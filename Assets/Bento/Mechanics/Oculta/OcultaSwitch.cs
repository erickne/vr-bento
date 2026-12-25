using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "oswitch": interruptor de luz gigante num pedestal. A criança chega perto e ele vira sozinho (uma vez): a tecla
    /// desce, fica verde e publica o sinal (signal=nome), que abre portas e acende luzes.
    /// </summary>
    public sealed class OcultaSwitch : MechanicBehaviour
    {
        private const float ReachM = 1.4f;           // m: perto assim a tecla vira
        private const float PostHighM = 1.0f;
        private const float PlateM = 0.7f;           // m de lado do espelho do interruptor
        private const float KeyTiltDeg = 14f;
        private const float GlowRadiusM = 3.5f;      // m da luzinha que mostra o interruptor no escuro

        private string _signal;
        private Transform _key;
        private MeshRenderer _keyLook;
        private GlowSource _glow;

        /// <summary>Verdadeiro depois de virado.</summary>
        public bool Pressed { get; private set; }

        public override bool Answers(string goal) => !Pressed && goal == "signal:" + _signal;

        protected override void OnInit(Params args)
        {
            OcultaKit.Turn(transform, args);
            _signal = args.GetString("signal", "");
            OcultaKit.Box(transform, new Vector3(0f, PostHighM * 0.5f, 0f), new Vector3(0.3f, PostHighM, 0.3f), OcultaKit.Metal, true);
            OcultaKit.Box(transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.7f, 0.12f, 0.7f), OcultaKit.Dark, false, false, 0.05f);
            OcultaKit.Box(transform, new Vector3(0f, PostHighM + PlateM * 0.5f, 0f), new Vector3(PlateM, PlateM, 0.2f), OcultaKit.Ceiling, true, false, 0.08f);
            _key = new GameObject("Key").transform;
            _key.SetParent(transform, false);
            _key.localPosition = new Vector3(0f, PostHighM + PlateM * 0.5f, 0f);
            _keyLook = OcultaKit.Box(_key, Vector3.zero, new Vector3(PlateM * 0.45f, PlateM * 0.6f, 0.34f), OcultaKit.Red, false, true, 0.06f).GetComponent<MeshRenderer>();
            _key.localRotation = Quaternion.Euler(KeyTiltDeg, 0f, 0f);
            _glow = GlowSource.Add(transform, new Vector3(0f, PostHighM + PlateM, 0f), GlowRadiusM, new Color(1.2f, 0.5f, 0.4f), 0f);
        }

        private void Update()
        {
            if (Pressed || !PlayerWithin(transform.position + Vector3.up, ReachM)) return;
            Pressed = true;
            _key.localRotation = Quaternion.Euler(-KeyTiltDeg, 0f, 0f);
            _keyLook.sharedMaterial = OcultaKit.Mat(OcultaKit.Green, true);
            _glow.Tint = new Color(0.5f, 1.2f, 0.6f);
            Game.Audio.Play(Cue.Clank, transform.position);
            Game.Events.Publish(new Signal { Name = _signal });
        }
    }
}
