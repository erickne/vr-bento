using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Laje parada no ar, para andares por cima de caminhos. O topo fica no y da peça.</summary>
    public sealed class Deck : MechanicBehaviour
    {
        private const float BoardStep = 1f;          // m de cada tábua
        private const float BoardGap = 0.03f;        // m de vão entre tábuas
        private const float RailHeight = 0.5f;       // m do guarda-corpo
        private const float VisualLiftM = 0.035f;     // m que o desenho do tampo sobe sobre o colisor (cartão 114)
        private const float RailThickness = 0.08f;   // m
        private const float PostDepth = 12f;         // m que as estacas descem
        private const float PostWidth = 0.25f;       // m
        private const float GuardHeight = 1f;        // m do colisor do corrimão (acima do desenho, para não pular por cima sem querer)
        private const float GuardThickness = 0.15f;  // m do colisor do corrimão
        private const float RailSampleM = 0.25f;     // m entre os pontos em que se procura uma entrada na borda
        private const float GapPadM = 0.7f;          // m de passagem aberta para cada lado de um ponto de entrada
        private const float MinRailM = 0.4f;         // m: trecho de corrimão mais curto que isto não sai
        private const float ProbeOutM = 0.45f;       // m fora da borda em que se procura chão
        private const float ProbeUpM = 1.3f;         // m acima do topo de onde o raio desce
        private const float ProbeDownM = 1f;         // m abaixo do topo que ainda é entrada (sobe pulando)
        private const float StepUpM = 0.6f;          // m acima do topo que ainda é entrada (desce do outro lado)
        private const float LadderNearM = 1.2f;      // m da borda em que a escada de mão ou o cabo contam como entrada
        private const float LadderJumpM = 3.5f;      // m à frente do topo da escada de mão em que ainda se pula para o deque
        private const float ZipTrackM = 4f;          // m do começo do cabo da tirolesa em que se procura a borda
        private const float StepDip = 0.6f;          // fração da afundadinha de pisar (o deque é grande: desce pouco)
        private const float RailCapM = 0.06f;        // m do raio da bola em cima de cada estaca do corrimão
        private const int PostSides = 8;             // lados das estacas de torno

        private bool _railPending;
        private float _railW, _railD;
        private Color _railColor;

        protected override void OnInit(Params args)
        {
            var w = Mathf.Max(0.5f, args.GetFloat("w", 4f));
            var d = Mathf.Max(0.5f, args.GetFloat("d", 4f));
            var thick = Mathf.Max(0.05f, args.GetFloat("thick", 0.3f));
            var color = StructureMechanics.LookColor(args.GetString("look", "wood"));
            transform.Rotate(0f, args.GetFloat("yaw", 0f), 0f);

            // Tábuas deitadas ao longo de x, uma a cada metro de profundidade.
            var count = Mathf.CeilToInt(d / BoardStep);
            var boardDepth = d / count;
            // Com a vida ligada as tábuas são macias, de pontas desiguais, num filho só de desenho que afunda ao pisar.
            var soft = Vida.On;
            var boards = transform;
            if (soft)
            {
                boards = new GameObject("Visual").transform;
                boards.SetParent(transform, false);
            }
            for (var i = 0; i < count; i++)
            {
                var z = -d * 0.5f + boardDepth * (i + 0.5f);
                var shade = (i % 2 == 0) ? color : Color.Lerp(color, Color.black, 0.12f);
                var size = new Vector3(w, thick, Mathf.Max(0.05f, boardDepth - BoardGap));
                // Cartão 114: o desenho sobe 2 cm sobre o colisor: com o deque rente ao chão (ou ao topo de outra peça) o topo brigava com ele.
                size.y += VisualLiftM;
                size.x += 0.04f;   // cartão 114: a borda do tampo passa 2 cm do plano do barranco
                var at = new Vector3(0f, -thick * 0.5f + VisualLiftM * 0.5f, z);
                if (soft) PecaMesh.Plank(boards, at, size, shade, i);
                else Art.Part(PrimitiveType.Cube, transform, at, size, shade);
            }
            if (soft) Pisada.Watch(boards, Game, Vector3.zero, new Vector2(w * 0.5f, d * 0.5f), StepDip);

            // Topo do colisor em y = 0 da peça.
            var box = gameObject.AddComponent<BoxCollider>();
            // Cartão 114: o colisor sobe junto com o desenho (VisualLiftM): o pé fica em cima da tábua, não afundado nela.
            box.center = new Vector3(0f, -thick * 0.5f + VisualLiftM * 0.5f, 0f);
            box.size = new Vector3(w, thick + VisualLiftM, d);

            if (args.GetBool("rail")) { _railW = w; _railD = d; _railColor = color; _railPending = true; }
            if (args.GetBool("posts")) BuildPosts(w, d, thick, color);
        }

        // O corrimão sai no primeiro quadro, quando o resto da fase (chão, outras peças) já existe: precisa saber por onde
        // se entra no deque para deixar a passagem aberta.
        private void Start()
        {
            if (!_railPending) return;
            _railPending = false;
            BuildRails(_railW, _railD, _railColor);
        }

        /// <summary>
        /// Guarda-corpo nas bordas longas, firme como o desenho (antes era só desenho e o corpo passava por ele). Onde a
        /// criança entra ou sai do deque (chão, outra peça ou o topo de uma escada de mão encostados na borda) ele abre
        /// uma passagem: o corrimão é só dos lados.
        /// </summary>
        private void BuildRails(float w, float d, Color color)
        {
            var alongX = w >= d;
            var length = alongX ? w : d;
            var offset = (alongX ? d : w) * 0.5f - RailThickness;
            Physics.SyncTransforms(); // peças criadas neste quadro ainda não estão no lugar para os raios
            var root = Game != null ? Game.LevelRoot : null;
            var ladders = root != null ? root.GetComponentsInChildren<Ladder>(true) : new Ladder[0];
            var ziplines = root != null ? root.GetComponentsInChildren<Zipline>(true) : new Zipline[0];
            var platforms = root != null ? root.GetComponentsInChildren<MovingPlatform>(true) : new MovingPlatform[0];
            var sleeping = SleepingColliders();
            var n = Mathf.Max(1, Mathf.RoundToInt(length / RailSampleM));
            for (var side = -1; side <= 1; side += 2)
            {
                var outward = alongX ? new Vector3(0f, 0f, side) : new Vector3(side, 0f, 0f);
                var tangent = alongX ? Vector3.right : Vector3.forward;
                var edge = outward * (offset + RailThickness);
                // Pontos ao longo da borda onde se entra; depois cada um abre GapPadM para cada lado.
                var open = new bool[n + 1];
                for (var i = 0; i <= n; i++)
                    open[i] = Entrance(edge + tangent * (-length * 0.5f + length * i / n), outward, ladders, ziplines, platforms, sleeping);
                var shut = new bool[n + 1];
                for (var i = 0; i <= n; i++)
                {
                    shut[i] = true;
                    for (var j = 0; j <= n && shut[i]; j++)
                        if (open[j] && Mathf.Abs(i - j) * length / n <= GapPadM) shut[i] = false;
                }
                // Cada trecho fechado vira um pedaço de corrimão com estaca nas pontas.
                for (var i = 0; i <= n;)
                {
                    if (!shut[i]) { i++; continue; }
                    var j = i;
                    while (j + 1 <= n && shut[j + 1]) j++;
                    var a = -length * 0.5f + length * i / n;
                    var b = -length * 0.5f + length * j / n;
                    if (i == 0) a = -length * 0.5f;
                    if (j == n) b = length * 0.5f;
                    if (b - a >= MinRailM) RailPiece(outward * offset, tangent, a, b, alongX, color);
                    i = j + 1;
                }
            }
        }

        private void RailPiece(Vector3 line, Vector3 tangent, float a, float b, bool alongX, Color color)
        {
            var span = b - a;
            var mid = line + tangent * ((a + b) * 0.5f);
            var size = alongX ? new Vector3(span, RailThickness, RailThickness) : new Vector3(RailThickness, RailThickness, span);
            if (Vida.On)
            {
                // Corrimão roliço e estacas com bola em cima, no mesmo lugar das barras de antes.
                PecaMesh.Stick(transform, line + tangent * a + Vector3.up * RailHeight, RailThickness * 0.5f, span, color, 0f, 6, tangent);
                foreach (var t in new[] { a + RailThickness * 0.5f, b - RailThickness * 0.5f })
                    PecaMesh.Stick(transform, line + tangent * t, RailThickness * 0.5f, RailHeight + RailCapM, color, RailCapM);
            }
            else
            {
                Art.Part(PrimitiveType.Cube, transform, mid + Vector3.up * RailHeight, size, color);
                foreach (var t in new[] { a + RailThickness * 0.5f, b - RailThickness * 0.5f })
                    Art.Part(PrimitiveType.Cube, transform, line + tangent * t + Vector3.up * (RailHeight * 0.5f), new Vector3(RailThickness, RailHeight, RailThickness), color);
            }
            // Colisor do deque até acima do corrimão: segura quem anda contra ele e quem pula encostado.
            var guard = new GameObject("RailGuard");
            guard.transform.SetParent(transform, false);
            guard.transform.localPosition = mid + Vector3.up * (GuardHeight * 0.5f);
            guard.AddComponent<BoxCollider>().size = alongX ? new Vector3(span, GuardHeight, GuardThickness) : new Vector3(GuardThickness, GuardHeight, span);
        }

        // Entra-se pela borda neste ponto (local, no nível do topo)? Chão de pé logo fora, perto da altura do deque, ou o
        // ponto em que uma escada de mão solta a criança em cima, rente à borda.
        private bool Entrance(Vector3 edgeLocal, Vector3 outwardLocal, Ladder[] ladders, Zipline[] ziplines, MovingPlatform[] platforms, Bounds[] sleeping)
        {
            var top = transform.position.y;
            var edge = transform.TransformPoint(edgeLocal);
            var probe = transform.TransformPoint(edgeLocal + outwardLocal * ProbeOutM);
            var hits = Physics.RaycastAll(probe + Vector3.up * ProbeUpM, Vector3.down, ProbeUpM + ProbeDownM, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform) || h.collider is CharacterController || h.normal.y < 0.7f) continue;
                if (h.point.y >= top - ProbeDownM && h.point.y <= top + StepUpM) return true;
            }
            // Ponte que só aparece com sinal: o colisor ainda está desligado, mas é passagem.
            foreach (var b in sleeping)
                if (probe.x >= b.min.x && probe.x <= b.max.x && probe.z >= b.min.z && probe.z <= b.max.z
                    && b.max.y >= top - ProbeDownM && b.max.y <= top + StepUpM) return true;
            foreach (var ladder in ladders)
            {
                if (ladder == null) continue;
                var topY = float.MinValue;
                foreach (var r in ladder.GetComponentsInChildren<Renderer>(true)) topY = Mathf.Max(topY, r.bounds.max.y);
                if (topY == float.MinValue) continue;
                var p = ladder.transform.position;
                // O topo solta a criança à frente da escada: entra no deque andando ou pulando reto para a frente.
                var ahead = ladder.transform.forward; ahead.y = 0f;
                if (Mathf.Abs(topY - top) <= StepUpM && ahead.sqrMagnitude > 1e-4f && NearTrack(new Vector3(p.x, 0f, p.z), ahead.normalized, edge, LadderJumpM))
                    return true;
                // O pé da escada também: quem desce do deque por ela passa pela borda.
                var foot = p - edge; foot.y = 0f;
                if (Mathf.Abs(p.y - top) <= StepUpM && foot.magnitude <= LadderNearM) return true;
            }
            // Plataforma que anda e encosta no deque (cartão 91): no começo ela está longe, mas o trajeto passa pela borda
            // na altura do topo; ali a criança desce dela, então é passagem.
            foreach (var platform in platforms)
            {
                if (platform == null) continue;
                var from = platform.From; var to = platform.To;
                var flatEdge = new Vector3(edge.x, 0f, edge.z);
                var a = new Vector3(from.x, 0f, from.z); var run = new Vector3(to.x, 0f, to.z) - a;
                var t = run.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector3.Dot(flatEdge - a, run) / run.sqrMagnitude) : 0f;
                var y = Mathf.Lerp(from.y, to.y, t);
                if ((a + run * t - flatEdge).magnitude <= platform.Span * 0.5f + ProbeOutM
                    && y >= top - ProbeDownM && y <= top + StepUpM) return true;
            }
            // Tirolesa que parte do deque: o cabo passa por cima da borda com a criança pendurada.
            foreach (var zip in ziplines)
            {
                if (zip == null || Mathf.Abs(zip.transform.position.y - top) > StepUpM) continue;
                var start = zip.transform.position; start.y = 0f;
                var away = zip.Direction; away.y = 0f;
                if (away.sqrMagnitude > 1e-4f && NearTrack(start, away.normalized, edge, ZipTrackM)) return true;
            }
            return false;
        }

        // A borda (ponto edge) fica a até LadderNearM da reta que sai de start na direção dir, nos primeiros reach metros?
        private static bool NearTrack(Vector3 start, Vector3 dir, Vector3 edge, float reach)
        {
            var flat = edge; flat.y = 0f;
            var along = Mathf.Clamp(Vector3.Dot(flat - start, dir), 0f, reach);
            return (start + dir * along - flat).magnitude <= LadderNearM;
        }

        // Colisores desligados da fase (ponte que espera o sinal), como caixas no mundo.
        private Bounds[] SleepingColliders()
        {
            if (Game == null || Game.LevelRoot == null) return new Bounds[0];
            var list = new System.Collections.Generic.List<Bounds>();
            foreach (var c in Game.LevelRoot.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger || c.transform.IsChildOf(transform) || c is CharacterController || c is MeshCollider) continue;
                if (c.enabled && c.gameObject.activeInHierarchy) continue;
                if (c is BoxCollider box)
                {
                    var center = c.transform.TransformPoint(box.center);
                    var ext = Vector3.Scale(box.size * 0.5f, c.transform.lossyScale);
                    var b = new Bounds(center, Vector3.zero);
                    for (var k = 0; k < 8; k++)
                        b.Encapsulate(center + c.transform.rotation * new Vector3((k & 1) == 0 ? -ext.x : ext.x, (k & 2) == 0 ? -ext.y : ext.y, (k & 4) == 0 ? -ext.z : ext.z));
                    list.Add(b);
                }
            }
            return list.ToArray();
        }

        /// <summary>Quatro estacas nos cantos descendo até o chão, só visual.</summary>
        private void BuildPosts(float w, float d, float thick, Color color)
        {
            var dark = Color.Lerp(color, Color.black, 0.3f);
            if (Vida.On)
            {
                // Estaca de torno: mais fina no pé e com um anel perto do topo, dentro do cilindro de antes.
                var r = PostWidth * 0.5f;
                var post = RoundMesh.Lathe(new[]
                {
                    new Vector2(0f, -PostDepth), new Vector2(r * 0.7f, -PostDepth), new Vector2(r * 0.8f, -0.7f), new Vector2(r, -0.6f),
                    new Vector2(r, -0.4f), new Vector2(r * 0.8f, -0.3f), new Vector2(r * 0.8f, 0f), new Vector2(0f, 0f),
                }, PostSides);
                for (var sx = -1; sx <= 1; sx += 2)
                    for (var sz = -1; sz <= 1; sz += 2)
                        Art.Soft(post, transform, new Vector3(sx * (w * 0.5f - PostWidth), -thick, sz * (d * 0.5f - PostWidth)), dark);
                return;
            }
            for (var sx = -1; sx <= 1; sx += 2)
                for (var sz = -1; sz <= 1; sz += 2)
                    Art.Part(PrimitiveType.Cylinder, transform,
                        new Vector3(sx * (w * 0.5f - PostWidth), -thick - PostDepth * 0.5f, sz * (d * 0.5f - PostWidth)),
                        new Vector3(PostWidth, PostDepth * 0.5f, PostWidth), dark); // cilindro tem 2 m de altura
        }
    }
}
