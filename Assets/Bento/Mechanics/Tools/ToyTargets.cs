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
    /// Alvo que entende as armas de brinquedo por conta própria (vida, escudo, casco). Quem não implementa
    /// e é só IBubbleTarget (os vilões de hoje) recebe o efeito por fora, pelo ToyStatus.
    /// </summary>
    public interface IToyTarget
    {
        Vector3 ToyCenter { get; }
        /// <summary>Falso quando já foi para a mochila: as armas passam direto.</summary>
        bool CanBeHit { get; }
        /// <summary>Tipo para a tabela de afinidade ("villain", "thief", ou o visual do vilão).</summary>
        string ToyKind { get; }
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

        // Cada arma é boa contra uns e fraca contra outros; a criança vê pelo efeito (longo e com estrelas, ou curto e cinza).
        private static readonly Dictionary<string, Dictionary<string, float>> Table = new Dictionary<string, Dictionary<string, float>>
        {
            ["icegun"] = new Dictionary<string, float> { ["villain"] = Strong, ["thief"] = Weak },
            ["paint"] = new Dictionary<string, float> { ["villain"] = Normal, ["thief"] = Strong },
            ["blower"] = new Dictionary<string, float> { ["villain"] = Weak, ["thief"] = Strong },
            ["boomerang"] = new Dictionary<string, float> { ["villain"] = Normal, ["thief"] = Normal },
            ["magnet"] = new Dictionary<string, float> { ["villain"] = Weak, ["thief"] = Strong },
        };

        /// <summary>Força da arma contra esse tipo de alvo (1 se a tabela não diz).</summary>
        public static float Affinity(string tool, string kind) =>
            tool != null && kind != null && Table.TryGetValue(tool, out var row) && row.TryGetValue(kind, out var k) ? k : Normal;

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
            var flat = direction; flat.y = 0f;
            var hit = new ToyHit { Tool = tool, From = from, Direction = flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward, Power = power };
            Feedback(game, CenterOf(target), power);
            if (target is IToyTarget toy) { toy.OnToyHit(hit); return; }
            ToyStatus.On((MonoBehaviour)target).Apply(hit);
        }

        // Forte: estrelinhas douradas. Fraco: fumacinha cinza que cai.
        private static void Feedback(GameContext game, Vector3 at, float power)
        {
            var parent = game?.LevelRoot;
            if (power > Normal) Burst.Play(parent, at, StrongColor, 14, 4f, 0.6f, 0.14f, 2f);
            else if (power < Normal) Burst.Play(parent, at, WeakColor, 8, 1.5f, 0.5f, 0.18f, 6f);
        }
    }
}
