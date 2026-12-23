using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Oficina do Bipe: troca porcas por uma habilidade permanente.</summary>
    public sealed class Workshop : MechanicBehaviour
    {
        private const float InteractRadiusM = 2.5f;
        private const float GearSpinDegPerSec = 90f;

        private Transform _gear;
        private string _ability;
        private int _cost;
        private string _currency;

        /// <summary>A criança está no raio e ainda não tem a habilidade desta oficina.</summary>
        public bool PlayerNear => Player != null && !Player.Abilities.Has(_ability) && PlayerWithin(InteractRadiusM);

        protected override void OnInit(Params args)
        {
            _ability = args.GetString("ability", Ability.Glide);
            _cost = args.GetInt("cost", 10);
            _currency = args.GetString("currency", "nut");

            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.9f, 0.8f), new Color(0.4f, 0.5f, 0.7f));
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.8f, 0.1f, 0.9f), new Color(0.75f, 0.75f, 0.8f));
            // Engrenagem: disco em pé com dentes, girando sobre a bancada.
            _gear = new GameObject("Gear").transform;
            _gear.SetParent(transform, false);
            _gear.localPosition = new Vector3(0f, 1.4f, 0f);
            var metal = new Color(0.95f, 0.65f, 0.15f);
            var disc = Art.Part(PrimitiveType.Cylinder, _gear, Vector3.zero, new Vector3(0.6f, 0.06f, 0.6f), metal);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (var i = 0; i < 6; i++)
            {
                var angle = i * 60f * Mathf.Deg2Rad;
                Art.Part(PrimitiveType.Cube, _gear, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.33f,
                    Vector3.one * 0.14f, metal);
            }
        }

        private void Update()
        {
            _gear.Rotate(0f, 0f, GearSpinDegPerSec * Time.deltaTime, Space.Self);
            if (!PlayerNear || Game.Input == null || !Game.Input.Frame.InteractPressed) return;

            if (Game.Inventory.Spend(_currency, _cost))
            {
                Player.Abilities.Grant(_ability);
                Game.Audio.Play(Cue.PowerUp, transform.position);
                Game.Events.Publish(new Signal { Name = "workshop_done" });
            }
            else
            {
                Game.Audio.Play(Cue.UiTap, transform.position);
                Game.Events.Publish(new Signal { Name = "workshop_need" });
            }
        }
    }
}
