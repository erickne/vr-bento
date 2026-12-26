using System.Collections;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Tocha de parede que dança e ilumina ("torch"). signal= acende só quando o sinal chega.
    /// Cartão 114: a tocha nunca fica no ar. Depois do primeiro quadro (com o terreno pronto) ela procura uma parede
    /// de verdade perto, cola a placa nela olhando para fora; sem parede, firma um poste de madeira até o chão.
    /// </summary>
    public sealed class Torch : FirePot
    {
        private const float PlateHeightM = 1.6f;     // m da placa acima do ponto da tocha
        private const float WallReachM = 1.1f;       // m até onde procura parede
        private const float PlateBackM = 0.08f;      // m da placa atrás do ponto da tocha
        private const float FloorReachM = 6f;        // m até onde procura chão por baixo
        private const float PostSizeM = 0.14f;       // m de lado do poste

        protected override Shape Kind => Shape.Wall;

        private IEnumerator Start()
        {
            yield return new WaitForFixedUpdate();
            Physics.SyncTransforms();
            var origin = transform.position + Vector3.up * PlateHeightM;
            // a direção de trás da tocha primeiro, depois as quatro do mundo: fica com a parede mais perto
            var best = float.MaxValue; var bestN = Vector3.zero; var bestAt = Vector3.zero;
            var dirs = new[] { -transform.forward, Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
            for (var i = 0; i < dirs.Length; i++)
            {
                var d = dirs[i];
                if (!Wall(origin, d, out var hit)) continue;
                var dist = hit.distance - (i == 0 ? 0.3f : 0f);      // a de trás já tem vantagem
                if (dist < best) { best = dist; bestN = hit.normal; bestAt = hit.point; }
            }
            if (best < float.MaxValue)
            {
                var n = new Vector3(bestN.x, 0f, bestN.z).normalized;
                var p = bestAt + n * PlateBackM;
                transform.position = new Vector3(p.x, transform.position.y, p.z);
                transform.rotation = Quaternion.LookRotation(n, Vector3.up);
                yield break;
            }
            Post();
        }

        // Parede vertical à frente do raio, sem contar a própria tocha, a criança ou gatilhos.
        private bool Wall(Vector3 from, Vector3 dir, out RaycastHit wall)
        {
            wall = default;
            var best = float.MaxValue;
            foreach (var h in Physics.RaycastAll(from, dir, WallReachM, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.transform.IsChildOf(transform) || h.collider is CharacterController || Mathf.Abs(h.normal.y) > 0.3f) continue;
                if (h.distance < best) { best = h.distance; wall = h; }
            }
            return best < float.MaxValue;
        }

        // Sem parede: poste de madeira atrás da placa, do chão de verdade até a placa.
        private void Post()
        {
            var from = transform.position + Vector3.up * PlateHeightM;
            var floor = float.MinValue;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, FloorReachM, ~0, QueryTriggerInteraction.Ignore))
                if (!h.transform.IsChildOf(transform) && !(h.collider is CharacterController) && h.normal.y > 0.5f) floor = Mathf.Max(floor, h.point.y);
            if (floor == float.MinValue) return;
            transform.position = new Vector3(transform.position.x, floor, transform.position.z);
            var top = PlateHeightM + 0.25f;
            var post = Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, top * 0.5f, -0.11f), new Vector3(PostSizeM, top, PostSizeM), ElementArt.Wood);
            post.name = "Post";
        }
    }
}
