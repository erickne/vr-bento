using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// A conta de cada tomada das cenas de história: onde a câmera fica e para onde olha, num instante u (0..1).
    /// Só matemática (os testes conferem sem quadros). O "quadro da cena" é: frente = da criança para o alvo, no chão.
    /// </summary>
    public static class CutsceneCamera
    {
        // Tomada "hero": de frente para a criança, um pouco de lado, pegando o Bipe junto.
        private const float HeroDistanceM = 4.2f;
        private const float HeroHeightM = 1.5f;
        private const float HeroSideM = 1.3f;
        // "look": por cima do ombro.
        private const float LookBackM = 3.6f;
        private const float LookHeightM = 2.1f;
        private const float LookSideM = 1.1f;
        private const float LookPushIn = 0.12f;      // fração da distância que chega mais perto
        // "closeup": perto do alvo.
        private const float CloseDistanceM = 3.2f;
        private const float CloseHeightM = 1.1f;
        private const float CloseSideM = 0.7f;
        private const float CloseStartFactor = 1.4f; // começa mais longe e chega
        // "rise": sobe atrás da criança.
        private const float RiseStartBackM = 4f;
        private const float RiseStartUpM = 1.8f;
        private const float RiseBackM = 7f;
        private const float RiseUpM = 10f;
        // "descend": do alto do alvo até perto dele.
        private const float DescendBackM = 8f;
        private const float DescendUpM = 10f;
        private const float DescendEndBackM = 4.5f;
        private const float DescendEndUpM = 2.2f;
        // "pan": parada ao lado, gira da criança ao alvo.
        private const float PanBackM = 2.8f;
        private const float PanSideM = 2.4f;
        private const float PanHeightM = 1.9f;
        // "orbit": volta em torno do alvo.
        private const float OrbitDistanceM = 6.5f;
        private const float OrbitHeightM = 3f;
        private const float OrbitDegrees = 35f;      // para cada lado
        // "sky": baixa, ao lado da criança, olhando para cima.
        private const float SkyBackM = 2.4f;
        private const float SkySideM = 0.9f;
        private const float SkyHeightM = 0.7f;
        // Para onde se olha num alvo (sem medir o desenho: no -nographics o Renderer.bounds é vazio).
        /// <summary>Altura, acima do pé de um alvo, para onde a câmera olha.</summary>
        public const float TargetLookUpM = 0.8f;
        private const float HeroLookUpM = 0.5f;
        private const float MinPlanarM = 0.5f;       // alvo mais perto que isto no chão: frente da criança

        /// <summary>Frente do quadro da cena: da criança para o alvo, no chão; perto demais, a frente da criança.</summary>
        public static Vector3 SceneForward(Vector3 hero, Vector3 heroForward, Vector3 target)
        {
            var f = target - hero;
            f.y = 0f;
            if (f.magnitude >= MinPlanarM) return f.normalized;
            heroForward.y = 0f;
            return heroForward.sqrMagnitude > 1e-6f ? heroForward.normalized : Vector3.forward;
        }

        /// <summary>
        /// A pose da tomada type no instante u. hero é o centro da criança, heroForward a frente do corpo,
        /// bipe onde o Bipe está, target o ponto do alvo. dist e height trocam os números do tipo (0 = do tipo).
        /// </summary>
        public static Pose Shot(string type, float u, Vector3 hero, Vector3 heroForward, Vector3 bipe, Vector3 target,
            float dist = 0f, float height = 0f)
        {
            u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u));
            var up = Vector3.up;
            var fwd = SceneForward(hero, heroForward, target);
            var right = Vector3.Cross(up, fwd);
            var look = target + up * TargetLookUpM;
            switch (type)
            {
                case Cutscene.ShotLook:
                {
                    var back = (dist > 0f ? dist : LookBackM) * (1f - LookPushIn * u);
                    var pos = hero - fwd * back + right * LookSideM + up * (height > 0f ? height : LookHeightM);
                    return Aim(pos, Vector3.Lerp(hero + up, look, 0.85f));
                }
                case Cutscene.ShotCloseup:
                {
                    var d = (dist > 0f ? dist : CloseDistanceM) * Mathf.Lerp(CloseStartFactor, 1f, u);
                    var pos = target - fwd * d + right * CloseSideM + up * (height > 0f ? height : CloseHeightM);
                    return Aim(pos, look);
                }
                case Cutscene.ShotRise:
                {
                    var start = hero - fwd * RiseStartBackM + up * RiseStartUpM;
                    var end = hero - fwd * (dist > 0f ? dist : RiseBackM) + up * (height > 0f ? height : RiseUpM);
                    return Aim(Vector3.Lerp(start, end, u), Vector3.Lerp(hero + up, look, Mathf.Clamp01(u * 1.5f)));
                }
                case Cutscene.ShotDescend:
                {
                    var start = target - fwd * (dist > 0f ? dist : DescendBackM) + up * (height > 0f ? height : DescendUpM);
                    var end = target - fwd * DescendEndBackM + up * DescendEndUpM;
                    return Aim(Vector3.Lerp(start, end, u), look);
                }
                case Cutscene.ShotPan:
                {
                    var pos = hero - fwd * (dist > 0f ? dist : PanBackM) + right * PanSideM + up * (height > 0f ? height : PanHeightM);
                    var from = Quaternion.LookRotation(Safe(hero + up * HeroLookUpM - pos, fwd));
                    var to = Quaternion.LookRotation(Safe(look - pos, fwd));
                    return new Pose(pos, Quaternion.Slerp(from, to, u));
                }
                case Cutscene.ShotOrbit:
                {
                    var angle = Mathf.Lerp(-OrbitDegrees, OrbitDegrees, u);
                    var away = Quaternion.AngleAxis(angle, up) * -fwd;
                    var pos = target + away * (dist > 0f ? dist : OrbitDistanceM) + up * (height > 0f ? height : OrbitHeightM);
                    return Aim(pos, look);
                }
                case Cutscene.ShotSky:
                {
                    var pos = hero - fwd * (dist > 0f ? dist : SkyBackM) + right * SkySideM + up * (height > 0f ? height : SkyHeightM);
                    return Aim(pos, target);
                }
                default:
                    return Hero(u, hero, heroForward, bipe, dist, height);
            }
        }

        /// <summary>A tomada de reserva: a criança e o Bipe, de frente.</summary>
        public static Pose Hero(float u, Vector3 hero, Vector3 heroForward, Vector3 bipe, float dist = 0f, float height = 0f)
        {
            var up = Vector3.up;
            heroForward.y = 0f;
            var front = heroForward.sqrMagnitude > 1e-6f ? heroForward.normalized : Vector3.forward;
            var side = Vector3.Cross(up, front);
            var d = (dist > 0f ? dist : HeroDistanceM) * Mathf.Lerp(1.1f, 1f, u);
            var pos = hero + front * d + side * HeroSideM + up * (height > 0f ? height : HeroHeightM);
            var mid = Vector3.Lerp(hero, bipe, 0.35f) + up * HeroLookUpM;
            return Aim(pos, mid);
        }

        /// <summary>Mistura duas poses (posição em linha reta, giro esférico).</summary>
        public static Pose Blend(Pose a, Pose b, float t)
        {
            t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            return new Pose(Vector3.Lerp(a.position, b.position, t), Quaternion.Slerp(a.rotation, b.rotation, t));
        }

        private static Pose Aim(Vector3 pos, Vector3 at) => new Pose(pos, Quaternion.LookRotation(Safe(at - pos, Vector3.forward)));

        private static Vector3 Safe(Vector3 dir, Vector3 fallback) => dir.sqrMagnitude > 1e-6f ? dir : fallback;
    }
}
