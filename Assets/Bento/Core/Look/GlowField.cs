using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Campo de luzes do nível (cartão 79): das muitas luzes do nível (tochas, fogueiras, lampiões, cristais, lava),
    /// entrega aos shaders só as MaxLights mais perto da criança, com cor e tremor, e as que saem da lista somem aos poucos.
    /// Também entrega a lanterna da criança no escuro e as bolas que fazem sombra (a criança e os bichos por perto).
    /// </summary>
    public sealed class GlowField : MonoBehaviour
    {
        /// <summary>Quantas luzes o shader aceita de uma vez (o resto apaga pela distância).</summary>
        public const int MaxLights = 8;
        /// <summary>Quantas bolas de sombra (personagens) o shader aceita.</summary>
        public const int MaxBlockers = 4;
        /// <summary>Alcance da lanterna que a criança sempre carrega no escuro, em metros.</summary>
        public const float LanternRadiusM = 5.5f;
        /// <summary>Força da lanterna da criança no breu (as tochas valem 1).</summary>
        public const float LanternStrength = 0.75f;
        /// <summary>m: a última luz da lista apaga aos poucos quando outra chega até esta folga dela.</summary>
        public const float FadeBandM = 4f;
        /// <summary>m: luz cuja poça fica além disto da criança está apagada (ninguém vê de tão longe).</summary>
        public const float ReachM = 40f;
        /// <summary>m antes de ReachM em que a luz começa a apagar.</summary>
        public const float FadeReachM = 10f;
        /// <summary>Quanto o fogo perde no fundo do tremor (0,28 = até 28% mais fraco).</summary>
        public const float FlickerDepth = 0.28f;
        /// <summary>Tremores por segundo do fogo.</summary>
        public const float FlickerHz = 3.2f;
        /// <summary>m: personagens além disto da criança não fazem sombra (as vagas ficam para quem está perto).</summary>
        public const float BlockerReachM = 16f;
        /// <summary>Raio da bola do corpo da criança e da cabeça, em metros, e onde ficam a partir do centro.</summary>
        public const float PlayerBodyM = 0.38f, PlayerHeadM = 0.3f, PlayerHeadUpM = 0.5f, PlayerBodyDownM = 0.1f;

        /// <summary>
        /// Sombra de verdade (mapa de sombra do Unity, cubo de 6 lados) na luz mais perto da criança, só no escuro
        /// (RealShadowMinDark) e na caverna. Chave única, desligada até medir no iPad: no Mac custou +0,3 a +1,5 ms de
        /// placa de vídeo na vista mais cheia (desenha de novo, seis vezes, o que está no alcance da luz, e mais uma
        /// passada em tudo que ela toca). Desligada, todas as luzes usam a sombra barata (bolas dos personagens).
        /// </summary>
        public const bool RealShadowsDefault = true;
        /// <summary>Escuro mínimo do tema (0 a 1) para a sombra de verdade valer a pena; de dia o sol já faz sombra.</summary>
        public const float RealShadowMinDark = 0.3f;
        /// <summary>Resolução da sombra de verdade quando ligada.</summary>
        public const UnityEngine.Rendering.LightShadowResolution RealShadowResolution = UnityEngine.Rendering.LightShadowResolution.Low;

        private static readonly Color LanternTint = new Color(1f, 0.86f, 0.68f);
        private static readonly int DarkId = Shader.PropertyToID("_VrDark");
        private static readonly int CaveId = Shader.PropertyToID("_VrCave");
        private static readonly int GlowId = Shader.PropertyToID("_VrGlow");
        private static readonly int GlowColorId = Shader.PropertyToID("_VrGlowColor");
        private static readonly int GlowCountId = Shader.PropertyToID("_VrGlowCount");
        private static readonly int BlockId = Shader.PropertyToID("_VrBlock");
        private static readonly int BlockCountId = Shader.PropertyToID("_VrBlockCount");
        private static readonly Vector4[] NoLights = new Vector4[MaxLights];
        private static readonly Vector4[] NoBlocks = new Vector4[MaxBlockers];
        // O campo que ligou o escuro por último. A fase antiga só morre no fim do quadro, depois de a nova já
        // estar montada: se ela apagasse o escuro ao sair, a noite da fase nova virava dia.
        private static GlowField _current;

        /// <summary>Liga a sombra de verdade na luz mais perto (só para medir; padrão RealShadowsDefault).</summary>
        public bool RealShadow = RealShadowsDefault;

        private readonly Vector4[] _lights = new Vector4[MaxLights];
        private readonly Vector4[] _colors = new Vector4[MaxLights];
        private readonly Vector4[] _blocks = new Vector4[MaxBlockers];
        private readonly List<GlowSource> _sources = new List<GlowSource>();
        private readonly List<LightBlocker> _blockers = new List<LightBlocker>();
        private readonly List<Vector3> _at = new List<Vector3>();
        private readonly List<float> _radius = new List<float>();
        private readonly int[] _picked = new int[MaxLights];
        private readonly float[] _weight = new float[MaxLights];
        private GameContext _game;
        private Light _real;

        /// <summary>Quantas luzes foram entregues no último quadro (com a lanterna).</summary>
        public int Active { get; private set; }
        /// <summary>Quantas bolas de sombra foram entregues no último quadro.</summary>
        public int Blockers { get; private set; }
        /// <summary>Luzes inscritas agora (acesas ou não).</summary>
        public IReadOnlyList<GlowSource> Sources => _sources;
        /// <summary>A luz do Unity com sombra de verdade (null com RealShadow desligado).</summary>
        public Light Real => _real;

        // Antes de qualquer nível: tudo apagado, e os vetores já com o tamanho que os shaders declaram.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Defaults() => Clear();

        private static void Clear()
        {
            Shader.SetGlobalVectorArray(GlowId, NoLights);
            Shader.SetGlobalVectorArray(GlowColorId, NoLights);
            Shader.SetGlobalFloat(GlowCountId, 0f);
            Shader.SetGlobalVectorArray(BlockId, NoBlocks);
            Shader.SetGlobalFloat(BlockCountId, 0f);
        }

        /// <summary>Liga o escuro (0 = dia, 1 = breu) e o campo de luzes sob root (um só por raiz; devolve o que já há).</summary>
        public static GlowField Apply(GameContext game, Transform root, float dark)
        {
            Shader.SetGlobalFloat(DarkId, Mathf.Clamp01(dark));
            var field = root.GetComponent<GlowField>();
            if (field == null) field = root.gameObject.AddComponent<GlowField>();
            field._game = game;
            _current = field;
            // Luzes montadas antes do campo entram agora; as de depois entram sozinhas (GlowSource.Join).
            foreach (var source in root.GetComponentsInChildren<GlowSource>()) source.Join();
            foreach (var blocker in root.GetComponentsInChildren<LightBlocker>()) blocker.Join();
            return field;
        }

        /// <summary>Multiplica o alcance das tochas, fogueiras e lanterna (noite de lua: 1,35; resto: 1).</summary>
        public float Reach { get; set; } = 1f;

        /// <summary>Inscreve uma luz (GlowSource faz sozinho).</summary>
        public void Add(GlowSource source) { if (source != null && !_sources.Contains(source)) _sources.Add(source); }
        /// <summary>Tira uma luz.</summary>
        public void Remove(GlowSource source) => _sources.Remove(source);
        /// <summary>Inscreve um personagem que faz sombra (LightBlocker faz sozinho).</summary>
        public void Add(LightBlocker blocker) { if (blocker != null && !_blockers.Contains(blocker)) _blockers.Add(blocker); }
        /// <summary>Tira um personagem.</summary>
        public void Remove(LightBlocker blocker) => _blockers.Remove(blocker);

        /// <summary>
        /// Escolhe até max luzes pela distância de focus até a borda da poça (perto primeiro). weight diz quanto cada
        /// escolhida acende: a última apaga aos poucos quando a primeira de fora chega perto dela, e longe de tudo apaga.
        /// Devolve quantas foram escolhidas; picked guarda os índices, da melhor para a pior.
        /// </summary>
        public static int Select(IList<Vector3> at, IList<float> radius, Vector3 focus, int max, int[] picked, float[] weight)
        {
            var count = 0;
            for (var k = 0; k < max; k++)
            {
                var best = -1;
                var bestScore = ReachM;
                for (var i = 0; i < at.Count; i++)
                {
                    if (radius[i] <= 0f) continue;
                    var score = Score(at, radius, focus, i);
                    if (score >= bestScore || Picked(picked, count, i)) continue;
                    best = i;
                    bestScore = score;
                }
                if (best < 0) break;
                picked[count++] = best;
            }
            // A primeira de fora vira a régua: a última de dentro apaga enquanto ela se aproxima.
            var cutoff = float.PositiveInfinity;
            for (var i = 0; i < at.Count; i++)
                if (radius[i] > 0f && !Picked(picked, count, i)) cutoff = Mathf.Min(cutoff, Score(at, radius, focus, i));
            for (var k = 0; k < count; k++)
            {
                var score = Score(at, radius, focus, picked[k]);
                var band = float.IsPositiveInfinity(cutoff) ? 1f : Mathf.Clamp01((cutoff - score) / FadeBandM);
                var far = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ReachM - FadeReachM, ReachM, score));
                weight[k] = band * far;
            }
            return count;
        }

        private static bool Picked(int[] picked, int count, int i)
        {
            for (var k = 0; k < count; k++) if (picked[k] == i) return true;
            return false;
        }

        private static float Score(IList<Vector3> at, IList<float> radius, Vector3 focus, int i) => Vector3.Distance(at[i], focus) - radius[i];

        /// <summary>Tremor do fogo: força de 1 - amount * FlickerDepth até 1, mexendo FlickerHz vezes por segundo.</summary>
        public static float Flicker(float time, float seed, float amount)
        {
            var a = Mathf.Clamp01(amount);
            if (a <= 0f) return 1f;
            var n = 0.65f * Mathf.PerlinNoise(time * FlickerHz, seed) + 0.35f * Mathf.PerlinNoise(time * FlickerHz * 2.7f, seed + 17.3f);
            return 1f - a * FlickerDepth * Mathf.Clamp01(n);
        }

        private void LateUpdate()
        {
            var focus = _game?.Player != null ? _game.Player.Center : transform.position;
            var dark = Shader.GetGlobalFloat(DarkId);
            Active = 0;

            // A lanterna da criança: só no escuro, e sem sombra dela mesma (a luz nasce dentro dela).
            if (dark > 0.01f)
            {
                _lights[0] = new Vector4(focus.x, focus.y + 0.3f, focus.z, LanternRadiusM * Reach);
                var c = LanternTint * (LanternStrength * dark);
                _colors[0] = new Vector4(c.r, c.g, c.b, 0f);
                Active = 1;
            }

            _sources.RemoveAll(s => s == null);
            _at.Clear();
            _radius.Clear();
            foreach (var s in _sources)
            {
                _at.Add(s.transform.position);
                _radius.Add(s.isActiveAndEnabled ? s.Radius * Reach : 0f);
            }
            var n = Select(_at, _radius, focus, MaxLights - Active, _picked, _weight);
            var realIndex = -1;
            for (var k = 0; k < n; k++)
            {
                var s = _sources[_picked[k]];
                var at = _at[_picked[k]];
                var seed = Mathf.Repeat(at.x * 12.9898f + at.z * 78.233f, 100f);
                var flick = Flicker(Time.time, seed, s.Flicker);
                var c = s.Tint * (s.Strength * _weight[k] * flick);
                _lights[Active] = new Vector4(at.x, at.y, at.z, s.Radius * Reach * (0.94f + 0.06f * flick));
                _colors[Active] = new Vector4(c.r, c.g, c.b, 1f);
                if (k == 0 && RealShadow && (dark >= RealShadowMinDark || Shader.GetGlobalFloat(CaveId) > 0.5f)) realIndex = Active;
                Active++;
            }
            for (var i = Active; i < MaxLights; i++) { _lights[i] = Vector4.zero; _colors[i] = Vector4.zero; }
            UpdateReal(realIndex);

            Blockers = 0;
            if (_game?.Player != null)
            {
                var body = focus + Vector3.down * PlayerBodyDownM;
                var head = focus + Vector3.up * PlayerHeadUpM;
                _blocks[Blockers++] = new Vector4(body.x, body.y, body.z, PlayerBodyM);
                _blocks[Blockers++] = new Vector4(head.x, head.y, head.z, PlayerHeadM);
            }
            _blockers.RemoveAll(b => b == null);
            _blockers.Sort((a, b) => (a.Center - focus).sqrMagnitude.CompareTo((b.Center - focus).sqrMagnitude));
            foreach (var b in _blockers)
            {
                if (Blockers >= MaxBlockers) break;
                if (!b.isActiveAndEnabled || (b.Center - focus).sqrMagnitude > BlockerReachM * BlockerReachM) continue;
                var at = b.Center;
                _blocks[Blockers++] = new Vector4(at.x, at.y, at.z, b.Radius);
            }
            for (var i = Blockers; i < MaxBlockers; i++) _blocks[i] = Vector4.zero;

            Shader.SetGlobalVectorArray(GlowId, _lights);
            Shader.SetGlobalVectorArray(GlowColorId, _colors);
            Shader.SetGlobalFloat(GlowCountId, Active);
            Shader.SetGlobalVectorArray(BlockId, _blocks);
            Shader.SetGlobalFloat(BlockCountId, Blockers);
        }

        // Sombra de verdade: uma luz de ponto do Unity no lugar da escolhida; a passada extra dos shaders a desenha,
        // e a vaga dela no vetor fica sem cor para não somar duas vezes.
        private void UpdateReal(int index)
        {
            if (index < 0)
            {
                if (_real != null) _real.enabled = false;
                return;
            }
            if (_real == null)
            {
                var go = new GameObject("RealShadowLight");
                go.transform.SetParent(transform, false);
                _real = go.AddComponent<Light>();
                _real.type = LightType.Point;
                _real.shadows = LightShadows.Soft;
                _real.shadowResolution = RealShadowResolution;
                _real.shadowNearPlane = 0.2f;
                _real.shadowBias = 0.05f;
                _real.renderMode = LightRenderMode.ForcePixel;
                if (QualitySettings.pixelLightCount < 1) QualitySettings.pixelLightCount = 1;
            }
            var l = _lights[index];
            var c = _colors[index];
            _real.enabled = true;
            _real.transform.position = new Vector3(l.x, l.y, l.z);
            _real.range = l.w;
            _real.color = new Color(c.x, c.y, c.z);
            _real.intensity = 1f;
            _colors[index] = Vector4.zero;
        }

        private void OnDestroy()
        {
            if (_current != this) return;
            _current = null;
            Shader.SetGlobalFloat(DarkId, 0f);
            Clear();
        }
    }
}
