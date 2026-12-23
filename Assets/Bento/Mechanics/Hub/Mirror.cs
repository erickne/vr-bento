using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Espelho alto da nave: perto dele aparece uma estrela; "usar" ali abre o guarda-roupa (sinal "wardrobe").</summary>
    public sealed class Mirror : MechanicBehaviour
    {
        public const string WardrobeSignal = "wardrobe";

        private const float ShowRangeM = 1.6f;          // m: distância em que a estrela aparece e o aperto vale
        private const float FrameHeightM = 3f;          // m
        private const float FrameWidthM = 1.6f;         // m
        private const float FrameThicknessM = 0.15f;    // m
        private const float StarCenterHeightM = 3.5f;   // m: acima da moldura
        private const float StarSizeM = 0.6f;           // m
        private const float StarPulseHz = 1.5f;         // pulsos por segundo
        private const float StarPulseAmount = 0.2f;     // fração da escala

        private static readonly Color FrameColor = new Color(0.55f, 0.35f, 0.18f);
        private static readonly Color GlassColor = new Color(0.72f, 0.9f, 1f);
        private static readonly Color StarColor = new Color(1f, 0.88f, 0.2f);

        private Transform _star;
        private bool _wasPressed;

        /// <summary>A estrela está aparecendo (a criança está perto).</summary>
        public bool StarVisible => _star != null && _star.gameObject.activeSelf;
        /// <summary>Quantas vezes o espelho pediu o guarda-roupa.</summary>
        public int Presses { get; private set; }

        protected override void OnInit(Params args)
        {
            var half = FrameWidthM * 0.5f;
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, FrameHeightM * 0.5f, 0f),
                new Vector3(FrameWidthM, FrameHeightM, FrameThicknessM * 0.5f), GlassColor);
            // Moldura: dois montantes, topo e base, um pouco à frente do vidro (a frente é +Z).
            var z = FrameThicknessM * 0.25f;
            Art.Part(PrimitiveType.Cube, transform, new Vector3(-half, FrameHeightM * 0.5f, z), new Vector3(FrameThicknessM, FrameHeightM, FrameThicknessM), FrameColor);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(half, FrameHeightM * 0.5f, z), new Vector3(FrameThicknessM, FrameHeightM, FrameThicknessM), FrameColor);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, FrameHeightM, z), new Vector3(FrameWidthM + FrameThicknessM, FrameThicknessM, FrameThicknessM), FrameColor);
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0f, z), new Vector3(FrameWidthM + FrameThicknessM, FrameThicknessM, FrameThicknessM), FrameColor);

            // Estrela: dois quadrados girados 45 graus um sobre o outro.
            _star = new GameObject("Star").transform;
            _star.SetParent(transform, false);
            _star.localPosition = new Vector3(0f, StarCenterHeightM, 0f);
            var a = Art.Part(PrimitiveType.Cube, _star, Vector3.zero, new Vector3(StarSizeM, StarSizeM, FrameThicknessM), StarColor);
            var b = Art.Part(PrimitiveType.Cube, _star, Vector3.zero, new Vector3(StarSizeM, StarSizeM, FrameThicknessM), StarColor);
            a.transform.localRotation = Quaternion.Euler(0f, 0f, 22.5f);
            b.transform.localRotation = Quaternion.Euler(0f, 0f, 67.5f);
            _star.gameObject.SetActive(false);
        }

        private void Update()
        {
            var near = PlayerWithin(transform.position + Vector3.up * 1f, ShowRangeM);
            if (near != _star.gameObject.activeSelf) _star.gameObject.SetActive(near);
            if (near) _star.localScale = Vector3.one * (1f + StarPulseAmount * Mathf.Sin(Time.time * StarPulseHz * Mathf.PI * 2f));

            var pressed = Game.Input != null && Game.Input.Frame.UsePressed;
            if (near && pressed && !_wasPressed)
            {
                Presses++;
                Game.Events.Publish(new Signal { Name = WardrobeSignal });
            }
            _wasPressed = pressed;
        }
    }
}
