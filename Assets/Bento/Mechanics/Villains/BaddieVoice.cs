using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// A voz de um vilão: resmunga de vez em quando, avisa antes de atacar, reclama do golpe, despede-se ao ir
    /// para a mochila e, se for grande, faz passos que se ouvem de longe. Tudo com pausas para não cansar.
    /// </summary>
    public sealed class BaddieVoice
    {
        public const float IdleMinS = 7f;         // resmungo: no mínimo a cada 7 s...
        public const float IdleMaxS = 13f;        // ...no máximo a cada 13 s
        public const float IdleHearM = 16f;       // só resmunga com a criança por perto
        public const float WarnCooldownS = 1.2f;
        public const float HitCooldownS = 0.4f;
        public const float StepCooldownS = 0.35f;
        public const float StrideM = 1.3f;        // um passo a cada tanto andado (vezes o tamanho)
        public const float NoticeM = 10f;         // a criança chegou mais perto que isto: "hã?"
        public const float NoticeCooldownS = 8f;  // e não repete antes disto
        public const float TrappedCooldownS = 1.5f;

        private readonly GameContext _game;
        private readonly Transform _self;
        private readonly string _voice;
        private readonly bool _steps;
        private readonly float _volume;
        private readonly float _stride;
        private float _idle;
        private float _warn;
        private float _hit;
        private float _step;
        private float _walked;
        private float _notice;
        private float _trapped;
        private bool _near;
        private Vector3 _last;

        /// <summary>Quantos sons já tocou (para testes).</summary>
        public int Played { get; private set; }
        /// <summary>O último som que tocou.</summary>
        public string Last { get; private set; } = "";

        /// <summary>voice: nome da voz (voice_&lt;voice&gt;_idle...); steps: faz passos; size: grandes soam mais alto.</summary>
        public BaddieVoice(GameContext game, Transform self, string voice, bool steps, float size = 1f)
        {
            _game = game;
            _self = self;
            _voice = voice;
            _steps = steps;
            _volume = Mathf.Clamp(0.6f + 0.2f * size, 0.6f, 1f);
            _stride = StrideM * Mathf.Sqrt(Mathf.Max(1f, size));
            _idle = Random.Range(IdleMinS * 0.5f, IdleMaxS);
            _last = self.position;
        }

        private void Play(string kind, float volume = 1f)
        {
            Last = "voice_" + _voice + "_" + kind;
            Played++;
            _game.Audio.Play(Last, _self.position, _volume * volume);
            if (kind != "step") Boca.Grito(_self, (_game.Audio as SynthAudio)?.LastClip);
        }

        /// <summary>Um quadro: resmungo e passos.</summary>
        public void Tick(float dt, bool active)
        {
            _warn -= dt; _hit -= dt; _step -= dt; _notice -= dt; _trapped -= dt;
            var moved = VillainMotion.Planar(_self.position - _last).magnitude;
            _last = _self.position;
            if (!active) return;
            Notice();
            _idle -= dt;
            if (_idle <= 0f)
            {
                _idle = Random.Range(IdleMinS, IdleMaxS);
                var p = _game.Player;
                if (p != null && VillainMotion.Planar(p.Body.position - _self.position).magnitude < IdleHearM) Play("idle", 0.7f);
            }
            if (!_steps || moved > 2f) return;   // teleporte não é passo
            _walked += moved;
            if (_walked < _stride || _step > 0f) return;
            _walked = 0f;
            _step = StepCooldownS;
            Play("step");
        }

        // A criança entrou no raio: o vilão repara nela (só na entrada, com pausa longa).
        private void Notice()
        {
            var p = _game.Player;
            if (p == null || p.Body == null) return;
            bool near = VillainMotion.Planar(p.Body.position - _self.position).magnitude < NoticeM;
            if (near && !_near && _notice <= 0f) { _notice = NoticeCooldownS; Play("notice", 0.8f); }
            _near = near;
        }

        /// <summary>Preso na bolha: resmungo abafado lá de dentro.</summary>
        public void Trapped()
        {
            if (_trapped > 0f) return;
            _trapped = TrappedCooldownS;
            Play("trapped", 0.8f);
        }

        /// <summary>Lá vem ataque (é o aviso sonoro).</summary>
        public void Warn()
        {
            if (_warn > 0f) return;
            _warn = WarnCooldownS;
            Play("warn");
        }

        /// <summary>Levou um golpe.</summary>
        public void Hit()
        {
            if (_hit > 0f) return;
            _hit = HitCooldownS;
            Play("hit");
        }

        /// <summary>Vencido: vai para a mochila.</summary>
        public void Defeat() => Play("defeat");
    }
}
