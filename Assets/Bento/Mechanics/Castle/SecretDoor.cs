using System;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Passagem secreta: um pedaço de parede igual aos outros que desliza para o lado quando a criança encosta (ou com um sinal).
    /// A parede corre ao longo de x local; passa-se de -z para +z. Args: w (vão, m), h (m), span (parede em volta, m; 0 = sem),
    /// signal, touch=1, look.
    /// </summary>
    public class SecretDoor : CastlePiece
    {
        /// <summary>Distância da face em que encostar abre, em metros.</summary>
        public const float TouchM = 1.2f;
        protected const float OpenSeconds = 1.4f;
        protected const float ThickM = 0.5f;

        protected Transform Panel;
        protected float Open;     // 0 fechada, 1 aberta
        protected float W, H;
        private bool _opening, _touch;
        private string _signal;
        private IDisposable _sub;

        /// <summary>Terminou de abrir.</summary>
        public bool IsOpen => Open >= 1f;

        protected override void Make(Params args)
        {
            W = Mathf.Max(1.2f, args.GetFloat("w", 1.8f));
            H = Mathf.Max(2.2f, args.GetFloat("h", 2.8f));
            var span = Mathf.Max(0f, args.GetFloat("span", 6f));
            _touch = args.GetBool("touch", true);
            _signal = args.GetString("signal", "");
            var wallH = H + 1f;
            if (span > W)
            {
                var side = (span - W) * 0.5f;
                Site.Block(new Vector3(-(W + side) * 0.5f, wallH * 0.5f, 0f), new Vector3(side, wallH, ThickM), Style.Wall);
                Site.Block(new Vector3((W + side) * 0.5f, wallH * 0.5f, 0f), new Vector3(side, wallH, ThickM), Style.Wall);
                Site.Block(new Vector3(0f, (wallH + H) * 0.5f, 0f), new Vector3(W, wallH - H, ThickM), Style.Wall);
            }
            Panel = new GameObject("Panel").transform;
            Panel.SetParent(transform, false);
            BuildPanel();
            var body = Panel.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            Site.Colliders++;
            // Sozinha, a parede falsa anota o chão da frente; dentro de outra construção, o chão é o dela.
            if (transform.parent == null || transform.parent.GetComponentInParent<CastlePiece>() == null)
                Site.Pad(new Vector3(0f, 0.02f, -1.2f), W, 1.6f, "secretfront");
            Site.Link(new Vector3(0f, 0f, -0.9f), new Vector3(0f, 0f, 0.9f), true, "secret", "touch");
            Site.Walk(new Vector3(0f, 0f, -2f));
            Site.Walk(new Vector3(0f, 0f, -0.6f));
            Site.Walk(new Vector3(0f, 0f, 2f));
            _sub = Game.Events.Subscribe<Signal>(s =>
            {
                if (_signal.Length > 0 && string.Equals(s.Name, _signal, StringComparison.OrdinalIgnoreCase)) _opening = true;
            });
        }

        /// <summary>Monta a folha que se mexe (com colisor).</summary>
        protected virtual void BuildPanel()
        {
            // Mesma pedra da parede, com uma rachadura quase invisível: quem olha bem desconfia.
            Art.Part(PrimitiveType.Cube, Panel, new Vector3(0f, H * 0.5f, 0f), new Vector3(W, H, ThickM), Style.Vary(Style.Wall, 0.25f));
            Art.Part(PrimitiveType.Cube, Panel, new Vector3(W * 0.2f, H * 0.45f, -ThickM * 0.5f - 0.01f), new Vector3(0.05f, H * 0.7f, 0.02f), Style.Trim);
            Art.Part(PrimitiveType.Cube, Panel, new Vector3(-W * 0.25f, H * 0.7f, -ThickM * 0.5f - 0.01f), new Vector3(0.3f, 0.3f, 0.03f), Style.Trim);
            var box = Panel.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, H * 0.5f, 0f);
            box.size = new Vector3(W, H, ThickM);
        }

        /// <summary>Põe a folha na posição de aberta t (0 a 1).</summary>
        protected virtual void Pose(float t) => Panel.localPosition = new Vector3(-W * 1.02f * Mathf.SmoothStep(0f, 1f, t), 0f, ThickM * 0.6f * Mathf.Clamp01(t * 4f));

        private void Update()
        {
            if (!_opening && _touch && Player != null)
            {
                var local = transform.InverseTransformPoint(Player.Body.position);
                if (Mathf.Abs(local.x) < W * 0.5f + 0.2f && Mathf.Abs(local.z) < TouchM + ThickM * 0.5f && local.y > -0.5f && local.y < H) _opening = true;
            }
            if (!_opening || Open >= 1f) return;
            if (Open <= 0f) Game.Audio.Play(Cue.Door, transform.position, 0.7f);
            Open = Mathf.MoveTowards(Open, 1f, Time.deltaTime / OpenSeconds);
            Pose(Open);
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
