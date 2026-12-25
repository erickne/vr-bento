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
        private const float BreatheFraction = 0.06f;   // quanto o raio incha e desincha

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
                // Forma macia: três aros de mola, do maior para o menor.
                if (Vida.On)
                    for (var i = 0; i < 3; i++)
                        Art.Soft(RoundMesh.Torus(0.17f - i * 0.04f, 0.04f, 12, 6), _visual, Vector3.up * (i * 0.12f - 0.12f), color);
                else for (var i = 0; i < 3; i++)
                    Art.Part(PrimitiveType.Cylinder, _visual, Vector3.up * (i * 0.12f - 0.12f),
                        new Vector3(0.4f - i * 0.08f, 0.05f, 0.4f - i * 0.08f), color);
            }
            else if (_stat == Stat.Magnet)
            {
                defaultMultiplier = 4f;
                defaultSeconds = 15f;
                color = new Color(0.9f, 0.15f, 0.15f);
                if (Vida.On)
                {
                    // Ferradura de quinas macias com as pontas brancas, como imã de desenho.
                    var tip = new Color(0.95f, 0.95f, 0.92f);
                    for (var side = -1; side <= 1; side += 2)
                    {
                        Art.Soft(RoundMesh.SoftBox(new Vector3(0.12f, 0.3f, 0.12f), 0.03f), _visual, new Vector3(side * 0.15f, -0.02f, 0f), color);
                        Art.Soft(RoundMesh.SoftBox(new Vector3(0.12f, 0.1f, 0.12f), 0.03f), _visual, new Vector3(side * 0.15f, 0.17f, 0f), tip);
                    }
                    Art.Soft(RoundMesh.SoftBox(new Vector3(0.42f, 0.13f, 0.12f), 0.05f), _visual, new Vector3(0f, -0.16f, 0f), color);
                }
                else
                {
                    Art.Part(PrimitiveType.Cube, _visual, new Vector3(-0.15f, 0f, 0f), new Vector3(0.1f, 0.35f, 0.1f), color);
                    Art.Part(PrimitiveType.Cube, _visual, new Vector3(0.15f, 0f, 0f), new Vector3(0.1f, 0.35f, 0.1f), color);
                    Art.Part(PrimitiveType.Cube, _visual, new Vector3(0f, -0.15f, 0f), new Vector3(0.4f, 0.1f, 0.1f), color);
                }
            }
            else if (Vida.On)
            {
                // Raio de verdade, em zigue-zague, respirando.
                Vida.Mark(Art.Soft(PecaMesh.Bolt(), _visual, Vector3.zero, color), Vida.Kind.Breathe, BreatheFraction);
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
