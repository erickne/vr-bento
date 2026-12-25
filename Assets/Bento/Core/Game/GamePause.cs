using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Marca uma peça que não é mecânica mas mexe no mundo (projétil, bolha voando): a pausa da cena a desliga.</summary>
    public interface IPausable { }

    /// <summary>
    /// Pausa do mundo sem mexer na escala do tempo (cena de história, regra 7): enquanto alguém segura, toda mecânica e todo
    /// IPausable dentro do nível ficam desligados (sem Update) e os corpos de física ficam parados.
    /// Corações não caem e a queda não conta (Lives e FallGuard olham Active). Soltar religa só o que ela desligou.
    /// </summary>
    public sealed class GamePause
    {
        private readonly Func<Transform> _root;
        private readonly List<object> _holders = new List<object>();
        private readonly List<Behaviour> _off = new List<Behaviour>();
        private readonly List<Rigidbody> _bodies = new List<Rigidbody>();
        private readonly List<Vector3> _velocities = new List<Vector3>();

        /// <summary>root diz qual é a raiz do nível agora (GameContext.LevelRoot).</summary>
        public GamePause(Func<Transform> root) => _root = root;

        /// <summary>Verdadeiro enquanto alguém segura a pausa.</summary>
        public bool Active => _holders.Count > 0;
        /// <summary>Quantas peças a pausa desligou (para testes).</summary>
        public int FrozenCount => _off.Count;

        /// <summary>Segura a pausa. keep: peças (e filhos) que continuam vivas, como o ator principal da cena.</summary>
        public void Hold(object owner, IList<Transform> keep = null)
        {
            if (owner == null || _holders.Contains(owner)) return;
            _holders.Add(owner);
            if (_holders.Count == 1) Freeze(keep);
        }

        /// <summary>Solta a pausa de owner; com ninguém mais segurando, o mundo volta.</summary>
        public void Release(object owner)
        {
            if (!_holders.Remove(owner) || _holders.Count > 0) return;
            Thaw();
        }

        private void Freeze(IList<Transform> keep)
        {
            var root = _root?.Invoke();
            if (root == null) return;
            foreach (var b in root.GetComponentsInChildren<MonoBehaviour>(false))
            {
                if (b == null || !b.enabled || !(b is MechanicBehaviour || b is IPausable) || Kept(b.transform, keep)) continue;
                b.enabled = false;
                _off.Add(b);
            }
            foreach (var body in root.GetComponentsInChildren<Rigidbody>(false))
            {
                if (body.isKinematic || Kept(body.transform, keep)) continue;
                _bodies.Add(body);
                _velocities.Add(body.linearVelocity);
                body.isKinematic = true;
            }
        }

        private static bool Kept(Transform t, IList<Transform> keep)
        {
            if (keep == null) return false;
            foreach (var k in keep) if (k != null && t.IsChildOf(k)) return true;
            return false;
        }

        private void Thaw()
        {
            foreach (var b in _off) if (b != null) b.enabled = true;
            _off.Clear();
            for (var i = 0; i < _bodies.Count; i++)
            {
                var body = _bodies[i];
                if (body == null) continue;
                body.isKinematic = false;
                body.linearVelocity = _velocities[i];
                body.WakeUp();
            }
            _bodies.Clear();
            _velocities.Clear();
        }
    }
}
