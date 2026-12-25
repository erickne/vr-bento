using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>O que uma arma de brinquedo fez ao acertar (qual arma, de onde veio, para onde empurra, força do efeito).</summary>
    public struct ToyHit
    {
        /// <summary>Nome do item: "icegun", "magnet", "boomerang", "paint", "blower".</summary>
        public string Tool;
        public Vector3 From;
        /// <summary>Direção do golpe no plano (o soprador empurra para cá).</summary>
        public Vector3 Direction;
        /// <summary>Multiplicador do efeito pela afinidade (forte maior que 1, fraco menor que 1).</summary>
        public float Power;
    }

    /// <summary>
    /// Alvo que entende as armas de brinquedo por conta própria (vida, escudo, casco, chefão). Quem não implementa
    /// e é só IBubbleTarget recebe o efeito por fora, pelo ToyStatus.
    /// </summary>
    public interface IToyTarget
    {
        Vector3 ToyCenter { get; }
        /// <summary>Falso quando já foi para a mochila: as armas passam direto.</summary>
        bool CanBeHit { get; }
        /// <summary>Tipo para a tabela de afinidade ("villain", "thief", ou o visual do vilão).</summary>
        string ToyKind { get; }
        /// <summary>Força com que o golpe chega de verdade (o chefão fora da janela, o escudo de frente: fraco).</summary>
        float ToyPower(string tool, float tablePower);
        void OnToyHit(ToyHit hit);
    }

    /// <summary>Acha os alvos das armas no nível e aplica o golpe, com a tabela de forte e fraco de cada arma.</summary>
    public static class ToyTargets
    {
        public const float Strong = 1.6f;
        public const float Normal = 1f;
        public const float Weak = 0.4f;
        private static readonly Color StrongColor = new Color(1f, 0.9f, 0.25f);
        private static readonly Color WeakColor = new Color(0.6f, 0.6f, 0.66f);
        // Áreas de trabalho da busca (não é estado de jogo).
        private static readonly List<IBubbleTarget> BubbleBuffer = new List<IBubbleTarget>();
        private static readonly List<IToyTarget> ToyBuffer = new List<IToyTarget>();

        private const float S = Strong, W = Weak;
        private static readonly string[] Tools = { "icegun", "paint", "blower", "boomerang", "magnet" };

        // A tabela única de forte (S) e fraco (W) por tipo de vilão; o que não está aqui vale 1 (normal).
        // A criança vê pelo efeito: forte dura mais e solta estrelinhas douradas; fraco é curto e solta fumaça cinza.
        // Colunas: gelo, tinta, sopro, bumerangue, ímã. O tipo é o nome registrado (ou o visual, nos chefões com nome).
        private static readonly Dictionary<string, float[]> Table = new Dictionary<string, float[]>
        {
            //                       gelo  tinta  sopro  bumer  ímã
            // Os de antes (cartão 62).
            ["villain"]    = new[] { S,    1f,    W,     1f,    W  },
            ["thief"]      = new[] { W,    S,     S,     1f,    S  },
            // Lava: o gelo apaga. Gelo e neve: o gelo quase não pega.
            ["magma"]      = new[] { S,    1f,    1f,    1f,    1f },
            ["snowman"]    = new[] { W,    S,     W,     1f,    1f },
            ["penguin"]    = new[] { W,    1f,    1f,    1f,    1f },
            ["yeti"]       = new[] { W,    1f,    W,     1f,    1f },
            // Os que miram e atiram: a tinta tapa a mira.
            ["cannon"]     = new[] { 1f,   S,     1f,    1f,    1f },
            ["monkey"]     = new[] { 1f,   S,     S,     1f,    1f },
            ["tossers"]    = new[] { 1f,   S,     1f,    1f,    1f },
            ["spider"]     = new[] { 1f,   S,     S,     1f,    1f },
            ["octopus"]    = new[] { 1f,   S,     W,     1f,    1f },
            ["golem"]      = new[] { 1f,   S,     W,     1f,    1f },
            ["tower"]      = new[] { 1f,   S,     W,     1f,    1f },
            // Voadores e leves: o sopro leva longe.
            ["bomber"]     = new[] { 1f,   S,     S,     1f,    1f },
            ["balloonist"] = new[] { 1f,   S,     S,     1f,    1f },
            ["diver"]      = new[] { 1f,   1f,    S,     1f,    1f },
            ["flock"]      = new[] { 1f,   1f,    S,     1f,    1f },
            ["owl"]        = new[] { 1f,   1f,    S,     1f,    1f },
            ["bat"]        = new[] { 1f,   1f,    S,     1f,    1f },
            ["bee"]        = new[] { 1f,   1f,    S,     1f,    1f },
            ["dragonfly"]  = new[] { 1f,   1f,    S,     1f,    1f },
            ["vulture"]    = new[] { 1f,   1f,    S,     1f,    1f },
            ["flyfish"]    = new[] { 1f,   1f,    S,     1f,    1f },
            ["stormcloud"] = new[] { 1f,   1f,    S,     1f,    1f },
            ["popper"]     = new[] { 1f,   1f,    S,     1f,    1f },
            ["puffer"]     = new[] { 1f,   1f,    S,     1f,    1f },
            ["ghost"]      = new[] { 1f,   S,     S,     1f,    1f },
            ["gull"]       = new[] { 1f,   1f,    S,     1f,    S  },
            ["pickpocket"] = new[] { 1f,   1f,    S,     1f,    S  },
            // Grandes: o sopro quase não mexe.
            ["giant"]      = new[] { 1f,   1f,    W,     1f,    1f },
            ["boulder"]    = new[] { 1f,   1f,    W,     1f,    1f },
            ["centipede"]  = new[] { 1f,   1f,    W,     1f,    1f },
            ["cloudwhale"] = new[] { 1f,   1f,    W,     1f,    1f },
            ["sumo"]       = new[] { 1f,   1f,    W,     1f,    1f },
            // Metal e escudo: o ímã arranca a guarda.
            ["knight"]     = new[] { 1f,   1f,    W,     1f,    S  },
            ["crab"]       = new[] { 1f,   1f,    W,     1f,    S  },
            ["charger"]    = new[] { 1f,   1f,    1f,    1f,    S  },
            ["roller"]     = new[] { 1f,   1f,    1f,    1f,    S  },
            ["blower"]     = new[] { 1f,   1f,    1f,    1f,    S  },
            ["robot"]      = new[] { 1f,   1f,    W,     1f,    S  },
        };

        /// <summary>Força da arma contra esse tipo de alvo (1 se a tabela não diz).</summary>
        public static float Affinity(string tool, string kind)
        {
            if (tool == null || kind == null || !Table.TryGetValue(kind, out var row)) return Normal;
            var column = System.Array.IndexOf(Tools, tool);
            return column >= 0 && column < row.Length ? row[column] : Normal;
        }

        /// <summary>Tipo do alvo para a tabela.</summary>
        public static string KindOf(Component target) =>
            target is IToyTarget toy ? toy.ToyKind : target is Thief ? "thief" : "villain";

        /// <summary>Meio do corpo do alvo.</summary>
        public static Vector3 CenterOf(Component target) =>
            target is IToyTarget toy ? toy.ToyCenter : target is IBubbleTarget bubble ? bubble.BubbleCenter : target.transform.position;

        /// <summary>O alvo ainda pode ser acertado (não foi para a mochila).</summary>
        public static bool Alive(Component target)
        {
            if (target == null) return false;
            if (target is IToyTarget toy) return toy.CanBeHit;
            if (target is Villain v) return v.State != VillainState.Captured;
            return target is IBubbleTarget;
        }

        /// <summary>Todos os alvos vivos do nível (vilões e ladrões).</summary>
        public static List<Component> All(GameContext game, List<Component> into)
        {
            into.Clear();
            if (game?.LevelRoot == null) return into;
            // Só os componentes que são alvo (como a bolha faz), sem varrer todo MonoBehaviour do nível.
            game.LevelRoot.GetComponentsInChildren(BubbleBuffer);
            foreach (var t in BubbleBuffer)
                if (t is MonoBehaviour mb && Alive(mb)) into.Add(mb);
            game.LevelRoot.GetComponentsInChildren(ToyBuffer);
            foreach (var t in ToyBuffer)
                if (t is MonoBehaviour mb && !(t is IBubbleTarget) && Alive(mb)) into.Add(mb);
            return into;
        }

        /// <summary>Alvo vivo mais perto do trecho from-to, a menos de radius metros. Null se não há.</summary>
        public static Component AlongSegment(GameContext game, Vector3 from, Vector3 to, float radius, List<Component> buffer, ICollection<Component> skip = null)
        {
            var segment = to - from;
            var length = segment.sqrMagnitude;
            Component best = null;
            var bestSqr = radius * radius;
            foreach (var target in All(game, buffer))
            {
                if (skip != null && skip.Contains(target)) continue;
                var center = CenterOf(target);
                var t = length > 0.0001f ? Mathf.Clamp01(Vector3.Dot(center - from, segment) / length) : 0f;
                var sqr = (center - (from + segment * t)).sqrMagnitude;
                if (sqr <= bestSqr) { bestSqr = sqr; best = target; }
            }
            return best;
        }

        /// <summary>Aplica o golpe: o alvo novo decide sozinho; o vilão de hoje recebe o efeito pelo ToyStatus.</summary>
        public static void Apply(GameContext game, Component target, string tool, Vector3 from, Vector3 direction)
        {
            if (!Alive(target)) return;
            var power = Affinity(tool, KindOf(target));
            if (target is IToyTarget aware) power = aware.ToyPower(tool, power);
            var flat = direction; flat.y = 0f;
            var hit = new ToyHit { Tool = tool, From = from, Direction = flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward, Power = power };
            Feedback(game, CenterOf(target), power);
            if (target is IToyTarget toy) { toy.OnToyHit(hit); return; }
            ToyStatus.On((MonoBehaviour)target).Apply(hit);
        }

        /// <summary>Forte: estrelinhas douradas. Fraco: fumacinha cinza que cai. Normal: nada a mais.</summary>
        private static readonly Color PuffColor = new Color(0.6f, 0.6f, 0.66f);

        /// <summary>"Nada aqui": zumbido e fumacinha cinza, para o toque nunca parecer sem resposta.</summary>
        public static void NothingHere(GameContext game, Vector3 at)
        {
            game.Audio.Play(Cue.VillainBuzz, at, 0.6f);
            Burst.Play(game.LevelRoot, at, PuffColor, 8, 1.5f, 0.5f, 0.18f, 3f);
        }

        public static void Feedback(GameContext game, Vector3 at, float power)
        {
            var parent = game?.LevelRoot;
            if (power > Normal) Burst.Play(parent, at, StrongColor, 14, 4f, 0.6f, 0.14f, 2f);
            else if (power < Normal) Burst.Play(parent, at, WeakColor, 8, 1.5f, 0.5f, 0.18f, 6f);
        }
    }
}
