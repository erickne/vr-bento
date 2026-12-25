using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Maestro das zonas de clima de um nível (um só, na raiz do nível): acha a zona mais de dentro onde a criança está e
    /// mistura em BlendSeconds o visual do nível com o da zona, trocando também música e ambiente. Volta ao sair.
    /// Por cima de tudo vem o clima de luta (cartão 82): enquanto alguém pede (a arena do chefão), escurece em volta,
    /// fecha a névoa e apaga o céu, no dia e no escuro, e devolve quando ninguém mais pede, na volta ao começo ou no fim do nível.
    /// </summary>
    public sealed class MoodDirector : MonoBehaviour
    {
        /// <summary>Tempo da mistura de visual e música, em segundos.</summary>
        public const float BlendSeconds = 1f;

        private static readonly int FogColorId = Shader.PropertyToID("_VrFogColor");
        private static readonly int FogRangeId = Shader.PropertyToID("_VrFogRange");
        private static readonly int SkyTintId = Shader.PropertyToID("_VrSkyTint");
        private static readonly int GroundTintId = Shader.PropertyToID("_VrGroundTint");
        private static readonly int DarkId = Shader.PropertyToID("_VrDark");
        private static readonly int HorizonId = Shader.PropertyToID("_Horizon");
        private static readonly int ZenithId = Shader.PropertyToID("_Zenith");
        private static readonly int SunAmountId = Shader.PropertyToID("_SunAmount");
        private static readonly int CloudsId = Shader.PropertyToID("_Clouds");
        private static readonly int StarsId = Shader.PropertyToID("_Stars");

        /// <summary>Clima de luta: escuro mínimo (0 a 1); de dia vira um fim de tarde fundo, não breu.</summary>
        public const float DramaDark = 0.72f;
        /// <summary>Em lugar já escuro, quanto o clima de luta passa do escuro de lá (senão nada mudaria na caverna).</summary>
        public const float DramaExtraDark = 0.15f;
        /// <summary>Nunca mais escuro que isto: o chão, as bordas e os perigos continuam à vista.</summary>
        public const float DramaMaxDark = 0.88f;
        /// <summary>Fração do sol que sobra na luta (as tochas mandam).</summary>
        public const float DramaSun = 0.4f;
        /// <summary>Fração da luz ambiente que sobra na luta.</summary>
        public const float DramaAmbient = 0.5f;
        /// <summary>Névoa da luta, em metros da câmera: o anel fica, o resto some no escuro.</summary>
        public const float DramaFogStartM = 22f, DramaFogEndM = 62f;
        /// <summary>Quanto a névoa e o céu vão para a cor da luta.</summary>
        public const float DramaFogMix = 0.85f;
        /// <summary>Estrelas que aparecem no céu da luta (0 a 1).</summary>
        public const float DramaStars = 0.6f;
        private static readonly Color DramaFog = new Color(0.11f, 0.09f, 0.18f);

        /// <summary>O visual que a zona mexe.</summary>
        public struct Look
        {
            public Color Fog, Sky, Ground, Sun, Ambient, Background;
            public Vector2 FogRange;
            public float Dark, SunIntensity;
            /// <summary>Clima de caverna do shader do estilo (0 a 1).</summary>
            public float Cave;

            /// <summary>Mistura dois visuais.</summary>
            public static Look Lerp(Look a, Look b, float t) => new Look
            {
                Fog = Color.Lerp(a.Fog, b.Fog, t), Sky = Color.Lerp(a.Sky, b.Sky, t), Ground = Color.Lerp(a.Ground, b.Ground, t),
                Sun = Color.Lerp(a.Sun, b.Sun, t), Ambient = Color.Lerp(a.Ambient, b.Ambient, t),
                Background = Color.Lerp(a.Background, b.Background, t), FogRange = Vector2.Lerp(a.FogRange, b.FogRange, t),
                Dark = Mathf.Lerp(a.Dark, b.Dark, t), SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t),
                Cave = Mathf.Lerp(a.Cave, b.Cave, t)
            };
        }

        private readonly List<MoodZone> _zones = new List<MoodZone>();
        private GameContext _game;
        private bool _captured, _snap;
        private Look _base, _from, _to, _now;
        private float _t = 1f;
        private Light _sun;
        private AudioSource _music;
        private string _clipKey;
        private string _baseAmbience;
        private System.IDisposable _sub;
        private readonly List<Object> _dramaOwners = new List<Object>();
        private float _drama;
        private Material _sky;
        private Color _skyHorizon, _skyZenith;
        private float _skySun, _skyClouds, _skyStars;

        /// <summary>A zona onde a criança está (null fora de todas).</summary>
        public MoodZone Current { get; private set; }
        /// <summary>Quanto da mistura já andou (1 = chegou).</summary>
        public float Progress => _t;
        /// <summary>O visual aplicado agora.</summary>
        public Look Now => _now;
        /// <summary>Tema da música pedida agora (null = a do nível).</summary>
        public string MusicKey { get; private set; }
        /// <summary>Quanto da música da zona está tocando (0 a 1).</summary>
        public float MusicBlend { get; private set; }
        /// <summary>Quanto do clima de luta está aplicado agora (0 a 1, anda em BlendSeconds).</summary>
        public float Drama => _drama;
        /// <summary>Alguém está pedindo o clima de luta agora?</summary>
        public bool DramaWanted
        {
            get { _dramaOwners.RemoveAll(o => o == null); return _dramaOwners.Count > 0; }
        }

        /// <summary>O maestro do nível (cria na raiz do nível se ainda não há).</summary>
        public static MoodDirector For(GameContext game, GameObject root)
        {
            var d = root.GetComponent<MoodDirector>();
            if (d == null)
            {
                d = root.AddComponent<MoodDirector>();
                d._game = game;
                d._sub = game.Events.Subscribe<PlayerRespawned>(_ => d._snap = true);
            }
            return d;
        }

        /// <summary>Registra uma zona.</summary>
        public void Add(MoodZone zone) { if (!_zones.Contains(zone)) _zones.Add(zone); }
        /// <summary>Tira uma zona.</summary>
        public void Remove(MoodZone zone) => _zones.Remove(zone);

        /// <summary>
        /// Pede (on) ou solta o clima de luta. Vale enquanto houver alguém pedindo; quem é destruído solta sozinho.
        /// Liga o campo de luzes do nível na hora, para as tochas de quem pediu já entrarem nele.
        /// </summary>
        public void SetDrama(Object owner, bool on)
        {
            if (owner == null) return;
            if (!on) { _dramaOwners.Remove(owner); return; }
            if (_dramaOwners.Contains(owner)) return;
            _dramaOwners.Add(owner);
            if (GetComponent<GlowField>() == null) GlowField.Apply(_game, transform, Shader.GetGlobalFloat(DarkId));
        }

        /// <summary>O visual com o clima de luta por cima, t de 0 (nada) a 1 (luta).</summary>
        public static Look Dramatize(Look a, float t)
        {
            if (t <= 0f) return a;
            var goal = Mathf.Min(DramaMaxDark, Mathf.Max(DramaDark, a.Dark + DramaExtraDark));
            var b = a;
            b.Dark = Mathf.Lerp(a.Dark, Mathf.Max(a.Dark, goal), t);
            b.SunIntensity = a.SunIntensity * Mathf.Lerp(1f, DramaSun, t);
            b.Ambient = a.Ambient * Mathf.Lerp(1f, DramaAmbient, t);
            b.Fog = Color.Lerp(a.Fog, DramaFog, DramaFogMix * t);
            b.FogRange = Vector2.Lerp(a.FogRange, new Vector2(Mathf.Min(a.FogRange.x, DramaFogStartM), Mathf.Min(a.FogRange.y, DramaFogEndM)), t);
            b.Background = Color.Lerp(a.Background, DramaFog, t);
            return b;
        }

        private void Capture()
        {
            _captured = true;
            foreach (var light in GetComponentsInChildren<Light>(true))
                if (light.type == LightType.Directional) { _sun = light; break; }
            var cam = _game.Camera?.Camera;
            var range = Shader.GetGlobalVector(FogRangeId);
            _base = new Look
            {
                Fog = Shader.GetGlobalColor(FogColorId), FogRange = new Vector2(range.x, range.y),
                Sky = Shader.GetGlobalColor(SkyTintId), Ground = Shader.GetGlobalColor(GroundTintId), Dark = Shader.GetGlobalFloat(DarkId),
                Cave = ToyLook.Cave,
                Sun = _sun != null ? _sun.color : Color.white, SunIntensity = _sun != null ? _sun.intensity : 1f,
                Ambient = RenderSettings.ambientLight, Background = cam != null ? cam.backgroundColor : Color.black
            };
            _now = _from = _to = _base;
            // O céu do nível (domo): a luta apaga o sol e as nuvens e acende estrelas.
            var dome = GetComponentInChildren<SkyDome>(true);
            var r = dome != null ? dome.GetComponent<MeshRenderer>() : null;
            _sky = r != null ? r.sharedMaterial : null;
            if (_sky != null && _sky.HasProperty(HorizonId))
            {
                _skyHorizon = _sky.GetColor(HorizonId);
                _skyZenith = _sky.GetColor(ZenithId);
                _skySun = _sky.GetFloat(SunAmountId);
                _skyClouds = _sky.GetFloat(CloudsId);
                _skyStars = _sky.GetFloat(StarsId);
            }
            else _sky = null;
        }

        /// <summary>O visual de dentro de uma zona.</summary>
        public static Look For(MoodZone zone)
        {
            var theme = LevelTheme.For(zone.Theme);
            LookSetup.Tints(theme, out var sky, out var ground);
            var dark = zone.Dark;
            return new Look
            {
                Fog = theme.Fog, FogRange = new Vector2(theme.FogStart, theme.FogEnd), Sky = sky, Ground = ground, Dark = dark,
                Sun = theme.SunColor * theme.LightTint, SunIntensity = 1f - 0.6f * dark,
                Ambient = Color.Lerp(sky, ground, 0.5f) * (1f - 0.6f * dark), Background = theme.Sky,
                // Zona de subsolo (caverna, mina, masmorra) ganha o clima de caverna do estilo; o visual antigo não lê o valor.
                Cave = !ToyLook.Off && Palette.For(theme).Underground ? 1f : 0f
            };
        }

        private MoodZone Innermost(Vector3 p)
        {
            MoodZone best = null;
            foreach (var z in _zones)
                if (z != null && z.isActiveAndEnabled && z.Contains(p) && (best == null || z.Volume < best.Volume)) best = z;
            return best;
        }

        private void LateUpdate()
        {
            var wantDrama = DramaWanted;
            if ((_zones.Count == 0 && !wantDrama && _drama <= 0f) || _game?.Player == null) return;
            // A luta começa com o nível parado: o "antes" é o de agora (outra peça pode ter mudado o visual depois da primeira vez).
            if (!_captured || (wantDrama && _drama <= 0f && Current == null && _t >= 1f)) Capture();
            var zone = Innermost(_game.Player.Center);
            if (zone != Current)
            {
                Current = zone;
                _from = _now;
                _to = zone != null ? For(zone) : _base;
                _t = 0f;
                if (_to.Dark > 0f && GetComponentInChildren<GlowField>() == null) GlowField.Apply(_game, transform, _to.Dark);
                ChangeSound(zone);
            }
            var instant = _snap;
            _snap = false;
            var changed = false;
            if (instant || _t < 1f)
            {
                _t = instant ? 1f : Mathf.MoveTowards(_t, 1f, Time.deltaTime / BlendSeconds);
                _now = _t >= 1f ? _to : Look.Lerp(_from, _to, Mathf.SmoothStep(0f, 1f, _t));
                changed = true;
            }
            var goal = wantDrama ? 1f : 0f;
            if (instant || _drama != goal)
            {
                _drama = instant ? goal : Mathf.MoveTowards(_drama, goal, Time.deltaTime / BlendSeconds);
                changed = true;
            }
            if (changed) Apply(Dramatize(_now, Mathf.SmoothStep(0f, 1f, _drama)));
            if (_zones.Count > 0) UpdateMusic(instant ? BlendSeconds : Time.deltaTime);
        }

        private void Apply(Look look)
        {
            Shader.SetGlobalColor(FogColorId, look.Fog);
            Shader.SetGlobalVector(FogRangeId, new Vector4(look.FogRange.x, look.FogRange.y, 0f, 0f));
            Shader.SetGlobalColor(SkyTintId, look.Sky);
            Shader.SetGlobalColor(GroundTintId, look.Ground);
            Shader.SetGlobalFloat(DarkId, look.Dark);
            ToyLook.SetCave(look.Cave);
            RenderSettings.ambientLight = look.Ambient;
            if (_sun != null) { _sun.color = look.Sun; _sun.intensity = look.SunIntensity; }
            var cam = _game.Camera?.Camera;
            if (cam != null) cam.backgroundColor = look.Background;
            ApplySky(Mathf.SmoothStep(0f, 1f, _drama));
        }

        private void ApplySky(float t)
        {
            if (_sky == null) return;
            _sky.SetColor(HorizonId, Color.Lerp(_skyHorizon, DramaFog, DramaFogMix * t));
            _sky.SetColor(ZenithId, Color.Lerp(_skyZenith, DramaFog * 0.6f, DramaFogMix * t));
            _sky.SetFloat(SunAmountId, _skySun * (1f - t));
            _sky.SetFloat(CloudsId, _skyClouds * (1f - 0.7f * t));
            _sky.SetFloat(StarsId, Mathf.Lerp(_skyStars, Mathf.Max(_skyStars, DramaStars), t));
        }

        private void ChangeSound(MoodZone zone)
        {
            MusicKey = zone?.Music;
            if (!(_game.Audio is SynthAudio synth)) return;
            if (_baseAmbience == null) _baseAmbience = synth.CurrentAmbience ?? "";
            synth.SetAmbience(zone != null && zone.Ambience != null ? zone.Ambience : _baseAmbience);
        }

        private void UpdateMusic(float dt)
        {
            var step = dt / BlendSeconds;
            var synth = _game.Audio as SynthAudio;
            // Na luta do chefão a música de luta manda: a da zona sai e volta depois.
            var wanted = synth != null && synth.BattleMusic ? null : MusicKey;
            // A música da zona entra quando a pedida é a que está carregada; se é outra, primeiro sai.
            if (wanted != _clipKey) MusicBlend = Mathf.MoveTowards(MusicBlend, 0f, step);
            if (MusicBlend <= 0f && wanted != _clipKey)
            {
                _clipKey = wanted;
                if (synth != null && _clipKey != null)
                {
                    var clips = Music.PlaylistFor(_clipKey);
                    if (_music == null)
                    {
                        var go = new GameObject("ZoneMusic");
                        go.transform.SetParent(transform, false);
                        _music = go.AddComponent<AudioSource>();
                        _music.loop = true;
                        _music.playOnAwake = false;
                        _music.spatialBlend = 0f;
                    }
                    _music.clip = clips.Length > 0 ? clips[0] : null;
                    if (_music.clip != null) _music.Play();
                }
            }
            if (wanted == _clipKey) MusicBlend = Mathf.MoveTowards(MusicBlend, wanted != null ? 1f : 0f, step);
            if (synth == null) return;
            synth.MusicFade = 1f - MusicBlend;
            if (_music != null)
            {
                // Mesmo nível da música do jogo (× 0,35, cartão 85): a da zona saía quase três vezes mais alta.
                _music.volume = synth.MusicVolume * SynthAudio.MusicMix * synth.DuckLevel * MusicBlend;
                if (MusicBlend <= 0f && _music.isPlaying && wanted == null) _music.Stop();
            }
        }

        private void OnDestroy()
        {
            _sub?.Dispose();
            // O nível acabou: devolve o visual de antes, para não sobrar escuro de caverna nem de luta no próximo.
            var hadDrama = _drama > 0f || _dramaOwners.Count > 0;
            _drama = 0f;
            if (_captured && (Current != null || hadDrama)) Apply(_base);
            if (_game?.Audio is SynthAudio synth) synth.MusicFade = 1f;
        }
    }
}
