using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Gêiser: a cada período liga um jato que lança a criança para cima; antes avisa com tremor, bolhas e ronco.</summary>
    public sealed class Geyser : MechanicBehaviour
    {
        private const float Gravity = 25f;           // m/s², a mesma do personagem
        private const float WarningSeconds = 1f;     // s de aviso antes do jato
        private const float VentRadius = 0.9f;       // m em que o jato pega a criança
        private const float VentBelow = 0.4f;        // m abaixo da boca que ainda pega
        private const float VentAbove = 1.2f;        // m acima da boca que ainda pega
        private const float CooldownSeconds = 0.5f;  // s entre dois lançamentos
        private const float RiseSeconds = 0.22f;     // s para a coluna chegar lá em cima
        private const float FallSeconds = 0.45f;     // s para a coluna baixar depois do jato
        private const float ColumnRadius = 0.95f;    // m, largura da coluna d'água
        private const float CraterSize = 2.3f;       // m, diâmetro da boca de pedra
        private const float PoolRise = 0.12f;        // m que a água sobe no aviso
        private const float ShakeMeters = 0.05f;     // m de tremor da boca
        private const float JetLifeS = 0.75f;        // s que uma nuvem do jato leva da boca ao topo
        private const float JetPuffM = 1.45f;        // m de cada nuvem de água do jato
        private const float JetRate = 44f;           // nuvens por segundo no jato
        private const float CapRate = 16f;           // nuvens por segundo na espuma do topo

        private static readonly Color Rock = new Color(0.36f, 0.3f, 0.3f);
        private static readonly Color RockDark = new Color(0.22f, 0.18f, 0.19f);
        private static readonly Color Water = new Color(0.78f, 0.93f, 1f);
        private static readonly Color JetColor = new Color(0.86f, 0.96f, 1f, 0.22f); // quase transparente: o volume vem das nuvens
        private static readonly Color Foam = new Color(0.97f, 0.99f, 1f);
        private static readonly Color Hot = new Color(1f, 0.62f, 0.2f);

        private float _height = 7f;                  // m de altura do lançamento
        private float _period = 5f;                  // s de um ciclo
        private float _on = 1.6f;                    // s de jato por ciclo
        private float _clock;
        private float _cooldown;
        private float _show;                         // 0 = coluna baixa, 1 = coluna inteira (animação)
        private Transform _crater;
        private Transform _pool;
        private Transform _ring;
        private Transform _column;
        private Transform _cap;
        private Transform[] _capPuffs;
        private Transform[] _risers;                 // bolhas de espuma que sobem pela coluna
        private ParticleSystem _steam;
        private ParticleSystem _spray;
        private ParticleSystem _bubbles;
        private ParticleSystem _jet;                 // nuvens brancas que sobem pela coluna (água batida)
        private ParticleSystem _capFoam;             // espuma que estoura para os lados no topo
        private ParticleSystem _mist;                // névoa baixa em volta da boca durante o jato
        private bool _wasWarning;
        private bool _wasErupting;

        /// <summary>Verdadeiro durante o jato.</summary>
        public bool Erupting { get; private set; }
        /// <summary>Verdadeiro no segundo de aviso antes do jato.</summary>
        public bool Warning { get; private set; }

        protected override void OnInit(Params args)
        {
            _height = Mathf.Max(1f, args.GetFloat("height", 7f));
            _period = Mathf.Max(1f, args.GetFloat("period", 5f));
            _on = Mathf.Clamp(args.GetFloat("on", 1.6f), 0.2f, _period - WarningSeconds);
            _clock = args.GetFloat("offset", 0f);

            // Boca de pedra: cratera baixa com pedrinhas em volta e água no fundo.
            _crater = new GameObject("Crater").transform;
            _crater.SetParent(transform, false);
            BiomeArt.Lathe("GeyserRim", BiomeArt.RimProfile, _crater, Vector3.zero, new Vector3(CraterSize, 1.1f, CraterSize), Rock);
            for (var i = 0; i < 7; i++)
            {
                var a = i * Mathf.PI * 2f / 7f + 0.4f;
                var s = 0.28f + 0.12f * Mathf.Repeat(i * 0.37f, 1f);
                var at = new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)) * (CraterSize * 0.56f);
                // Pedrinha em bola leve: a esfera pronta custava 768 triângulos cada.
                if (Vida.On) PecaMesh.BallPart(_crater, at, new Vector3(s * 1.3f, s * 0.7f, s), i % 2 == 0 ? Rock : RockDark, 8, 4).transform.localRotation = Quaternion.Euler(0f, i * 53f, 0f);
                else Art.Part(PrimitiveType.Sphere, _crater, at, new Vector3(s * 1.3f, s * 0.7f, s), i % 2 == 0 ? Rock : RockDark);
            }
            _pool = Art.Part(PrimitiveType.Cylinder, _crater, new Vector3(0f, 0.12f, 0f), new Vector3(CraterSize * 0.62f, 0.02f, CraterSize * 0.62f), Water).transform;
            // Anel quente: acende no aviso e no jato (lê bem de cima e de lado).
            _ring = BiomeArt.Glowing(Art.Part(PrimitiveType.Cylinder, _crater, new Vector3(0f, 0.13f, 0f),
                new Vector3(CraterSize * 0.7f, 0.01f, CraterSize * 0.7f), Hot)).transform;

            // Coluna d'água: malha de revolução esticada até a altura do pulo, com espuma no topo.
            _column = new GameObject("Column").transform;
            _column.SetParent(transform, false);
            var jet = BiomeArt.NoShadow(BiomeArt.Lathe("GeyserColumn", BiomeArt.ColumnProfile, _column, Vector3.zero, Vector3.one, Water));
            // Água é clara e meio transparente: a coluna não pode parecer um poste cinza.
            jet.GetComponent<Renderer>().sharedMaterial = BiomeArt.Mist(JetColor);
            // Miolo mais branco, também translúcido: o volume da coluna vem das nuvens do jato (cartão 97).
            BiomeArt.NoShadow(BiomeArt.Lathe("GeyserColumn", BiomeArt.ColumnProfile, _column, Vector3.zero, new Vector3(0.55f, 1.04f, 0.55f), Foam))
                .GetComponent<Renderer>().sharedMaterial = BiomeArt.Mist(new Color(Foam.r, Foam.g, Foam.b, 0.18f));
            _cap = new GameObject("Cap").transform;
            _cap.SetParent(transform, false);
            // As bolas de espuma de plástico viraram nuvens macias (jato e topo); os vetores ficam vazios.
            _capPuffs = new Transform[0];
            _risers = new Transform[0];
            _jet = JetCloud("GeyserJet", transform, new Vector3(0f, 0.2f, 0f), ColumnRadius * 0.55f, 4f, 56);
            _capFoam = JetCloud("GeyserCap", _cap, Vector3.zero, 0.5f, 70f, 16);
            _mist = Fx.Mist(transform, new Vector3(0f, 0.4f, 0f), new Vector3(CraterSize * 1.6f, 0.4f, CraterSize * 1.6f), new Color(0.95f, 0.98f, 1f, 0.35f), 0.6f);
            _steam = BiomeArt.Particles(transform, new Vector3(0f, 0.25f, 0f), new Color(1f, 1f, 1f, 0.7f), 0.7f, 1.6f, 3f, new Vector3(0.25f, 1.4f, 0.25f), 0.5f);
            _spray = BiomeArt.Particles(transform, Vector3.zero, Foam, 0.28f, 1f, 0f, new Vector3(2.2f, 1.5f, 2.2f), 0.4f, Gravity * 0.5f);
            _bubbles = BiomeArt.Particles(transform, new Vector3(0f, 0.2f, 0f), Foam, 0.22f, 0.4f, 0f, new Vector3(0.4f, 1.6f, 0.4f), 0.5f, 6f);
            // O aviso (bolhas e vapor) é sinal de jogo: aparece até na qualidade mais baixa.
            FxEmitter.Attach(_bubbles, signal: true);
            FxEmitter.Attach(_steam, signal: true);
            Apply();
        }

        // Nuvens de água que saem da boca num cone (jato: estreito, topo: aberto) e se desfazem.
        private static ParticleSystem JetCloud(string name, Transform parent, Vector3 at, float radius, float angle, int max)
        {
            var ps = Fx.NewSystem(name, parent, at, max);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(JetLifeS * 0.8f, JetLifeS);
            main.startSize = new ParticleSystem.MinMaxCurve(JetPuffM * 0.75f, JetPuffM * 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.85f), new Color(0.85f, 0.95f, 1f, 0.8f));
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.5f, 1f), new Keyframe(1f, 1.3f)));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fx.Fade(1f, 0.08f, 0.55f);
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            Fx.Style(ps, Fx.Look.Puff, true, false);
            FxEmitter.Attach(ps);
            ps.Play();
            return ps;
        }

        private void Update()
        {
            _clock += Time.deltaTime;
            _cooldown -= Time.deltaTime;
            var phase = Mathf.Repeat(_clock, _period);
            Erupting = phase >= _period - _on;
            Warning = !Erupting && phase >= _period - _on - WarningSeconds;

            if (Warning && !_wasWarning) Game.Audio.Play(Cue.Rumble, transform.position, 0.6f);
            if (Erupting && !_wasErupting)
            {
                Game.Audio.Play(Cue.Whoosh, transform.position);
                Game.Audio.Play(Cue.Splash, transform.position, 0.6f);
                BiomeArt.Puff(_spray, 18);
            }
            _wasWarning = Warning;
            _wasErupting = Erupting;
            Animate(phase);

            if (!Erupting || _cooldown > 0f || Player == null) return;
            var rel = Player.Body.position - transform.position;
            if (new Vector2(rel.x, rel.z).magnitude > VentRadius || rel.y < -VentBelow || rel.y > VentAbove) return;
            var v = Player.Velocity;
            Player.Launch(new Vector3(v.x, Mathf.Sqrt(2f * Gravity * _height), v.z));
            _cooldown = CooldownSeconds;
        }

        private void Animate(float phase)
        {
            var dt = Time.deltaTime;
            // A coluna sobe rápido (passa um pouco do ponto) e desce devagar.
            _show = Erupting ? Mathf.MoveTowards(_show, 1f, dt / RiseSeconds) : Mathf.MoveTowards(_show, 0f, dt / FallSeconds);
            // Aviso: quanto mais perto do jato, mais treme, mais a água sobe e mais bolhas saem.
            var warn = Warning ? Mathf.InverseLerp(_period - _on - WarningSeconds, _period - _on, phase) : 0f;
            var shake = ShakeMeters * (Warning ? 0.4f + warn : Erupting ? 0.6f : 0f);
            _crater.localPosition = new Vector3(Mathf.Sin(Time.time * 70f) * shake, 0f, Mathf.Cos(Time.time * 63f) * shake);
            var pool = Warning ? BiomeArt.Smooth(warn) : Erupting ? 1f : 0f;
            _pool.localPosition = new Vector3(0f, 0.12f + PoolRise * pool + Mathf.Sin(Time.time * 9f) * 0.02f * pool, 0f);
            var glow = Warning ? 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Time.time * (6f + 10f * warn))) : Erupting ? 1f : 0f;
            _ring.gameObject.SetActive(glow > 0.01f);
            _ring.localScale = new Vector3(CraterSize * (0.55f + 0.2f * glow), 0.01f, CraterSize * (0.55f + 0.2f * glow));
            BiomeArt.Rate(_bubbles, Warning ? 8f + 20f * warn : 0f);
            BiomeArt.Rate(_steam, Warning ? 6f + 6f * warn : Erupting ? 14f : 2.5f);
            BiomeArt.Rate(_spray, Erupting ? 22f : 0f);
            BiomeArt.Rate(_jet, Erupting ? JetRate : 0f);
            BiomeArt.Rate(_capFoam, _show > 0.3f ? CapRate : 0f);
            BiomeArt.Rate(_mist, Erupting ? 4f : 0f);
            Apply();
        }

        private void Apply()
        {
            var e = BiomeArt.Overshoot(_show);
            var visible = _show > 0.01f;
            _column.gameObject.SetActive(visible);
            _cap.gameObject.SetActive(visible);
            foreach (var r in _risers) r.gameObject.SetActive(visible);
            if (!visible) return;
            var top = Mathf.Max(0.3f, _height * 0.9f * e);
            var wobble = 1f + Mathf.Sin(Time.time * 17f) * 0.05f;
            _column.localScale = new Vector3(ColumnRadius * 2f * wobble * Mathf.Lerp(0.6f, 1f, _show), top, ColumnRadius * 2f * (2f - wobble) * Mathf.Lerp(0.6f, 1f, _show));
            _column.localPosition = new Vector3(Mathf.Sin(Time.time * 5f) * 0.05f, 0.1f, 0f);
            _cap.localPosition = new Vector3(0f, top + 0.1f, 0f);
            _spray.transform.localPosition = new Vector3(0f, top, 0f);
            // O jato chega ao topo da coluna no tempo de vida de cada nuvem.
            var jetMain = _jet.main;
            jetMain.startSpeed = top / JetLifeS;
            var capMain = _capFoam.main;
            capMain.startSpeed = 2.2f;
            // Espuma que sobe colada na coluna: mostra a direção do jato num quadro parado.
            for (var i = 0; i < _risers.Length; i++)
            {
                var f = Mathf.Repeat(Time.time * 1.6f + i / (float)_risers.Length, 1f);
                var a = i * 2.4f;
                var rad = ColumnRadius * Mathf.Lerp(0.95f, 0.8f, f);
                var s = 0.55f * Mathf.Sin(f * Mathf.PI) * _show + 0.05f;
                _risers[i].localPosition = new Vector3(Mathf.Cos(a) * rad, 0.2f + f * top, Mathf.Sin(a) * rad);
                _risers[i].localScale = new Vector3(s, s * 1.3f, s);
            }
            // Espuma do topo: bolhas que fervem em volta da ponta.
            for (var i = 0; i < _capPuffs.Length; i++)
            {
                var a = i * Mathf.PI * 2f / _capPuffs.Length + Time.time * 2.5f;
                var r = 0.45f + 0.15f * Mathf.Sin(Time.time * 7f + i);
                var s = (0.75f + 0.25f * Mathf.Sin(Time.time * 9f + i * 1.7f)) * _show;
                _capPuffs[i].localPosition = new Vector3(Mathf.Cos(a) * r, 0.15f * Mathf.Sin(Time.time * 6f + i), Mathf.Sin(a) * r);
                _capPuffs[i].localScale = new Vector3(s, s * 0.8f, s);
            }
        }
    }
}
