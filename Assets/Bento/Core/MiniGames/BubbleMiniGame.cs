using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Bento.Core
{
    /// <summary>Laço de Bolhas: bichinhos fujões passeiam pela tela; tocar envolve cada uma numa bolha. Ninguém escapa.</summary>
    public sealed class BubbleMiniGame : MiniGame
    {
        private const int Cans = 6;
        private const float CanPx = 210f, SpeedPx = 130f;       // px/s na tela de referência
        private const float FloatPx = 320f, FloatSeconds = 0.9f;
        private const float EdgeX = 0.1f, EdgeBottom = 0.2f, EdgeTop = 0.82f;   // fração da área

        private sealed class Can
        {
            public RectTransform Body;
            public Vector2 Where, Speed;
            public float Caught = -1f;
        }

        private readonly List<Can> _cans = new List<Can>();

        /// <inheritdoc/>
        protected override string VoiceLine => "minigame_bolhas";
        /// <inheritdoc/>
        protected override int Goal => Cans;

        /// <inheritdoc/>
        protected override void Build()
        {
            var mid = new Vector2(0.5f, 0.5f);
            for (var i = 0; i < Cans; i++)
            {
                // Duas fileiras para começar separadas; cada uma anda para um lado.
                var where = new Vector2(0.2f + 0.3f * (i % 3), i < 3 ? 0.62f : 0.36f);
                var face = UiKit.Picture("Can", Area, Icons.Get("villain"), mid, mid, Vector2.zero, Vector2.one * CanPx);
                var angle = (37f + i * 61f) * Mathf.Deg2Rad;
                var can = new Can { Body = face.rectTransform, Where = where, Speed = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SpeedPx };
                _cans.Add(can);
                Place(can);
                Touch(face.gameObject, () => Catch(can));
            }
        }

        private void Catch(Can can)
        {
            if (can.Caught >= 0f) return;
            can.Caught = 0f;
            Retire(can.Body.gameObject);
            var mid = new Vector2(0.5f, 0.5f);
            var bubble = UiKit.Picture("Bubble", can.Body, Icons.Get("bubble"), mid, mid, Vector2.zero, Vector2.one * CanPx * 1.35f);
            bubble.raycastTarget = false;
            Hit(Cue.BubbleCatch);
        }

        /// <inheritdoc/>
        protected override void Step(float seconds)
        {
            var area = Area.rect.size;
            foreach (var can in _cans)
            {
                if (can.Caught >= 0f)
                {
                    if (can.Caught >= FloatSeconds) continue;
                    can.Caught += seconds;
                    can.Body.anchoredPosition += Vector2.up * (FloatPx * seconds);
                    var k = Mathf.Clamp01(can.Caught / FloatSeconds);
                    can.Body.localScale = Vector3.one * (1f - k);
                    continue;
                }
                if (area.x <= 0f || area.y <= 0f) continue;
                can.Where += new Vector2(can.Speed.x / area.x, can.Speed.y / area.y) * seconds;
                if (can.Where.x < EdgeX || can.Where.x > 1f - EdgeX) can.Speed.x = can.Where.x < EdgeX ? Mathf.Abs(can.Speed.x) : -Mathf.Abs(can.Speed.x);
                if (can.Where.y < EdgeBottom || can.Where.y > EdgeTop) can.Speed.y = can.Where.y < EdgeBottom ? Mathf.Abs(can.Speed.y) : -Mathf.Abs(can.Speed.y);
                Place(can);
            }
        }

        private void Place(Can can) => can.Body.anchorMin = can.Body.anchorMax = can.Where;
    }
}
