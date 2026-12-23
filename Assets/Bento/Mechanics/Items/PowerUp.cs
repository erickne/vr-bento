using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Item flutuante que dá um efeito temporário (velocidade, pulo ou imã) e volta depois.</summary>
    public sealed class PowerUp : MechanicBehaviour
    {
        private const float FloatHeightM = 0.8f;
        private const float BobAmplitudeM = 0.1f;
        private const float BobSpeedHz = 0.5f;
        private const float SpinDegPerSec = 90f;
        private const float PickupRadiusM = 1f;
        private const float DefaultRespawnS = 20f;

        private Transform _visual;
        private string _stat;
        private float _multiplier;
        private float _seconds;
        private float _respawnS;
        private float _hiddenLeft;
        private bool _hidden;

        protected override void OnInit(Params args)
        {
            _stat = args.GetString("stat", Stat.Speed);
            var color = Color.yellow;
            var defaultMultiplier = 1.5f;
            var defaultSeconds = 10f;
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            _visual.localPosition = Vector3.up * FloatHeightM;

            if (_stat == Stat.Jump)
            {
                defaultMultiplier = 1.4f;
                color = new Color(0.2f, 0.8f, 0.3f);
                for (var i = 0; i < 3; i++)
                    Art.Part(PrimitiveType.Cylinder, _visual, Vector3.up * (i * 0.12f - 0.12f),
                        new Vector3(0.4f - i * 0.08f, 0.05f, 0.4f - i * 0.08f), color);
            }
            else if (_stat == Stat.Magnet)
            {
                defaultMultiplier = 4f;
                defaultSeconds = 15f;
                color = new Color(0.9f, 0.15f, 0.15f);
                Art.Part(PrimitiveType.Cube, _visual, new Vector3(-0.15f, 0f, 0f), new Vector3(0.1f, 0.35f, 0.1f), color);
                Art.Part(PrimitiveType.Cube, _visual, new Vector3(0.15f, 0f, 0f), new Vector3(0.1f, 0.35f, 0.1f), color);
                Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, -0.15f, 0f), new Vector3(0.4f, 0.1f, 0.1f), color);
            }
            else
            {
                // Raio amarelo: dois cones, um para cima e outro invertido.
                Art.Cone(_visual, new Vector3(0f, -0.05f, 0f), new Vector3(0.3f, 0.4f, 0.3f), color);
                var down = Art.Cone(_visual, new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.4f, 0.3f), color);
                down.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            }

            _multiplier = args.GetFloat("multiplier", defaultMultiplier);
            _seconds = args.GetFloat("seconds", defaultSeconds);
            _respawnS = args.GetFloat("respawn", DefaultRespawnS);
        }

        private void Update()
        {
            if (_hidden)
            {
                _hiddenLeft -= Time.deltaTime;
                if (_hiddenLeft <= 0f) SetHidden(false);
                return;
            }

            var bob = Mathf.Sin(Time.time * BobSpeedHz * Mathf.PI * 2f) * BobAmplitudeM;
            _visual.localPosition = Vector3.up * (FloatHeightM + bob);
            _visual.Rotate(0f, SpinDegPerSec * Time.deltaTime, 0f, Space.Self);

            if (!PlayerWithin(transform.position + Vector3.up * FloatHeightM, PickupRadiusM)) return;
            Player.Abilities.AddBuff(_stat, _multiplier, _seconds);
            Game.Audio.Play(Cue.PowerUp, transform.position);
            _hiddenLeft = _respawnS;
            SetHidden(true);
        }

        private void SetHidden(bool hidden)
        {
            _hidden = hidden;
            _visual.gameObject.SetActive(!hidden);
        }
    }
}
