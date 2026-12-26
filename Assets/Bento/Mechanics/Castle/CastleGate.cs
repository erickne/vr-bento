using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Portão: trecho de muralha com passagem, grade levadiça que sobe com o sinal e passarela por cima.
    /// Corre ao longo de x local; fora é -z. Args: length, h, signal (padrão gate), open=1, moat=1 (põe a ponte levadiça), look.
    /// </summary>
    public sealed class CastleGate : CastlePiece
    {
        /// <summary>Largura da passagem, em metros.</summary>
        public const float PassageM = 3.6f;
        /// <summary>Altura da passagem, em metros.</summary>
        public const float PassageHeightM = 4f;
        private const float RaiseSeconds = 2.5f;   // a grade leva isto para subir
        private const float BarEveryM = 0.45f;

        private Transform _grate;
        private float _open;          // 0 fechado, 1 aberto
        private bool _opening;
        private IDisposable _sub;
        private string _signal;
        private float _chain;         // s até o próximo ronco de corrente

        /// <summary>A grade terminou de subir.</summary>
        public bool IsOpen => _open >= 1f;
        /// <summary>A ponte levadiça na frente (se moat=1).</summary>
        public Drawbridge Bridge { get; private set; }

        protected override void Make(Params args)
        {
            var length = Mathf.Max(PassageM + 3f, args.GetFloat("length", 8f));
            var h = Mathf.Max(PassageHeightM + 1.5f, args.GetFloat("h", 2f * CastleKit.StoreyM));
            _signal = args.GetString("signal", "gate");
            var t = CastleWall.ThickM;
            var half = length * 0.5f;
            var side = (length - PassageM) * 0.5f;
            var g = Site.Group("Body", Vector3.zero);
            Site.See().Add(g, false);
            Site.Block(new Vector3(-half + side * 0.5f, h * 0.5f, 0f), new Vector3(side, h, t), Style.Wall, 0f, g);
            Site.Block(new Vector3(half - side * 0.5f, h * 0.5f, 0f), new Vector3(side, h, t), Style.Wall, 0f, g);
            Site.Block(new Vector3(0f, (h + PassageHeightM) * 0.5f, 0f), new Vector3(PassageM, h - PassageHeightM, t), Style.Wall, 0f, g);
            Site.Cube(new Vector3(0f, h - 0.23f, 0f), new Vector3(length + 0.04f, 0.5f, t + 0.3f), Style.Trim, 0f, g);   // cartão 114: sobe 2 cm, o topo não cai no do bloco
            Site.Cube(new Vector3(0f, h + 0.01f, 0f), new Vector3(length, 0.04f, t - 0.8f), Style.Floor, 0f, g);
            // Arco: moldura em volta da passagem, nas duas faces.
            foreach (var z in new[] { -t * 0.5f - 0.08f, t * 0.5f + 0.08f })
            {
                Site.Cube(new Vector3(-PassageM * 0.5f - 0.2f, PassageHeightM * 0.5f, z), new Vector3(0.4f, PassageHeightM, 0.2f), Style.Trim, 0f, g);
                Site.Cube(new Vector3(PassageM * 0.5f + 0.2f, PassageHeightM * 0.5f, z), new Vector3(0.4f, PassageHeightM, 0.2f), Style.Trim, 0f, g);
                Site.Cube(new Vector3(0f, PassageHeightM + 0.25f, z), new Vector3(PassageM + 0.8f, 0.5f, 0.2f), Style.Trim, 0f, g);
            }
            // Bastiões redondos dos dois lados da entrada.
            foreach (var x in new[] { -half + side * 0.5f, half - side * 0.5f })
            {
                Site.Shape(PrimitiveType.Cylinder, new Vector3(x, (h + 1.2f) * 0.5f, -t * 0.5f - 0.4f), new Vector3(2.2f, (h + 1.2f) * 0.5f, 2.2f), Style.Wall, 0f, g);
                // Colisor do tamanho do desenho (antes uma caixa menor deixava 0,3 m de bastião atravessável) e a tampa firme.
                Site.SolidDisc(new Vector3(x, (h + 1.2f) * 0.5f, -t * 0.5f - 0.4f), 1.1f, h + 1.2f);
                Site.Shape(PrimitiveType.Cylinder, new Vector3(x, h + 1.3f, -t * 0.5f - 0.4f), new Vector3(2.5f, 0.12f, 2.5f), Style.Trim, 0f, g);
                Site.SolidDisc(new Vector3(x, h + 1.3f, -t * 0.5f - 0.4f), 1.25f, 0.24f);
                Site.Torch(new Vector3(x + (x < 0f ? 1.15f : -1.15f), 2.6f, -t * 0.5f - 0.35f), 180f);
            }
            var outerZ = -t * 0.5f + CastleKit.ParapetThickM * 0.5f;
            var innerZ = t * 0.5f - CastleKit.ParapetThickM * 0.5f;
            CastleParts.Parapet(Site, new Vector3(-half, h, outerZ), new Vector3(half, h, outerZ), h, g, true, Style.Wall);
            CastleParts.Parapet(Site, new Vector3(-half, h, innerZ), new Vector3(half, h, innerZ), h, g, false, Style.Wall);
            Site.Cube(new Vector3(0f, 0.01f, 0f), new Vector3(PassageM, 0.04f, t), Style.Floor, 0f, g);

            BuildGrate();
            Site.Pad(new Vector3(0f, h, 0f), length, t - 0.8f, "gatewalk");
            Site.Pad(new Vector3(0f, 0.02f, 0f), PassageM, t, "passage");
            Site.Link(new Vector3(-half + 0.6f, h, 0f), new Vector3(-half - 0.6f, h, 0f), true, "wallend");
            Site.Link(new Vector3(half - 0.6f, h, 0f), new Vector3(half + 0.6f, h, 0f), true, "wallend");
            Site.Link(new Vector3(0f, 0f, -t * 0.5f - 0.7f), new Vector3(0f, 0f, 0f), true, "portcullis", _signal);
            Site.Link(new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, t * 0.5f + 0.7f), true, "passage");
            Site.Walk(new Vector3(0f, 0f, -t * 0.5f - 2f));
            Site.Walk(new Vector3(0f, 0f, t * 0.5f + 2f));

            if (args.GetBool("moat", false))
                Bridge = Child<Drawbridge>("Drawbridge", new Vector3(0f, 0f, -t * 0.5f - 0.6f), 0f,
                    $"signal={_signal};len={CastleKit.F(args.GetFloat("bridge", 6.6f))};moat=1;moatlen={CastleKit.F(args.GetFloat("moatlen", length + 6f))};look={Style.Name}");
            if (args.GetBool("open", false)) { _open = 1f; _opening = true; Apply(); }
            _sub = Game.Events.Subscribe<Signal>(OnSignal);
        }

        private void BuildGrate()
        {
            _grate = new GameObject("Portcullis").transform;
            _grate.SetParent(transform, false);
            _grate.localPosition = new Vector3(0f, 0f, -CastleWall.ThickM * 0.5f + 0.3f);
            var bars = Mathf.FloorToInt(PassageM / BarEveryM);
            for (var i = 0; i <= bars; i++)
            {
                var x = -PassageM * 0.5f + i * PassageM / bars;
                Art.Part(PrimitiveType.Cube, _grate, new Vector3(x, PassageHeightM * 0.5f, 0f), new Vector3(0.1f, PassageHeightM, 0.1f), Style.Metal);
                Art.Cone(_grate, new Vector3(x, -0.25f, 0f), new Vector3(0.14f, -0.3f, 0.14f), Style.Metal);
            }
            for (var y = 0.6f; y < PassageHeightM; y += 0.9f)
                Art.Part(PrimitiveType.Cube, _grate, new Vector3(0f, y, 0f), new Vector3(PassageM, 0.1f, 0.12f), Style.Metal);
            var box = _grate.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, PassageHeightM * 0.5f, 0f);
            box.size = new Vector3(PassageM, PassageHeightM, 0.3f);
            var body = _grate.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            Site.Colliders++;
        }

        private void OnSignal(Signal s)
        {
            if (!string.Equals(s.Name, _signal, StringComparison.OrdinalIgnoreCase) || _opening) return;
            _opening = true;
            Game.Audio.Play(Cue.Clank, transform.position, 0.8f);
        }

        private void Update()
        {
            if (!_opening || _open >= 1f) return;
            _open = Mathf.MoveTowards(_open, 1f, Time.deltaTime / RaiseSeconds);
            // A grade sobe roncando; no alto, trava com um clanque.
            _chain -= Time.deltaTime;
            if (_chain <= 0f && _open < 1f) { _chain = 0.8f; Game.Audio.Play(Cue.Lift, transform.position, 0.6f); }
            if (_open >= 1f) Game.Audio.Play(Cue.Clank, transform.position, 0.6f);
            Apply();
        }

        private void Apply()
        {
            var y = Mathf.SmoothStep(0f, PassageHeightM - 0.2f, _open);
            _grate.localPosition = new Vector3(0f, y, _grate.localPosition.z);
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
