using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Caminho estreito sobre o vazio ("narrowpath"): vigas de w metros (0,7 por padrão) em zigue-zague ao longo de
    /// +z, com bolinhas brancas de guia no meio. Cair custa um coração e volta à beira. Não se mexe: o desafio é
    /// só andar com cuidado (no óculos, olhar para os pés).
    /// </summary>
    public sealed class NarrowPath : Challenge
    {
        private const float Thick = 0.35f;            // m de espessura da viga
        private const float GuideEvery = 0.8f;        // m entre bolinhas de guia

        private float _length = 8f, _width = 0.7f, _zig = 1.2f;
        private int _turns = 3;

        /// <summary>Pontos (locais) do caminho, da entrada à saída.</summary>
        public Vector3[] Points { get; private set; }

        protected override void Build(Params args)
        {
            _length = Mathf.Clamp(args.GetFloat("length", 8f), 3f, 20f);
            _width = Mathf.Clamp(args.GetFloat("w", 0.7f), 0.5f, 1.5f);
            _zig = Mathf.Clamp(args.GetFloat("zig", 1.2f), 0f, 3f);
            _turns = Mathf.Clamp(args.GetInt("turns", 3), 1, 8);
            Points = new Vector3[_turns + 1];
            for (var i = 0; i <= _turns; i++)
                Points[i] = new Vector3(i == 0 || i == _turns ? 0f : (i % 2 == 1 ? _zig : -_zig), 0f, _length * i / _turns);
            ChallengeArt.Abyss(transform, new Vector3(0f, -0.5f, _length * 0.5f), new Vector2(_zig * 2f + 3f, _length));
            for (var i = 0; i < _turns; i++)
            {
                var a = Points[i]; var b = Points[i + 1];
                var mid = (a + b) * 0.5f;
                var run = (b - a).magnitude + _width; // sobrepõe nas curvas, sem frestas
                var yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                var pad = AddPad(transform, mid + Vector3.up * ((i % 2) * 0.02f), new Vector3(_width, Thick, run), false, "Beam" + i);   // cartão 114: vigas vizinhas se cruzam, uma sobe 2 cm
                pad.T.localRotation = Quaternion.Euler(0f, yaw, 0f);
                Art.Part(PrimitiveType.Cube, pad.T, new Vector3(0f, -Thick * 0.5f, 0f), new Vector3(_width, Thick, run), i % 2 == 0 ? ChallengeArt.Wood : ChallengeArt.WoodLight);
                for (var d = GuideEvery * 0.5f; d < run - 0.1f; d += GuideEvery)
                    BiomeArt.NoShadow(Art.Part(PrimitiveType.Cylinder, pad.T, new Vector3(0f, 0.005f, d - run * 0.5f), new Vector3(0.14f, 0.01f, 0.14f), Color.white));
                // Toco embaixo de cada curva: mostra que a viga está apoiada.
                Art.Part(PrimitiveType.Cylinder, transform, b + new Vector3(0f, -2f, 0f), new Vector3(0.35f, 1.8f, 0.35f), ChallengeArt.WoodDark);
            }
        }

        protected override void Tick(float dt)
        {
            if (Player == null) return;
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (Player.Grounded && local.y > -0.3f && (local.z < -0.3f || local.z > _length + 0.3f)) SafePoint(Player.Body.position);
            FellInto(new Vector3(0f, 0f, _length * 0.5f), new Vector2(_zig * 2f + 3f, _length));
        }
    }
}
