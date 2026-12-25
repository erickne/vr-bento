using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Roda que gira em volta do eixo x local e leva plataformas sempre retas (roda-d'água, moinho). Quem está em cima
    /// de uma plataforma vai junto. Com signal= fica parada até o sinal chegar.
    /// </summary>
    public abstract class Wheel : MechanicBehaviour
    {
        private const float PlatformW = 2f;          // m de largura (x)
        private const float PlatformD = 1.4f;        // m de fundura (z)
        private const float PlatformT = 0.3f;        // m de espessura
        private const float CarryAbove = 0.35f;      // m acima do topo que contam como "em cima"
        private const float StartSeconds = 1.2f;     // s acelerando quando o sinal chega

        private float _radius = 4f, _rpm = 3f, _angle, _speed;
        private Transform _spin;
        private Transform[] _platforms;
        private System.IDisposable _sub;

        /// <summary>Verdadeiro enquanto gira.</summary>
        public bool Turning { get; private set; }
        /// <summary>Raio da roda em metros.</summary>
        protected float Radius => _radius;
        /// <summary>Peça que gira (os enfeites da roda vão nela).</summary>
        protected Transform Spin => _spin;
        /// <summary>Quantas plataformas.</summary>
        public int Count => _platforms.Length;
        /// <summary>Posição (mundo) do topo da plataforma i.</summary>
        public Vector3 PlatformTop(int i) => _platforms[i].position;

        /// <summary>Desenha a roda (aros, pás, velas) dentro de Spin.</summary>
        protected abstract void Decorate();
        /// <summary>Cor das plataformas.</summary>
        protected abstract Color PlatformColor { get; }

        protected override void OnInit(Params args)
        {
            _radius = Mathf.Clamp(args.GetFloat("r", 4f), 2f, 10f);
            _rpm = args.GetFloat("rpm", 3f);
            var n = Mathf.Clamp(args.GetInt("n", 4), 2, 8);
            var signal = args.GetString("signal", "");
            // Eixo no alto: o ponto da peça fica no chão, embaixo do centro da roda.
            _spin = new GameObject("Spin").transform;
            _spin.SetParent(transform, false);
            _spin.localPosition = new Vector3(0f, _radius + PlatformT + 0.6f, 0f);
            foreach (var side in new[] { -1f, 1f })
            {
                var leg = Art.Part(PrimitiveType.Cube, transform, new Vector3(side * (PlatformW * 0.5f + 0.6f), _spin.localPosition.y * 0.5f, 0f), new Vector3(0.35f, _spin.localPosition.y, 0.5f), ElementArt.StoneDark);
                leg.AddComponent<BoxCollider>();
                if (!Vida.On) continue;
                // Perna macia: o colisor fica na peça de antes (sem desenho) e a pedra de quina redonda entra ao lado.
                PecaMesh.Bare(leg);
                Art.Soft(RoundMesh.SoftBox(new Vector3(0.35f, _spin.localPosition.y, 0.5f), 0.09f), transform, leg.transform.localPosition, ElementArt.StoneDark);
            }
            Decorate();
            _platforms = new Transform[n];
            for (var i = 0; i < n; i++)
            {
                var p = new GameObject("Platform" + i).transform;
                p.SetParent(transform, false);
                if (Vida.On)
                {
                    // Plataforma de quina redonda que afunda um tiquinho quando a criança pisa (só o desenho).
                    var visual = new GameObject("Visual").transform;
                    visual.SetParent(p, false);
                    Art.Soft(RoundMesh.SoftBox(new Vector3(PlatformW, PlatformT, PlatformD), 0.08f), visual, new Vector3(0f, -PlatformT * 0.5f, 0f), PlatformColor);
                    Art.Soft(RoundMesh.SoftBox(new Vector3(PlatformW * 0.3f, 0.1f, 0.3f), 0.04f, 1), visual, new Vector3(0f, -PlatformT - 0.05f, 0f), ElementArt.Iron);
                    Pisada.Watch(visual, Game, Vector3.zero, new Vector2(PlatformW * 0.5f, PlatformD * 0.5f));
                }
                else
                {
                    Art.Part(PrimitiveType.Cube, p, new Vector3(0f, -PlatformT * 0.5f, 0f), new Vector3(PlatformW, PlatformT, PlatformD), PlatformColor);
                    Art.Part(PrimitiveType.Cube, p, new Vector3(0f, -PlatformT - 0.05f, 0f), new Vector3(PlatformW * 0.3f, 0.1f, 0.3f), ElementArt.Iron);
                }
                var box = p.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, -PlatformT * 0.5f, 0f);
                box.size = new Vector3(PlatformW, PlatformT, PlatformD);
                _platforms[i] = p;
            }
            Turning = string.IsNullOrEmpty(signal);
            _speed = Turning ? 1f : 0f;
            if (!Turning)
                _sub = Game.Events.Subscribe<Signal>(e =>
                {
                    if (Turning || !ElementArt.Is(e, signal)) return;
                    Turning = true;
                    Game.Audio.Play(Cue.Clank, transform.position);
                });
            Place();
        }

        private void Update()
        {
            _speed = Mathf.MoveTowards(_speed, Turning ? 1f : 0f, Time.deltaTime / StartSeconds);
            if (_speed <= 0f) return;
            // Só a plataforma de quem está em cima importa: guarda onde ela estava, sem criar lista a cada quadro.
            var rider = Riding();
            var before = rider >= 0 ? _platforms[rider].position : Vector3.zero;
            _angle += _rpm * 6f * _speed * Time.deltaTime; // 1 rpm = 6 graus por segundo
            Place();
            if (rider < 0) return;
            Player.Body.position += _platforms[rider].position - before;
            Physics.SyncTransforms(); // o CharacterController lê a posição do transform
        }

        private void Place()
        {
            _spin.localRotation = Quaternion.Euler(_angle, 0f, 0f);
            for (var i = 0; i < _platforms.Length; i++)
            {
                var a = (_angle + i * 360f / _platforms.Length) * Mathf.Deg2Rad;
                // Pendura na ponta: a plataforma fica embaixo do ponto da roda, sempre reta.
                _platforms[i].localPosition = _spin.localPosition + new Vector3(0f, Mathf.Cos(a) * _radius - 0.25f, -Mathf.Sin(a) * _radius);
            }
        }

        private int Riding()
        {
            if (Player == null || !Player.Grounded) return -1;
            for (var i = 0; i < _platforms.Length; i++)
            {
                var local = _platforms[i].InverseTransformPoint(Player.Body.position);
                if (Mathf.Abs(local.x) <= PlatformW * 0.5f && Mathf.Abs(local.z) <= PlatformD * 0.5f && local.y >= -0.1f && local.y <= CarryAbove) return i;
            }
            return -1;
        }

        private void OnDestroy() => _sub?.Dispose();
    }
}
