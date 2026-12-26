using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// A entrada do chefão (cartão 113), a mesma para toda arena: o portão fecha, a criança e os bichos congelam, o
    /// diretor de cenas mostra o anel, o chefão chegando do jeito dele, o pouso (tremor, poeira, rugido) e um close.
    /// A cena termina parada no chefão com o convite "aperte quando estiver pronto" (<see cref="ReadyPrompt"/>); a luta só
    /// começa com um botão ou toque. Ao perder e voltar na mesma sessão, vale a versão curta (chefão já lá, um close).
    /// Não é MechanicBehaviour de propósito: a pausa do mundo desliga a arena e o chefão, e este corpo precisa seguir rodando.
    /// </summary>
    public sealed class BossIntro : MonoBehaviour
    {
        /// <summary>Jeito do chefão chegar.</summary>
        public enum Arrival { Drop, Rise, Walk, Fly }

        // Tabela por nome registrado (o que não está aqui cai em Drop).
        private static readonly Dictionary<string, Arrival> Arrivals = new Dictionary<string, Arrival>
        {
            { "boss_frog", Arrival.Drop }, { "boss_armadillo", Arrival.Drop }, { "boss_robot", Arrival.Drop },
            { "boss_slime", Arrival.Rise }, { "boss_flower", Arrival.Rise }, { "boss_magma", Arrival.Rise },
            { "boss_worm", Arrival.Rise }, { "boss_shadow", Arrival.Rise },
            { "boss_bull", Arrival.Walk }, { "boss_yeti", Arrival.Walk }, { "boss_duo", Arrival.Walk },
            { "boss_bird", Arrival.Fly }, { "boss_eagle", Arrival.Fly }, { "boss_storm", Arrival.Fly }, { "boss_glow", Arrival.Fly }
        };

        private const float ArenaShotS = 2.2f;         // câmera sobe e mostra o anel
        private const float ArriveAtS = 1.6f;          // o chefão começa a chegar ainda na tomada do anel
        private const float AfterLandS = 0.9f;         // câmera fica no pouso um tico depois
        private const float ReactionS = 1.2f;          // corte rápido na criança e no Bipe
        private const float HeroShotS = 3.0f;          // o close final (a cena fica parada nele)
        private const float ShortShotS = 2.0f;         // versão curta: só o close
        private const float HeroFill = 0.45f;           // fração da tela que o chefão ocupa no close
        private const float HeroLower = 0.17f;        // o chefão sobe na tela: o rodapé é do convite
        private const float OrbitDistM = 7f;
        private const float OrbitHeightM = 3.2f;
        private const float ShakeM = 0.3f;
        private const float ShakeS = 0.8f;
        private const float ReactionEmoteS = 1.4f;

        private const float DropHeightM = 16f;
        private const float RiseDepthM = 4f;
        private const float WalkLateralFactor = 0.45f; // do raio da arena
        private const float FlyOutFactor = 1.1f;       // do raio da arena
        private const float FlyHeightM = 9f;
        private const float HiddenDepthM = 80f;        // onde o chefão espera antes de chegar (debaixo do mundo)
        private const float BobM = 0.12f;
        private const float BobSteps = 5f;
        private const float BreathHz = 0.35f;
        private const float BreathAmount = 0.02f;
        private const float TurnRate = 6f;
        private const float LeaveSlackM = 1.5f;        // como na arena: além do raio mais isto, saiu do anel

        private static readonly Dictionary<Arrival, float> ArriveSeconds = new Dictionary<Arrival, float>
        {
            { Arrival.Drop, 0.9f }, { Arrival.Rise, 1.8f }, { Arrival.Walk, 2.2f }, { Arrival.Fly, 1.9f }
        };

        // Ajuste do close por chefão: fração da tela (fill) e altura da câmera (lift, m; 0 = a do tipo). Fino ou largo pede mais; atrás de pilar pede subir.
        private static readonly Dictionary<string, (float Fill, float Lift)> HeroTweaks = new Dictionary<string, (float, float)>
        {
            { "boss_bird", (0.8f, 0f) }, { "boss_eagle", (0.6f, 0f) }, { "boss_glow", (0.65f, 0f) }, { "boss_storm", (0.55f, 0f) },
            { "boss_magma", (0.6f, 0f) }, { "boss_worm", (0.45f, 4.5f) }, { "boss_yeti", (0.5f, 0f) }
        };

        private enum Phase { Scene, Waiting, Returning, Over }

        private GameContext _game;
        private CutsceneDirector _dir;
        private Transform _boss;
        private Rig _rig;
        private WormQueen _worm;   // a minhoca nasce escondida debaixo de um monte: na entrada aparece inteira
        private Transform _mark;
        private ReadyPrompt _prompt;
        private Vector3 _spot, _center, _outward, _lateral;
        private Arrival _arrival;
        private string _key, _track, _bossName;
        private Action _onLanded, _onDone;
        private bool _short, _landed, _started;
        private float _arriveAt, _arriveS, _radius;
        private Vector3 _baseScale;
        private Phase _phase;

        /// <summary>O jeito de o chefão registrado com esse nome chegar.</summary>
        public static Arrival ArrivalFor(string bossName) =>
            !string.IsNullOrEmpty(bossName) && Arrivals.TryGetValue(bossName, out var a) ? a : Arrival.Drop;

        /// <summary>A música de luta do chefão registrado com esse nome (cada um tem a sua).</summary>
        public static string TrackFor(string bossName) => Music.BossTrack(bossName);

        /// <summary>A cena está rodando ou esperando o aperto (a luta ainda não começou).</summary>
        public bool Active => _started && _phase != Phase.Over;

        /// <summary>
        /// Começa a entrada do chefão boss (já posto no lugar dele). Devolve null, sem mexer em nada, se não dá (sem diretor
        /// de cenas, outra cena tocando, algo falhou): quem chamou começa a luta na hora, como antes.
        /// onLanded roda no pouso (a música de luta entra); onDone, quando a cena acaba e a luta começa.
        /// </summary>
        public static BossIntro Play(GameContext game, Transform parent, string key, GameObject boss, string bossName,
            Vector3 center, float radius, Action onLanded, Action onDone)
        {
            var dir = game?.Cutscenes;
            if (dir == null || boss == null || game.Player?.Body == null || dir.Busy) return null;
            var go = new GameObject("BossIntro");
            go.transform.SetParent(parent, false);
            var intro = go.AddComponent<BossIntro>();
            try
            {
                if (intro.Begin(game, dir, key, boss.transform, bossName, TrackFor(bossName), center, radius, onLanded, onDone)) return intro;
            }
            catch (Exception e)
            {
                Debug.LogWarning("BossIntro: " + e.Message);
            }
            intro.Quit();
            Destroy(go);
            return null;
        }

        private bool Begin(GameContext game, CutsceneDirector dir, string key, Transform boss, string bossName, string track,
            Vector3 center, float radius, Action onLanded, Action onDone)
        {
            _radius = Mathf.Max(4f, radius);
            _bossName = bossName;
            _game = game; _dir = dir; _key = key; _boss = boss; _track = track; _center = center;
            _onLanded = onLanded; _onDone = onDone;
            _rig = boss.GetComponentInChildren<Rig>();
            _worm = boss.GetComponent<WormQueen>();
            _spot = boss.position;
            _baseScale = boss.localScale;
            _outward = Planar(_spot - _center);
            if (_outward.sqrMagnitude < 0.01f) _outward = Vector3.back;
            _outward.Normalize();
            _lateral = Vector3.Cross(Vector3.up, _outward);
            _arrival = ArrivalFor(bossName);
            _arriveS = ArriveSeconds[_arrival];
            _arriveAt = ArriveAtS;
            _short = dir.BossIntroduced(key);

            _mark = new GameObject("BossIntroMark").transform;
            _mark.SetParent(transform, false);
            _mark.position = _center;
            var actors = new Dictionary<string, Transform> { { "boss", boss }, { "mark", _mark } };
            _prompt = ReadyPrompt.Create(transform);

            // O diretor entra na cena dentro de um recorte torto (cartão 122): o que mexe no chefão e na música só roda
            // quando a tela está coberta (BeginScene), senão ele sumia do chão antes de a tela fechar.
            _started = true;
            _phase = Phase.Scene;
            if (dir.PlayCustom(Build(), actors, BeginScene)) return true;
            _started = false;
            return false;
        }

        // Começa de verdade: roda quando a cena abre, com a tela coberta.
        private void BeginScene()
        {
            _worm?.Reveal(true);
            _game.Audio.Play(Cue.BossSting, null, 1f);
            Music.ReleaseBattleTracks(_track);
            Music.Generated(_track);   // nasce aqui, no começo da cena, e não no pouso
            if (_short)
            {
                _landed = true;
                Place(_spot);
                Menace();
                _game.Audio.Battle(true, _track);
                _onLanded?.Invoke();
            }
            else Place(_spot + Vector3.down * HiddenDepthM);
        }

        // A cena: anel, chegada, pouso, corte na criança e no Bipe, close (e fica nele). Ou, na volta, só o close.
        private CutsceneDef Build()
        {
            var shots = new List<CutsceneShot>();
            var acts = new List<CutsceneAction>();
            float total;
            if (_short)
            {
                shots.Add(Closeup(ShortShotS));
                total = ShortShotS;
            }
            else
            {
                var landAt = _arriveAt + _arriveS;
                var chase = landAt + AfterLandS - ArenaShotS;
                shots.Add(new CutsceneShot { type = Cutscene.ShotRise, target = "prop:mark", seconds = ArenaShotS });
                shots.Add(new CutsceneShot { type = Cutscene.ShotOrbit, target = "prop:boss", seconds = chase, dist = OrbitDistM, lift = OrbitHeightM, cam = Cutscene.CamAuthor });
                shots.Add(new CutsceneShot { type = Cutscene.ShotHero, target = "hero", seconds = ReactionS });
                shots.Add(Closeup(HeroShotS));
                total = ArenaShotS + chase + ReactionS + HeroShotS;
                if (_arrival == Arrival.Rise)
                    acts.Add(new CutsceneAction { at = _arriveAt, act = Cutscene.ActShake, amount = ShakeM * 0.4f, seconds = _arriveS });
                acts.Add(new CutsceneAction { at = landAt, act = Cutscene.ActShake, amount = ShakeM, seconds = ShakeS });
                var react = landAt + AfterLandS;
                acts.Add(new CutsceneAction { at = react, act = Cutscene.ActEmote, actor = "hero", prop = "eye", seconds = ReactionEmoteS });
                acts.Add(new CutsceneAction { at = react + 0.15f, act = Cutscene.ActEmote, actor = "bipe", prop = "villain", seconds = ReactionEmoteS });
            }
            return new CutsceneDef
            {
                id = "boss_intro", seconds = total, hold = true,
                shots = shots.ToArray(), actions = acts.ToArray()
            };
        }

        private CutsceneShot Closeup(float seconds)
        {
            var t = HeroTweaks.TryGetValue(_bossName ?? "", out var v) ? v : (HeroFill, 0f);
            return new CutsceneShot { type = Cutscene.ShotCloseup, target = "prop:boss", seconds = seconds, fill = t.Item1, lift = t.Item2, lower = HeroLower };
        }

        // ---------- Quadro a quadro ----------

        private void Update()
        {
            if (!_started || _phase == Phase.Over) return;
            if (_boss == null) { Finish(); return; }
            // A criança foi levada para fora do anel (pausa: voltar ao ponto de salvar): a cena acaba e a arena recomeça a luta do zero.
            if (_phase != Phase.Returning && Planar(_game.Player.Body.position - _center).magnitude > _radius + LeaveSlackM) { _dir.Abort(); Finish(); return; }
            Drive();
            switch (_phase)
            {
                case Phase.Scene:
                    if (_dir.Holding) { _prompt.Show(true); _phase = Phase.Waiting; }
                    else if (!_dir.CustomPlaying) Finish();
                    break;
                case Phase.Waiting:
                    if (!_dir.CustomPlaying) Finish();
                    else if (_dir.HoldReady && ReadyInput.Pressed(_game.Input)) Go();
                    break;
                case Phase.Returning:
                    if (!_dir.CustomPlaying) Finish();
                    break;
            }
        }

        // Quem mexe no chefão durante a cena sou eu (a pausa do mundo o deixou parado): chegada, pouso e respiro de ameaça.
        private void Drive()
        {
            if (!_dir.Playing) return;   // a troca de tela ainda fecha: o chefão fica como estava
            if (_short || _landed)
            {
                Menace();
                return;
            }
            var u = Mathf.Clamp01((_dir.Elapsed - _arriveAt) / _arriveS);
            if (_dir.Elapsed < _arriveAt) return;
            var pos = Path(u, out var heading);
            Place(pos);
            Face(heading);
            if (_dir.Elapsed >= _arriveAt + _arriveS) Land();
        }

        private Vector3 Path(float u, out Vector3 heading)
        {
            heading = ToPlayer();
            var e = 1f - (1f - u) * (1f - u);
            switch (_arrival)
            {
                case Arrival.Rise:
                    return _spot + Vector3.down * (RiseDepthM * (1f - e));
                case Arrival.Walk:
                {
                    var from = _spot + _lateral * (WalkLateralFactor * _radius);
                    var s = Mathf.SmoothStep(0f, 1f, u);
                    var pos = Vector3.Lerp(from, _spot, s) + Vector3.up * (Mathf.Abs(Mathf.Sin(u * Mathf.PI * BobSteps)) * BobM);
                    if (u < 0.8f) heading = Planar(_spot - from);
                    return pos;
                }
                case Arrival.Fly:
                {
                    var from = _spot + _outward * (FlyOutFactor * _radius) + Vector3.up * FlyHeightM;
                    _rig?.SetMode(RigMode.Fly);
                    return Vector3.Lerp(from, _spot, e);
                }
                default:
                    return Vector3.Lerp(_spot + Vector3.up * DropHeightM, _spot, u * u);
            }
        }

        private void Land()
        {
            _landed = true;
            Place(_spot);
            _rig?.SetMode(RigMode.Normal);
            Dust.Ring(transform, _spot, 1f, 20);
            Dust.Land(transform, _spot, 10);
            _game.Audio.Play(Cue.Land, _spot, 1f);
            _game.Audio.Play(Cue.Gong, _spot, 0.9f);
            _game.Audio.Play(Cue.VoiceBossWarn, _spot, 1f);
            Boca.Grito(_boss, (_game.Audio as SynthAudio)?.LastClip);
            if (_rig != null) { _rig.Play(RigShot.Attack); _rig.FaceOverride = RigFace.Angry; }
            _dir.MarkBossIntroduced(_key);
            _game.Audio.Battle(true, _track);
            _onLanded?.Invoke();
        }

        // Parado, o chefão encara a criança e respira devagar.
        private void Menace()
        {
            if (_boss == null) return;
            Face(ToPlayer());
            if (_rig != null) _rig.FaceOverride = RigFace.Angry;
            _boss.localScale = _baseScale * (1f + BreathAmount * Mathf.Sin(Time.time * BreathHz * Mathf.PI * 2f));
        }

        private void Go()
        {
            _prompt.Go();
            _game.Audio.Play(Cue.ArenaStart, null, 0.9f);
            _game.Audio.Play(Cue.Chime, null, 0.8f);
            if (_boss != null)
            {
                _boss.localScale = _baseScale;
                if (_rig != null) _rig.FaceOverride = null;
                // A criança volta a olhar para o chefão: a câmera de jogo fica atrás dela, de frente para ele.
                var to = ToPlayer() * -1f;
                _game.Player.Teleport(_game.Player.Body.position, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            }
            _dir.ReleaseHold();
            _phase = Phase.Returning;
        }

        private void Finish()
        {
            if (_phase == Phase.Over) return;
            _phase = Phase.Over;
            Quit();
            _onDone?.Invoke();
            _onDone = null;
            if (_prompt != null && _prompt.Going) Destroy(gameObject, 1f);
            else Destroy(gameObject);
        }

        // Devolve o chefão ao normal (tamanho, rosto, lugar) e esconde o convite.
        private void Quit()
        {
            if (_boss != null)
            {
                _boss.localScale = _baseScale;
                if (_started) Place(_spot);
                if (_rig != null) _rig.FaceOverride = null;
                if (!_dir.CustomPlaying) _worm?.Reveal(false);
            }
            if (_prompt != null) _prompt.Show(false);
        }

        private void OnDestroy()
        {
            // A fase saiu do ar ou a arena foi desfeita no meio da cena: nada fica congelado.
            if (_started && _dir != null && _dir.CustomPlaying) _dir.Abort();
            if (_started && _phase != Phase.Over) Quit();
        }

        // ---------- Pequenas contas ----------

        private void Place(Vector3 at)
        {
            if (_boss != null) _boss.position = at;
        }

        private Vector3 ToPlayer() => Planar(_game.Player.Body.position - _boss.position);

        private void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 1e-4f) return;
            var want = Quaternion.LookRotation(dir.normalized, Vector3.up);
            _boss.rotation = Quaternion.Slerp(_boss.rotation, want, 1f - Mathf.Exp(-TurnRate * Time.deltaTime));
        }

        private static Vector3 Planar(Vector3 v) { v.y = 0f; return v; }
    }
}
