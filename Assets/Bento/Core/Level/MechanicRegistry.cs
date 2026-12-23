using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Tudo o que uma mecânica recebe ao nascer no nível.</summary>
    public sealed class SpawnContext
    {
        public GameContext Game;
        public Transform Parent;
        /// <summary>Ponto no chão onde a entidade fica, em metros, no espaço do mundo.</summary>
        public Vector3 Position;
        public float Yaw;
        public Params Args = Params.Empty;
    }

    /// <summary>Cria uma entidade no nível e devolve o objeto raiz dela.</summary>
    public delegate GameObject MechanicFactory(SpawnContext context);

    /// <summary>
    /// Catálogo de mecânicas pelo nome usado nos níveis. O conteúdo cita nomes;
    /// nunca cita classes. Uma mecânica nova só precisa de um Register.
    /// </summary>
    public sealed class MechanicRegistry
    {
        private readonly Dictionary<string, MechanicFactory> _factories =
            new Dictionary<string, MechanicFactory>(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<string> Names => _factories.Keys;

        public void Register(string name, MechanicFactory factory)
        {
            if (_factories.ContainsKey(name)) throw new ArgumentException($"Mecânica '{name}' registrada duas vezes.");
            _factories[name] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public bool Has(string name) => _factories.ContainsKey(name);

        /// <summary>Nome desconhecido não derruba o nível: avisa no log e devolve null.</summary>
        public GameObject Spawn(string name, SpawnContext context)
        {
            if (!_factories.TryGetValue(name, out var factory))
            {
                Debug.LogWarning($"Bento: mecânica '{name}' não existe. Entidade ignorada.");
                return null;
            }
            return factory(context);
        }
    }
}
