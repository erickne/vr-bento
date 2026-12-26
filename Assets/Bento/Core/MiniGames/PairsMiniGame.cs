using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Pares da Nave: oito cartas, quatro peças; tocar em duas e achar as iguais. Sem limite de jogadas.</summary>
    public sealed class PairsMiniGame : MiniGame
    {
        private const float CardPx = 250f, GapPx = 36f, FaceScale = 0.7f;
        private const float WrongSeconds = 1.1f;   // tempo para olhar as duas antes de virarem
        private static readonly string[] Pieces = { "gear", "ship", "wing", "antenna" };
        private static readonly Color Down = new Color(0.25f, 0.35f, 0.75f), Up = Color.white, Found = new Color(0.45f, 0.9f, 0.65f);

        private sealed class Card
        {
            public Image Back, Face;
            public string Piece;
        }

        private Card _first, _second;
        private float _wait;

        /// <inheritdoc/>
        protected override string VoiceLine => "minigame_pares";
        /// <inheritdoc/>
        protected override int Goal => Pieces.Length;

        /// <inheritdoc/>
        protected override void Build()
        {
            var deck = new string[Pieces.Length * 2];
            for (var i = 0; i < deck.Length; i++) deck[i] = Pieces[i % Pieces.Length];
            for (var i = deck.Length - 1; i > 0; i--)
            {
                var j = Random.Range(0, i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            var mid = new Vector2(0.5f, 0.5f);
            for (var i = 0; i < deck.Length; i++)
            {
                var at = new Vector2((i % 4 - 1.5f) * (CardPx + GapPx), (i < 4 ? 0.5f : -0.5f) * (CardPx + GapPx));
                var card = new Card { Piece = deck[i], Back = MenuKit.Toy("Card", Area, Down, mid, mid, at, Vector2.one * CardPx) };
                card.Face = UiKit.Picture("Face", card.Back.transform, Icons.Get(deck[i]), mid, mid, Vector2.zero, Vector2.one * CardPx * FaceScale);
                card.Face.raycastTarget = false;
                card.Face.enabled = false;
                Touch(card.Back.gameObject, () => Flip(card));
            }
        }

        private void Flip(Card card)
        {
            if (_second != null || card.Face.enabled) return;
            Show(card, true, Up);
            if (_first == null) { _first = card; return; }
            if (_first.Piece != card.Piece) { _second = card; _wait = WrongSeconds; return; }
            Show(_first, true, Found);
            Show(card, true, Found);
            Retire(_first.Back.gameObject);
            Retire(card.Back.gameObject);
            _first = null;
            Hit(Cue.Collect);
        }

        /// <inheritdoc/>
        protected override void Step(float seconds)
        {
            if (_second == null) return;
            _wait -= seconds;
            if (_wait > 0f) return;
            Show(_first, false, Down);
            Show(_second, false, Down);
            _first = _second = null;
        }

        private static void Show(Card card, bool face, Color color)
        {
            card.Face.enabled = face;
            card.Back.color = color;
        }
    }
}
