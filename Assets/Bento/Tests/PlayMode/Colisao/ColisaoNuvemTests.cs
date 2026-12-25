using System.Collections;
using System.Collections.Generic;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Nuvem-trampolim com o corpo de verdade: quica onde a nuvem está desenhada e não fora dela.</summary>
    public class ColisaoNuvemTests
    {
        private const float DropFromM = 1.2f;   // m acima do chão de onde o corpo cai na nuvem
        private const float WaitS = 1f;         // s caindo

        private readonly List<ColisaoRig> _rigs = new List<ColisaoRig>();

        [TearDown]
        public void TearDown() => ColisaoRig.DisposeAll(_rigs);

        // Pontas das bolotas dos lados (x ±1,5: antes ficavam fora do raio de 1,2 m) quicam; um pouco além do fundo
        // desenhado (z 1,15, a nuvem vai até ~0,95) não.
        [UnityTest]
        public IEnumerator Colisao_Nuvem_QuicaOndeEstaDesenhada()
        {
            var spots = new[] { (new Vector3(1.5f, 0f, 0f), true), (new Vector3(-1.5f, 0f, 0f), true), (new Vector3(0f, 0f, 0.7f), true),
                (new Vector3(0f, 0f, 1.15f), false), (new Vector3(0f, 0f, -1.15f), false), (new Vector3(1.9f, 0f, 0f), false) };
            var clouds = new List<CloudBounce>();
            for (var i = 0; i < spots.Length; i++)
            {
                var rig = ColisaoRig.Make(i, "cloudbounce", "height=3");
                _rigs.Add(rig);
                clouds.Add(rig.Piece.GetComponent<CloudBounce>());
            }
            yield return null;
            for (var i = 0; i < spots.Length; i++) _rigs[i].Body(_rigs[i].World(spots[i].Item1 + Vector3.up * DropFromM));
            yield return new WaitForSeconds(WaitS);
            var wrong = new List<string>();
            for (var i = 0; i < spots.Length; i++)
            {
                var bounced = clouds[i].LastHeight > 0f;
                if (bounced != spots[i].Item2) wrong.Add($"em {spots[i].Item1}: {(bounced ? "quicou fora da nuvem" : "não quicou na nuvem")}");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }
    }
}
