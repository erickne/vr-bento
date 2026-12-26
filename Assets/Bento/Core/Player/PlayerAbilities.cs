using System;
using System.Collections.Generic;

namespace Bento.Core
{
    /// <summary>Habilidades permanentes, ganhas na oficina do Bipe ou em itens.</summary>
    public static class Ability
    {
        public const string DoubleJump = "double_jump";
        public const string Glide = "glide";
        public const string Hook = "hook";
    }

    /// <summary>Números do personagem que um item temporário pode multiplicar.</summary>
    public static class Stat
    {
        public const string Speed = "speed";
        public const string Jump = "jump";
        /// <summary>Raio que puxa coletáveis.</summary>
        public const string Magnet = "magnet";
    }

    /// <summary>
    /// O que modifica o personagem: habilidades permanentes e efeitos com duração.
    /// O motor do personagem só lê; itens e a oficina só escrevem.
    /// </summary>
    public sealed class PlayerAbilities
    {
        private struct Buff { public string Stat; public float Multiplier; public float Left; }

        private readonly HashSet<string> _permanent = new HashSet<string>();
        private readonly List<Buff> _buffs = new List<Buff>();
        private readonly EventBus _events;

        public PlayerAbilities(EventBus events = null) => _events = events;

        public IEnumerable<string> Permanent => _permanent;

        public bool Has(string ability) => _permanent.Contains(ability);

        public void Grant(string ability)
        {
            if (!_permanent.Add(ability)) return;
            _events?.Publish(new AbilityGranted { Ability = ability });
        }

        /// <summary>Tira as habilidades permanentes (o perfil aberto devolve as dele).</summary>
        public void RevokeAll() => _permanent.Clear();

        /// <summary>Efeito temporário. O mesmo stat pego de novo renova o tempo, não acumula.</summary>
        public void AddBuff(string stat, float multiplier, float seconds)
        {
            _buffs.RemoveAll(b => b.Stat == stat);
            _buffs.Add(new Buff { Stat = stat, Multiplier = multiplier, Left = seconds });
            _events?.Publish(new BuffStarted { Stat = stat, Multiplier = multiplier, Seconds = seconds });
        }

        /// <summary>Acaba com o efeito temporário na hora (a ferramenta foi desligada na barra do difícil).</summary>
        public void Cancel(string stat) => _buffs.RemoveAll(b => b.Stat == stat);

        /// <summary>Multiplicador atual do stat (1 quando não há efeito).</summary>
        public float Multiplier(string stat)
        {
            foreach (var buff in _buffs)
                if (buff.Stat == stat) return buff.Multiplier;
            return 1f;
        }

        /// <summary>Segundos que faltam do efeito (0 quando não há).</summary>
        public float SecondsLeft(string stat)
        {
            foreach (var buff in _buffs)
                if (buff.Stat == stat) return buff.Left;
            return 0f;
        }

        public void Tick(float deltaTime)
        {
            for (var i = _buffs.Count - 1; i >= 0; i--)
            {
                var buff = _buffs[i];
                buff.Left -= deltaTime;
                if (buff.Left <= 0f) _buffs.RemoveAt(i);
                else _buffs[i] = buff;
            }
        }
    }
}
