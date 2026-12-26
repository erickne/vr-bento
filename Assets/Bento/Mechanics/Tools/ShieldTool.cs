using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Bolha-escudo: uma bolha em volta da criança que aguenta um encostão de vilão (ou um tiro). Quando estoura,
    /// empurra quem está perto e dá um instante para a criança fugir. Buraco, água e lava continuam valendo.
    /// </summary>
    public sealed class ShieldTool : ToyTool
    {
        public const string Name = "shield";
        /// <summary>Efeito no PlayerAbilities enquanto a bolha está de pé (os vilões perguntam por ele em Absorb).</summary>
        public const string Buff = "shield";
        /// <summary>Efeito curto depois do estouro: ninguém pega a criança nesse instante.</summary>
        public const string GraceBuff = "shield_grace";
        public const float ShieldS = 8f;             // quanto a bolha dura sem levar nada
        public const float GraceS = 1.5f;            // proteção depois de estourar
        public const float PopRadiusM = 4f;          // quem está mais perto que isto é empurrado no estouro
        public const float RechargeS = 12f;          // conta desde o toque
        private const float BubbleSizeM = 1.7f;
        private static readonly Vector3 BubbleAt = new Vector3(0f, 0.75f, 0f);
        private static readonly Color RimColor = new Color(0.8f, 0.97f, 1f);

        private Transform _bubble;

        public override string Item => Name;
        protected override string Icon => "shield";
        protected override float CooldownS => RechargeS;

        /// <summary>A bolha está de pé em volta da criança?</summary>
        public static bool Up(GameContext game) => game?.Player != null && !game.Items.IsOff(Name) && game.Player.Abilities.SecondsLeft(Buff) > 0f;

        /// <summary>Desligada na barra (difícil): a bolha some e não protege mais.</summary>
        protected override void OnSwitchedOff()
        {
            var abilities = Game.Player?.Abilities;
            abilities?.Cancel(Buff);
            abilities?.Cancel(GraceBuff);
        }

        /// <summary>
        /// Um vilão ia pegar a criança: verdadeiro se a bolha segurou (ela estoura e empurra quem está perto) ou se
        /// ainda vale o instante de proteção depois do estouro. Quem recebe verdadeiro não chama Respawn.
        /// </summary>
        public static bool Absorb(GameContext game)
        {
            var player = game?.Player;
            if (player == null) return false;
            var abilities = player.Abilities;
            if (game.Items.IsOff(Name)) return false;
            if (abilities.SecondsLeft(GraceBuff) > 0f) return true;
            if (abilities.SecondsLeft(Buff) <= 0f) return false;
            abilities.AddBuff(Buff, 1f, 0f);
            abilities.AddBuff(GraceBuff, 1f, GraceS);
            game.Audio.Play(Cue.BubblePop, player.Center);
            Burst.Play(game.LevelRoot, player.Center, RimColor, 16, 4f, 0.5f);
            Ring.Play(game.LevelRoot, player.Center, RimColor, PopRadiusM, 0.4f);
            foreach (var t in ToyTargets.All(game, new List<Component>()))
            {
                var away = ToyTargets.CenterOf(t) - player.Center;
                if (away.magnitude > PopRadiusM) continue;
                ToyTargets.Apply(game, t, BlowerTool.Name, player.Center, away);
            }
            return true;
        }

        protected override void Use(Vector3 origin, Vector3 direction, Component target)
        {
            var player = Game.Player;
            player.Abilities.AddBuff(Buff, 1f, ShieldS);
            Game.Audio.Play(Cue.BubbleReady, player.Center);
            Ring.Play(Game.LevelRoot, player.Center, RimColor, 1.4f, 0.35f);
        }

        protected override void Update()
        {
            base.Update();
            var player = Game?.Player;
            if (player == null || player.Body == null) return;
            var up = Up(Game);
            if (!up && _bubble == null) return;
            EnsureBubble(player.Body);
            _bubble.gameObject.SetActive(up);
            if (!up) return;
            // Respira devagar; nos últimos 2 s pisca para avisar que vai sumir.
            var left = player.Abilities.SecondsLeft(Buff);
            var breathe = 1f + Mathf.Sin(Time.time * 2.4f) * 0.03f;
            var blink = left < 2f && Mathf.Repeat(Time.time * 5f, 1f) < 0.4f;
            _bubble.localScale = Vector3.one * (blink ? 0.92f : breathe);
        }

        private void OnDestroy()
        {
            if (_bubble != null) Destroy(_bubble.gameObject);
        }

        private void EnsureBubble(Transform body)
        {
            if (_bubble != null && _bubble.parent == body) return;
            if (_bubble != null) Destroy(_bubble.gameObject);
            _bubble = new GameObject("ShieldBubble").transform;
            _bubble.SetParent(body, false);
            _bubble.localPosition = BubbleAt;
            BuildBubble(_bubble, BubbleSizeM);
        }

        /// <summary>A bolha (casca de sabão e dois brilhos) do tamanho dado. Também é o modelo da peça achada na fase.</summary>
        internal static void BuildBubble(Transform bubble, float size)
        {
            // Casca de bolha de sabão (a mesma que prende os bichos): dá para ver a criança lá dentro.
            var shell = Art.Part(PrimitiveType.Sphere, bubble, Vector3.zero, Vector3.one * size, RimColor);
            var renderer = shell.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = SoapBubble.Material();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            // Dois brilhos pequenos, para ler como bolha e não como névoa.
            Art.Part(PrimitiveType.Sphere, bubble, new Vector3(-0.42f, 0.5f, 0.42f) * size / BubbleSizeM, new Vector3(0.2f, 0.12f, 0.06f), Color.white);
            Art.Part(PrimitiveType.Sphere, bubble, new Vector3(-0.56f, 0.3f, 0.36f) * size / BubbleSizeM, new Vector3(0.09f, 0.07f, 0.04f), Color.white);
        }
    }
}
