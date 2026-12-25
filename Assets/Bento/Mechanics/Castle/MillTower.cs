using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Moinho de vento: torre redonda de madeira com telhado de cone e quatro pás grandes que giram na frente (do lado da porta).
    /// Por dentro, escada em caracol até o último andar, com janela para as pás. Args da torre (floors, door, look), speed (graus/s).
    /// </summary>
    public sealed class MillTower : CastleTower
    {
        private const float BladeM = 5.2f;      // comprimento de cada pá
        private const float SailWaveM = 0.06f;  // m de onda na beira solta do pano da pá (cartão 98)
        protected override string DefaultLook => "wood";
        protected override string DefaultRoof => "cone";
        protected override Color WallColor(int storey) => storey == 0 ? Style.Trim : Style.Wall;

        protected override void Extras(Params args)
        {
            Site.Apron(Vector3.zero, OuterRM, OuterRM, 4f);
            var hubY = (Floors - 0.4f) * CastleKit.StoreyM;
            var hub = new GameObject("Sails").transform;
            hub.SetParent(Site.Live, false);
            hub.localPosition = Ring(DoorYaw, OuterRM + 0.9f, hubY);
            hub.localRotation = Quaternion.Euler(0f, DoorYaw, 0f);
            Site.Block(Ring(DoorYaw, OuterRM + 0.4f, hubY), new Vector3(0.5f, 0.5f, 1.2f), Style.Trim, DoorYaw, Site.Art);
            Art.Part(PrimitiveType.Sphere, hub, Vector3.zero, Vector3.one * 0.8f, Style.Trim);
            var soft = Vida.On;
            var arms = new Transform[4];
            for (var i = 0; i < 4; i++)
            {
                var arm = arms[i] = new GameObject("Blade" + i).transform;
                arm.SetParent(hub, false);
                arm.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
                Art.Part(PrimitiveType.Cube, arm, new Vector3(0f, BladeM * 0.5f, 0f), new Vector3(0.18f, BladeM, 0.18f), Style.Wood);
                if (!soft) Art.Part(PrimitiveType.Cube, arm, new Vector3(0.55f, BladeM * 0.55f, 0.05f), new Vector3(1f, BladeM * 0.8f, 0.04f), new Color(0.96f, 0.94f, 0.88f));
                for (var k = 1; k <= 4; k++)
                    Art.Part(PrimitiveType.Cube, arm, new Vector3(0.55f, BladeM * (0.15f + k * 0.18f), soft ? 0.13f : 0.08f), new Vector3(1.05f, 0.06f, 0.06f), Style.Wood);
            }
            if (soft)
            {
                // Cartão 98: a armação das quatro pás vira uma malha por cor, e o pano é pano: preso na haste, ondula na beira.
                Art.Merge(hub);
                foreach (var arm in arms)
                {
                    var sail = Art.Soft(RoundMesh.Cloth(1f, BladeM * 0.8f, 3, 6), arm, new Vector3(0.09f, BladeM * 0.55f, 0.05f), new Color(0.96f, 0.94f, 0.88f));
                    Vida.Mark(sail, Vida.Kind.Cloth, SailWaveM);
                }
            }
            var spin = hub.gameObject.AddComponent<CastleMotion>();
            spin.Axis = Vector3.forward;
            spin.Speed = args.GetFloat("speed", 35f);
        }
    }
}
