using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Túnel de vento (comprimento z, largura x) com dois arcos e fitas que apontam o sopro. Vento contra ("headwind")
    /// deixa a criança lenta; vento a favor ("tailwind") empurra no ar e alonga os pulos.
    /// </summary>
    public abstract class WindTunnel : MechanicBehaviour
    {
        private const float Height = 3.2f;           // m de altura do túnel

        private static readonly Color Ribbon = new Color(0.4f, 0.75f, 0.95f);

        private float _length = 10f, _width = 3f;
        private WindFlag[] _ribbons;

        /// <summary>Verdadeiro para vento a favor (+z); falso para vento contra (-z).</summary>
        protected abstract bool Tail { get; }
        /// <summary>Verdadeiro com a criança dentro do túnel.</summary>
        public bool Inside { get; private set; }
        /// <summary>Empurrão do vento no ar, em m/s.</summary>
        protected float AirPush { get; private set; }
        /// <summary>Empurrão do vento no chão, em m/s.</summary>
        protected float GroundPush { get; private set; }
        /// <summary>Fração da velocidade no chão.</summary>
        protected float Slow { get; private set; }
        private const float WindLoopGain = 0.6f;     // volume do laço de vento do túnel (0 a 1)

        protected override void OnInit(Params args)
        {
            _length = Mathf.Max(2f, args.GetFloat("length", 10f));
            _width = Mathf.Max(1.5f, args.GetFloat("width", 3f));
            // O vento do túnel sopra de verdade: laço de rajada no meio dele (só se ouve de perto).
            var hum = new GameObject("WindSound").transform;
            hum.SetParent(transform, false);
            hum.localPosition = new Vector3(0f, 1f, _length * 0.5f);
            Game.Audio.Loop("gust", hum, WindLoopGain);
            var force = Mathf.Max(0f, args.GetFloat("force", Tail ? 4f : 1.2f));
            AirPush = Tail ? force : force * 0.8f;
            GroundPush = Tail ? force * 0.25f : force;
            Slow = Tail ? 1f : Mathf.Clamp(args.GetFloat("slow", 0.6f), 0.3f, 1f);
            // Fluxo: riscos e folhas no sentido do vento.
            var flow = new GameObject("Flow").transform;
            flow.SetParent(transform, false);
            flow.localPosition = new Vector3(0f, 0f, _length * 0.5f);
            flow.localRotation = Quaternion.Euler(0f, Tail ? 0f : 180f, 0f);
            ElementArt.Streaks(flow, new Vector3(0f, Height * 0.5f, 0f), new Vector3(_width, Height * 0.8f, _length), 10f, 18f, new Color(1f, 1f, 1f, 0.75f));
            ElementArt.Leaves(flow, new Vector3(0f, 0.9f, 0f), new Vector3(_width, 1.4f, _length), 8f, 5f, new Color(0.55f, 0.75f, 0.25f), new Color(0.9f, 0.65f, 0.2f));
            // Dois arcos de madeira; fitas presas no alto apontam para onde o vento vai.
            _ribbons = new WindFlag[4];
            var k = 0;
            foreach (var z in new[] { 0f, _length })
            {
                foreach (var side in new[] { -1f, 1f })
                    Art.Part(PrimitiveType.Cube, transform, new Vector3(side * (_width * 0.5f + 0.2f), Height * 0.5f, z), new Vector3(0.3f, Height, 0.3f), ElementArt.Wood);
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, Height + 0.1f, z), new Vector3(_width + 0.8f, 0.3f, 0.36f), ElementArt.WoodDark);
                foreach (var side in new[] { -0.25f, 0.25f })
                {
                    var holder = new GameObject("Ribbon").transform;
                    holder.SetParent(transform, false);
                    holder.localPosition = new Vector3(side * _width, Height - 2.2f, z);
                    holder.localRotation = Quaternion.Euler(0f, Tail ? 0f : 180f, 0f);
                    var ribbon = WindFlag.Create(holder, Vector3.zero, 2.1f, Ribbon);
                    ribbon.transform.GetChild(0).gameObject.SetActive(false); // sem mastro: a fita pende do arco
                    ribbon.transform.GetChild(1).gameObject.SetActive(false);
                    ribbon.Strength = 1f;
                    _ribbons[k++] = ribbon;
                }
            }
        }

        private void Update()
        {
            Inside = false;
            if (Player == null || Player.Held) return;
            var local = transform.InverseTransformPoint(Player.Body.position);
            if (local.z < 0f || local.z > _length || Mathf.Abs(local.x) > _width * 0.5f || local.y < -0.5f || local.y > Height) return;
            Inside = true;
            var forward = transform.forward * (Tail ? 1f : -1f);
            if (Player.Grounded)
            {
                if (Slow < 1f) Player.RequestTerrain(Slow, 1f, 1f);
                ElementArt.Push(Player, forward * (GroundPush * Time.deltaTime));
            }
            else ElementArt.Push(Player, forward * (AirPush * Time.deltaTime));
        }
    }
}
