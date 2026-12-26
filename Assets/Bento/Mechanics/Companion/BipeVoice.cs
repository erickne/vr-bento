using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// A voz do Bipe: como a criança não lê, ele fala o que fazer nos momentos importantes.
    /// Uma fala por vez; fala importante espera a atual acabar, fala de enfeite é descartada.
    /// </summary>
    public sealed class BipeVoice : MonoBehaviour
    {
        private const float RepeatAfterSeconds = 25f;   // a mesma fala não repete antes disso
        private const float GapSeconds = 0.4f;          // respiro entre duas falas
        private const float DefaultVolume = 1f;

        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly Dictionary<string, float> _lastSaid = new Dictionary<string, float>();
        private AudioSource _source;
        private string _waiting;
        private float _quietUntil, _startedAt;

        /// <summary>Volume das falas (0 a 1).</summary>
        public float Volume { get => _source.volume; set => _source.volume = Mathf.Clamp01(value); }
        /// <summary>A última fala que começou a tocar ("" se nenhuma).</summary>
        public string LastLine { get; private set; } = "";
        /// <summary>Quantas falas já começaram a tocar.</summary>
        public int SpokenCount { get; private set; }
        /// <summary>A fala de ensino (chave "voice:nome") já foi ouvida neste perfil? O App liga ao save; sem isso, sempre fala.</summary>
        public Func<string, bool> IsHeard { get; set; }
        /// <summary>Guarda no save que a fala de ensino começou a tocar (quem sai no meio dela não a ouve de novo).</summary>
        public Action<string> MarkHeard { get; set; }
        /// <summary>Chamado a cada quadro com a fala que toca e o segundo dela.</summary>
        public Action<AudioClip, float> Mouth { get; set; }
        /// <summary>Verdadeiro quando outra voz tem a vez (a narração da história): fala importante espera, enfeite cai.</summary>
        public Func<bool> Hush { get; set; }
        private bool Hushed => Hush != null && Hush();
        /// <summary>Verdadeiro enquanto o tutorial dos controles roda: a dica da missão espera ele acabar.</summary>
        public Func<bool> HoldGuidance { get; set; }
        private string _heldGuide;

        public static BipeVoice Attach(GameContext game, Transform parent)
        {
            var go = new GameObject("BipeVoice");
            go.transform.SetParent(parent, false);
            var voice = go.AddComponent<BipeVoice>();
            voice._source = go.AddComponent<AudioSource>();
            voice._source.playOnAwake = false;
            voice._source.spatialBlend = 0f;
            voice._source.volume = DefaultVolume;
            voice.Listen(game);
            return voice;
        }

        private void Listen(GameContext game)
        {
            var e = game.Events;
            // Enquanto o tutorial dos controles roda, a dica da missão espera: primeiro os controles, depois a coleta.
            _subs.Add(e.Subscribe<MissionStepStarted>(s =>
            {
                var line = LineFor(s.Goal);
                if (HoldGuidance != null && HoldGuidance()) _heldGuide = line; else Say(line, true);
            }));
            // Cada passo do tutorial é uma fala do Bipe (tut_walk, tut_jump, tut_look, tut_run, tut_bubble), uma por vez.
            _subs.Add(e.Subscribe<Signal>(s =>
            {
                if (s.Name != null && s.Name.StartsWith(TutorialCoach.SignalPrefix)) Say("tut_" + s.Name.Substring(TutorialCoach.SignalPrefix.Length), true);
            }));
            _subs.Add(e.Subscribe<CreatureBubbled>(_ => Say("caught", false)));
            _subs.Add(e.Subscribe<CreatureEscaped>(_ => Say("escaped", false)));
            _subs.Add(e.Subscribe<CreatureDelivered>(_ => Say("delivered", false)));
            _subs.Add(e.Subscribe<Signal>(s => { if (s.Name == "workshop_need") Say("need_nuts", true); }));
            // O pulo duplo vem desde o começo, dado a cada carregamento: o Bipe não anuncia (só a planada, que é achada na fase).
            _subs.Add(e.Subscribe<AbilityGranted>(a => { if (a.Ability == Ability.Glide) Say("glide", true); }));
            _subs.Add(e.Subscribe<LevelCompleted>(_ => Say("done", true)));
            _subs.Add(e.Subscribe<PlayerRespawned>(_ => Say("again", false)));
            // Cartão 123: desafio vencido ganha "muito bem"; falhou, "de novo" (falas que já existem).
            _subs.Add(e.Subscribe<ChallengeWon>(_ => Say("nice", true)));
            _subs.Add(e.Subscribe<ChallengeFailed>(_ => Say("again", false)));
        }

        // Falas que ensinam ou apresentam (cartão 124): tocam uma vez por perfil, nunca de novo ao entrar, tentar outra vez
        // ou voltar do título. As que só reagem ao que a criança fez (pegou, caiu, entregou) continuam a cada vez.
        private static readonly HashSet<string> Teaching = new HashSet<string>
        {
            "start", "nuts", "gears", "flags", "animals", "workshop", "ship", "need_nuts", "glide", "double_jump",
            "tut_walk", "tut_jump", "tut_look", "tut_run", "tut_bubble",
        };

        /// <summary>A fala é de ensino, dita só uma vez por perfil?</summary>
        public static bool IsTeaching(string line) => line != null && Teaching.Contains(line);

        private bool AlreadyHeard(string line) => IsTeaching(line) && IsHeard != null && IsHeard("voice:" + line);

        /// <summary>A fala que explica um objetivo de missão ("" se não há).</summary>
        public static string LineFor(string goal)
        {
            if (string.IsNullOrEmpty(goal)) return "";
            if (GoalKey.Matches(goal, "collect:nut")) return "nuts";
            if (GoalKey.Matches(goal, "collect:gear")) return "gears";
            if (goal.StartsWith("checkpoint:")) return "flags";
            if (goal.StartsWith("deliver:") || goal.StartsWith("bubble:")) return "animals";
            if (goal.StartsWith("ability:")) return "workshop";
            if (goal.StartsWith("zone:") || goal.StartsWith("signal:")) return "ship";
            return "";
        }

        /// <summary>Pede uma fala. As importantes esperam a vez; as outras só tocam se o Bipe estiver calado.</summary>
        public void Say(string line, bool important)
        {
            if (string.IsNullOrEmpty(line)) return;
            if (AlreadyHeard(line)) return;
            if (_lastSaid.TryGetValue(line, out var when) && Time.time - when < RepeatAfterSeconds) return;
            if (Busy || Hushed) { if (important) _waiting = line; return; }
            Play(line);
        }

        // Só o relógio: uma fonte recém-criada pode dizer que está tocando no primeiro quadro.
        /// <summary>Verdadeiro enquanto o Bipe está falando.</summary>
        public bool Busy => Time.time < _quietUntil;

        private void Play(string line)
        {
            if (AlreadyHeard(line)) return;   // chegou duas vezes na espera
            // As falas de reação têm uma segunda gravação (<id>_2): sorteia entre as duas para não repetir sempre igual.
            var other = IsTeaching(line) ? null : Voice.Line(line + "_2");
            var clip = other != null && UnityEngine.Random.value < 0.5f ? other : Voice.Line(line);
            _lastSaid[line] = Time.time;
            if (IsTeaching(line)) MarkHeard?.Invoke("voice:" + line);   // conta como ouvida ao COMEÇAR
            LastLine = line;
            SpokenCount++;
            if (clip == null) return;
            _source.clip = clip;
            _source.Play();
            _startedAt = Time.time;
            _quietUntil = Time.time + clip.length + GapSeconds;
        }

        private void Update()
        {
            // A boca do Bipe é dele: quem a liga é o App.
            if (Busy && _source.clip != null) Mouth?.Invoke(_source.clip, Time.time - _startedAt);
            // O tutorial acabou: a dica da missão que ficou esperando é dita agora.
            if (_heldGuide != null && (HoldGuidance == null || !HoldGuidance()))
            {
                var held = _heldGuide;
                _heldGuide = null;
                Say(held, true);
            }
            if (_waiting == null || Busy || Hushed) return;
            var line = _waiting;
            _waiting = null;
            Play(line);
        }

        private void OnDestroy()
        {
            foreach (var sub in _subs) sub.Dispose();
            _subs.Clear();
        }
    }
}
