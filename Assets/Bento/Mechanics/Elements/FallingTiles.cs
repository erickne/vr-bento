using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Fileira de lajotas (+z local): pisou, a lajota treme, cai logo depois e volta subindo após alguns segundos.
    /// Correr faz elas caírem uma atrás da outra, logo atrás da criança.
    /// </summary>
    public sealed class FallingTiles : MechanicBehaviour
    {
        private const float Thickness = 0.35f;       // m da lajota
        private const float Gap = 0.12f;             // m de fresta entre lajotas
        private const float FallGravity = 18f;       // m/s² da queda
        private const float FallMeters = 9f;         // m que cai antes de sumir
        private const float RiseSeconds = 0.7f;      // s subindo de volta
        private const float ShakeMeters = 0.05f;     // m de tremor
        private const float OnAbove = 0.35f;         // m acima do topo que contam como "em cima"

        private static readonly Color Top = new Color(0.72f, 0.62f, 0.5f);
        private static readonly Color Side = new Color(0.52f, 0.43f, 0.35f);
        private static readonly Color Crack = new Color(0.32f, 0.26f, 0.22f);

        private sealed class Tile
        {
            public Transform Root;
            public BoxCollider Box;
            public GameObject Cracks;
            public float Timer;
            public float Speed;
            public float Drop;
            public int State;                        // 0 parada, 1 tremendo, 2 caindo, 3 fora, 4 subindo
        }

        private Tile[] _tiles;
        private float _w = 2f, _delay = 0.6f, _respawn = 3f;

        /// <summary>Quantas lajotas.</summary>
        public int Count => _tiles.Length;
        /// <summary>A lajota i está tremendo?</summary>
        public bool Shaking(int i) => _tiles[i].State == 1;
        /// <summary>A lajota i caiu (sem chão)?</summary>
        public bool Fallen(int i) => _tiles[i].State == 2 || _tiles[i].State == 3;
        /// <summary>O colisor da lajota i está ligado?</summary>
        public bool Solid(int i) => _tiles[i].Box.enabled;

        protected override void OnInit(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 6), 1, 20);
            _w = Mathf.Clamp(args.GetFloat("w", 2f), 0.8f, 4f);
            _delay = Mathf.Max(0.4f, args.GetFloat("delay", 0.6f));
            _respawn = Mathf.Max(1f, args.GetFloat("respawn", 3f));
            _tiles = new Tile[n];
            for (var i = 0; i < n; i++)
            {
                var root = new GameObject("Tile" + i).transform;
                root.SetParent(transform, false);
                root.localPosition = new Vector3(0f, 0f, i * _w + _w * 0.5f);
                var size = _w - Gap;
                if (Vida.On)
                {
                    // Lajota macia: corpo chanfrado e tampo de beira redonda (pedra gasta de tanto pisar).
                    Art.Soft(RoundMesh.SoftBox(new Vector3(size, Thickness - 0.06f, size), 0.06f, 1), root, new Vector3(0f, -Thickness * 0.5f - 0.03f, 0f), Side);
                    Art.Soft(RoundMesh.SoftBox(new Vector3(size, 0.06f, size), 0.028f), root, new Vector3(0f, -0.03f, 0f), Top);
                }
                else
                {
                    Art.Part(PrimitiveType.Cube, root, new Vector3(0f, -Thickness * 0.5f - 0.03f, 0f), new Vector3(size, Thickness - 0.06f, size), Side);
                    Art.Part(PrimitiveType.Cube, root, new Vector3(0f, -0.03f, 0f), new Vector3(size, 0.06f, size), Top);
                }
                // Rachaduras: aparecem quando treme (aviso).
                var cracks = new GameObject("Cracks");
                cracks.transform.SetParent(root, false);
                for (var k = 0; k < 3; k++)
                {
                    var c = Art.Part(PrimitiveType.Cube, cracks.transform, new Vector3((k - 1) * size * 0.22f, 0.005f, (k % 2 - 0.5f) * size * 0.2f),
                        new Vector3(size * 0.5f, 0.012f, 0.05f), Crack);
                    c.transform.localRotation = Quaternion.Euler(0f, 25f + k * 55f, 0f);
                }
                cracks.SetActive(false);
                var box = root.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, -Thickness * 0.5f, 0f);
                box.size = new Vector3(size, Thickness, size);
                _tiles[i] = new Tile { Root = root, Box = box, Cracks = cracks };
            }
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            for (var i = 0; i < _tiles.Length; i++)
            {
                var tile = _tiles[i];
                var home = new Vector3(0f, 0f, i * _w + _w * 0.5f);
                switch (tile.State)
                {
                    case 0:
                        if (On(home))
                        {
                            tile.State = 1; tile.Timer = 0f; tile.Cracks.SetActive(true);
                            Game.Audio.Play(Cue.Crack, transform.TransformPoint(home), 0.5f);
                        }
                        break;
                    case 1:
                        tile.Timer += dt;
                        var amp = ShakeMeters * (0.5f + tile.Timer / _delay);
                        tile.Root.localPosition = home + new Vector3(Mathf.Sin(Time.time * 80f + i) * amp, 0f, Mathf.Cos(Time.time * 71f + i) * amp);
                        if (tile.Timer >= _delay)
                        {
                            tile.State = 2; tile.Timer = 0f; tile.Speed = 0f; tile.Drop = 0f; tile.Box.enabled = false;
                            Game.Audio.Play(Cue.Rumble, transform.TransformPoint(home), 0.4f);
                            Burst.Play(transform, transform.TransformPoint(home), Side, 8, 2f, 0.5f, 0.16f, 9f, true);
                        }
                        break;
                    case 2:
                        tile.Timer += dt;
                        tile.Speed += FallGravity * dt;
                        tile.Drop += tile.Speed * dt;
                        tile.Root.localPosition = home + Vector3.down * tile.Drop;
                        tile.Root.localRotation = Quaternion.Euler(tile.Drop * 6f, 0f, tile.Drop * (i % 2 == 0 ? 4f : -4f));
                        if (tile.Drop >= FallMeters) { tile.State = 3; tile.Root.gameObject.SetActive(false); }
                        if (tile.Timer >= _respawn) Rise(tile);
                        break;
                    case 3:
                        tile.Timer += dt;
                        if (tile.Timer >= _respawn) Rise(tile);
                        break;
                    case 4:
                        tile.Timer += dt;
                        var f = BiomeArt.Smooth(tile.Timer / RiseSeconds);
                        tile.Root.localPosition = home + Vector3.down * (1f - f) * 1.5f;
                        tile.Root.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, f);
                        if (tile.Timer >= RiseSeconds && !On(home))
                        {
                            tile.State = 0; tile.Root.localPosition = home; tile.Root.localScale = Vector3.one; tile.Box.enabled = true;
                        }
                        break;
                }
            }
        }

        private void Rise(Tile tile)
        {
            tile.State = 4;
            tile.Timer = 0f;
            tile.Root.gameObject.SetActive(true);
            tile.Root.localRotation = Quaternion.identity;
            tile.Cracks.SetActive(false);
        }

        private bool On(Vector3 home)
        {
            if (Player == null) return false;
            var local = transform.InverseTransformPoint(Player.Body.position) - home;
            var half = _w * 0.5f;
            return Mathf.Abs(local.x) <= half && Mathf.Abs(local.z) <= half && local.y >= -0.2f && local.y <= OnAbove;
        }
    }
}
