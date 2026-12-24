using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Maestro das zonas de clima de um nível (um só, na raiz do nível): acha a zona mais de dentro onde a criança está e
    /// mistura em BlendSeconds o visual do nível com o da zona, trocando também música e ambiente. Volta ao sair.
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
            if (_zones.Count == 0 || _game?.Player == null) return;
            if (!_captured) Capture();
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
            if (instant || _t < 1f)
            {
                _t = instant ? 1f : Mathf.MoveTowards(_t, 1f, Time.deltaTime / BlendSeconds);
                _now = _t >= 1f ? _to : Look.Lerp(_from, _to, Mathf.SmoothStep(0f, 1f, _t));
                Apply(_now);
            }
            UpdateMusic(instant ? BlendSeconds : Time.deltaTime);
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
            // A música da zona entra quando a pedida é a que está carregada; se é outra, primeiro sai.
            if (MusicKey != _clipKey) MusicBlend = Mathf.MoveTowards(MusicBlend, 0f, step);
            if (MusicBlend <= 0f && MusicKey != _clipKey)
            {
                _clipKey = MusicKey;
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
            if (MusicKey == _clipKey) MusicBlend = Mathf.MoveTowards(MusicBlend, MusicKey != null ? 1f : 0f, step);
            if (synth == null) return;
            synth.MusicFade = 1f - MusicBlend;
            if (_music != null)
            {
                _music.volume = synth.MusicVolume * synth.DuckLevel * MusicBlend;
                if (MusicBlend <= 0f && _music.isPlaying && MusicKey == null) _music.Stop();
            }
        }

        private void OnDestroy()
        {
            _sub?.Dispose();
            // O nível acabou: devolve o visual de antes, para não sobrar escuro de caverna no próximo.
            if (_captured && Current != null) Apply(_base);
            if (_game?.Audio is SynthAudio synth) synth.MusicFade = 1f;
        }
    }
}
