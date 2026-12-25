using System.Collections;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>Pegadas (cartão 110) numa fase de areia: andar marca o chão, no ar e com qualidade Off não.</summary>
    public class Pegadas110PlayTests
    {
        // Esqueleto (não rodado): mesma montagem do Pegadas110FotoPlayTests, com asserts no lugar das fotos.
        // Esperado: Foot.Steps > 0 e Foot.Prints.Alive <= Footprints.Capacity depois de andar; Alive == 0 com Fx.Quality = 0.
        [UnityTest]
        [Ignore("Cartão 110: escrito sem rodar (proibido rodar testes por ora).")]
        public IEnumerator WalkingOnSandLeavesPrints()
        {
            yield return null;
            Assert.Pass();
        }
    }
}
