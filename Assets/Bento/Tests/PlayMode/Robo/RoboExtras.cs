using Bento.Core;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Liga e desliga, nas fotos e testes do robô, os jeitos que vêm de fora do motor (pendurado, subindo, carregando, golpe, bolha).</summary>
    public static class RoboExtras
    {
        /// <summary>Põe o robô no jeito pedido; anchor é o corpo (a alça fica acima dele).</summary>
        public static void Set(PlayerAvatar avatar, string state, Transform anchor)
        {
            switch (state)
            {
                case "carry": avatar.Carrying = true; break;
                case "hit": avatar.Hit(); break;
                case "shoot": avatar.Aim(anchor.forward + anchor.right * 0.3f + Vector3.up * 0.1f); break;
            }
            Hold(avatar, state, anchor);
        }

        /// <summary>A cada quadro: quem segura o robô (tirolesa, escada) avisa onde estão as mãos.</summary>
        public static void Hold(PlayerAvatar avatar, string state, Transform anchor)
        {
            if (state == "hang") avatar.HoldAt(anchor.position + Vector3.up * HangBelowM);
            else if (state == "climb") avatar.HoldAt(anchor.position, true);
        }

        private const float HangBelowM = 1.3f;   // como a tirolesa

        /// <summary>Volta ao normal.</summary>
        public static void Clear(PlayerAvatar avatar)
        {
            avatar.Release();
            avatar.Carrying = false;
        }
    }

    /// <summary>Conta peças desenhadas e triângulos de um boneco.</summary>
    public static class RoboCusto
    {
        /// <summary>Linha de texto com renderers ativos, triângulos e materiais distintos.</summary>
        public static string Measure(GameObject root)
        {
            var renderers = 0; var tris = 0;
            var mats = new System.Collections.Generic.HashSet<Material>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!r.enabled) continue;
                renderers++;
                mats.Add(r.sharedMaterial);
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) tris += (int)(mf.sharedMesh.GetIndexCount(0) / 3);
            }
            return $"renderers={renderers} triangles={tris} materials={mats.Count}";
        }

        /// <summary>Só os triângulos.</summary>
        public static int Triangles(GameObject root)
        {
            var tris = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (r.enabled && mf != null && mf.sharedMesh != null) tris += (int)(mf.sharedMesh.GetIndexCount(0) / 3);
            }
            return tris;
        }

        /// <summary>Só os renderers ativos.</summary>
        public static int Renderers(GameObject root)
        {
            var n = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false)) if (r.enabled) n++;
            return n;
        }
    }
}
