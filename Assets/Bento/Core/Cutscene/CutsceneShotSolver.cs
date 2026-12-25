using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Escolhe, uma vez no começo da tomada, onde a câmera fica em volta do alvo: dá nota a vários lugares
    /// (giros em volta, três alturas, três distâncias) e fica com o melhor, nunca pior que o lugar do autor.
    /// A nota soma: tamanho do alvo na tela, alvo cortado, alvo tampado, coisa grande na frente da lente,
    /// câmera dentro de coisa ou embaixo do chão (proibido), quanto fugiu do autor e se pulou a linha da cena.
    /// Só conta (sem física própria): o diretor entrega as peças e as perguntas de colisão.
    /// </summary>
    public sealed class CutsceneShotSolver
    {
        /// <summary>O que uma peça é, para a nota.</summary>
        public enum Kind
        {
            /// <summary>Enfeite do cenário (some enquanto tampa): tampar custa pouco, na frente da lente custa muito.</summary>
            Decor,
            /// <summary>Ator da cena (não some): tampar e ficar na frente custam muito.</summary>
            Actor,
            /// <summary>A criança e o Bipe: no "por cima do ombro" podem aparecer mais na frente.</summary>
            Lens,
            /// <summary>Peça enorme do cenário (morro, muralha, pilar): a tampa fica com a física; só conta na frente da lente.</summary>
            Solid,
        }

        /// <summary>Uma peça que pode tampar ou entrar na frente.</summary>
        public struct Piece
        {
            /// <summary>Caixa do desenho, no mundo.</summary>
            public Bounds Box;
            /// <summary>O que ela é.</summary>
            public Kind Kind;
        }

        /// <summary>O que a tomada pede.</summary>
        public sealed class Request
        {
            /// <summary>Caixa de tudo que precisa aparecer (o alvo e o grupo).</summary>
            public Bounds Subject;
            /// <summary>As caixas de cada um do grupo (só o alvo, se não há grupo): delas saem os raios de tampa.</summary>
            public readonly List<Bounds> Members = new List<Bounds>();
            /// <summary>Há grupo (also): o tamanho mede pela largura.</summary>
            public bool Group;
            /// <summary>Fração da altura pedida pela tomada (0 = a do tipo).</summary>
            public float Fill;
            /// <summary>Quanto o alvo ainda anda nesta tomada (a câmera segue: confere também lá).</summary>
            public Vector3 Travel;
            /// <summary>Onde o autor pôs a câmera no meio da tomada.</summary>
            public Pose Authored;
            /// <summary>
            /// O movimento que a tomada faz do começo ao fim, em relação ao meio: giro e altura somados (graus),
            /// distância multiplicada (volta: giros -35, 0, 35; closeup: chega perto). A tampa é conferida em cada um.
            /// </summary>
            public readonly List<Spot> Motion = new List<Spot>();
            /// <summary>Tomada por cima do ombro: a criança pode aparecer mais.</summary>
            public bool Look;
            /// <summary>A linha da cena: da criança ao alvo (no chão).</summary>
            public Vector3 LineFrom, LineTo;
            /// <summary>De que lado da linha a tomada anterior estava (+1, -1; 0 = não importa).</summary>
            public int PreviousSide;
            /// <summary>Campo de visão vertical, em graus.</summary>
            public float FovDeg = 60f;
            /// <summary>Largura/altura da tela.</summary>
            public float Aspect = 16f / 9f;
            /// <summary>Fração da altura que cada faixa de cinema tapa.</summary>
            public float Bar;
        }

        /// <summary>Um lugar de câmera em volta do meio do alvo: giro e altura em graus, distância em metros.</summary>
        public struct Spot
        {
            /// <summary>Giro em volta do eixo vertical (graus, 0 = +Z).</summary>
            public float Yaw;
            /// <summary>Ângulo de cima para baixo (graus, positivo = câmera acima).</summary>
            public float Elevation;
            /// <summary>Distância ao meio do alvo (m).</summary>
            public float Distance;
        }

        /// <summary>A escolha: o lugar, a nota dele e a nota do lugar do autor.</summary>
        public struct Result
        {
            /// <summary>Onde a câmera fica (no meio da tomada).</summary>
            public Spot Spot;
            /// <summary>Nota do lugar escolhido (menor é melhor).</summary>
            public float Cost;
            /// <summary>Nota do lugar do autor.</summary>
            public float AuthoredCost;
            /// <summary>Ficou o lugar do autor.</summary>
            public bool KeptAuthored;
        }

        // Faixas do tamanho do alvo (fração da área útil da tela)
        private const float SingleMinFill = 0.35f;      // um alvo: altura entre isto...
        private const float SingleMaxFill = 0.55f;      // ...e isto
        private const float SingleGoalFill = 0.45f;
        private const float AskedBand = 0.06f;          // tomada que pede fill: mais ou menos isto
        private const float GroupMinWidth = 0.6f;       // grupo: largura pelo menos isto da largura útil...
        private const float GroupMaxWidth = 0.95f;      // ...e no máximo isto (ninguém cortado); no meio, manda o tamanho de cada um
        private const float GroupGoalWidth = 0.75f;
        private const float GroupMaxHeight = 0.85f;
        private const float SafeX = 0.94f;              // área útil: um tico para dentro das bordas
        private const float SafeY = 0.96f;
        // Pesos da nota
        private const float SizeCostPerTenth = 1f;      // por 0,1 de altura fora da faixa
        private const float CropCost = 8f;              // fração da caixa do alvo fora da área útil
        private const float HardCoverCost = 8f;         // fração dos raios tampada por algo que não some
        private const float SoftCoverCost = 4f;         // ...por enfeite (some só se tampar o meio: de lado ele fica)
        private const float IntruderLimit = 0.06f;      // peça toda na frente do alvo cobrindo mais que isto da tela
        private const float BesideLimit = 0.2f;         // peça do lado do alvo, um tico mais perto: só conta se encher isto
        private const float CutActorLimit = 0.08f;      // ator cortado pela beira do quadro cobrindo mais que isto: feio (meio capuz na beira)
        private const float CutDecorLimit = 0.15f;      // ...enfeite cortado na beira, toda na frente: mais tolerância (árvore na beira é normal)
        private const float CutActorBaseCost = 2f;
        private const float CutActorSlopeCost = 10f;
        private const float IntruderDecorMaxM = 6f;     // enfeite maior que isto: a caixa não diz o desenho (muro, morro); fica com os raios
        private const float LensIntruderLimit = 0.14f;  // a criança e o Bipe no "por cima do ombro"
        private const float IntruderSmallCost = 4f;     // por fração da tela, abaixo do limite
        private const float IntruderBaseCost = 2.5f;    // passou do limite
        private const float IntruderSlopeCost = 12f;    // por fração da tela acima do limite
        private const float YawCostPer90 = 2f;          // fugir do giro do autor (virar muito só por motivo forte)
        private const float ElevationCostPer20 = 0.4f;  // fugir da altura do autor
        private const float DistanceCost = 0.3f;        // por ln da razão de distância (chegando perto)
        private const float FartherCost = 1.5f;         // por ln da razão de distância (afastando)
        private const float CrossLineCost = 0.5f;       // pular a linha da cena sem precisar
        private const float CrossLineMinM = 0.4f;       // perto da linha não há lado
        private const float TravelWeight = 0.5f;        // peso da conferência onde o alvo vai parar
        private const float RejectCost = 1000f;         // câmera dentro de coisa ou embaixo do chão
        private const float KeepMargin = 1f;            // o autor ganha se a outra não for claramente melhor (a história manda)
        private const float KeepRatio = 1.5f;           // ...nem esta vez melhor (a nota é estimada por caixas: na dúvida, o autor)
        // Lugares tentados
        // Giros tentados em volta do autor: fino perto dele, largo longe (perto primeiro: empate fica com o mais perto).
        private static readonly float[] YawTriesDeg = { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f, 90f, -90f, 120f, -120f, 150f, -150f, 180f };
        private static readonly float[] ElevationStepDeg = { 0f, 12f, -8f };
        private static readonly float[] DistanceSteps = { 1f, 0.85f, 1.2f, 0.7f };
        private const float MinElevationDeg = -4f;
        private const float MaxElevationDeg = 50f;
        private const float MinDistanceM = 1.6f;
        private const float MaxDistanceM = 30f;
        private const float NearZ = 0.1f;               // plano de perto da conta de projeção (m)
        private const float GroundSlackM = 0.3f;        // peça mais baixa que o pé do alvo + isto é chão
        private const float TouchM = 0.15f;             // ator a menos que isto do alvo está encostado nele (é da cena)
        private const float LookSizeWeight = 0.5f;      // no "por cima do ombro" o tamanho do alvo pesa menos (a cena é o contexto)
        private const float MemberMinFill = 0.25f;      // grupo: cada um com pelo menos esta altura (senão some na tela)
        private const float MemberCostPerTenth = 2f;
        private const float WorstMomentWeight = 0.5f;   // tampa: metade é a média do movimento, metade o pior momento
        private const float PassingWeight = 0.5f;       // coisa na frente num momento em que a câmera anda (passa)

        /// <summary>As peças da vizinhança (o diretor enche antes de Solve).</summary>
        public readonly List<Piece> Pieces = new List<Piece>();
        /// <summary>Tem algo sólido (colisor que não é ator nem o alvo) entre os dois pontos.</summary>
        public Func<Vector3, Vector3, bool> SolidBetween { get; set; }
        /// <summary>A câmera ali está dentro de algo ou embaixo do chão.</summary>
        public Func<Vector3, bool> BadCamera { get; set; }

        /// <summary>O lugar (giro, altura, distância) de uma pose em volta de center.</summary>
        public static Spot SpotOf(Vector3 position, Vector3 center)
        {
            var away = position - center;
            var flat = new Vector2(away.x, away.z);
            return new Spot
            {
                Yaw = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg,
                Elevation = Mathf.Atan2(away.y, Mathf.Max(1e-4f, flat.magnitude)) * Mathf.Rad2Deg,
                Distance = away.magnitude,
            };
        }

        /// <summary>A pose do lugar s olhando para center.</summary>
        public static Pose PoseOf(Spot s, Vector3 center)
        {
            var yaw = s.Yaw * Mathf.Deg2Rad;
            var el = s.Elevation * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(yaw) * Mathf.Cos(el));
            return CutsceneCamera.Aim(center + dir * Mathf.Max(0.1f, s.Distance), center);
        }

        /// <summary>Mistura dois lugares (giro pelo lado mais curto).</summary>
        public static Spot Blend(Spot a, Spot b, float t)
        {
            t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            return new Spot
            {
                Yaw = a.Yaw + Mathf.DeltaAngle(a.Yaw, b.Yaw) * t,
                Elevation = Mathf.Lerp(a.Elevation, b.Elevation, t),
                Distance = Mathf.Lerp(a.Distance, b.Distance, t),
            };
        }

        /// <summary>
        /// Retângulo da caixa na tela (x e y de -1 a 1, como a tela) e a profundidade mais perto e do meio.
        /// Ponta atrás da lente conta no plano de perto (a caixa enche a tela, como na foto).
        /// </summary>
        public static Rect ScreenRect(Pose cam, Bounds box, float fovDeg, float aspect, out float nearZ, out float midZ)
        {
            var inverse = Quaternion.Inverse(cam.rotation);
            var tanH = Mathf.Tan(Mathf.Clamp(fovDeg, 10f, 120f) * 0.5f * Mathf.Deg2Rad);
            var tanW = tanH * Mathf.Max(0.1f, aspect);
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            nearZ = float.MaxValue;
            midZ = (inverse * (box.center - cam.position)).z;
            var any = false;
            for (var i = 0; i < 8; i++)
            {
                var corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                var local = inverse * (corner - cam.position);
                nearZ = Mathf.Min(nearZ, local.z);
                if (local.z > NearZ) any = true;
                var z = Mathf.Max(NearZ, local.z);
                var x = local.x / (z * tanW);
                var y = local.y / (z * tanH);
                // Ponta atrás da lente: o lado dela vai até o infinito.
                if (local.z <= NearZ) { x = local.x >= 0f ? 1e4f : -1e4f; y = local.y >= 0f ? 1e4f : -1e4f; }
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
                y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            if (!any) return Rect.zero;
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        /// <summary>Fração da tela inteira (0..1) que o retângulo r (em -1..1) cobre.</summary>
        public static float Coverage(Rect r)
        {
            var w = Mathf.Max(0f, Mathf.Min(1f, r.xMax) - Mathf.Max(-1f, r.xMin));
            var h = Mathf.Max(0f, Mathf.Min(1f, r.yMax) - Mathf.Max(-1f, r.yMin));
            return w * h / 4f;
        }

        /// <summary>A nota do lugar pose para o pedido (menor é melhor; RejectCost ou mais = proibido).</summary>
        public float Score(Request q, Pose pose, Spot authored)
        {
            var cam = pose.position;
            if (BadCamera != null && BadCamera(cam)) return RejectCost;
            // Dentro de um ator, da criança ou do Bipe: proibido (dentro de enfeite pode: ele some enquanto tampa).
            foreach (var p in Pieces)
                if ((p.Kind == Kind.Actor || p.Kind == Kind.Lens) && p.Box.Contains(cam)) return RejectCost;
            var cost = Framing(q, pose);
            var center = q.Subject.center;
            var here = SpotOf(cam, center);
            // A tomada anda (gira, chega perto, sobe): a tampa conta em cada momento, e o pior pesa mais.
            var sum = 0f;
            var worst = 0f;
            var moments = Mathf.Max(1, q.Motion.Count);
            for (var i = 0; i < moments; i++)
            {
                var at = pose;
                if (q.Motion.Count > 0)
                {
                    var m = q.Motion[i];
                    if (m.Yaw != 0f || m.Elevation != 0f || m.Distance != 1f)
                        at = PoseOf(new Spot { Yaw = here.Yaw + m.Yaw, Elevation = here.Elevation + m.Elevation, Distance = here.Distance * m.Distance }, center);
                }
                if (i > 0 && BadCamera != null && BadCamera(at.position)) return RejectCost;
                // Nos momentos em que a câmera anda, o que passa pela beira do quadro pesa menos (passa e vai embora).
                var pass = at.position == pose.position ? 1f : PassingWeight;
                var b = Obstruction(q, at, Vector3.zero, null, pass);
                if (q.Travel.sqrMagnitude > 0.01f)
                    b += TravelWeight * Obstruction(q, new Pose(at.position + q.Travel, at.rotation), q.Travel, null, pass);
                sum += b;
                worst = Mathf.Max(worst, b);
            }
            cost += (1f - WorstMomentWeight) * sum / moments + WorstMomentWeight * worst;
            cost += YawCostPer90 * Mathf.Abs(Mathf.DeltaAngle(here.Yaw, authored.Yaw)) / 90f;
            cost += ElevationCostPer20 * Mathf.Abs(here.Elevation - authored.Elevation) / 20f;
            // Afastar custa mais que chegar perto (de longe tudo fica pequeno e o cenário entra na frente).
            var away = Mathf.Log(Mathf.Max(0.1f, here.Distance) / Mathf.Max(0.1f, authored.Distance));
            cost += (away > 0f ? FartherCost : DistanceCost) * Mathf.Abs(away);
            var side = Side(q, cam);
            if (q.PreviousSide != 0 && side != 0 && side != q.PreviousSide) cost += CrossLineCost;
            return cost;
        }

        /// <summary>As partes da nota de um lugar (para o registro de revisão): enquadramento, tampa, fuga do autor.</summary>
        public string Explain(Request q, Pose pose, Spot authored)
        {
            var bad = BadCamera != null && BadCamera(pose.position);
            var r = ScreenRect(pose, q.Subject, q.FovDeg, q.Aspect, out _, out _);
            var safeY = (1f - 2f * q.Bar) * SafeY;
            var why = new System.Text.StringBuilder();
            var block = Obstruction(q, pose, Vector3.zero, why);
            var here = SpotOf(pose.position, q.Subject.center);
            foreach (var m in q.Motion)
            {
                if (m.Yaw == 0f && m.Elevation == 0f && m.Distance == 1f) continue;
                why.Append($" | mov({m.Yaw:0},{m.Elevation:0},{m.Distance:0.00}):");
                var at = PoseOf(new Spot { Yaw = here.Yaw + m.Yaw, Elevation = here.Elevation + m.Elevation, Distance = here.Distance * m.Distance }, q.Subject.center);
                why.Append($"{Obstruction(q, at, Vector3.zero, why):0.00}");
            }
            return $"ruim={bad} quadro={Framing(q, pose):0.00} h={r.height / (2f * safeY):0.00} w={r.width / (2f * SafeX):0.00} tampa={block:0.00} d={SpotOf(pose.position, q.Subject.center).Distance:0.0}{why}";
        }

        /// <summary>De que lado da linha da cena o ponto está (+1, -1; 0 = em cima da linha).</summary>
        public static int Side(Request q, Vector3 point)
        {
            var line = q.LineTo - q.LineFrom;
            line.y = 0f;
            if (line.sqrMagnitude < 1e-4f) return 0;
            var right = Vector3.Cross(Vector3.up, line.normalized);
            var lateral = Vector3.Dot(point - q.LineFrom, right);
            return Mathf.Abs(lateral) < CrossLineMinM ? 0 : (lateral > 0f ? 1 : -1);
        }

        // Tamanho do alvo e corte nas bordas.
        private float Framing(Request q, Pose pose)
        {
            var r = SubjectRect(q, pose, out var nearZ);
            if (nearZ <= NearZ) return RejectCost * 0.5f;   // a lente dentro do alvo
            var safeY = (1f - 2f * q.Bar) * SafeY;
            var safeX = SafeX;
            var h = r.height / (2f * safeY);
            var w = r.width / (2f * safeX);
            var cost = 0f;
            var weight = q.Look ? LookSizeWeight : 1f;
            if (q.Group)
            {
                cost += weight * Band(w, GroupMinWidth, GroupMaxWidth);
                if (h > GroupMaxHeight) cost += (h - GroupMaxHeight) * 10f * SizeCostPerTenth;
                cost += weight * MemberShortfall(q, pose, safeY) * 10f * MemberCostPerTenth;
            }
            else
            {
                var lo = q.Fill > 0f ? q.Fill - AskedBand : SingleMinFill;
                var hi = q.Fill > 0f ? q.Fill + AskedBand : SingleMaxFill;
                cost += weight * Band(h, lo, hi);
                // Largo demais para a tela (4:3): só a parte que passa da área útil, mas o corte também pesa.
                if (w > 1f && q.Fill <= 0f) cost += (w - 1f) * 10f * SizeCostPerTenth;
            }
            // Corte: quanto da caixa sai da área útil (sem contar tomada que pediu passar da tela).
            var area = Mathf.Max(1e-4f, r.width * r.height);
            var inside = Mathf.Max(0f, Mathf.Min(safeX, r.xMax) - Mathf.Max(-safeX, r.xMin))
                * Mathf.Max(0f, Mathf.Min(safeY, r.yMax) - Mathf.Max(-safeY, r.yMin));
            var outside = Mathf.Clamp01(1f - inside / area);
            if (q.Fill <= 1f) cost += CropCost * outside;
            return cost;
        }

        // Quanto, em média, cada um do grupo fica abaixo da altura mínima (três coelhos espalhados não podem virar pontinhos).
        private static float MemberShortfall(Request q, Pose pose, float safeY)
        {
            var small = 0f;
            foreach (var m in q.Members)
            {
                var mr = ScreenRect(pose, m, q.FovDeg, q.Aspect, out _, out _);
                small += Mathf.Max(0f, MemberMinFill - mr.height / (2f * safeY));
            }
            return small / Mathf.Max(1, q.Members.Count);
        }

        // O retângulo do alvo na tela: no grupo, a soma dos retângulos de cada um (a caixa de todos junto,
        // funda, abre os cantos da frente e deixa cada um pequeno).
        private static Rect SubjectRect(Request q, Pose pose, out float nearZ)
        {
            if (!q.Group || q.Members.Count == 0) return ScreenRect(pose, q.Subject, q.FovDeg, q.Aspect, out nearZ, out _);
            var all = Rect.zero;
            nearZ = float.MaxValue;
            var any = false;
            foreach (var m in q.Members)
            {
                var r = ScreenRect(pose, m, q.FovDeg, q.Aspect, out var near, out _);
                nearZ = Mathf.Min(nearZ, near);
                if (r.width <= 0f) continue;
                all = any ? Rect.MinMaxRect(Mathf.Min(all.xMin, r.xMin), Mathf.Min(all.yMin, r.yMin), Mathf.Max(all.xMax, r.xMax), Mathf.Max(all.yMax, r.yMax)) : r;
                any = true;
            }
            return all;
        }

        private static float Band(float v, float lo, float hi)
        {
            if (v < lo) return (lo - v) * 10f * SizeCostPerTenth;
            if (v > hi) return (v - hi) * 10f * SizeCostPerTenth;
            return 0f;
        }

        // Alvo tampado (raios do alvo até a lente) e peças grandes na frente dele.
        private float Obstruction(Request q, Pose pose, Vector3 shift, System.Text.StringBuilder why, float frontWeight = 1f)
        {
            var cam = pose.position;
            var hard = 0;
            var soft = 0;
            var rays = 0;
            var right = pose.rotation * Vector3.right;
            foreach (var m in q.Members)
            {
                var box = new Bounds(m.center + shift, m.size);
                var side = Mathf.Abs(right.x) * box.extents.x + Mathf.Abs(right.z) * box.extents.z;
                for (var k = 0; k < 4; k++)
                {
                    var point = box.center + (k == 1 ? Vector3.up * (box.extents.y * 0.7f) : Vector3.zero)
                        + (k == 2 ? right * (side * 0.6f) : k == 3 ? -right * (side * 0.6f) : Vector3.zero);
                    rays++;
                    var c = Covered(q, point, cam, shift, box);
                    if (c == 2) hard++;
                    else if (c == 1) soft++;
                }
            }
            var cost = 0f;
            if (rays > 0) cost += HardCoverCost * hard / rays + SoftCoverCost * soft / rays;
            why?.Append($" duro={hard}/{rays} mole={soft}/{rays}");
            // Peças mais perto que o alvo enchendo a tela.
            var subject = new Bounds(q.Subject.center + shift, q.Subject.size);
            ScreenRect(pose, subject, q.FovDeg, q.Aspect, out var subjectNear, out var subjectMid);
            foreach (var p in Pieces)
            {
                // Chão, a sala em volta do alvo, e a caixa larga em volta da câmera (morro, vale): não é "coisa na frente".
                if (Ground(p.Box, subject) || p.Box.Contains(subject.center) || p.Box.Contains(cam)) continue;
                var r = ScreenRect(pose, p.Box, q.FovDeg, q.Aspect, out var near, out var mid);
                if (r.width <= 0f) continue;
                // Coisa grande cortada pela beira do quadro (meio capuz, meio braço): ator na frente ou do lado do alvo,
                // enfeite pequeno só se estiver todo na frente.
                var edge = r.xMin < -1f || r.xMax > 1f || r.yMin < -1f || r.yMax > 1f;
                var cutKind = p.Kind == Kind.Actor ? mid < subjectMid + q.Subject.extents.magnitude
                    : p.Kind == Kind.Decor && 2f * mid - near < subjectNear
                      && Mathf.Max(p.Box.size.x, Mathf.Max(p.Box.size.y, p.Box.size.z)) <= IntruderDecorMaxM;
                if (edge && cutKind && !Ground(p.Box, subject))
                {
                    var shown = Coverage(r);
                    if (shown > (p.Kind == Kind.Actor ? CutActorLimit : CutDecorLimit))
                    {
                        var cut = frontWeight * (CutActorBaseCost + CutActorSlopeCost * (shown - CutActorLimit));
                        cost += cut;
                        why?.Append($" beira:{shown:0.00}@{p.Box.center}");
                        continue;
                    }
                }
                if (mid >= subjectMid || near >= subjectNear) continue;
                if (p.Kind == Kind.Decor && Mathf.Max(p.Box.size.x, Mathf.Max(p.Box.size.y, p.Box.size.z)) > IntruderDecorMaxM) continue;
                var cover = Coverage(r);
                if (cover <= 0f) continue;
                // Toda na frente (o fundo dela antes da frente do alvo) ou do lado (o Bipe pingando o óleo, que é da cena).
                var far = 2f * mid - near;
                var limit = far >= subjectNear ? BesideLimit : q.Look && p.Kind == Kind.Lens ? LensIntruderLimit : IntruderLimit;
                var c = frontWeight * (cover <= limit ? IntruderSmallCost * cover : IntruderBaseCost + IntruderSlopeCost * (cover - limit));
                cost += c;
                if (why != null && c > 0.5f) why.Append($" frente:{p.Kind}:{cover:0.00}@{p.Box.center}");
            }
            return cost;
        }

        // 0 = livre, 1 = só enfeite (que some), 2 = algo que não some.
        private int Covered(Request q, Vector3 point, Vector3 cam, Vector3 shift, Bounds member)
        {
            var near = member;
            near.Expand(TouchM);
            var away = cam - point;
            var dist = away.magnitude;
            if (dist < 0.1f) return 0;
            var ray = new Ray(point, away / dist);
            var result = 0;
            foreach (var p in Pieces)
            {
                if (p.Kind == Kind.Solid || p.Box.Contains(point) || p.Box.Contains(cam)) continue;
                // Ator encostado no alvo (a alavanca do lado do robô) faz parte da cena, não é tampa.
                if (p.Kind != Kind.Decor && p.Box.Intersects(near)) continue;
                if (!p.Box.IntersectRay(ray, out var at) || at >= dist) continue;
                // Por cima do ombro, a criança perto da lente é de propósito: tampa leve.
                if (p.Kind == Kind.Actor || (p.Kind == Kind.Lens && !q.Look)) return 2;
                result = 1;
            }
            if (SolidBetween != null && SolidBetween(point, cam)) return 2;
            return result;
        }

        // Caixa que fica toda abaixo do pé do alvo: chão.
        private static bool Ground(Bounds piece, Bounds subject) => piece.max.y < subject.min.y + GroundSlackM;

        /// <summary>
        /// Procura o melhor lugar em volta do alvo. Fica com o do autor se ele não perde por mais de KeepMargin.
        /// </summary>
        public Result Solve(Request q)
        {
            var center = q.Subject.center;
            var authored = SpotOf(q.Authored.position, center);
            var authoredPose = CutsceneCamera.Aim(q.Authored.position, center);
            var authoredCost = Score(q, authoredPose, authored);
            var best = authored;
            var bestCost = float.MaxValue;
            foreach (var turn in YawTriesDeg)
            {
                var yaw = authored.Yaw + turn;
                foreach (var de in ElevationStepDeg)
                {
                    var el = Mathf.Clamp(authored.Elevation + de, MinElevationDeg, MaxElevationDeg);
                    var fit = FitDistance(q, yaw, el, authored.Distance);
                    foreach (var f in DistanceSteps)
                    {
                        var s = new Spot { Yaw = yaw, Elevation = el, Distance = Mathf.Clamp(fit * f, MinDistanceM, MaxDistanceM) };
                        var c = Score(q, PoseOf(s, center), authored);
                        if (c < bestCost) { bestCost = c; best = s; }
                    }
                }
            }
            var keep = authoredCost < RejectCost && authoredCost <= bestCost * KeepRatio + KeepMargin;
            return new Result
            {
                Spot = keep ? authored : best,
                Cost = keep ? authoredCost : bestCost,
                AuthoredCost = authoredCost,
                KeptAuthored = keep,
            };
        }

        /// <summary>A distância em que o alvo fica no tamanho certo, olhando de (yaw, el).</summary>
        public float FitDistance(Request q, float yaw, float el, float start)
        {
            var center = q.Subject.center;
            var safeY = (1f - 2f * q.Bar) * SafeY;
            var d = Mathf.Clamp(start, MinDistanceM, MaxDistanceM);
            for (var i = 0; i < 3; i++)
            {
                var s = new Spot { Yaw = yaw, Elevation = el, Distance = d };
                var r = SubjectRect(q, PoseOf(s, center), out var near);
                if (near <= NearZ || r.height <= 1e-4f) { d *= 1.5f; continue; }
                var h = r.height / (2f * safeY);
                var w = r.width / (2f * SafeX);
                float k;
                if (q.Group)
                {
                    // Chega perto até cada um ter o tamanho mínimo, sem passar da largura máxima.
                    var members = 0f;
                    foreach (var m in q.Members)
                        members += ScreenRect(PoseOf(s, center), m, q.FovDeg, q.Aspect, out _, out _).height / (2f * safeY);
                    members /= Mathf.Max(1, q.Members.Count);
                    k = Mathf.Max(w / GroupMaxWidth, h / GroupMaxHeight, Mathf.Min(w / GroupGoalWidth, members / MemberMinFill));
                }
                else
                {
                    k = h / (q.Fill > 0f ? q.Fill : SingleGoalFill);
                    if (q.Fill <= 0f) k = Mathf.Max(k, w / 0.95f);   // largo no 4:3: cabe na largura
                }
                d = Mathf.Clamp(d * k, MinDistanceM, MaxDistanceM);
            }
            return d;
        }
    }
}
