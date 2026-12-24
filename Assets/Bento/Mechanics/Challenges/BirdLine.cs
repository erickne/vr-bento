using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Fila de passarões ("birdline"): n pássaros grandes e gordinhos parados no ar em fila ao longo de +z, batendo
    /// as asas e subindo e descendo devagar (vizinhos em contratempo). As costas são plataforma: pula-se de um para o
    /// outro. Cantam quando a criança chega perto. Embaixo de cada um, uma sombra mostra onde ele está.
    /// </summary>
    public sealed class BirdLine : Challenge
    {
        private const float BackSize = 1.5f;          // m das costas (onde se pisa)
        private const float FlapHz = 1.6f;            // batidas de asa por segundo
        private const float TweetSeconds = 2.5f;      // s entre cantos

        private static readonly Color[] Feathers =
        {
            new Color(0.4f, 0.7f, 1f), new Color(1f, 0.55f, 0.45f), new Color(0.55f, 0.85f, 0.45f), new Color(1f, 0.8f, 0.3f), new Color(0.8f, 0.55f, 0.95f),
        };
        private static readonly Color Beak = new Color(1f, 0.7f, 0.15f);

        private float _bob = 0.4f, _clock, _tweet;
        private Pad[] _birds;
        private Transform[][] _wings;
        private float[] _homeY;

        /// <summary>Posição (mundo) do pássaro i.</summary>
        public Vector3 Bird(int i) => _birds[i].T.position;

        protected override void Build(Params args)
        {
            var n = Mathf.Clamp(args.GetInt("n", 4), 1, 10);
            var gap = Mathf.Clamp(args.GetFloat("gap", 2.6f), 2f, 3.4f);
            var rise = Mathf.Clamp(args.GetFloat("rise", 0.3f), -0.8f, 0.8f);
            _bob = Mathf.Clamp(args.GetFloat("bob", 0.4f), 0f, 0.8f);
            _clock = args.GetFloat("offset", 0f);
            _birds = new Pad[n]; _wings = new Transform[n][]; _homeY = new float[n];
            for (var i = 0; i < n; i++)
            {
                _homeY[i] = rise * (i + 1);
                var pad = AddPad(transform, new Vector3(0f, _homeY[i], (i + 0.5f) * gap), new Vector3(BackSize, 0.4f, BackSize), true, "Bird" + i);
                var c = Feathers[i % Feathers.Length];
                var body = Art.Part(PrimitiveType.Sphere, pad.T, new Vector3(0f, -0.45f, 0f), new Vector3(BackSize * 1.1f, 0.9f, BackSize * 1.35f), c);
                body.name = "Body";
                Art.Part(PrimitiveType.Sphere, pad.T, new Vector3(0f, -0.62f, 0.15f), new Vector3(BackSize * 0.8f, 0.6f, BackSize * 0.9f), Color.Lerp(c, Color.white, 0.6f));
                // Cabeça de lado (+x): o pássaro voa de lado para o caminho, mostrando o perfil.
                var head = Art.Part(PrimitiveType.Sphere, pad.T, new Vector3(BackSize * 0.62f, -0.15f, 0f), Vector3.one * 0.62f, c).transform;
                Art.Part(PrimitiveType.Sphere, head, new Vector3(0.2f, 0.15f, 0.32f), Vector3.one * 0.22f, Color.white);
                Art.Part(PrimitiveType.Sphere, head, new Vector3(0.24f, 0.17f, 0.4f), Vector3.one * 0.1f, Color.black);
                Art.Part(PrimitiveType.Sphere, head, new Vector3(0.2f, 0.15f, -0.32f), Vector3.one * 0.22f, Color.white);
                Art.Part(PrimitiveType.Sphere, head, new Vector3(0.24f, 0.17f, -0.4f), Vector3.one * 0.1f, Color.black);
                var beak = Art.Cone(head, new Vector3(0.38f, -0.02f, 0f), new Vector3(0.22f, 0.3f, 0.22f), Beak);
                beak.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                var tail = Art.Cone(pad.T, new Vector3(-BackSize * 0.6f, -0.3f, 0f), new Vector3(0.5f, 0.5f, 0.35f), Color.Lerp(c, Color.black, 0.2f));
                tail.transform.localRotation = Quaternion.Euler(0f, 0f, 70f);
                _wings[i] = new Transform[2];
                for (var s = 0; s < 2; s++)
                {
                    var wing = new GameObject("Wing").transform;
                    wing.SetParent(pad.T, false);
                    wing.localPosition = new Vector3(0f, -0.3f, (s * 2 - 1) * BackSize * 0.55f);
                    Art.Part(PrimitiveType.Sphere, wing, new Vector3(0f, 0f, (s * 2 - 1) * 0.6f), new Vector3(0.9f, 0.12f, 1.3f), Color.Lerp(c, Color.black, 0.15f));
                    _wings[i][s] = wing;
                }
                Shadow(pad.T, 0.8f);
                _birds[i] = pad;
            }
            Pose();
        }

        protected override void Tick(float dt)
        {
            _clock += dt;
            Pose();
            _tweet -= dt;
            if (_tweet <= 0f && PlayerWithin(_birds[0].T.position, 8f))
            {
                _tweet = TweetSeconds;
                Sound(Cue.Tweet, _birds[Random.Range(0, _birds.Length)].T.position, 0.35f);
            }
        }

        private void Pose()
        {
            for (var i = 0; i < _birds.Length; i++)
            {
                var t = _birds[i].T;
                var p = t.localPosition;
                p.y = _homeY[i] + Mathf.Sin(_clock * 1.3f + i * Mathf.PI) * _bob;
                t.localPosition = p;
                var flap = Mathf.Sin((_clock * FlapHz + i * 0.3f) * Mathf.PI * 2f) * 35f;
                _wings[i][0].localRotation = Quaternion.Euler(flap, 0f, 0f);
                _wings[i][1].localRotation = Quaternion.Euler(-flap, 0f, 0f);
            }
        }
    }
}
