using System;
using System.Collections.Generic;
using System.Text;
using Bento.Core;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>
    /// Varredura de colisão: compara o que se vê (malhas) com o que segura (colisores). Cada malha ganha, só durante a
    /// varredura, uma cópia como colisor numa camada própria; raios em grade, de seis lados, acham os pontos da superfície
    /// visível, e cada ponto precisa ter um colisor de verdade encostado.
    /// </summary>
    public static class ColisaoProbe
    {
        /// <summary>Camada sem nome usada só pelas cópias da varredura.</summary>
        public const int ShadowLayer = 31;
        /// <summary>Espaço entre os raios da grade, em metros.</summary>
        public const float GridM = 0.25f;
        /// <summary>Distância máxima entre a superfície vista e um colisor (menos que o raio do corpo, 0,3 m).</summary>
        public const float TouchM = 0.2f;
        /// <summary>Altura acima da base da peça abaixo da qual nada conta: o corpo sobe por cima sem pular.</summary>
        public const float LowM = 0.2f;
        /// <summary>Área mínima de superfície sem colisor numa malha para virar defeito, em m².</summary>
        public const float MinHoleM2 = 0.5f;
        /// <summary>Colisor mais fino que isto é suspeito de ser atravessado, em metros.</summary>
        public const float MinThickM = 0.1f;
        /// <summary>m: malha fina assim em duas direções é vareta (cabo de tocha, haste): não segura ninguém em pé.</summary>
        public const float StickM = 0.25f;

        /// <summary>Uma malha com superfície visível sem colisor perto.</summary>
        public sealed class Hole
        {
            public string Path;
            public int Samples;
            public Vector3 Example;
            public float Area => Samples * GridM * GridM;
            public override string ToString() => $"{Path} ({Area:0.00} m², ex. {Example})";
        }

        /// <summary>Caminho do objeto a partir da raiz, para o relatório.</summary>
        public static string PathOf(Transform t, Transform root)
        {
            var parts = new List<string>();
            while (t != null && t != root) { parts.Add(t.name); t = t.parent; }
            parts.Reverse();
            return string.Join("/", parts);
        }

        private static bool IsStick(Vector3 size)
        {
            var thin = 0;
            if (size.x < StickM) thin++;
            if (size.y < StickM) thin++;
            if (size.z < StickM) thin++;
            return thin >= 2;
        }

        private static bool UnderLive(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent) if (t.name == "Live") return true;
            return false;
        }

        /// <summary>
        /// Malhas de root com superfície visível (acima de LowM da base) sem colisor a menos de TouchM.
        /// exempt deixa de fora malhas que são de enfeite por desenho (fumaça, fogo e o que mora em "Live" já ficam fora).
        /// </summary>
        public static List<Hole> Uncovered(Transform root, Func<Renderer, bool> exempt = null)
        {
            Physics.SyncTransforms();
            var map = new Dictionary<Collider, Renderer>();
            var shadows = new List<GameObject>();
            var any = false;
            var box = new Bounds();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || UnderLive(r.transform, root)) continue;
                if (exempt != null && exempt(r)) continue;
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                // Mede a peça no eixo dela, não na caixa do mundo: uma haste inclinada (alavanca) continua sendo vareta.
                var own = Vector3.Scale(filter.sharedMesh.bounds.size, r.transform.lossyScale);
                if (IsStick(new Vector3(Mathf.Abs(own.x), Mathf.Abs(own.y), Mathf.Abs(own.z)))) continue;
                var shadow = new GameObject("ColisaoShadow") { layer = ShadowLayer };
                shadow.transform.SetParent(r.transform, false);
                var mc = shadow.AddComponent<MeshCollider>();
                mc.sharedMesh = filter.sharedMesh;
                map[mc] = r;
                shadows.Add(shadow);
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
            var holes = new Dictionary<Renderer, Hole>();
            if (any)
            {
                Physics.SyncTransforms();
                var backfaces = Physics.queriesHitBackfaces;
                Physics.queriesHitBackfaces = true;
                try { Scan(root, box, map, holes); }
                finally { Physics.queriesHitBackfaces = backfaces; }
            }
            foreach (var s in shadows) UnityEngine.Object.DestroyImmediate(s);
            Physics.SyncTransforms();
            var list = new List<Hole>();
            foreach (var h in holes.Values) if (h.Area >= MinHoleM2) list.Add(h);
            list.Sort((a, b) => b.Samples.CompareTo(a.Samples));
            return list;
        }

        private static void Scan(Transform root, Bounds box, Dictionary<Collider, Renderer> map, Dictionary<Renderer, Hole> holes)
        {
            box.Expand(1f);
            var baseY = root.position.y + LowM;
            var real = ~(1 << ShadowLayer);
            var shadowMask = 1 << ShadowLayer;
            var axes = new[] { Vector3.down, Vector3.up, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
            foreach (var dir in axes)
            {
                // Dois eixos da grade, perpendiculares ao raio.
                var u = Mathf.Abs(dir.y) > 0.5f ? Vector3.right : Vector3.up;
                var v = Vector3.Cross(dir, u).normalized;
                var size = box.size;
                var su = Mathf.Abs(Vector3.Dot(size, u));
                var sv = Mathf.Abs(Vector3.Dot(size, new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z))));
                var length = Mathf.Abs(Vector3.Dot(size, new Vector3(Mathf.Abs(dir.x), Mathf.Abs(dir.y), Mathf.Abs(dir.z))));
                var start = box.center - dir * (length * 0.5f);
                for (var a = -su * 0.5f; a <= su * 0.5f; a += GridM)
                    for (var b = -sv * 0.5f; b <= sv * 0.5f; b += GridM)
                    {
                        var origin = start + u * a + v * b;
                        foreach (var hit in Physics.RaycastAll(origin, dir, length, shadowMask, QueryTriggerInteraction.Collide))
                        {
                            if (hit.point.y < baseY) continue;
                            if (!map.TryGetValue(hit.collider, out var renderer)) continue;
                            if (Physics.CheckSphere(hit.point, TouchM, real, QueryTriggerInteraction.Ignore)) continue;
                            if (!holes.TryGetValue(renderer, out var hole))
                                holes[renderer] = hole = new Hole { Path = PathOf(renderer.transform, root), Example = hit.point };
                            hole.Samples++;
                        }
                    }
            }
        }

        /// <summary>Colisores de caixa (não gatilho) com algum lado mais fino que MinThickM.</summary>
        public static List<string> Thin(Transform root)
        {
            var list = new List<string>();
            foreach (var c in root.GetComponentsInChildren<BoxCollider>())
            {
                if (c.isTrigger || !c.enabled) continue;
                var s = Vector3.Scale(c.size, c.transform.lossyScale);
                var min = Mathf.Min(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                if (min < MinThickM) list.Add($"{PathOf(c.transform, root)} ({min:0.000} m)");
            }
            return list;
        }

        /// <summary>
        /// m: quanto o miolo do corpo pode afundar num colisor antes de contar como atravessar. O controlador da física
        /// ignora o que ele já encosta ao começar um passo (pele de 0,08 m), então quem pula colado embaixo de uma saliência
        /// afunda um pouco nela; acima disto o corpo está dentro da peça, não encostado.
        /// </summary>
        public const float MaxSinkM = 0.25f;

        /// <summary>
        /// O corpo de verdade está dentro de algum colisor de root? Mede quanto um miolo (raio 0,18 m, longe das pontas)
        /// entra em cada colisor que toca, e acusa quem passa de MaxSinkM. Devolve o caminho e a medida, ou null.
        /// </summary>
        public static string Inside(PlayerMotor motor, Transform root)
        {
            var p = motor.Body.position;
            var hits = Physics.OverlapCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 0.75f, 0.18f, ~(1 << ShadowLayer), QueryTriggerInteraction.Ignore);
            foreach (var c in hits)
            {
                if (!c.transform.IsChildOf(root) || c is CharacterController) continue;
                var depth = CoreDepth(p, c);
                if (depth > MaxSinkM) return $"{PathOf(c.transform, root)} ({depth:F2} m)";
            }
            return null;
        }

        // Quanto o miolo do corpo em p entra no colisor c, em metros.
        private static float CoreDepth(Vector3 p, Collider c)
        {
            var probe = new GameObject("ProbeCore");
            probe.layer = ShadowLayer;
            var cap = probe.AddComponent<CapsuleCollider>();
            cap.radius = 0.18f; cap.height = 0.66f; cap.center = Vector3.up * 0.6f;
            var depth = Physics.ComputePenetration(cap, p, Quaternion.identity, c, c.transform.position, c.transform.rotation, out _, out var d) ? d : 0f;
            UnityEngine.Object.DestroyImmediate(probe);
            return depth;
        }

        /// <summary>Lista curta para mensagem de teste.</summary>
        public static string Report<T>(IList<T> items, int max = 12)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < items.Count && i < max; i++) sb.Append("\n  ").Append(items[i]);
            if (items.Count > max) sb.Append($"\n  ... e mais {items.Count - max}");
            return sb.ToString();
        }
    }
}
