using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Lições sem texto de todos os itens do cinto (cartão 111), numa tabela só: item, três ícones (item → em quem age →
    /// resultado) e a situação que torna o item útil. O Bipe mostra a sequência ao pegar o item e, uma vez, quando a
    /// situação aparece pela primeira vez; para quando a criança usa o item de verdade. O botão de usar pulsa enquanto
    /// a situação vale. No save: "tip:item" (lição de pegar) e "tip:itemuse" (já usou direito).
    /// </summary>
    public sealed class ItemLessons : MonoBehaviour
    {
        /// <summary>Situação em que o item serve.</summary>
        public enum Near { None, Villain, Guarded, Falling }

        /// <summary>Uma linha da tabela.</summary>
        public sealed class Lesson
        {
            public readonly string Item;
            public readonly string[] Icons;
            public readonly Near Situation;
            public readonly float RangeM;

            public Lesson(string item, string a, string b, string c, Near situation, float rangeM)
            {
                Item = item; Icons = new[] { a, b, c }; Situation = situation; RangeM = rangeM;
            }
        }

        /// <summary>Prefixo do sinal que manda o Bipe mostrar a lição ("lesson:item").</summary>
        public const string SignalPrefix = "lesson:";
        /// <summary>Sinais que pulsam o botão de usar.</summary>
        public const string PulseOn = "usepulse:1", PulseOff = "usepulse:0";

        private const float ScanEveryS = 0.25f;
        private const float LessonRangeM = 12f;           // a lição reaparece quando a situação chega a esta distância
        private const float FallingMps = -1.5f;           // caindo mais rápido que isto conta como "caindo"

        // O jetpack fica de fora: ele já tem a dica própria dele (JetpackTool.TipKind).
        private static readonly Lesson[] Table =
        {
            new Lesson(MagnetTool.Name,       "magnet",      "shield",  "springboots", Near.Guarded,  10f),
            new Lesson(IceRayTool.Name,       "icegun",      "villain", "check",       Near.Villain,  IceRayTool.RangeM),
            new Lesson(BoomerangTool.Name,    "boomerang",   "villain", "star",        Near.Villain,  14f),
            new Lesson(PaintTool.Name,        "paint",       "villain", "eye",         Near.Villain,  14f),
            new Lesson(BlowerTool.Name,       "blower",      "villain", "wing",        Near.Villain,  BlowerTool.RangeM),
            new Lesson(SpringBootsTool.Name,  "springboots", "jump",    "flag",        Near.None,     0f),
            new Lesson(UmbrellaTool.Name,     "umbrella",    "jump",    "wing",        Near.Falling,  0f),
            new Lesson(LanternTool.Name,      "lantern",     "villain", "speed",       Near.Villain,  LanternTool.ScareRadiusM),
            new Lesson(ShieldTool.Name,       "shield",      "villain", "check",       Near.Villain,  8f),
            new Lesson(SkateTool.Name,        "skate",       "speed",   "flag",        Near.None,     0f),
        };

        private GameContext _game;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly List<Component> _scan = new List<Component>();
        private readonly HashSet<string> _shownNear = new HashSet<string>();
        private float _scanT;
        private bool _pulsing;

        /// <summary>O botão de usar está pulsando (a situação do item na mão vale e ele está pronto).</summary>
        public bool Pulsing => _pulsing;

        /// <summary>A linha da tabela do item (nulo se ele não tem lição).</summary>
        public static Lesson Find(string item)
        {
            foreach (var l in Table) if (l.Item == item) return l;
            return null;
        }

        /// <summary>Os três ícones da lição do item (nulo se não tem).</summary>
        public static string[] IconsOf(string item) => Find(item)?.Icons;

        /// <summary>Liga as lições à partida (o ToyBelt chama).</summary>
        public static ItemLessons Attach(GameContext game, Transform parent)
        {
            var go = new GameObject("ItemLessons");
            go.transform.SetParent(parent, false);
            var lessons = go.AddComponent<ItemLessons>();
            lessons._game = game;
            lessons._subs.Add(game.Events.Subscribe<ItemGranted>(lessons.OnGranted));
            lessons._subs.Add(game.Events.Subscribe<ToolUsed>(lessons.OnUsed));
            return lessons;
        }

        private void OnDestroy() { foreach (var s in _subs) s.Dispose(); }

        private void OnGranted(ItemGranted e)
        {
            if (Find(e.Item) != null) Show(e.Item, "tip:" + e.Item);
        }

        // Usou com a situação valendo (ou o item não tem situação): aprendeu, a lição não volta.
        private void OnUsed(ToolUsed e)
        {
            var l = Find(e.Tool);
            if (l == null || _game.Inventory == null || !Holds(l, l.RangeM)) return;
            var key = "tip:" + l.Item + "use";
            if (_game.Inventory.Get(key) == 0) _game.Inventory.Add(key, 1);
        }

        private void Show(string item, string tipKey)
        {
            if (_game.Inventory != null && tipKey != null)
            {
                if (_game.Inventory.Get(tipKey) != 0) return;
                _game.Inventory.Add(tipKey, 1);
            }
            _game.Events.Publish(new Signal { Name = SignalPrefix + item });
        }

        private void Update()
        {
            if (_game?.Player == null || _game.Items == null) return;
            _scanT -= Time.deltaTime;
            if (_scanT > 0f) return;
            _scanT = ScanEveryS;

            var active = Find(_game.Items.Active);
            var pulse = active != null && active.Situation != Near.None && Holds(active, active.RangeM) && RechargeLeft(active.Item) <= 0f;
            if (pulse != _pulsing)
            {
                _pulsing = pulse;
                _game.Events.Publish(new Signal { Name = pulse ? PulseOn : PulseOff });
            }

            // Barra de ferramentas (cartão 112): cada ferramenta da barra brilha quando a situação dela vale e ela está pronta.
            // O jogo só mostra: quem escolhe a ferramenta é sempre a criança.
            if (_game.Items.Mode != BarMode.Free)
                foreach (var item in _game.Items.BarItems())
                {
                    var lesson = Find(item);
                    var useful = lesson != null && lesson.Situation != Near.None && Holds(lesson, lesson.RangeM) && RechargeLeft(item) <= 0f;
                    _game.Items.SetUseful(item, useful);
                }

            // Primeira vez que a situação aparece com o item no cinto e ainda sem usar: a lição volta uma vez.
            foreach (var l in Table)
            {
                if (l.Situation == Near.None || _shownNear.Contains(l.Item) || !_game.Items.Owns(l.Item)) continue;
                if (_game.Inventory != null && _game.Inventory.Get("tip:" + l.Item + "use") != 0) continue;
                if (!Holds(l, Mathf.Max(l.RangeM, LessonRangeM))) continue;
                _shownNear.Add(l.Item);
                Show(l.Item, null);
                return;
            }
        }

        private float RechargeLeft(string item)
        {
            // As armas são irmãs deste componente, debaixo do mesmo pai.
            var home = transform.parent;
            if (home == null) return 0f;
            foreach (var t in home.GetComponentsInChildren<ToyTool>(true))
                if (t.Item == item) return t.RechargeLeft;
            var umbrella = home.GetComponentInChildren<UmbrellaTool>(true);
            return item == UmbrellaTool.Name && umbrella != null && umbrella.Left <= 0f ? 1f : 0f;
        }

        // A situação do item vale agora? Sem situação (botas, skate) vale sempre.
        private bool Holds(Lesson l, float rangeM)
        {
            var player = _game.Player;
            switch (l.Situation)
            {
                case Near.Falling:
                    return !player.Grounded && player.Velocity.y < FallingMps;
                case Near.Villain:
                case Near.Guarded:
                    foreach (var t in ToyTargets.All(_game, _scan))
                    {
                        if (!(t is Villain || t is IToyTarget)) continue;
                        if (l.Situation == Near.Guarded && !(t is Baddie b && b.MagnetCanStrip)) continue;
                        if ((ToyTargets.CenterOf(t) - player.Center).sqrMagnitude <= rangeM * rangeM) return true;
                    }
                    return false;
                default:
                    return true;
            }
        }
    }
}
