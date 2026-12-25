using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// Pisos vistos de cima (cartão 76): raios de cima para baixo comparam o topo de cada malha (o que parece pisável) com
    /// o topo dos colisores (o que segura). Topo desenhado sem colisor na mesma altura é chão falso (afunda ou cai);
    /// colisor com topo sem desenho em cima é vão falso (a criança anda no ar).
    /// </summary>
    public static class ColisaoTops
    {
        /// <summary>m entre os raios.</summary>
        public const float GridM = 0.25f;
        /// <summary>m de diferença de altura aceita entre o topo desenhado e o colisor.</summary>
        public const float SinkM = 0.15f;
        /// <summary>m acima da base da peça abaixo do qual nada conta (o chão do teste segura).</summary>
        public const float LowM = 0.2f;
        /// <summary>m²: menos que isto de defeito numa peça é ruído de borda.</summary>
        public const float MinAreaM2 = 0.25f;
        /// <summary>m: colisor mais estreito que isto não é piso (parede invisível de corrimão).</summary>
        public const float NarrowM = 0.3f;
        /// <summary>m que a criança alcança pulando: topo desenhado mais alto que isto acima de todo piso perto não conta.</summary>
        public const float ReachUpM = 1.2f;
        /// <summary>m de distância em planta de um piso de onde ainda se alcança o topo pulando.</summary>
        public const float ReachAcrossM = 3f;
        /// <summary>m: desenho até esta distância acima de um topo desenhado o esconde.</summary>
        public const float CoverM = 0.5f;
        /// <summary>m: desenho mais fino que isto (corda, corrimão) não é piso.</summary>
        public const float ThinM = 0.15f;

        /// <summary>Um ponto de piso bom: desenhado e sólido na mesma altura.</summary>
        public struct Spot { public Vector3 Point; public Collider Collider; }

        /// <summary>Resultado de uma varredura: defeitos por peça (caminho, amostras) e pontos de piso bons.</summary>
        public sealed class Result
        {
            public readonly Dictionary<string, int> FakeFloor = new Dictionary<string, int>();
            public readonly Dictionary<string, List<Vector3>> FakeFloorAt = new Dictionary<string, List<Vector3>>();
            public float BaseY;
            public readonly Dictionary<string, int> FakeGap = new Dictionary<string, int>();
            public readonly List<Spot> Good = new List<Spot>();

            /// <summary>Lista dos defeitos grandes o bastante, para a mensagem.</summary>
            public List<string> Problems(string when)
            {
                var list = new List<string>();
                var min = Mathf.CeilToInt(MinAreaM2 / (GridM * GridM));
                foreach (var kv in FakeFloorAt)
                {
                    // Só conta o topo falso que a criança alcança: perto do chão ou a um pulo de um piso de verdade.
                    var reach = kv.Value.FindAll(Reachable);
                    if (reach.Count >= min)
                        list.Add($"{when}: desenhado sem chão: {kv.Key} ({reach.Count * GridM * GridM:0.00} m², a {reach[0].y - BaseY:0.0} m)");
                }
                foreach (var kv in FakeGap) if (kv.Value >= min) list.Add($"{when}: chão invisível: {kv.Key} ({kv.Value * GridM * GridM:0.00} m²)");
                return list;
            }

            private bool Reachable(Vector3 p)
            {
                if (p.y - BaseY <= ReachUpM) return true;
                foreach (var g in Good)
                {
                    var flat = g.Point - p; flat.y = 0f;
                    if (g.Point.y >= p.y - ReachUpM && flat.magnitude <= ReachAcrossM) return true;
                }
                return false;
            }
        }

        private static bool UpFace(RaycastHit h) => h.normal.y > 0.7f;

        // Há espaço para ficar de pé em cima do ponto? Topo enterrado em outra peça não é piso.
        private static bool Exposed(Vector3 p) =>
            !Physics.CheckCapsule(p + Vector3.up * 0.25f, p + Vector3.up * 0.9f, 0.1f, ~0, QueryTriggerInteraction.Ignore);

        // Topo desenhado logo abaixo de outro desenho (pedra embaixo do disco de grama): ninguém pisa nele, pisa no de cima.
        private static bool Covered(RaycastHit v, RaycastHit[] seen)
        {
            foreach (var w in seen)
                if (w.collider != v.collider && w.point.y > v.point.y + 0.01f && w.point.y - v.point.y <= CoverM) return true;
            return false;
        }

        private static bool Narrow(Collider c)
        {
            if (c is BoxCollider b)
            {
                var s = Vector3.Scale(b.size, b.transform.lossyScale);
                return Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.z)) < NarrowM;
            }
            var e = c.bounds.size;
            return Mathf.Min(e.x, e.z) < NarrowM;
        }

        /// <summary>Varre os pisos de root. skipVisual tira malhas de enfeite ou de perigo; skipSolid tira colisores de propósito invisíveis.</summary>
        public static Result Scan(Transform root, Func<Renderer, bool> skipVisual = null, Func<Collider, bool> skipSolid = null)
        {
            var result = new Result();
            Physics.SyncTransforms();
            var shadows = new List<GameObject>();
            var owner = new Dictionary<Collider, Renderer>();
            var any = false;
            var box = new Bounds();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (skipVisual != null && skipVisual(r)) continue;
                // Corda, barra fina (menos de ThinM de largura): ninguém fica de pé nela.
                var ls = r.transform.lossyScale;
                if (Mathf.Min(Mathf.Abs(ls.x), Mathf.Abs(ls.z)) < ThinM) continue;
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                var shadow = new GameObject("ColisaoTopShadow") { layer = ColisaoProbe.ShadowLayer };
                shadow.transform.SetParent(r.transform, false);
                var mc = shadow.AddComponent<MeshCollider>();
                mc.sharedMesh = filter.sharedMesh;
                owner[mc] = r;
                shadows.Add(shadow);
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            foreach (var c in root.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger || !c.enabled || c is CharacterController) continue;
                if (!any) { box = c.bounds; any = true; } else box.Encapsulate(c.bounds);
            }
            if (!any) return result;
            Physics.SyncTransforms();
            var back = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = false;
            try
            {
                result.BaseY = root.position.y;
                var baseY = root.position.y + LowM;
                var shadowMask = 1 << ColisaoProbe.ShadowLayer;
                var real = ~shadowMask;
                var top = box.max.y + 1f;
                var length = box.size.y + 2f;
                // Raios no meio de cada casa da grade, nunca em cima da quina exata de uma caixa: ali a caixa acerta e a
                // malha desenhada às vezes não (aresta de triângulo), e aparecia "chão invisível" que não existe.
                for (var x = box.min.x + GridM * 0.5f; x <= box.max.x; x += GridM)
                    for (var z = box.min.z + GridM * 0.5f; z <= box.max.z; z += GridM)
                    {
                        var origin = new Vector3(x, top, z);
                        var seen = Physics.RaycastAll(origin, Vector3.down, length, shadowMask, QueryTriggerInteraction.Collide);
                        var held = Physics.RaycastAll(origin, Vector3.down, length, real, QueryTriggerInteraction.Ignore);
                        foreach (var v in seen)
                        {
                            if (!UpFace(v) || v.point.y < baseY || !owner.TryGetValue(v.collider, out var rend) || !Exposed(v.point)) continue;
                            if (Covered(v, seen)) continue;
                            Collider holder = null;
                            foreach (var s in held)
                                if (UpFace(s) && Mathf.Abs(s.point.y - v.point.y) <= SinkM) { holder = s.collider; break; }
                            if (holder != null) result.Good.Add(new Spot { Point = v.point, Collider = holder });
                            else
                            {
                                var key = ColisaoProbe.PathOf(rend.transform, root);
                                Count(result.FakeFloor, key);
                                if (!result.FakeFloorAt.TryGetValue(key, out var at)) result.FakeFloorAt[key] = at = new List<Vector3>();
                                at.Add(v.point);
                            }
                        }
                        foreach (var s in held)
                        {
                            if (!UpFace(s) || s.point.y < baseY || !s.collider.transform.IsChildOf(root) || s.collider is CharacterController) continue;
                            if (Narrow(s.collider) || (skipSolid != null && skipSolid(s.collider)) || !Exposed(s.point)) continue;
                            var drawn = false;
                            foreach (var v in seen)
                                if (owner.ContainsKey(v.collider) && Mathf.Abs(s.point.y - v.point.y) <= SinkM) { drawn = true; break; }
                            if (!drawn) Count(result.FakeGap, ColisaoProbe.PathOf(s.collider.transform, root) + "[" + s.collider.GetType().Name + "]");
                        }
                    }
            }
            finally { Physics.queriesHitBackfaces = back; }
            foreach (var s in shadows) UnityEngine.Object.DestroyImmediate(s);
            Physics.SyncTransforms();
            return result;
        }

        private static void Count(Dictionary<string, int> map, string key) => map[key] = map.TryGetValue(key, out var n) ? n + 1 : 1;
    }
}
