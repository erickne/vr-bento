using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>Caixa de empurrar: andar contra ela (ou apertar usar perto) empurra a caixa uma casa (2 m), se couber.</summary>
    public sealed class PushCrate : UseObject
    {
        private const float Size = 1.4f;             // m de lado
        private const float Step = 2f;               // m por empurrão (uma casa)
        private const float SlideSeconds = 0.4f;     // s deslizando
        private const float ContactM = 0.6f;         // m além da face da caixa em que a criança "encosta"
        private const float PushHoldSeconds = 0.3f;  // s andando contra a caixa até ela se mexer
        private const float PushAim = 0.6f;          // quanto o comando precisa apontar para a caixa (cosseno)

        private Vector3 _from, _to;
        private float _slide = -1f;
        private BoxCollider _box;
        private readonly Collider[] _hits = new Collider[8];
        private float _leaning;                      // s que a criança já anda contra a caixa

        /// <summary>Quantas vezes já foi empurrada.</summary>
        public int Pushes { get; private set; }
        /// <summary>Verdadeiro enquanto desliza.</summary>
        public bool Sliding => _slide >= 0f;

        protected override float Reach => 1.9f;
        protected override float HintHeight => Size + 0.6f;
        protected override bool CanUse => !Sliding;

        protected override void Build(Params args)
        {
            Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, Size * 0.5f, 0f), Vector3.one * Size, ElementArt.Wood);
            foreach (var y in new[] { 0.08f, Size - 0.08f })
                Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, y, 0f), new Vector3(Size + 0.04f, 0.14f, Size + 0.04f), ElementArt.WoodDark);
            foreach (var side in new[] { -1f, 1f })
            {
                var brace = Art.Part(PrimitiveType.Cube, transform, new Vector3(0f, Size * 0.5f, side * (Size * 0.5f + 0.01f)), new Vector3(Size * 1.25f, 0.14f, 0.04f), ElementArt.WoodDark);
                brace.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            _box = gameObject.AddComponent<BoxCollider>();
            _box.center = new Vector3(0f, Size * 0.5f, 0f);
            _box.size = Vector3.one * Size;
        }

        protected override void OnUse() => TryPush();

        // Criança encostada, andando para o lado da caixa: depois de um instante, ela anda.
        private void LeanPush()
        {
            if (Sliding || Player == null || Game.Input == null || Game.Camera == null) { _leaning = 0f; return; }
            var rel = transform.position - Player.Body.position;
            rel.y = 0f;
            var reach = Size * 0.5f + ContactM;
            var touching = Mathf.Abs(rel.x) < reach && Mathf.Abs(rel.z) < reach && Mathf.Abs(Player.Body.position.y - transform.position.y) < 0.8f;
            var move = Game.Input.Frame.Move;
            var forward = Game.Camera.PlanarForward;
            var right = Vector3.Cross(Vector3.up, forward);
            var wish = forward * move.y + right * move.x;
            var leaning = touching && wish.sqrMagnitude > 0.1f && rel.sqrMagnitude > 0.01f && Vector3.Dot(wish.normalized, rel.normalized) > PushAim;
            _leaning = leaning ? _leaning + Time.deltaTime : 0f;
            if (_leaning < PushHoldSeconds) return;
            _leaning = 0f;
            TryPush();
        }

        private void TryPush()
        {
            var away = transform.position - Player.Body.position;
            away.y = 0f;
            var dir = Mathf.Abs(away.x) > Mathf.Abs(away.z) ? new Vector3(Mathf.Sign(away.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(away.z));
            var target = transform.position + dir * Step;
            // Só anda se o lugar novo estiver livre (parede, outra caixa) e tiver chão embaixo.
            var center = target + Vector3.up * (Size * 0.5f + 0.05f);
            _box.enabled = false;
            Physics.SyncTransforms();
            var blocked = false;
            var count = Physics.OverlapBoxNonAlloc(center, Vector3.one * (Size * 0.45f), _hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            // A própria criança não conta como obstáculo (ela fica do outro lado, mas o colisor dela pode encostar).
            for (var i = 0; i < count && !blocked; i++) blocked = !_hits[i].transform.IsChildOf(Player.Body);
            var floor = Physics.Raycast(target + Vector3.up * 0.5f, Vector3.down, 1.2f);
            _box.enabled = true;
            if (blocked || !floor)
            {
                Game.Audio.Play(Cue.Land, transform.position, 0.5f);
                return;
            }
            _from = transform.position;
            _to = target;
            _slide = 0f;
            Pushes++;
            Game.Audio.Play(Cue.Rumble, transform.position, 0.35f);
        }

        protected override void Update()
        {
            base.Update();
            LeanPush();
            if (_slide < 0f) return;
            _slide += Time.deltaTime / SlideSeconds;
            transform.position = Vector3.Lerp(_from, _to, BiomeArt.Smooth(_slide));
            Physics.SyncTransforms();
            if (_slide < 1f) return;
            _slide = -1f;
            Burst.Play(transform.parent, transform.position, new Color(0.8f, 0.72f, 0.6f), 8, 1.5f, 0.4f, 0.14f, 4f, true);
        }
    }
}
