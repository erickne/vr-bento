using UnityEngine;

namespace Bento.Core
{
    /// <summary>O que a outra criança fez numa peça, do jeito que chegou pela rede.</summary>
    public struct NetAction
    {
        /// <summary>"collect", "bubble", "escape", "deliver", "signal", "checkpoint" ou "villain".</summary>
        public string Action;
        public string Arg;
        public int Amount;
        public Vector3 At;
        /// <summary>O robô da outra criança aqui (um bicho na bolha segue ele). Pode ser null.</summary>
        public Transform Friend;
    }

    /// <summary>
    /// Peça do nível que sabe repetir aqui o que aconteceu com ela no aparelho do amigo. Ela mesma publica
    /// os eventos de sempre (Collected, CreatureDelivered...), então missões, álbum e save contam como se fosse aqui.
    /// Precisa ser idempotente: aplicar de novo não muda nada.
    /// </summary>
    public interface INetPiece
    {
        /// <summary>Faz o efeito aqui. Falso se não havia nada a fazer (já estava assim).</summary>
        bool ApplyRemote(NetAction action);
        /// <summary>Verdadeiro se este acontecimento local (ex.: o Signal "abre") veio desta peça agora.</summary>
        bool Owns(string action, string arg);
    }
}
