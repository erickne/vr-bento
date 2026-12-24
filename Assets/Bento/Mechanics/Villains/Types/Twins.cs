using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// "twins": o grandão de duas caras persegue devagar; pisado ou preso na bolha, ele se divide em dois pequenos
    /// rápidos que nascem tontos (chance de pegar). Cada pequeno vai para a mochila com um pisão ou uma bolha.
    /// "small=1" cria direto um pequeno.
    /// </summary>
    public sealed class Twins : Baddie
    {
        private const float SmallSpeedMps = 3.2f;
        private const float SplitApartM = 1.1f;
        private const float SmallDizzyS = 1.6f;

        private bool _small;
        private Color? _color;

        /// <summary>Verdadeiro para um dos pequenos.</summary>
        public bool Small => _small;

        protected override string Type => "twins";
        protected override BaddieSize Size => _small ? BaddieSize.Small : BaddieSize.Normal;
        protected override float DefaultSpeedMps => 2.2f;
        protected override float DefaultSightM => 10f;

        protected override BaddieLook BuildLook(Params args, Color? color)
        {
            _small = args.GetBool("small");
            _color = color;
            return BaddieLook.Build(Model, _small ? "twin" : "twins", color);
        }

        protected override void Setup(Params args)
        {
            EnsureKit();
            var dizzy = args.GetFloat("dizzy", 0f);
            if (dizzy > 0f) Stun(dizzy, false);
        }

        protected override void Think(float dt)
        {
            var engaged = Sees();
            Moves.Tick(dt, engaged);
            if (Moves.Busy) return;
            if (!engaged) { GoHome(dt); return; }
            if (Touching()) { Catch(); return; }
            Walk(ToPlayer, _small ? SmallSpeedMps * Pace.Speed : Speed, dt);
        }

        protected override void Beaten()
        {
            if (_small) { Capture(); return; }
            Game.Audio.Play(Cue.BubblePop, transform.position);
            var side = transform.right;
            var color = _color.HasValue ? ";color=" + ColorUtility.ToHtmlStringRGB(_color.Value) : "";
            foreach (var s in new[] { -1f, 1f })
                Game.Mechanics.Spawn("twins", new SpawnContext
                {
                    Game = Game, Parent = transform.parent, Position = transform.position + side * (s * SplitApartM),
                    Yaw = transform.eulerAngles.y,
                    Args = new Params("small=1;dizzy=" + SmallDizzyS.ToString(System.Globalization.CultureInfo.InvariantCulture) + color)
                });
            Destroy(gameObject);
        }
    }
}
