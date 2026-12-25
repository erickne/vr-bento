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
        private const float HeroDistanceM = 3.1f;     // mais perto que antes: a criança ocupava só 15% da altura
        private const float HeroHeightM = 1.25f;
        private const float HeroSideM = 1.0f;
        // A tomada "hero" de antes do cartão 108 (cam "autor"): mais longe, mais alta, mais de lado.
        private const float ClassicHeroDistanceM = 4.2f;
        private const float ClassicHeroHeightM = 1.5f;
        private const float ClassicHeroSideM = 1.3f;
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
            float dist = 0f, float height = 0f, bool classic = false)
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
                    return Hero(u, hero, heroForward, bipe, dist, height, classic);
            }
        }

        /// <summary>A tomada de reserva: a criança e o Bipe, de frente. classic: com os números de antes do cartão 108.</summary>
        public static Pose Hero(float u, Vector3 hero, Vector3 heroForward, Vector3 bipe, float dist = 0f, float height = 0f,
            bool classic = false)
        {
            var up = Vector3.up;
            heroForward.y = 0f;
            var front = heroForward.sqrMagnitude > 1e-6f ? heroForward.normalized : Vector3.forward;
            var side = Vector3.Cross(up, front);
            var d = (dist > 0f ? dist : classic ? ClassicHeroDistanceM : HeroDistanceM) * Mathf.Lerp(1.1f, 1f, u);
            var pos = hero + front * d + side * (classic ? ClassicHeroSideM : HeroSideM)
                + up * (height > 0f ? height : classic ? ClassicHeroHeightM : HeroHeightM);
            var mid = Vector3.Lerp(hero, bipe, 0.35f) + up * HeroLookUpM;
            return Aim(pos, mid);
        }

        /// <summary>Fração da altura da tela que o alvo enquadrado deve ocupar (look, closeup, orbit).</summary>
        public const float FrameFill = 0.34f;
        private const float FrameMinFill = 0.24f;     // menor que isto o alvo some na tela: a câmera chega perto
        private const float FrameMaxFill = 0.62f;     // maior que isto corta: a câmera recua
        private const float CloseFill = 0.45f;        // closeup enche um pouco mais
        private const float AskedMaxFill = 1.2f;      // o máximo que uma tomada pode pedir (fill): passa um pouco da tela
        private const float MinLookDownDeg = -4f;     // câmera no máximo um tico abaixo do meio do alvo (nada de "de baixo")
        private const float MaxLookDownDeg = 38f;     // e no máximo assim de cima
        private const float MinFrameM = 1.6f;         // nunca mais perto que isto do meio do alvo
        private const float WidthFill = 0.7f;         // o alvo largo ocupa no máximo esta fração da LARGURA da tela (iPad 4:3 não corta)
        private const float WideAspect = 16f / 9f;    // formato de referência dos números do tipo
        private const float WidenGain = 0.75f;        // quanto da diferença de formato a tomada de criança recua

        /// <summary>
        /// Enquadra o alvo (meio center, altura height em m) para tomadas look, closeup e orbit: a mesma direção
        /// da câmera, mas na distância em que ele enche cerca de um terço da tela e sem olhar de baixo para cima.
        /// Outras tomadas (céu, subida, descida, panorâmica, criança) voltam iguais. fill > 0 manda na fração da tela
        /// (a tomada pediu): o alvo fica sempre desse tamanho, mesmo passando da largura (pássaro de asa aberta).
        /// </summary>
        public static Pose Frame(Pose pose, string type, Vector3 center, float height, float fovDeg, float fill = 0f,
            float aspect = 0f, float width = 0f)
        {
            var close = type == Cutscene.ShotCloseup;
            if (!close && type != Cutscene.ShotLook && type != Cutscene.ShotOrbit) return pose;
            if (height <= 0.05f) return pose;
            var away = pose.position - center;
            var dist = away.magnitude;
            if (dist < 1e-3f) return pose;
            var half = Mathf.Tan(Mathf.Clamp(fovDeg, 20f, 100f) * 0.5f * Mathf.Deg2Rad);
            var asked = fill > 0f;
            var want = asked ? Mathf.Clamp(fill, FrameMinFill, AskedMaxFill) : close ? CloseFill : FrameFill;
            fill = height / (2f * dist * half);
            var target = dist;
            if (fill < FrameMinFill || fill > FrameMaxFill || close || asked) target = height / (2f * want * half);
            // Tela mais quadrada que 16:9 (iPad 4:3): o alvo largo não pode passar da largura (tomada que pede fill manda).
            var wide = aspect > 0f && width > 0.05f && !asked;
            if (wide) target = Mathf.Max(target, width / (2f * half * aspect * WidthFill));
            target = Mathf.Max(MinFrameM, target);
            // Ângulo de cima para baixo: dentro da faixa (o alvo no céu é visto de lado, não de baixo).
            var flat = new Vector3(away.x, 0f, away.z);
            if (flat.sqrMagnitude < 1e-4f) flat = -(pose.rotation * Vector3.forward);
            flat.y = 0f;
            flat = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector3.back;
            var raw = Mathf.Atan2(away.y, new Vector2(away.x, away.z).magnitude) * Mathf.Rad2Deg;
            var steady = !asked && fill >= FrameMinFill && fill <= FrameMaxFill && raw >= MinLookDownDeg && raw <= MaxLookDownDeg
                && (!wide || width / (2f * dist * half * aspect) <= WidthFill);
            if (type == Cutscene.ShotLook && steady) return pose;   // o look já enquadra bem: por cima do ombro, como estava
            var elev = Mathf.Clamp(raw, MinLookDownDeg, MaxLookDownDeg) * Mathf.Deg2Rad;
            var dir = flat * Mathf.Cos(elev) + Vector3.up * Mathf.Sin(elev);
            var pos = center + dir * target;
            return Aim(pos, center);
        }

        /// <summary>
        /// Recua a câmera da tomada de criança (hero) quando a tela é mais quadrada que 16:9: o campo de visão horizontal
        /// encolhe e a criança com o Bipe cortava. Em tela larga não mexe (a altura manda).
        /// </summary>
        public static Pose Widen(Pose pose, Vector3 focus, float aspect)
        {
            if (aspect <= 0f || aspect >= WideAspect) return pose;
            var k = Mathf.Lerp(1f, WideAspect / aspect, WidenGain);
            pose.position = focus + (pose.position - focus) * k;
            return pose;
        }

        /// <summary>Mistura duas poses (posição em linha reta, giro esférico).</summary>
        public static Pose Blend(Pose a, Pose b, float t)
        {
            t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            return new Pose(Vector3.Lerp(a.position, b.position, t), Quaternion.Slerp(a.rotation, b.rotation, t));
        }

        /// <summary>Pose em pos olhando para at.</summary>
        public static Pose Aim(Vector3 pos, Vector3 at) => new Pose(pos, Quaternion.LookRotation(Safe(at - pos, Vector3.forward)));

        private static Vector3 Safe(Vector3 dir, Vector3 fallback) => dir.sqrMagnitude > 1e-6f ? dir : fallback;
    }
}
