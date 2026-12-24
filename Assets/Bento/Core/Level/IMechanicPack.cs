using System;
using System.Collections.Generic;
using System.Reflection;

namespace Bento.Core
{
    /// <summary>Um pacote de mecânicas: registra seus nomes no MechanicRegistry da partida.</summary>
    public interface IMechanicPack
    {
        /// <summary>Registra as mecânicas do pacote.</summary>
        void Register(MechanicRegistry registry);
    }

    /// <summary>Acha os pacotes de mecânicas de um assembly (por reflexão) e registra todos, uma vez por partida.</summary>
    public static class MechanicPacks
    {
        /// <summary>Os tipos de pacote do assembly, em ordem de nome completo (a ordem não muda de uma execução para outra).</summary>
        public static Type[] Find(Assembly assembly)
        {
            var found = new List<Type>();
            foreach (var type in assembly.GetTypes())
                if (typeof(IMechanicPack).IsAssignableFrom(type) && !type.IsAbstract && !type.IsInterface
                    && type.GetConstructor(Type.EmptyTypes) != null)
                    found.Add(type);
            found.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            return found.ToArray();
        }

        /// <summary>Cria cada pacote do assembly e registra as mecânicas dele; devolve quantos pacotes achou.</summary>
        public static int RegisterAll(MechanicRegistry registry, Assembly assembly)
        {
            var packs = Find(assembly);
            foreach (var type in packs) ((IMechanicPack)Activator.CreateInstance(type)).Register(registry);
            return packs.Length;
        }
    }
}
