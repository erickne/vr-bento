using System.Collections;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bento.Tests
{
    /// <summary>A altura do topo do robô que a seta grande do guia usa (cartão 125): antena e itens de cabeça contam.</summary>
    public class Coracao125SetaPlayTests
    {
        [Test]
        public void AvatarTopIsAboveTheFeet()
        {
            var holder = new GameObject("Coracao125Avatar");
            try
            {
                var avatar = PlayerAvatar.Create(holder.transform);
                Assert.Greater(avatar.TopY(), holder.transform.position.y + 0.8f);
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [UnityTest]
        public IEnumerator TallHeadItemRaisesTheTop()
        {
            var holder = new GameObject("Coracao125Avatar");
            var avatar = PlayerAvatar.Create(holder.transform);
            yield return null;
            var before = avatar.TopY();
            var tower = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tower.transform.SetParent(avatar.HeadAnchor, false);
            tower.transform.localPosition = Vector3.up * 1.5f;
            yield return new WaitForSecondsRealtime(0.6f);   // a lista de desenhos é refeita a cada meio segundo
            Assert.Greater(avatar.TopY(), before + 1f);
            Object.Destroy(holder);
        }
    }
}
