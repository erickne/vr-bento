using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Regras de desafio de um mundo, ligadas às ferramentas das mãos: escuro (lanterna alarga a névoa),
    /// bichos mudos (sininho faz todos responderem) e nevasca (névoa fecha; o radar some no HUD).
    /// </summary>
    public sealed class Challenge : MonoBehaviour
    {
        private const float EchoSeconds = 5f;
        private const float FogSpeed = 3f;

        private static readonly Vector2 DarkFog = new Vector2(1.5f, 5.5f);
        private static readonly Vector2 LanternFog = new Vector2(3f, 15f);
        private static readonly Vector2 StormFog = new Vector2(2f, 7f);

        private BiomePhase _phase;
        private Hands _hands;
        private Vector2 _fog;

        public static Challenge Attach(BiomePhase phase, Hands hands)
        {
            var challenge = phase.gameObject.AddComponent<Challenge>();
            challenge._phase = phase;
            challenge._hands = hands;
            challenge._fog = new Vector2(phase.Biome.FogNear, phase.Biome.FogFar);
            hands.Rang += challenge.OnRang;
            return challenge;
        }

        private void OnDestroy()
        {
            if (_hands != null) _hands.Rang -= OnRang;
        }

        /// <summary>Alcance da névoa com o que está na mão agora.</summary>
        public static Vector2 FogFor(Biome biome, Tool? held)
        {
            var fog = new Vector2(biome.FogNear, biome.FogFar);
            if (biome.Dark) fog = held == Tool.Lanterna ? LanternFog : DarkFog;
            if (biome.Blizzard) fog = new Vector2(Mathf.Min(fog.x, StormFog.x), Mathf.Min(fog.y, StormFog.y));
            return fog;
        }

        private void OnRang()
        {
            foreach (var animal in _phase.GetComponentsInChildren<HiddenAnimal>())
                if (!animal.Found) animal.Echo(EchoSeconds);
        }

        private void Update()
        {
            _fog = Vector2.Lerp(_fog, FogFor(_phase.Biome, _hands.Current), Time.deltaTime * FogSpeed);
            Shader.SetGlobalVector("_VrFogRange", new Vector4(_fog.x, _fog.y, 0f, 0f));
        }
    }
}
