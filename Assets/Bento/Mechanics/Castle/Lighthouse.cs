using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Farol: torre redonda listrada (padrão vermelho e branco) com escada em caracol e, no alto, galeria com corrimão e a
    /// sala da lanterna com o facho que gira. Args da torre (floors até 6, door, look), mais beam=1.
    /// </summary>
    public sealed class Lighthouse : CastleTower
    {
        private const float BeamSpinDegPerS = 40f;
        private const float CageRM = 2.3f;
        private const float BeamNearM = 0.15f;   // raio do facho junto da lâmpada
        private const float BeamFarM = 0.55f;    // raio do facho na ponta
        private const float BeamLenM = 6.5f;     // comprimento do facho, o mesmo de antes

        protected override string DefaultLook => "red";
        protected override int MaxFloors => 6;
        protected override bool Brazier => false;
        protected override Color WallColor(int storey) => storey % 2 == 0 ? Style.Wall : Style.Trim;

        protected override void Extras(Params args) => Site.Apron(Vector3.zero, OuterRM, OuterRM, 4f);

        protected override void Top(bool flag)
        {
            var y = TopY;
            var g = Storeys[Floors];
            // Galeria: corrimão em volta (paredes invisíveis seguram) e beiral escuro, firme (quem pula nele não afunda).
            for (var i = 0; i < 16; i++)
            {
                var yaw = i * 22.5f;
                CastleParts.Rail(Site, Ring(yaw - 11.4f, OuterRM - 0.15f, y), Ring(yaw + 11.4f, OuterRM - 0.15f, y), y, g, Style.Metal);
                Site.Block(Ring(yaw, OuterRM + 0.15f, y - 0.2f), new Vector3(1.75f, 0.4f, 0.6f), Style.Metal, yaw, g);
            }
            // Sala da lanterna: postes e chapéu vermelho, todos firmes (a criança passa entre os postes, não através deles,
            // e quem pula em cima do chapéu fica em cima).
            for (var i = 0; i < 6; i++)
                Site.Block(Ring(i * 60f + 30f, CageRM, y + 1.4f), new Vector3(0.12f, 2.8f, 0.12f), Style.Metal, i * 60f, g);
            Site.Shape(PrimitiveType.Cylinder, Vector3.up * (y + 2.85f), new Vector3(CageRM * 2.3f, 0.12f, CageRM * 2.3f), Style.Metal, 0f, g);
            Site.SolidDisc(Vector3.up * (y + 2.85f), CageRM * 1.15f, 0.24f);
            Site.Hull(Art.Cone(g, Vector3.up * 3f, new Vector3(CageRM * 2.2f, 1.8f, CageRM * 2.2f), Style.Trim));
            var lamp = new GameObject("Lamp").transform;
            lamp.SetParent(Site.Live, false);
            lamp.localPosition = Vector3.up * (y + 1.9f);
            Art.Part(PrimitiveType.Sphere, lamp, Vector3.zero, Vector3.one * 0.8f, Style.Glow);
            var light = Color.Lerp(Style.Glow, Color.white, 0.4f);
            if (Vida.On)
            {
                // Cartão 98: o facho abre para longe (um cone de luz de cada lado), em vez de duas ripas.
                var beam = RoundMesh.Lathe(new[] { new Vector2(0f, 0f), new Vector2(BeamNearM, 0f), new Vector2(BeamFarM, BeamLenM), new Vector2(0f, BeamLenM) }, 8);
                for (var side = 0; side < 2; side++)
                    Art.Soft(beam, lamp, Vector3.zero, light, false).transform.localRotation = Quaternion.Euler(90f, side * 180f, 0f);
            }
            else
            {
                Art.Part(PrimitiveType.Cube, lamp, new Vector3(0f, 0f, 3.5f), new Vector3(0.5f, 0.35f, 6f), light);
                Art.Part(PrimitiveType.Cube, lamp, new Vector3(0f, 0f, -3.5f), new Vector3(0.5f, 0.35f, 6f), light);
            }
            lamp.gameObject.AddComponent<GlowSource>().As(GlowSource.LampTint, 0f).Radius = 10f;
            var spin = lamp.gameObject.AddComponent<CastleMotion>();
            spin.Speed = BeamSpinDegPerS;
        }
    }
}
