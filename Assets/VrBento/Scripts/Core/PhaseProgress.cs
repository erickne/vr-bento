using System;
using System.Collections.Generic;

namespace VrBento
{
    /// <summary>
    /// Estado do desafio atual. Só guarda ids, para no multiplayer o host poder
    /// replicar os mesmos eventos para os clientes.
    /// </summary>
    public sealed class PhaseProgress
    {
        private readonly HashSet<int> _found = new HashSet<int>();

        public PhaseProgress(int total) { Total = total; }

        public int Total { get; }
        public int Found => _found.Count;
        public bool IsComplete => Found >= Total;

        /// <summary>Um bit por alvo achado, para o checkpoint.</summary>
        public int Mask
        {
            get
            {
                var mask = 0;
                foreach (var id in _found) mask |= 1 << id;
                return mask;
            }
        }

        public event Action<int> TargetFound;
        public event Action Completed;

        public bool MarkFound(int targetId)
        {
            if (targetId < 0 || targetId >= Total || !_found.Add(targetId)) return false;
            TargetFound?.Invoke(targetId);
            if (IsComplete) Completed?.Invoke();
            return true;
        }
    }
}
