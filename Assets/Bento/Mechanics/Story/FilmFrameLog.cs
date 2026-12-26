using System.Text;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Diagnóstico quadro a quadro de um filme (só com DebugCapture ligado): dt, relógio, câmera, herói e Bipe, o chão
    /// embaixo de cada um e a sola mais baixa do herói. Vai para Documents/debug/&lt;arquivo&gt;, em blocos.
    /// </summary>
    public sealed class FilmFrameLog
    {
        private const int FlushEvery = 60;
        private readonly string _file;
        private readonly StringBuilder _buffer = new StringBuilder();
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private int _lines;

        /// <summary>Abre o registro (vazio se o diagnóstico está desligado).</summary>
        public FilmFrameLog(string file)
        {
            _file = file;
            if (!DebugCapture.On) return;
            DebugCapture.Raw(_file, DebugCapture.Stamp + " começo " + DebugCapture.DeviceLine());
            DebugCapture.Raw(_file, "q dtReal dt t tomada | cam x y z rx ry | heroi x y z chao(colisor) sola | bipe x y z chao");
        }

        /// <summary>Uma linha do quadro (chamar no fim do LateUpdate do filme).</summary>
        public void Frame(float clock, int shot, Camera cam, Transform hero, Transform bipe)
        {
            if (!DebugCapture.On) return;
            var b = _buffer;
            b.Append(Time.frameCount).Append(' ').Append(F(Time.unscaledDeltaTime * 1000f)).Append("ms ").Append(F(Time.deltaTime * 1000f))
             .Append("ms ").Append(F(clock)).Append(' ').Append(shot).Append(" | ");
            if (cam != null)
            {
                var p = cam.transform.position;
                var e = cam.transform.eulerAngles;
                b.Append(V(p)).Append(' ').Append(F(e.x)).Append(' ').Append(F(e.y));
            }
            b.Append(" | ");
            if (hero != null)
            {
                b.Append(V(hero.position)).Append(' ').Append(Floor(hero.position, hero)).Append(' ').Append(F(Sole(hero)));
            }
            b.Append(" | ");
            if (bipe != null) b.Append(V(bipe.position)).Append(' ').Append(Floor(bipe.position, bipe));
            b.Append('\n');
            if (++_lines % FlushEvery == 0) Flush();
        }

        /// <summary>Grava o que falta (fim do filme).</summary>
        public void Flush()
        {
            if (_buffer.Length == 0 || !DebugCapture.On) return;
            DebugCapture.Raw(_file, _buffer.ToString().TrimEnd('\n'));
            _buffer.Clear();
        }

        // O chão de verdade embaixo (primeiro colisor que não é o próprio), com o nome dele.
        private string Floor(Vector3 at, Transform self)
        {
            var count = Physics.RaycastNonAlloc(at + Vector3.up * 2f, Vector3.down, _hits, 6f, ~0, QueryTriggerInteraction.Ignore);
            var best = float.MaxValue;
            var y = float.NaN;
            var name = "-";
            for (var i = 0; i < count; i++)
            {
                var h = _hits[i];
                if (h.collider.transform.IsChildOf(self) || h.distance >= best) continue;
                best = h.distance;
                y = h.point.y;
                name = h.collider.name;
            }
            return F(y) + "(" + name + ")";
        }

        // A parte mais baixa do boneco que se vê (as botas).
        private static float Sole(Transform who)
        {
            var low = float.MaxValue;
            foreach (var r in who.GetComponentsInChildren<Renderer>())
                if (r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer)) low = Mathf.Min(low, r.bounds.min.y);
            return low;
        }

        private static string V(Vector3 v) => F(v.x) + " " + F(v.y) + " " + F(v.z);
        private static string F(float f) => f.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
    }
}
