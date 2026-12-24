using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Deixa ver a criança dentro das construções: o que fica acima dela (estando dentro) e o que fica entre a câmera e ela
    /// afunda devagar até virar um toco baixo, e volta quando sai. Só o desenho mexe; os colisores ficam onde estão.
    /// </summary>
    public sealed class CastleSeeThrough : MonoBehaviour
    {
        /// <summary>Tempo para afundar ou voltar, em segundos.</summary>
        public const float FadeSeconds = 0.4f;
        /// <summary>Fração da altura que sobra quando afundado (o toco mostra onde a parede está).</summary>
        public const float StubFraction = 0.1f;
        private const float AboveMarginM = 0.4f;   // a base do grupo precisa estar isto acima do pé para sumir
        private const float FootprintMarginM = 0.3f; // folga na planta para contar "dentro"
        private const float ShrinkM = 0.15f;         // encolhe a caixa no teste da linha, para não sumir de raspão

        private sealed class Group
        {
            public Transform T;
            public bool Above;
            public bool Ready;
            public Bounds Box;
            public float Base;
            public float Amount = 1f;
            public Renderer[] Parts;
            public Bounds[] PartBoxes;
            public UnityEngine.Rendering.ShadowCastingMode[] Shadows;
            public bool PartsHidden;
        }

        private readonly List<Group> _groups = new List<Group>();
        private GameContext _game;

        /// <summary>Põe (ou acha) o esmaecedor no objeto.</summary>
        public static CastleSeeThrough Attach(GameObject go, GameContext game)
        {
            var see = go.GetComponent<CastleSeeThrough>();
            if (see == null) see = go.AddComponent<CastleSeeThrough>();
            see._game = game;
            return see;
        }

        /// <summary>Acrescenta um grupo com o pivô na base. above: some também quando a criança está dentro, abaixo dele.</summary>
        public void Add(Transform group, bool above)
        {
            if (group != null) _groups.Add(new Group { T = group, Above = above });
        }

        /// <summary>Quantos grupos o esmaecedor cuida.</summary>
        public int Count => _groups.Count;

        /// <summary>Fração visível do grupo: 1 inteiro, 0 afundado. -1 se não é deste esmaecedor.</summary>
        public float Level(Transform group)
        {
            foreach (var g in _groups) if (g.T == group) return g.Amount;
            return -1f;
        }

        private void LateUpdate()
        {
            var player = _game?.Player;
            var rig = _game?.Camera;
            var cam = rig?.Camera;
            var firstPerson = rig != null && rig.FirstPerson;
            var dt = Time.deltaTime;
            foreach (var g in _groups)
            {
                if (g.T == null) continue;
                if (!g.Ready) Measure(g);
                var hide = false;
                var room = false;
                if (player != null && !firstPerson && g.Ready)
                {
                    var feet = player.Body.position;
                    var center = player.Center;
                    if (g.Above && feet.y < g.Base - AboveMarginM && InsidePlan(g.Box, feet)) hide = true;
                    else if (cam != null && !g.Box.Contains(center) && Crosses(g.Box, cam.transform.position, center)) hide = true;
                    else if (cam != null && g.Box.Contains(center) && g.Box.Contains(cam.transform.position))
                    {
                        // Câmera e criança dentro do mesmo grupo (a sala): some só a peça que tapa, na hora.
                        room = true;
                        HideBlocking(g, cam.transform.position, center);
                    }
                }
                if (!room && g.PartsHidden) ShowParts(g);
                g.Amount = Mathf.MoveTowards(g.Amount, hide ? 0f : 1f, dt / FadeSeconds);
                var s = Mathf.Lerp(StubFraction, 1f, Mathf.SmoothStep(0f, 1f, g.Amount));
                var scale = g.T.localScale;
                if (!Mathf.Approximately(scale.y, s)) g.T.localScale = new Vector3(scale.x, s, scale.z);
            }
        }

        // A peça que tem a câmera dentro, ou fica entre ela e a criança, só faz sombra (some da tela, a sombra fica).
        private static void HideBlocking(Group g, Vector3 cam, Vector3 center)
        {
            for (var i = 0; i < g.Parts.Length; i++)
            {
                var r = g.Parts[i];
                if (r == null) continue;
                var box = g.PartBoxes[i];
                var block = box.Contains(cam) || (!box.Contains(center) && Crosses(box, cam, center));
                var mode = block ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : g.Shadows[i];
                if (r.shadowCastingMode != mode) r.shadowCastingMode = mode;
                if (block) g.PartsHidden = true;
            }
        }

        private static void ShowParts(Group g)
        {
            for (var i = 0; i < g.Parts.Length; i++)
                if (g.Parts[i] != null) g.Parts[i].shadowCastingMode = g.Shadows[i];
            g.PartsHidden = false;
        }

        // A caixa é medida uma vez, com o grupo inteiro: as construções não andam.
        private static void Measure(Group g)
        {
            var renderers = g.T.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            var box = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) box.Encapsulate(renderers[i].bounds);
            g.Box = box;
            g.Parts = renderers;
            g.PartBoxes = new Bounds[renderers.Length];
            g.Shadows = new UnityEngine.Rendering.ShadowCastingMode[renderers.Length];
            for (var i = 0; i < renderers.Length; i++)
            {
                g.PartBoxes[i] = renderers[i].bounds;
                g.Shadows[i] = renderers[i].shadowCastingMode;
            }
            g.Base = g.T.position.y;
            g.Ready = true;
        }

        private static bool InsidePlan(Bounds b, Vector3 p) =>
            p.x > b.min.x - FootprintMarginM && p.x < b.max.x + FootprintMarginM &&
            p.z > b.min.z - FootprintMarginM && p.z < b.max.z + FootprintMarginM;

        /// <summary>O segmento de a até b passa pela caixa (encolhida um pouco)?</summary>
        public static bool Crosses(Bounds box, Vector3 a, Vector3 b)
        {
            var min = box.min + Vector3.one * ShrinkM;
            var max = box.max - Vector3.one * ShrinkM;
            var d = b - a;
            float t0 = 0f, t1 = 1f;
            for (var i = 0; i < 3; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-6f)
                {
                    if (a[i] < min[i] || a[i] > max[i]) return false;
                    continue;
                }
                var inv = 1f / d[i];
                var tn = (min[i] - a[i]) * inv;
                var tf = (max[i] - a[i]) * inv;
                if (tn > tf) { var t = tn; tn = tf; tf = t; }
                t0 = Mathf.Max(t0, tn);
                t1 = Mathf.Min(t1, tf);
                if (t0 > t1) return false;
            }
            return true;
        }
    }
}
