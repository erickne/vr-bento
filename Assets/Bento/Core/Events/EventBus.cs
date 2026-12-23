using System;
using System.Collections.Generic;

namespace Bento.Core
{
    /// <summary>
    /// Barramento de eventos tipados. É o único canal entre mecânicas, missões, HUD e som:
    /// quem publica não conhece quem escuta.
    /// </summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();

        /// <summary>Escuta eventos do tipo T. Descarte o retorno para parar de escutar.</summary>
        public IDisposable Subscribe<T>(Action<T> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (!_handlers.TryGetValue(typeof(T), out var list))
                _handlers[typeof(T)] = list = new List<Delegate>();
            list.Add(handler);
            return new Subscription(() => list.Remove(handler));
        }

        public void Publish<T>(T message)
        {
            if (!_handlers.TryGetValue(typeof(T), out var list)) return;
            // Cópia: um ouvinte pode se inscrever ou sair durante a entrega.
            foreach (var handler in list.ToArray()) ((Action<T>)handler)(message);
        }

        private sealed class Subscription : IDisposable
        {
            private Action _dispose;
            public Subscription(Action dispose) => _dispose = dispose;
            public void Dispose() { _dispose?.Invoke(); _dispose = null; }
        }
    }
}
