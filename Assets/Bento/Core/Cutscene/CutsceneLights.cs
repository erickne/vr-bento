using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Luz barata de cinema em volta de quem a tomada mostra: uma luz quente de frente (chave) e uma fria por trás (contorno),
    /// duas luzes de ponto que seguem o alvo. Valem só durante a cena e por nível gráfico (Grafico): no visual antigo não há.
    /// </summary>
    public sealed class CutsceneLights
    {
        private const float KeyAheadM = 2.5f;         // a chave fica à frente do alvo, do lado da câmera
        private const float KeySideM = -2.2f;         // e à esquerda dela
        private const float KeyUpM = 2.8f;
        private const float RimBehindM = 3.2f;        // o contorno fica atrás do alvo
        private const float RimSideM = 2.4f;
        private const float RimUpM = 2.2f;
        private const float RangeM = 9f;
        private const float FadeInSeconds = 0.7f;
        private const float FollowRate = 4f;          // por segundo: a luz acompanha a troca de tomada sem pular
        private static readonly Color KeyColor = new Color(1f, 0.92f, 0.8f);
        private static readonly Color RimColor = new Color(0.62f, 0.8f, 1f);

        private readonly Light _key;
        private readonly Light _rim;
        private readonly float _keyMax;
        private readonly float _rimMax;
        private float _amount;
        private bool _placed;

        private CutsceneLights(Transform parent, float key, float rim)
        {
            _keyMax = key;
            _rimMax = rim;
            _key = Make("CutsceneKey", parent, KeyColor);
            _rim = Make("CutsceneRim", parent, RimColor);
        }

        /// <summary>Intensidade da chave e do contorno por nível gráfico (0 = sem luz).</summary>
        public static void Intensity(Grafico.Level tier, out float key, out float rim)
        {
            switch (tier)
            {
                case Grafico.Level.Completo: key = 1.1f; rim = 0.9f; break;
                case Grafico.Level.Medio: key = 0.9f; rim = 0.7f; break;
                case Grafico.Level.Leve: key = 0.6f; rim = 0.5f; break;
                default: key = 0f; rim = 0f; break;
            }
        }

        /// <summary>Monta as luzes sob parent; null no visual antigo.</summary>
        public static CutsceneLights Create(Transform parent, Grafico.Level tier)
        {
            Intensity(tier, out var key, out var rim);
            return key <= 0f ? null : new CutsceneLights(parent, key, rim);
        }

        /// <summary>Intensidade atual da chave (0 enquanto entra).</summary>
        public float KeyNow => _key != null ? _key.intensity : 0f;

        /// <summary>Põe as luzes em volta de subject, vistas da câmera cam; dt em segundos de cena.</summary>
        public void Follow(Vector3 subject, Pose cam, float dt)
        {
            if (_key == null) return;
            _amount = Mathf.Min(1f, _amount + dt / FadeInSeconds);
            var toCam = cam.position - subject;
            toCam.y = 0f;
            toCam = toCam.sqrMagnitude > 1e-4f ? toCam.normalized : Vector3.back;
            var right = Vector3.Cross(Vector3.up, -toCam);
            var keyAt = subject + toCam * KeyAheadM + right * KeySideM + Vector3.up * KeyUpM;
            var rimAt = subject - toCam * RimBehindM + right * RimSideM + Vector3.up * RimUpM;
            var k = _placed ? 1f - Mathf.Exp(-FollowRate * dt) : 1f;
            _placed = true;
            _key.transform.position = Vector3.Lerp(_key.transform.position, keyAt, k);
            _rim.transform.position = Vector3.Lerp(_rim.transform.position, rimAt, k);
            var e = Mathf.SmoothStep(0f, 1f, _amount);
            _key.intensity = _keyMax * e;
            _rim.intensity = _rimMax * e;
        }

        /// <summary>Apaga as luzes.</summary>
        public void Destroy()
        {
            if (_key != null) Object.Destroy(_key.gameObject);
            if (_rim != null) Object.Destroy(_rim.gameObject);
        }

        private static Light Make(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = RangeM;
            light.color = color;
            light.shadows = LightShadows.None;
            light.intensity = 0f;
            return light;
        }
    }
}
