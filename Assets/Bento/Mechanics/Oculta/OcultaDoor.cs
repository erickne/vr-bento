using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "odoor": porta de escritório num vão de uma célula. Fechada até o sinal (signal=nome) chegar; aí a folha corre
    /// para dentro da parede e a luzinha de cima fica verde. yaw=90 vira a porta para vãos em paredes norte-sul.
    /// </summary>
    public sealed class OcultaDoor : MechanicBehaviour
    {
        private const float LeafHighM = 2.7f;        // m de altura da folha
        private const float LeafThickM = 0.2f;
        private const float OpenSeconds = 0.9f;
        private const float LampM = 0.22f;           // m da luzinha em cima da porta
        private const float SlideM = OcultaKit.CellM - 0.1f;   // m que a folha corre (some na parede vizinha)

        private string _signal;
        private Transform _leaf;
        private BoxCollider _block;
        private MeshRenderer _lampA, _lampB;
        private float _shown;                        // 0 fechada, 1 aberta
        private IDisposable _sub;

        /// <summary>Verdadeiro com a porta aberta (ou abrindo).</summary>
        public bool Open { get; private set; }

        protected override void OnInit(Params args)
        {
            OcultaKit.Turn(transform, args);
            _signal = args.GetString("signal", "");
            OcultaShell.For(transform.parent).Cover(transform.position);
            var w = OcultaKit.CellM;
            var top = OcultaKit.CeilingM;
            // Bandeira: o pedaço de parede por cima do vão, até o teto.
            OcultaKit.Box(transform, new Vector3(0f, (LeafHighM + top) * 0.5f, 0f), new Vector3(w, top - LeafHighM, w), OcultaKit.Wall, true);
            OcultaKit.Box(transform, new Vector3(0f, LeafHighM + 0.06f, 0f), new Vector3(w, 0.12f, w + 0.08f), OcultaKit.Skirting, false, false, 0.03f);

            _leaf = new GameObject("Leaf").transform;
            _leaf.SetParent(transform, false);
            OcultaKit.Box(_leaf, new Vector3(0f, LeafHighM * 0.5f, 0f), new Vector3(w - 0.06f, LeafHighM, LeafThickM), OcultaKit.Wood, false);
            foreach (var side in new[] { -1f, 1f })
            {
                OcultaKit.Box(_leaf, new Vector3(0f, 1.85f, side * LeafThickM * 0.5f), new Vector3(0.7f, 0.7f, 0.04f), OcultaKit.Water, false, false, 0.1f);
                OcultaKit.Box(_leaf, new Vector3(0.6f, 1.1f, side * (LeafThickM * 0.5f + 0.05f)), new Vector3(0.12f, 0.12f, 0.14f), OcultaKit.Metal, false, false, 0.05f);
            }
            _block = gameObject.AddComponent<BoxCollider>();
            _block.center = new Vector3(0f, LeafHighM * 0.5f, 0f);
            _block.size = new Vector3(w, LeafHighM, LeafThickM + 0.2f);

            _lampA = Lamp(1f);
            _lampB = Lamp(-1f);
            if (_signal != "") _sub = Game.Events.Subscribe<Signal>(e => { if (ElementArt.Is(e, _signal)) Unlock(); });
        }

        private MeshRenderer Lamp(float side) =>
            OcultaKit.Box(transform, new Vector3(0f, LeafHighM + 0.4f, side * (OcultaKit.CellM * 0.5f + 0.03f)), new Vector3(LampM, LampM, 0.1f), OcultaKit.Red, false, true, 0.08f)
                .GetComponent<MeshRenderer>();

        /// <summary>Abre a porta (o sinal faz isto sozinho).</summary>
        public void Unlock()
        {
            if (Open) return;
            Open = true;
            _block.enabled = false;
            _lampA.sharedMaterial = _lampB.sharedMaterial = OcultaKit.Mat(OcultaKit.Green, true);
            Game.Audio.Play(Cue.Door, transform.position);
        }

        private void Update()
        {
            if (_shown >= 1f || !Open) return;
            _shown = Mathf.MoveTowards(_shown, 1f, Time.deltaTime / OpenSeconds);
            _leaf.localPosition = new Vector3(SlideM * Mathf.SmoothStep(0f, 1f, _shown), 0f, 0f);
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
