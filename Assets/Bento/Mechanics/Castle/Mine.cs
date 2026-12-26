using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Mina: boca no morro com torre de roldana que gira do lado de fora; trilhos que entram até o fundo, com um carrinho em
    /// que a criança sobe e vai e volta sozinho; escoras de madeira, lanternas, pepitas que brilham; elevador e escada de mão
    /// até a galeria de cima, com o baú. Dentro, escuro de caverna. Entrada em -z.
    /// Args: size=small|medium|large (fundo 16, 20 ou 26 m), look (padrão rock).
    /// </summary>
    public sealed class Mine : CastlePiece
    {
        /// <summary>Altura da galeria de cima, em metros.</summary>
        public const float GalleryM = 4.5f;
        /// <summary>Velocidade do carrinho, em m/s.</summary>
        public const float CartMps = 2.2f;
        /// <summary>Tempo com a criança em cima antes de o carrinho andar, em segundos.</summary>
        public const float CartWaitSeconds = 0.8f;
        private const float WidthM = 14f;
        private const float HeightM = 8.5f;
        private const float RailX = 0f;           // linha dos trilhos (passa no meio da boca)
        private const float CartFloorM = 0.3f;    // altura do fundo do carrinho (um degrau)
        private const float CartLenM = 1.8f;
        private const float CartWM = 1.4f;

        private Transform _cart;
        private float _from, _to, _pos, _wait;
        private int _dir = 1;
        private bool _moving;

        /// <summary>Posição do carrinho ao longo dos trilhos (z local).</summary>
        public float CartZ => _pos;
        /// <summary>Ponto de parada de fora (z local).</summary>
        public float OutsideStop => _from;
        /// <summary>Ponto de parada do fundo (z local).</summary>
        public float InsideStop => _to;

        protected override string DefaultLook => "rock";

        protected override void Make(Params args)
        {
            var size = args.GetString("size", "medium").Trim().ToLowerInvariant();
            var d = size == "large" ? 26f : size == "small" ? 16f : 20f;
            var hd = d * 0.5f;
            Child<CavePart>("Shell", new Vector3(0f, 0f, hd), 0f,
                $"kind=plain;w={CastleKit.F(WidthM)};d={CastleKit.F(d)};h={CastleKit.F(HeightM)};open=s;music=cave;look={Style.Name}");
            var inner = WidthM * 0.5f - CavePart.RockM * 0.5f;

            // Escoras: pares de postes com viga a cada 3 m, longe dos trilhos e do elevador.
            for (var z = 2f; z < d - 1f; z += 3f)
                foreach (var sx in new[] { -1f, 1f })
                {
                    Site.Block(new Vector3(sx * (inner - 0.3f), 2f, z), new Vector3(0.3f, 4f, 0.3f), Style.Wood);
                    Site.Block(new Vector3(sx * (inner - 1.2f), 3.9f, z), new Vector3(2f, 0.25f, 0.3f), Style.Wood, 0f);
                }
            for (var z = 3.5f; z < d - 1f; z += 4.5f)
                Lamp(new Vector3(-inner + 0.35f, 2.6f, z));
            for (var i = 0; i < 6; i++)   // pepitas de ouro na parede
            {
                var nug = new GameObject("Nugget").transform;
                nug.SetParent(Site.Live, false);
                nug.localPosition = new Vector3((i % 2 == 0 ? -1f : 1f) * (inner - 0.05f), 1f + (i % 3) * 0.9f, 3f + i * (d - 5f) / 6f);
                Art.Part(PrimitiveType.Sphere, nug, Vector3.zero, new Vector3(0.35f, 0.3f, 0.3f), new Color(1f, 0.82f, 0.25f));
                nug.gameObject.AddComponent<GlowSource>().As(GlowSource.LampTint, 0f).Radius = 2.5f;
            }

            // Trilhos de fora até o fundo, e o carrinho.
            _from = -5f; _to = d - 2.5f; _pos = _from;
            for (var z = _from - 1f; z < _to + 1.5f; z += 0.8f)
                Site.Cube(new Vector3(RailX, 0.05f, z), new Vector3(1.6f, 0.08f, 0.25f), Style.Wood);
            foreach (var sx in new[] { -0.55f, 0.55f })
                Site.Cube(new Vector3(RailX + sx, 0.12f, (_from + _to) * 0.5f), new Vector3(0.08f, 0.08f, _to - _from + 2.5f), Style.Metal);
            Site.Block(new Vector3(RailX, 0.4f, _to + 1.4f), new Vector3(1.6f, 0.8f, 0.3f), Style.Wood);   // batente do fim
            BuildCart();
            Site.Link(new Vector3(RailX, 0f, _from - 1.4f), new Vector3(RailX, 0f, _to - 1.4f), true, "cart");

            // Galeria de cima na metade do fundo, com elevador e escada de mão.
            var g = Site.Group("Gallery", Vector3.up * GalleryM);
            Site.See().Add(g, true);
            var gFrom = hd;
            var galleryW = WidthM - CavePart.RockM;
            CastleParts.Floor(Site, new Vector3(1.2f, GalleryM, (gFrom + d) * 0.5f - 0.25f), galleryW - 2.4f, d - gFrom - 0.5f, Style.Floor, g, "gallery");
            CastleParts.Rail(Site, new Vector3(-inner + 2.4f, GalleryM, gFrom), new Vector3(1.6f, GalleryM, gFrom), GalleryM, g, Style.Wood);
            CastleParts.Rail(Site, new Vector3(-inner + 2.4f, GalleryM, d - 0.5f), new Vector3(-inner + 2.4f, GalleryM, gFrom), GalleryM, g, Style.Wood);
            Child<Lift>("Lift", new Vector3(3.6f, 0f, gFrom - 1.35f), 180f, $"h={CastleKit.F(GalleryM)};look=wood");
            CastleParts.Ladder(Site, new Vector3(inner - 1f, 0f, gFrom - 0.05f), 0f, GalleryM);
            var chest = new GameObject("Chest").transform;
            chest.SetParent(Site.Live, false);
            chest.localPosition = new Vector3(2f, GalleryM, d - 2f);
            Art.Part(PrimitiveType.Cube, chest, Vector3.up * 0.3f, new Vector3(1f, 0.6f, 0.6f), new Color(0.55f, 0.33f, 0.15f));
            Art.Part(PrimitiveType.Cube, chest, Vector3.up * 0.65f, new Vector3(1.05f, 0.12f, 0.65f), new Color(1f, 0.8f, 0.25f));
            chest.gameObject.AddComponent<GlowSource>().As(GlowSource.LampTint, 0f).Radius = 4f;
            Site.Solid(new Vector3(2f, GalleryM + 0.35f, d - 2f), new Vector3(1f, 0.7f, 0.6f));

            Headframe(new Vector3(3.5f, 0f, -4.5f));
            Site.Cube(new Vector3(0f, 0.01f, -4.5f), new Vector3(WidthM, 0.02f, 8f), Style.Vary(Style.Floor, 0.5f));
            Site.Pad(new Vector3(0f, 0.02f, -4.6f), WidthM, 7.8f, "yard");
            Site.Walk(new Vector3(1.1f, 0f, -6f));
            Site.Walk(new Vector3(1.1f, 0f, 2f));
            Site.Walk(new Vector3(3.6f, 0f, gFrom - 3.6f));
        }

        private void Lamp(Vector3 at)
        {
            var lamp = new GameObject("Lantern").transform;
            lamp.SetParent(Site.Live, false);
            lamp.localPosition = at;
            Art.Part(PrimitiveType.Cube, lamp, Vector3.zero, new Vector3(0.26f, 0.4f, 0.26f), new Color(1f, 0.85f, 0.4f));
            Art.Part(PrimitiveType.Cube, lamp, new Vector3(0.2f, 0.25f, 0f), new Vector3(0.4f, 0.05f, 0.05f), Style.Metal);
            lamp.gameObject.AddComponent<GlowSource>().As(GlowSource.LampTint, 0.6f).Radius = 5.5f;
            var fire = new GameObject("Flame").transform;
            fire.SetParent(lamp, false);
            fire.gameObject.AddComponent<CastleFire>().Build(0.18f);
        }

        // Carrinho: fundo com colisor (um degrau de altura) e laterais só de desenho, para dar para subir de qualquer lado.
        private void BuildCart()
        {
            _cart = new GameObject("Cart").transform;
            _cart.SetParent(transform, false);
            _cart.localPosition = new Vector3(RailX, 0f, _pos);
            var ore = new Color(0.45f, 0.42f, 0.4f);
            Art.Part(PrimitiveType.Cube, _cart, Vector3.up * (CartFloorM - 0.1f), new Vector3(CartWM, 0.2f, CartLenM), Style.Metal);
            foreach (var sx in new[] { -1f, 1f })
                Art.Part(PrimitiveType.Cube, _cart, new Vector3(sx * CartWM * 0.5f, CartFloorM + 0.25f, 0f), new Vector3(0.08f, 0.5f, CartLenM), Style.Wood);
            Art.Part(PrimitiveType.Cube, _cart, new Vector3(0f, CartFloorM + 0.25f, CartLenM * 0.5f), new Vector3(CartWM, 0.5f, 0.08f), Style.Wood);
            foreach (var sz in new[] { -0.6f, 0.6f })
                foreach (var sx in new[] { -0.55f, 0.55f })
                    Art.Part(PrimitiveType.Cylinder, _cart, new Vector3(sx, 0.16f, sz), new Vector3(0.32f, 0.04f, 0.32f), ore).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var box = _cart.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * (CartFloorM - 0.1f);
            box.size = new Vector3(CartWM, 0.2f, CartLenM);
            _cart.gameObject.AddComponent<Rigidbody>().isKinematic = true;
            Site.Colliders++;
        }

        // Torre de roldana do lado de fora: quatro pernas, travessas e a roda que gira.
        private void Headframe(Vector3 at)
        {
            const float h = 7f;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    Site.Block(at + new Vector3(sx * 1.2f, h * 0.5f, sz * 1.2f), new Vector3(0.25f, h, 0.25f), Style.Wood);
            for (var y = 2f; y < h; y += 2.4f)
            {
                Site.Cube(at + new Vector3(0f, y, -1.2f), new Vector3(2.6f, 0.2f, 0.2f), Style.Wood);
                Site.Cube(at + new Vector3(0f, y, 1.2f), new Vector3(2.6f, 0.2f, 0.2f), Style.Wood);
            }
            var wheel = new GameObject("Wheel").transform;
            wheel.SetParent(Site.Live, false);
            wheel.localPosition = at + Vector3.up * (h + 0.6f);
            Art.Part(PrimitiveType.Cylinder, wheel, Vector3.zero, new Vector3(2.2f, 0.08f, 2.2f), Style.Metal).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (var i = 0; i < 3; i++)
                Art.Part(PrimitiveType.Cube, wheel, Vector3.zero, new Vector3(0.12f, 2.1f, 0.12f), Style.Wood).transform.localRotation = Quaternion.Euler(i * 60f, 0f, 0f);
            var spin = wheel.gameObject.AddComponent<CastleMotion>();
            spin.Axis = Vector3.right; spin.Speed = 45f;
            Site.Cube(at + new Vector3(0f, (h + 0.6f) * 0.5f, 0f), new Vector3(0.04f, h + 0.6f, 0.04f), Style.Trim);
        }

        private bool OnCart()
        {
            if (Player == null) return false;
            var p = transform.InverseTransformPoint(Player.Body.position);
            var c = _cart.localPosition;
            return Mathf.Abs(p.x - c.x) < CartWM * 0.5f + 0.1f && Mathf.Abs(p.z - c.z) < CartLenM * 0.5f + 0.1f
                && p.y > CartFloorM - 0.15f && p.y < CartFloorM + 0.45f;
        }

        private void Update()
        {
            if (_cart == null) return;
            var riding = OnCart();
            if (!_moving)
            {
                _wait = riding ? _wait + Time.deltaTime : 0f;
                if (_wait < CartWaitSeconds) return;
                _moving = true;
                _dir = _pos <= (_from + _to) * 0.5f ? 1 : -1;
            }
            var target = _dir > 0 ? _to : _from;
            var next = Mathf.MoveTowards(_pos, target, CartMps * Time.deltaTime);
            var delta = transform.TransformVector(new Vector3(0f, 0f, next - _pos));
            _pos = next;
            _cart.localPosition = new Vector3(RailX, 0f, _pos);
            if (riding && Player != null)
            {
                Player.Body.position += delta;
                Physics.SyncTransforms();
            }
            if (Mathf.Approximately(_pos, target)) { _moving = false; _wait = -1.5f; }
        }
    }
}
