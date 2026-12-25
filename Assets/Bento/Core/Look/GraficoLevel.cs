using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Gráfico novo de uma fase (cartão 90), na raiz dela: mede de cima a altura do que é sólido e parado e entrega
    /// o mapa aos shaders (sombra de contato, pé de parede, margem da água), cuida da passada de tela na câmera
    /// e desce o nível de qualidade quando os quadros ficam lentos. Some com a fase e devolve o visual antigo.
    /// </summary>
    public sealed class GraficoLevel : MonoBehaviour
    {
        private const float TexelM = 0.33f;          // m por ponto do mapa
        private const int MaxSide = 384, MinSide = 32;
        private const float MarginM = 5f;            // m além do chão da fase (pega o pé do paredão)
        private const float NightExposure = 0.12f;   // exposição a mais na noite de lua
        private const float NightContrast = 0.04f;   // contraste a mais na noite (formas separadas do fundo)
        private const float SkyAboveM = 60f;         // m acima do chão mais alto de onde os raios descem
        private const float BakeDelayS = 0.5f;       // espera para ver o que se mexe (plataformas) antes de medir
        private const float BakeBudgetMs = 3f;       // ms de raios por quadro: a medição se espalha, sem engasgo
        private const float MovedM = 0.02f;          // quem andou mais que isto na espera não entra no mapa
        private const float BlurM = 0.9f;            // m de raio do borrão: largura da sombra de contato
        private const float AoStrength = 0.42f;      // quanto a oclusão cheia tira da luz
        private const float AoFullAtM = 1.8f;        // m de altura ao lado que dão oclusão cheia
        private const float AoFadeS = 0.6f;          // a sombra de contato entra aos poucos quando o mapa fica pronto
        private const float LeafSwayM = 0.055f;      // m de balanço no alto das folhas
        private const float SlowFrameS = 1f / 38f;   // quadro mais lento que isto conta como lento (alvo: 60 por segundo)
        private const float SlowForS = 4f;           // tanto tempo seguido lento desce um nível
        private const float GraceS = 3f;             // começo da fase e depois de cada troca: não mede
        private const int MaxHits = 12;

        private static readonly int MapId = Shader.PropertyToID("_VrFxMap");
        private static readonly int RectId = Shader.PropertyToID("_VrFxRect");
        private static readonly int AoId = Shader.PropertyToID("_VrFxAo");
        private static readonly int HorizonId = Shader.PropertyToID("_VrFxHorizon");
        private static readonly int ZenithId = Shader.PropertyToID("_VrFxZenith");
        private static readonly int SunDirId = Shader.PropertyToID("_VrFxSunDir");

        // Qual fase manda nos globais agora (a anterior só é destruída no fim do quadro) e a textura vazia padrão.
        private static GraficoLevel _current;
        private static Texture2D _empty;

        private GameContext _game;
        private LevelTheme _theme;
        private GraficoPost.Look _look;
        private Bounds _area;
        private int _w, _h;
        private float[] _heights;
        private Texture2D _map;
        private readonly Dictionary<Transform, Vector3> _startAt = new Dictionary<Transform, Vector3>();
        private readonly HashSet<Transform> _moving = new HashSet<Transform>();
        private readonly RaycastHit[] _hits = new RaycastHit[MaxHits];
        private float _age, _ao, _slow, _grace = GraceS, _smoothed;
        private int _row = -1;
        private bool _baked, _noMap;
        private Grafico.Level _applied = Grafico.Level.Off;
        private int _fx = -1;                         // qualidade de efeitos já entregue ao Fx (-1 = ainda não)
        private GraficoPost _post;

        /// <summary>O mapa de altura já foi medido e entregue aos shaders.</summary>
        public bool Baked => _baked;
        /// <summary>Nível em uso nesta fase agora.</summary>
        public Grafico.Level Applied => _applied;
        /// <summary>A passada de tela na câmera (null nos níveis sem ela).</summary>
        public GraficoPost Post => _post;
        /// <summary>Altura borrada do mapa no ponto (x, z) do mundo; NaN antes de medir.</summary>
        public float HeightAt(float x, float z)
        {
            if (!_baked) return float.NaN;
            var c = Mathf.Clamp(Mathf.FloorToInt((x - _area.min.x) / _area.size.x * _w), 0, _w - 1);
            var r = Mathf.Clamp(Mathf.FloorToInt((z - _area.min.z) / _area.size.z * _h), 0, _h - 1);
            return _heights[r * _w + c];
        }

        /// <summary>Guarda a fase e o tema; o resto acontece no Update, conforme o nível.</summary>
        public void Init(GameContext game, LevelTheme theme, Bounds ground)
        {
            _game = game;
            _theme = theme;
            _look = LookFor(theme);
            _area = ground;
            _area.Expand(new Vector3(MarginM * 2f, 0f, MarginM * 2f));
            _w = Mathf.Clamp(Mathf.CeilToInt(_area.size.x / TexelM), MinSide, MaxSide);
            _h = Mathf.Clamp(Mathf.CeilToInt(_area.size.z / TexelM), MinSide, MaxSide);
            _current = this;
            // A fase anterior só some no fim do quadro e não mexe mais nos globais: começa do zero aqui.
            Shader.DisableKeyword(Grafico.Keyword);
            ResetGlobals();
            Sync();
        }

        /// <summary>Volta os globais ao padrão (sem mapa, sem oclusão). Chamado também ao abrir o jogo.</summary>
        public static void ResetGlobals()
        {
            if (_empty == null)
            {
                _empty = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "GraficoVazio", hideFlags = HideFlags.HideAndDontSave };
                _empty.SetPixel(0, 0, Color.black);
                _empty.Apply();
            }
            Shader.SetGlobalTexture(MapId, _empty);
            Shader.SetGlobalVector(RectId, new Vector4(0f, 0f, 1f, 1f));
            Shader.SetGlobalVector(AoId, Vector4.zero);
        }

        // Ajuste de tela pelo tema: de dia, cor viva e brilho contido; no escuro e na caverna, o fogo brilha mais.
        private static GraficoPost.Look LookFor(LevelTheme theme)
        {
            var dark = Mathf.Clamp01(theme.Dark);
            var topLum = theme.Top.r * 0.3f + theme.Top.g * 0.59f + theme.Top.b * 0.11f;
            var look = new GraficoPost.Look
            {
                // Chão claro (neve, areia, nuvem) sobe o limiar: senão a fase inteira vira um clarão.
                Threshold = Mathf.Lerp(Mathf.Lerp(0.80f, 0.93f, Mathf.InverseLerp(0.40f, 0.80f, topLum)), 0.64f, dark),
                Knee = 0.12f,
                Bloom = Mathf.Lerp(1.2f, 1.6f, dark),
                EmissiveGain = 1.7f,
                Exposure = Mathf.Lerp(1.0f, 1.12f, dark),
                Contrast = Mathf.Lerp(0.22f, 0.14f, dark),
                Saturation = 1.2f,
                Vignette = Mathf.Lerp(0.20f, 0.36f, dark),
                ShadowTint = new Color(0.96f, 0.98f, 1.05f),
                LightTint = new Color(1.04f, 1.01f, 0.96f),
            };
            switch (theme.Hour)
            {
                case SkyHour.Dusk:
                    look.ShadowTint = new Color(0.95f, 0.93f, 1.07f); look.LightTint = new Color(1.07f, 1.00f, 0.92f); look.Bloom += 0.2f; break;
                case SkyHour.Cold:
                    look.ShadowTint = new Color(0.95f, 0.98f, 1.06f); look.LightTint = new Color(1.00f, 1.01f, 1.03f); look.Saturation = 1.10f; break;
                case SkyHour.Night:
                    // Noite clara de desenho: um tico mais de exposição e de contraste, para o caminho aparecer sem lanterna.
                    look.ShadowTint = new Color(0.94f, 0.97f, 1.08f); look.LightTint = new Color(1.03f, 1.01f, 0.98f);
                    look.Exposure += NightExposure; look.Contrast += NightContrast; break;
                case SkyHour.Underground:
                    look.ShadowTint = new Color(0.97f, 0.96f, 1.04f); look.LightTint = new Color(1.07f, 1.00f, 0.92f); break;
            }
            return look;
        }

        private void Update()
        {
            if (_current != this) return;
            Sync();
            if (_applied == Grafico.Level.Off) return;
            _age += Time.deltaTime;
            Bake();
            if (_baked && _ao < 1f)
            {
                _ao = Mathf.MoveTowards(_ao, 1f, Time.deltaTime / AoFadeS);
                PushAo();
            }
            Govern();
        }

        // Põe em uso o nível pedido: palavra-chave dos shaders, globais do tema e a passada de tela na câmera certa.
        private void Sync()
        {
            var want = Grafico.Effective(_game);
            var cam = _game?.Camera?.Camera;
            var needPost = want >= Grafico.Level.Medio && cam != null;
            if (_post != null && (!needPost || _post.gameObject != cam.gameObject)) { Destroy(_post); _post = null; }
            if (needPost && _post == null)
            {
                _post = cam.gameObject.AddComponent<GraficoPost>();
                _post.Set(_look);
            }
            if (_post != null) _post.Bloom = want >= Grafico.Level.Completo;
            // Os efeitos de partícula seguem o nível: o pai baixou ou o aparelho desceu, a fumaça desce junto.
            var fx = Grafico.FxQuality(want);
            if (fx != _fx) { _fx = fx; Fx.Quality = fx; }
            if (want == _applied) return;
            var wasOff = _applied == Grafico.Level.Off;
            _applied = want;
            _grace = GraceS;
            _slow = 0f;
            if (want == Grafico.Level.Off)
            {
                Shader.DisableKeyword(Grafico.Keyword);
                return;
            }
            if (!wasOff) return;
            Shader.EnableKeyword(Grafico.Keyword);
            Shader.SetGlobalColor(HorizonId, _theme.Fog);
            Shader.SetGlobalColor(ZenithId, _theme.Zenith);
            Shader.SetGlobalVector(SunDirId, _theme.SunDirection.normalized);
            Shader.SetGlobalTexture(MapId, _map != null ? _map : _empty);
            Shader.SetGlobalVector(RectId, new Vector4(_area.min.x, _area.min.z, 1f / _area.size.x, 1f / _area.size.z));
            PushAo();
        }

        private void PushAo()
        {
            Shader.SetGlobalVector(AoId, new Vector4(_baked ? AoStrength * _ao : 0f, AoFullAtM, LeafSwayM, 0f));
        }

        // Mede a fase de cima com raios, um pouco por quadro. Só o que é sólido, parado e da fase entra:
        // plataforma que anda, caixa de empurrar, bicho e a criança ficam de fora (deixariam sombra onde não estão mais).
        private void Bake()
        {
            if (_baked || _noMap) return;
            if (_row < 0)
            {
                if (_startAt.Count == 0)
                    foreach (var c in GetComponentsInChildren<Collider>()) if (c != null && !_startAt.ContainsKey(c.transform)) _startAt[c.transform] = c.transform.position;
                if (_age < BakeDelayS) return;
                foreach (var pair in _startAt)
                    if (pair.Key != null && (pair.Key.position - pair.Value).sqrMagnitude > MovedM * MovedM) _moving.Add(pair.Key);
                _startAt.Clear();
                _heights = new float[_w * _h];
                _row = 0;
            }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var top = _area.max.y + SkyAboveM;
            var floor = _area.min.y;
            var reach = top - floor;
            for (; _row < _h; _row++)
            {
                if (watch.Elapsed.TotalMilliseconds > BakeBudgetMs) return;
                var z = _area.min.z + (_row + 0.5f) / _h * _area.size.z;
                for (var c = 0; c < _w; c++)
                {
                    var x = _area.min.x + (c + 0.5f) / _w * _area.size.x;
                    var n = Physics.RaycastNonAlloc(new Vector3(x, top, z), Vector3.down, _hits, reach, ~0, QueryTriggerInteraction.Ignore);
                    var best = floor;
                    for (var k = 0; k < n; k++)
                    {
                        var hit = _hits[k];
                        if (hit.point.y <= best || !Counts(hit.collider)) continue;
                        best = hit.point.y;
                    }
                    _heights[_row * _w + c] = best;
                }
            }
            Finish();
        }

        private bool Counts(Collider collider)
        {
            if (collider == null || collider.attachedRigidbody != null || collider is CharacterController) return false;
            var t = collider.transform;
            if (!t.IsChildOf(transform)) return false;
            for (; t != null && t != transform; t = t.parent) if (_moving.Contains(t)) return false;
            return true;
        }

        // Engorda o que é fino (cerca, parede estreita sumiria no borrão), borra e manda para a placa de vídeo.
        private void Finish()
        {
            var fat = new float[_heights.Length];
            for (var r = 0; r < _h; r++)
                for (var c = 0; c < _w; c++)
                {
                    var m = float.MinValue;
                    for (var dr = -1; dr <= 1; dr++)
                        for (var dc = -1; dc <= 1; dc++)
                            m = Mathf.Max(m, _heights[Mathf.Clamp(r + dr, 0, _h - 1) * _w + Mathf.Clamp(c + dc, 0, _w - 1)]);
                    // Meio caminho: engorda sem dobrar a largura das coisas grandes.
                    fat[r * _w + c] = Mathf.Lerp(_heights[r * _w + c], m, 0.6f);
                }
            var radius = Mathf.Max(1, Mathf.RoundToInt(BlurM / (_area.size.x / _w)));
            var kernel = new float[radius * 2 + 1];
            var sum = 0f;
            for (var i = -radius; i <= radius; i++) { kernel[i + radius] = Mathf.Exp(-(i * i) / (2f * (radius * 0.55f) * (radius * 0.55f))); sum += kernel[i + radius]; }
            for (var i = 0; i < kernel.Length; i++) kernel[i] /= sum;
            var tmp = new float[fat.Length];
            for (var r = 0; r < _h; r++)
                for (var c = 0; c < _w; c++)
                {
                    var a = 0f;
                    for (var i = -radius; i <= radius; i++) a += fat[r * _w + Mathf.Clamp(c + i, 0, _w - 1)] * kernel[i + radius];
                    tmp[r * _w + c] = a;
                }
            for (var r = 0; r < _h; r++)
                for (var c = 0; c < _w; c++)
                {
                    var a = 0f;
                    for (var i = -radius; i <= radius; i++) a += tmp[Mathf.Clamp(r + i, 0, _h - 1) * _w + c] * kernel[i + radius];
                    _heights[r * _w + c] = a;
                }
            _baked = true;
            _moving.Clear();

            // Meia precisão: todo aparelho com Metal filtra; sem ela, o mapa não sobe e a oclusão fica desligada.
            if (!SystemInfo.SupportsTextureFormat(TextureFormat.RHalf)) { _baked = false; _noMap = true; return; }
            var half = new ushort[_heights.Length];
            for (var i = 0; i < half.Length; i++) half[i] = Mathf.FloatToHalf(_heights[i]);
            _map = new Texture2D(_w, _h, TextureFormat.RHalf, false, true)
            {
                name = "GraficoMapa", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave,
            };
            _map.SetPixelData(half, 0);
            _map.Apply(false, true);
            if (_current == this && _applied != Grafico.Level.Off) Shader.SetGlobalTexture(MapId, _map);
        }

        // Quadros lentos por alguns segundos seguidos: desce um nível. No fim da escada está o visual antigo.
        private void Govern()
        {
            if (Grafico.Locked) return;
            var dt = Time.unscaledDeltaTime;
            if (_grace > 0f) { _grace -= dt; _smoothed = dt; return; }
            _smoothed = Mathf.Lerp(_smoothed, dt, 0.1f);
            _slow = _smoothed > SlowFrameS ? _slow + dt : 0f;
            if (_slow < SlowForS) return;
            _slow = 0f;
            if (Grafico.Drop()) Sync();
        }

        private void OnDestroy()
        {
            if (_post != null) Destroy(_post);
            if (_map != null) Destroy(_map);
            if (_current != this) return;
            _current = null;
            Shader.DisableKeyword(Grafico.Keyword);
            ResetGlobals();
        }
    }
}
