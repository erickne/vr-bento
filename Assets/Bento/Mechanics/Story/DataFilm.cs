using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Cena montada só pelos dados (cartão 126, transições de fase): o par no lugar da criança, o elenco que a cena
    /// pede de frente para ele, e cada tomada encenada por um preset (conversa, chegada, vilao, festa, horizonte) com a
    /// câmera do preset ou a pedida (dois, close, ombro, sobe, aberto). O tempo vem das falas; sem nave, sem roteiro.
    /// </summary>
    public sealed class DataFilm : ChapterFilm
    {
        /// <summary>Tomada sem tempo nos dados (s).</summary>
        private const float DefaultShotS = 3f;
        private const float CastAheadM = 3.4f, CastGapM = 1.6f;
        private const float WalkInM = 4f, WalkInPart = 0.55f;   // chegada: anda isto, nesta parte da tomada
        private const float RevealS = 0.9f;                      // vilão: aparece depois disto
        private const float HopEveryS = 0.8f;                    // festa: pulinhos
        private const float OrbitDegPerS = 14f;
        private static readonly Color RevealPuff = new Color(0.55f, 0.3f, 0.75f);
        // nave: o herói põe a engrenagem, o motor tosse, a nave dá pulinhos. pouso: a nave desce aos pulos e assenta.
        private const float BesideShipM = 3.4f, ShipGapM = 1.8f, ShipRadiusMaxM = 4.5f, ShipSkinM = 0.7f;
        private float _shipR;
        private const float GearFlyFromS = 0.6f, GearFlyS = 1.8f;   // devagar, para a criança ver a peça entrar
        private const float GearScale = 1.1f, GearArcM = 1.6f;
        private const float HopS = 0.55f, HopM = 0.9f;
        private const int Hops = 2;
        private const float LandFromM = 16f, LandS = 2f;
        private const float GearCloseM = 4.2f;
        private const float HorizonRoomM = 4f, HorizonFacing = 40f, HorizonLookM = 2.5f;
        private Vector3 _lookDir = Vector3.forward, _wideDir;
        private const float WideFacing = 60f;
        private const float WideM = 7.5f, WideUpM = 2.8f;   // alto o bastante para não entrar no morro da fase
        private const float WalkSideMps = 0.45f;          // o bicho da cena passa andando
        private static readonly Color Smoke = new Color(0.55f, 0.55f, 0.6f);
        private static readonly Color Gold = new Color(1f, 0.8f, 0.2f);

        private readonly NarrationFilm _def;
        private readonly List<Transform> _cast = new List<Transform>();
        private readonly Dictionary<Transform, float> _faceUp = new Dictionary<Transform, float>();
        private Vector3 _castAt, _walkFrom;
        private bool _hero = true, _bipe = true;
        private float _hopT;
        private Transform _ship, _gear;
        private Vector3 _shipRest;
        private float _hopAt = -1f;
        private GameObject _fire;
        private Light _gearLamp;
        private float _sparkT;

        /// <summary>Cena dos dados def.</summary>
        public DataFilm(NarrationFilm def) { _def = def; }

        /// <summary>Os dados têm o que montar uma cena (tomadas ou falas)?</summary>
        public static bool Buildable(NarrationFilm def) => def != null && (def.shots.Length > 0 || def.lines.Length > 0);

        /// <inheritdoc/>
        public override int Shots
        {
            get
            {
                var n = _def.shots.Length;
                foreach (var line in _def.lines) if (line != null) n = Mathf.Max(n, line.shot);
                return Mathf.Max(1, n);
            }
        }

        /// <inheritdoc/>
        public override float MinSeconds(int shot)
        {
            var s = Shot(shot);
            return s != null && s.seconds > 0f ? s.seconds : DefaultShotS;
        }

        /// <inheritdoc/>
        public override bool NeedsRocket => false;

        private NarrationShot Shot(int shot) => shot >= 0 && shot < _def.shots.Length ? _def.shots[shot] : null;
        private string Preset(int shot) => string.IsNullOrEmpty(Shot(shot)?.preset) ? "conversa" : Shot(shot).preset;

        /// <inheritdoc/>
        public override void Setup()
        {
            // Os finais ficam sem paredão no fundo; as passagens de fase seguem como estão.
            Film.ClearBackdrop = !string.IsNullOrEmpty(Film.Id) && Film.Id.EndsWith("-final");
            var first = Preset(0);
            _ship = (first == "nave" || first == "pouso") && Film.Rocket != null ? Film.Rocket.Ship : null;
            if (_ship != null)
            {
                // O par fica do lado da nave que dá para onde a criança começa; na nave, olha para ela; no pouso, para a fase.
                _shipRest = _ship.position;
                var ground = Film.Ground(Film.ShipCenter);
                var away = FilmKit.Flat(Film.Spawn - ground, Quaternion.Euler(0f, Film.SpawnYaw, 0f) * Vector3.forward);
                // Nave grande ou deitada: os dois ficam fora dela (a lente também), pelo tamanho de verdade.
                _shipR = ShipRadius(ground);
                var at = ground + away * Mathf.Max(BesideShipM, _shipR + ShipGapM);
                StagePair(at, first == "nave" ? -away : away);
                // Na nave a lente fica de lado (nunca do lado da nave, que a engoliria): o herói e a nave de perfil.
                if (first == "nave") CamDir = Film.SkyDir(Pair, Ahead, 4f, Right, true, WideFacing);
            }
            else StagePair();
            var others = new List<string>();
            _hero = _bipe = _def.cast.Length == 0;
            foreach (var who in _def.cast)
            {
                if (who == Narration.Hero) _hero = true;
                else if (who == Narration.Bipe) _bipe = true;
                else if (!string.IsNullOrEmpty(who)) others.Add(who);
            }
            // Quem fala tem de aparecer: herói e Bipe entram sozinhos se tiverem falas.
            foreach (var line in _def.lines)
            {
                var speaker = Narration.SpeakerOf(line);
                if (speaker == Narration.Hero) _hero = true;
                if (speaker == Narration.Bipe) _bipe = true;
            }
            if (!_hero) Film.HideHero(true);
            if (!_bipe && Film.Bipe != null) Film.Bipe.gameObject.SetActive(false);
            _castAt = Film.Ground(Pair + Ahead * CastAheadM);
            var across = Vector3.Cross(Vector3.up, Ahead);
            for (var i = 0; i < others.Count; i++)
            {
                var at = Film.Ground(_castAt + across * ((i - (others.Count - 1) * 0.5f) * CastGapM));
                // "capuz=bunny": quem fala (capuz) com o desenho dado (bunny); sem "=", o nome é os dois.
                var cut = others[i].IndexOf('=');
                var speaker = cut < 0 ? others[i] : others[i].Substring(0, cut);
                var kind = cut < 0 ? KindOf(others[i]) : others[i].Substring(cut + 1);
                var t = Film.Prop(kind, at, Quaternion.LookRotation(FilmKit.Flat(Pair - at, -Ahead)).eulerAngles.y);
                if (t == null) continue;
                var up = Height(t);
                _cast.Add(t);
                _faceUp[t] = up * 0.8f;
                Film.Cast(speaker, t, up + 0.3f, i % 2 == 0 ? 0.5f : -0.5f);
                foreach (var line in _def.lines) if (Narration.SpeakerOf(line) == speaker) _speakers.Add(t);
            }
            _walkFrom = Film.Ground(HeroAt - Ahead * WalkInM);
            if (_ship != null && first == "pouso")
            {
                // Começa lá em cima, sem ninguém: o par só aparece depois que ela assenta.
                _ship.position = _shipRest + Vector3.up * LandFromM;
                Film.HideHero(true);
                if (Film.Bipe != null) Film.Bipe.gameObject.SetActive(false);
            }
        }

        // O nome do personagem vira o desenho dele; qualquer outro nome é um desenho de StoryProps.
        private static string KindOf(string who)
        {
            switch (who)
            {
                case Narration.Capuz: return "hooded";
                default: return who;   // magma, ferrugem, zuca, deer, bunny, alien...
            }
        }

        private static float Height(Transform t)
        {
            var top = t.position.y;
            foreach (var r in t.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
            return Mathf.Clamp(top - t.position.y, 0.5f, 6f);
        }

        /// <inheritdoc/>
        public override void Enter(int shot)
        {
            var preset = Preset(shot);
            foreach (var t in _cast) if (t != null) t.gameObject.SetActive(preset != "vilao" || shot > FirstReveal());
            // Olham para onde está o alvo, mas por um lado aberto (sem muro na frente): é o que a câmera mostra.
            var toTarget = FilmKit.Flat(Target(shot) - Pair, Ahead);
            // SkyDir dá o lado da lente (com o fundo aberto atrás dos dois): eles olham para o lado contrário.
            _lookDir = Shot(shot)?.look == "elenco" ? toTarget : -Film.SkyDir(Pair, Vector3.zero, HorizonRoomM, -toTarget, true, HorizonFacing);
            if (preset == "horizonte") PlacePair(_lookDir);
            else if (preset == "chegada") Film.PlaceHero(_walkFrom, HeroAt);
            else if (preset == "nave" && _ship != null) PlacePair(FilmKit.Flat(Film.ShipCenter - HeroAt, Ahead));
            else if (preset == "pouso" && _ship != null) { }
            else PlacePair(_cast.Count > 0 ? FilmKit.Flat(_castAt - HeroAt, Ahead) : CamDir);
            if (preset == "festa")
            {
                Fx.Confetti(Film.Root, Pair + Vector3.up * 2f, 40);
                Film.Sfx(Cue.ConfettiPop, 0.5f);
                foreach (var t in _cast)
                {
                    var rig = t != null ? t.GetComponentInChildren<Rig>() : null;
                    if (rig != null) { rig.SetMode(RigMode.Cheer); rig.FaceOverride = RigFace.Happy; }
                }
            }
        }

        private int FirstReveal()
        {
            for (var i = 0; i < Shots; i++) if (Preset(i) == "vilao") return i;
            return -1;
        }

        // Para onde olhar: a engrenagem mais perto, a nave ou o elenco.
        private Vector3 Target(int shot)
        {
            switch (Shot(shot)?.look)
            {
                case "nave": return Film.ShipCenter;
                case "elenco": return _cast.Count > 0 ? _castAt + Vector3.up : GearAt;
                default: return GearAt + Vector3.up * 0.8f;
            }
        }

        /// <inheritdoc/>
        public override void Tick(int shot, float u, float dt)
        {
            var len = Film.ShotLength(shot);
            var k = u / Mathf.Max(0.1f, len);
            var preset = Preset(shot);
            switch (preset)
            {
                case "chegada":
                {
                    var w = FilmKit.Ease(k / WalkInPart);
                    var at = Film.Ground(Vector3.Lerp(_walkFrom, HeroAt, w));
                    Film.PlaceHero(at, w < 1f ? HeroAt + Ahead : HeroAt + CamDir);
                    if (Film.Bipe != null) Film.Bipe.Stage(at + Right * 0.95f + Vector3.up * 0.8f, w < 1f ? at + Ahead * 3f : HeroHead);
                    if (w < 1f && Film.Once("passos")) Film.Sfx(Cue.Whoosh, 0.25f);
                    break;
                }
                case "vilao":
                    if (u >= RevealS && Film.Once("revela" + shot))
                    {
                        foreach (var t in _cast)
                        {
                            if (t == null) continue;
                            t.gameObject.SetActive(true);
                            Fx.Puff(Film.Root, t.position + Vector3.up * 0.6f, RevealPuff, 14, 1.2f, 1.6f);
                        }
                        Film.Sfx(Cue.BossSting, 0.45f);
                        Film.Avatar()?.Hit();
                    }
                    LookAt(_castAt + Vector3.up);
                    break;
                case "festa":
                    _hopT -= dt;
                    if (_hopT <= 0f)
                    {
                        _hopT = HopEveryS;
                        Film.Avatar()?.OnLand();
                        Sparkle.Play(Film.Root, Pair + Vector3.up, 6);
                    }
                    break;
                case "nave":
                    if (_ship != null) { ShipGear(shot, u, dt); return; }
                    break;
                case "pouso":
                    if (_ship != null) { Landing(shot, u, k, dt); return; }
                    break;
                case "horizonte":
                    LookAt(Target(shot));
                    if (Film.Once("brilho" + shot)) Sparkle.Play(Film.Root, Target(shot), 12);
                    break;
            }
            Camera(shot, preset, u, k);
        }

        // nave: a engrenagem voa da mão do herói para a nave, o motor tosse fumaça; na última fala ela pula (Segura!).
        private void ShipGear(int shot, float u, float dt)
        {
            var center = Film.ShipCenter;
            if (u >= GearFlyFromS && _gear == null && Film.Once("engrenagem"))
            {
                _gear = Art.Soft(PecaMesh.Gear(), Film.Root, HeroHead, Gold).transform;
                _gear.localScale = Vector3.one * GearScale;
                _gearLamp = Film.Lamp("GearGlow", HeroHead, Gold, 4f, 3f);
                Film.Avatar()?.OnLand();
            }
            var f = (u - GearFlyFromS) / GearFlyS;
            if (_gear != null && f <= 1f)
            {
                var p = Vector3.Lerp(HeroHead + Vector3.up * 0.3f, center, FilmKit.Ease(f)) + Vector3.up * Mathf.Sin(f * Mathf.PI) * GearArcM;
                _gear.position = p;
                _gear.rotation = Quaternion.LookRotation(CamDir) * Quaternion.Euler(0f, 0f, u * 240f);   // de frente para a câmera, girando
                if (_gearLamp != null) _gearLamp.transform.position = p;
                _sparkT -= dt;
                if (_sparkT <= 0f) { _sparkT = 0.12f; Sparkle.Play(Film.Root, p, 3); }
            }
            else if (_gear != null && Film.Once("encaixou"))
            {
                Object.Destroy(_gear.gameObject);
                if (_gearLamp != null) Object.Destroy(_gearLamp.gameObject);
                Sparkle.Play(Film.Root, center, 14);
                Fx.Puff(Film.Root, center + Vector3.up * 1.2f, Smoke, 10, 0.9f, 1.4f);
                Film.Shake(0.35f);
                Film.Sfx(Cue.Rumble, 0.35f);
            }
            // O pulo vem quando começa a última fala (o "Segura!"), ou no fim da tomada se só há uma fala.
            var last = Film.Voice.Cues(shot);
            if (_hopAt < 0f && last.Count > 1 && Film.Voice.Current == last[last.Count - 1]) _hopAt = u + 0.6f;
            if (_hopAt < 0f && last.Count <= 1 && u > Film.ShotLength(shot) * 0.65f) _hopAt = u;
            var hop = _hopAt >= 0f ? u - _hopAt : -1f;
            if (hop >= 0f && hop < HopS * Hops)
            {
                var h = Mathf.Repeat(hop, HopS) / HopS;
                _ship.position = _shipRest + Vector3.up * (Mathf.Sin(h * Mathf.PI) * HopM);
                if (Film.Once("pulo" + Mathf.FloorToInt(hop / HopS))) Fx.Puff(Film.Root, Film.Ground(center), Smoke, 6, 0.7f, 1f);
            }
            else if (hop >= HopS * Hops && Film.Once("assentou"))
            {
                _ship.position = _shipRest;
                Dust.Ring(Film.Root, Film.Ground(center), 1.2f, 16);
                Film.Shake(0.25f);
            }
            // Câmera: os dois e a nave juntos enquanto a engrenagem voa e a nave pula; senão, close de quem fala.
            var flying = u >= GearFlyFromS - 0.2f && u < GearFlyFromS + GearFlyS + 0.6f;
            var hopping = _hopAt >= 0f && hop >= -0.6f && hop < HopS * Hops + 0.5f;
            if (flying)
            {
                // Perto, de lado: a mão do herói e a porta da nave no mesmo quadro, a peça cruzando entre elas.
                var path = OutsideShip(Vector3.Lerp(HeroHead, center, 0.45f), center) + Vector3.up * 0.2f;
                var back = Mathf.Max(GearCloseM, Vector3.Distance(HeroHead, center) * 0.9f);
                Film.Aim(path, path + CamDir * back + Vector3.up * 0.4f, path);
            }
            else if (hopping || !Film.Voice.Talking) Wide(OutsideShip(Vector3.Lerp(Pair, center, 0.45f), center), u, WideM);
            else Speaker(0.5f);
        }

        // pouso: a nave desce em pulos curtos do alto e assenta com poeira; o par sai dela; o bicho da cena passa.
        private void Landing(int shot, float u, float k, float dt)
        {
            var center = Film.ShipCenter;
            if (u < LandS)
            {
                var f = u / LandS;
                var fall = 1f - FilmKit.Ease(f);
                _ship.position = _shipRest + Vector3.up * (LandFromM * fall * fall + Mathf.Abs(Mathf.Sin(f * Mathf.PI * 3f)) * 0.6f * fall);
                if (_fire == null) _fire = Fx.Fire(_ship, Vector3.zero, 1.2f);
            }
            else if (Film.Once("pousou"))
            {
                _ship.position = _shipRest;
                if (_fire != null) { Object.Destroy(_fire); _fire = null; }
                Dust.Ring(Film.Root, Film.Ground(center), 2f, 22);
                Fx.Puff(Film.Root, Film.Ground(center), Smoke, 12, 1.2f, 1.6f);
                Film.Shake(0.4f);
                Film.Sfx(Cue.LandHard, 0.45f);
                Film.HideHero(false);
                if (Film.Bipe != null) Film.Bipe.gameObject.SetActive(true);
                PlacePair(Ahead);
                Fx.Puff(Film.Root, Pair, Color.white, 8, 0.6f, 1f);
            }
            // O bicho da cena que não fala passa andando de lado na frente do par.
            var across = Vector3.Cross(Vector3.up, Ahead);
            foreach (var t in _cast)
                if (t != null && IsWalker(t))
                    t.position = Film.Ground(t.position + across * WalkSideMps * dt);
            if (u < LandS + 0.4f) { Wide(Vector3.Lerp(_shipRest, center, 0.5f) + Vector3.up * 1.5f, u, WideM + 4f, 2.5f); return; }
            Camera(shot, "pouso", u, k);
        }

        private readonly HashSet<Transform> _speakers = new HashSet<Transform>();
        private bool IsWalker(Transform t) => !_speakers.Contains(t);

        // Plano aberto girando devagar em volta de mid (do lado da câmera dos dois).
        private void Wide(Vector3 mid, float u, float dist, float up = WideUpM)
        {
            // O lado do plano aberto é escolhido uma vez (perto do lado dos dois), com espaço para a lente inteira.
            if (_wideDir == Vector3.zero) _wideDir = Film.SkyDir(mid, Vector3.zero, dist, CamDir, true, WideFacing);
            var dir = Quaternion.Euler(0f, Mathf.Clamp((u - 2f) * OrbitDegPerS * 0.6f, -12f, 12f), 0f) * _wideDir;
            Film.Aim(mid, mid + dir * dist + Vector3.up * up, mid);
        }

        /// <inheritdoc/>
        public override void Teardown()
        {
            if (_fire != null) Object.Destroy(_fire);
            if (_gear != null) Object.Destroy(_gear.gameObject);
            if (_gearLamp != null) Object.Destroy(_gearLamp.gameObject);
        }

        private void Camera(int shot, string preset, float u, float k)
        {
            var cam = Shot(shot)?.camera;
            if (string.IsNullOrEmpty(cam))
                cam = preset == "chegada" ? "dois" : preset == "pouso" ? "aberto" : preset == "horizonte" ? "sobe" : preset == "festa" ? "aberto"
                    : preset == "vilao" ? (u < RevealS + 1.4f ? "ombro" : "close") : "close";
            switch (cam)
            {
                case "dois": TwoShot(k); break;
                case "ombro": Over(_cast.Count > 0 && preset != "horizonte" ? _castAt + Vector3.up : Target(shot), k); break;
                case "sobe": Horizon(k); break;
                case "aberto":
                {
                    var dir = Quaternion.Euler(0f, (k - 0.5f) * OrbitDegPerS * Film.ShotLength(shot), 0f) * CamDir;
                    var mid = _cast.Count > 0 ? Vector3.Lerp(Pair, _castAt + Vector3.up, 0.4f) : Pair;
                    Film.Aim(mid, mid + dir * 6.5f + Vector3.up * 1.6f, mid);
                    break;
                }
                default: Speaker(k); break;
            }
        }

        // Ponto de mira fora do casco: dentro dele o desvio de parede da câmera não vê nada e a lente entra na nave.
        private Vector3 OutsideShip(Vector3 p, Vector3 center)
        {
            var flat = p - center;
            flat.y = 0f;
            var keep = _shipR + ShipSkinM;
            if (flat.magnitude >= keep) return p;
            var dir = FilmKit.Flat(flat, FilmKit.Flat(Pair - center, Ahead));
            return new Vector3(center.x, p.y, center.z) + dir * keep;
        }

        // Quanto a nave ocupa no chão a partir do centro (raio horizontal das peças dela).
        private float ShipRadius(Vector3 ground)
        {
            var radius = 0f;
            foreach (var mesh in _ship.GetComponentsInChildren<MeshRenderer>())
            {
                var b = mesh.bounds;
                var dx = Mathf.Max(Mathf.Abs(b.min.x - ground.x), Mathf.Abs(b.max.x - ground.x));
                var dz = Mathf.Max(Mathf.Abs(b.min.z - ground.z), Mathf.Abs(b.max.z - ground.z));
                radius = Mathf.Max(radius, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return Mathf.Min(radius, ShipRadiusMaxM);
        }

        // Por trás dos dois, subindo um pouco: eles no terço de baixo, grandes, e o caminho aberto à frente
        // (a mira fica perto, nunca no alvo lá longe: senão os dois somem na borda da tela).
        private void Horizon(float k)
        {
            var e = FilmKit.Ease(k);
            var side = Vector3.Cross(Vector3.up, _lookDir);
            var want = Pair - _lookDir * (2.6f + 1.0f * e) + side * 0.9f + Vector3.up * (1.0f + 0.5f * e);
            Film.Aim(Pair + Vector3.up * 0.4f, want, Pair + _lookDir * HorizonLookM + Vector3.up * 0.55f);
        }

        // Close de quem fala: herói, Bipe ou alguém do elenco; sem fala, os dois.
        private void Speaker(float k)
        {
            var who = Film.ActorOf(Film.Voice.Speaker);
            if (who != null && _faceUp.TryGetValue(who, out var up))
            {
                var face = who.position + Vector3.up * up;
                var dir = FilmKit.Flat(Pair - who.position, CamDir) + Vector3.Cross(Vector3.up, CamDir) * 0.35f;
                var dist = Mathf.Clamp(up * 2.2f, 1.6f, 8f);
                Film.Aim(face, face + dir.normalized * Mathf.Lerp(dist + 0.3f, dist, FilmKit.Ease(k)) + Vector3.up * 0.15f, face);
                return;
            }
            if (Film.Voice.Speaker == Narration.Bipe && _bipe && Film.Voice.Talking) CloseBipe(k);
            else if (Film.Voice.Speaker == Narration.Hero && _hero && Film.Voice.Talking) CloseHero(k);
            else TwoShot(k);
        }
    }
}
