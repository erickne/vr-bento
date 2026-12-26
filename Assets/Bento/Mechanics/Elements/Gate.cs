using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Portão de grade (largura w em x): fechado bloqueia; quando chega o sinal (signal=) as barras descem para o chão.
    /// Com hold=1 fecha de novo ao receber "&lt;sinal&gt;:off" (botão que solta).
    /// </summary>
    public sealed class Gate : MechanicBehaviour
    {
        private const float Height = 2.6f;           // m do portão
        private const float BarEvery = 0.35f;        // m entre barras
        private const float MoveSeconds = 0.8f;      // s abrindo ou fechando

        private BoxCollider _box;
        private Transform _bars;
        private System.IDisposable _sub;
        private string _signal;
        private bool _hold;
        private float _shown;                        // 0 fechado, 1 aberto
        private float _width = 3f;

        /// <summary>Verdadeiro com o portão aberto (ou abrindo).</summary>
        public bool Open { get; private set; }

        protected override void OnInit(Params args)
        {
            _width = Mathf.Clamp(args.GetFloat("w", 3f), 1f, 8f);
            _signal = args.GetString("signal", "porta");
            _hold = args.GetBool("hold", false);
            foreach (var side in new[] { -1f, 1f })
            {
                var post = Art.Part(PrimitiveType.Cube, transform, new Vector3(side * (_width * 0.5f + 0.25f), (Height + 0.4f) * 0.5f, 0f), new Vector3(0.54f, Height + 0.4f, 0.54f), ElementArt.Stone);   // cartão 114: 2 cm a mais por lado, fora do plano do barranco
                post.AddComponent<BoxCollider>();
                Art.Part(PrimitiveType.Cube, transform, new Vector3(side * (_width * 0.5f + 0.25f), Height + 0.45f, 0f), new Vector3(0.65f, 0.15f, 0.65f), ElementArt.StoneDark).AddComponent<BoxCollider>();
            }
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, Height + 0.315f, 0f), new Vector3(_width + 1f, 0.2f, 0.4f), ElementArt.StoneDark).AddComponent<BoxCollider>();   // verga firme
            _bars = new GameObject("Bars").transform;
            _bars.SetParent(transform, false);
            var n = Mathf.Max(2, Mathf.RoundToInt(_width / BarEvery));
            for (var i = 0; i < n; i++)
            {
                var x = -_width * 0.5f + _width * (i + 0.5f) / n;
                Art.Part(PrimitiveType.Cylinder, _bars, new Vector3(x, Height * 0.5f, 0f), new Vector3(0.09f, Height * 0.5f, 0.09f), ElementArt.Iron);
                Art.Cone(_bars, new Vector3(x, Height, 0f), new Vector3(0.16f, 0.2f, 0.16f), ElementArt.Iron);
            }
            foreach (var y in new[] { 0.5f, Height - 0.4f })
                Art.Part(PrimitiveType.Cube, _bars, new Vector3(0f, y, 0f), new Vector3(_width, 0.1f, 0.08f), ElementArt.Iron);
            _box = gameObject.AddComponent<BoxCollider>();
            _box.center = new Vector3(0f, Height * 0.5f, 0f);
            _box.size = new Vector3(_width, Height, 0.4f);
            _sub = Game.Events.Subscribe<Signal>(OnSignal);
        }

        public override bool Answers(string goal) => false;

        private void OnSignal(Signal e)
        {
            if (ElementArt.Is(e, _signal) && !Open) Move(true);
            else if (_hold && Open && ElementArt.Is(e, _signal + ":off")) Move(false);
        }

        private void Move(bool open)
        {
            Open = open;
            _box.enabled = !open;
            Game.Audio.Play(Cue.Clank, transform.position);
            Game.Audio.Play(Cue.Rumble, transform.position, 0.4f);
        }

        private void Update()
        {
            _shown = Mathf.MoveTowards(_shown, Open ? 1f : 0f, Time.deltaTime / MoveSeconds);
            _bars.localPosition = new Vector3(Mathf.Sin(Time.time * 40f) * 0.02f * (_shown > 0f && _shown < 1f ? 1f : 0f), -Height * BiomeArt.Smooth(_shown), 0f);
            _bars.gameObject.SetActive(_shown < 0.999f);
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
