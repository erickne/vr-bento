using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// O que cada desafio do cartão 67 significa para o teste de alcance das fases: de onde a onde leva (em
    /// coordenadas da peça, frente = +z), quanto lança para cima, e que retângulo de chão é perigo (lava).
    /// Fica junto das peças para que mudar uma peça e o que ela declara seja a mesma mudança.
    /// </summary>
    public static class ChallengeReach
    {
        /// <summary>A peça leva de from a to (local)? both = vale nos dois sentidos.</summary>
        public static bool Link(string type, Params a, out Vector3 from, out Vector3 to, out bool both)
        {
            both = true;
            from = Vector3.back * 1f;
            to = Vector3.zero;
            switch (type)
            {
                case "swaybridge": to = Ahead(a.GetFloat("length", 10f)); return true;
                case "plankrun": to = Ahead(a.GetInt("n", 8) * 1.2f); return true;
                case "spinbridge": to = Ahead(a.GetFloat("length", 8f)); return true;
                case "buttonbridge": from = Vector3.back * 1.2f; to = Ahead(a.GetFloat("length", 8f)); return true;
                case "icebridge": to = Ahead(a.GetFloat("length", 8f)); return true;
                case "crankbridge": to = Ahead(a.GetFloat("length", 8f)); return true;
                case "rainbow": to = Ahead(a.GetFloat("length", 8f)); return true;
                case "logroll": to = Ahead(a.GetFloat("length", 8f)); return true;
                case "pillars": to = Ahead(Mathf.Clamp(a.GetInt("n", 6), 2, 16) * a.GetFloat("gap", 2.2f)); return true;
                case "blinkpads": to = Ahead(a.GetInt("n", 6) * a.GetFloat("gap", 2.4f)); return true;
                case "spinpads": from = Vector3.back * a.GetFloat("r", 2.4f); to = Vector3.forward * (a.GetFloat("r", 2.4f) + 1.5f); return true;
                case "liftpads": to = Ahead(a.GetInt("n", 4) * a.GetFloat("gap", 2.2f)) + Vector3.up * a.GetFloat("h", 2f); return true;
                case "conveyor": both = a.GetFloat("speed", 2f) >= 0f; to = Ahead(a.GetFloat("length", 8f)); return true;
                case "trampolines": both = false; to = Ahead(a.GetInt("n", 4) * Mathf.Min(3.2f, a.GetFloat("gap", 3f)) + 2f); return true;
                case "pendulums": to = Ahead((a.GetInt("n", 3) + 0.5f) * a.GetFloat("gap", 2.4f)); return true;
                case "hammers": to = Ahead(a.GetInt("n", 3) * a.GetFloat("gap", 3f)); return true;
                case "sawrun": to = Ahead(a.GetInt("n", 3) * a.GetFloat("gap", 2.5f)); return true;
                case "songblocks": to = Ahead(a.GetInt("n", 5) * a.GetFloat("gap", 2.3f)) + Vector3.up * (a.GetFloat("rise", 0.4f) * (a.GetInt("n", 5) - 1) + 0.3f); return true;
                case "autostairs": to = Ahead(Mathf.Max(a.GetFloat("h", 2f) * 2.2f, a.GetFloat("length", 6f)) + 1.5f) + Vector3.up * a.GetFloat("h", 2f); return true;
                case "lavariver": to = Ahead((Mathf.Clamp(a.GetInt("lanes", 3), 1, 8) + 1) * 1.8f); return true;
                case "lavatide": to = Ahead((a.GetInt("n", 4) + 1) * a.GetFloat("gap", 2f)); return true;
                case "lavafall": to = Ahead(1.2f); return true;
                case "lavahop": to = Ahead(a.GetInt("n", 2) * a.GetFloat("gap", 2.5f)); return true;
                case "hotfloor": to = Ahead(a.GetInt("n", 6) * 1.5f); return true;
                case "chasm": to = Ahead(a.GetFloat("span", 7f)); return true;
                case "narrowpath": to = Ahead(a.GetFloat("length", 8f)); return true;
                case "ghostbridge": to = Ahead(a.GetFloat("length", 8f)); return true;
                case "chainlift": from = Vector3.zero; to = Vector3.up * a.GetFloat("h", 6f); return true;
                case "cablecar": from = Vector3.back * 2.3f; to = new Vector3(0f, a.GetFloat("dy", 3f), a.GetFloat("dz", 14f) + 2.3f); return true;
                case "birdline": to = Ahead(a.GetInt("n", 4) * a.GetFloat("gap", 2.6f)) + Vector3.up * (a.GetFloat("rise", 0.3f) * a.GetInt("n", 4)); return true;
                case "flock": to = Ahead(a.GetFloat("depth", 2f) + 2f); return true;
                case "balloons": both = false; from = Vector3.zero; to = new Vector3(0f, a.GetFloat("h", 4f), a.GetFloat("dz", 4f)); return true;
                case "soapbubbles": both = false; from = Vector3.back * 0.7f; to = Ahead(a.GetFloat("drift", 1.5f) * a.GetFloat("life", 5f)); return true;
                case "leafride": both = false; from = Vector3.zero; to = Ahead(a.GetFloat("length", 12f)) + Vector3.up * a.GetFloat("rise", 0f); return true;
                case "airship": from = Vector3.back * 2.4f; to = new Vector3(a.GetFloat("dx", 0f), a.GetFloat("dy", 2f), a.GetFloat("dz", 14f) + 2.4f); return true; // desce pela proa: o navio para antes da beira (cartão 91)
                case "floatrocks": to = Ahead(a.GetInt("n", 5) * a.GetFloat("gap", 2.6f)) + Vector3.up * (a.GetFloat("rise", 0.6f) * a.GetInt("n", 5)); return true;
                case "voidwind": to = Ahead(a.GetFloat("length", 10f)); return true;
                case "gustcorridor": from = Vector3.zero; to = Ahead(a.GetFloat("length", 12f)); return true;
                case "windferry": both = false; to = Ahead(a.GetFloat("gap", 4.5f) + 1.5f) + Vector3.up * a.GetFloat("rise", 0f); return true;
                case "vortexlift":
                    var r = a.GetFloat("r", 1.6f);
                    from = Vector3.zero;
                    to = new Vector3(0f, a.GetFloat("height", 6f) - 0.8f, r + 1.2f);
                    return true;
            }
            return false;
        }

        /// <summary>Retângulo local (centro, tamanho x/z em metros) que é chão de lava, se a peça tiver.</summary>
        public static bool Hazard(string type, Params a, out Vector3 center, out Vector2 size)
        {
            center = Vector3.zero;
            size = Vector2.zero;
            switch (type)
            {
                case "lavariver":
                    var w = (Mathf.Clamp(a.GetInt("lanes", 3), 1, 8) + 1) * 1.8f;
                    center = new Vector3(0f, 0f, w * 0.5f); size = new Vector2(a.GetFloat("span", 10f), w); return true;
                case "lavatide":
                    var l = (a.GetInt("n", 4) + 1) * a.GetFloat("gap", 2f);
                    center = new Vector3(0f, 0f, l * 0.5f); size = new Vector2(a.GetFloat("w", 3f), l); return true;
            }
            return false;
        }

        private static Vector3 Ahead(float meters) => Vector3.forward * (meters + 1f);
    }
}
