using System;
using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// As vozes de um filme: as falas de cada tomada em fila (um diálogo curto entre personagens), cada uma pelo
    /// tamanho do próprio áudio. Fala sem áudio vira um tempo calado, do tamanho do texto, para o balão ainda aparecer.
    /// Ninguém aqui conhece a duração de um áudio de antemão: tudo sai do AudioClip carregado.
    /// </summary>
    public sealed class FilmVoice
    {
        /// <summary>Respiro entre duas falas da mesma tomada (s).</summary>
        public const float GapS = 0.35f;
        private const float SilentPerCharS = 0.07f;    // fala sem áudio: tempo por letra do texto
        private const float SilentMinS = 1.2f, SilentMaxS = 6f;

        /// <summary>Uma fala posta no tempo da tomada.</summary>
        public sealed class Cue
        {
            /// <summary>A fala do manifesto.</summary>
            public NarrationLine Line;
            /// <summary>O áudio (null = fala calada).</summary>
            public AudioClip Clip;
            /// <summary>Quem fala.</summary>
            public string Speaker;
            /// <summary>Começo e fim dentro da voz da tomada (s, contando do começo da voz).</summary>
            public float Start, End;
        }

        private readonly AudioSource _source;
        private List<Cue>[] _shots = Array.Empty<List<Cue>>();
        private int _shot = -1, _index = -1;

        /// <summary>Usa a fonte de áudio do filme.</summary>
        public FilmVoice(AudioSource source) => _source = source;

        /// <summary>Quem está falando agora (null = ninguém).</summary>
        public string Speaker => Current?.Speaker;
        /// <summary>A fala da vez (null = ninguém falando).</summary>
        public Cue Current { get; private set; }
        /// <summary>Verdadeiro no passo em que uma fala nova começou.</summary>
        public bool Started { get; private set; }
        /// <summary>Segundos desde que a fala da vez começou.</summary>
        public float LineTime { get; private set; }
        /// <summary>Algum personagem fala agora (áudio tocando ou fala calada no tempo dela).</summary>
        public bool Talking => Current != null;
        /// <summary>O Bipe fala agora (a música abaixa e a antena dele pisca).</summary>
        public bool BipeTalking => Speaker == Narration.Bipe;
        /// <summary>Quantas falas com áudio foram carregadas.</summary>
        public int Loaded { get; private set; }

        /// <summary>Distribui as falas pelas tomadas e carrega os áudios. shot 0 numa fala = a tomada da vez (uma por tomada).</summary>
        public void Load(string story, NarrationLine[] lines, int shots, Func<string, AudioClip> loader)
        {
            Stop();
            Loaded = 0;
            _shots = new List<Cue>[Mathf.Max(0, shots)];
            for (var i = 0; i < _shots.Length; i++) _shots[i] = new List<Cue>();
            if (lines == null || _shots.Length == 0) return;
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                if (line == null) continue;
                var shot = Mathf.Clamp((line.shot > 0 ? line.shot : i + 1) - 1, 0, _shots.Length - 1);
                var clip = !string.IsNullOrEmpty(line.clip) ? loader?.Invoke(Narration.ClipPath(story, line.clip)) : null;
                if (clip != null) Loaded++;
                var list = _shots[shot];
                var start = list.Count > 0 ? list[list.Count - 1].End + GapS : 0f;
                list.Add(new Cue { Line = line, Clip = clip, Speaker = Narration.SpeakerOf(line), Start = start, End = start + Seconds(line, clip) });
            }
        }

        /// <summary>Tamanho da fala: o áudio, ou o tempo calado pelo texto quando o áudio falta.</summary>
        public static float Seconds(NarrationLine line, AudioClip clip)
        {
            if (clip != null) return clip.length;
            var chars = line?.text?.Length ?? 0;
            return chars == 0 ? 0f : Mathf.Clamp(chars * SilentPerCharS, SilentMinS, SilentMaxS);
        }

        /// <summary>Segundos de voz da tomada (todas as falas e os respiros); 0 sem falas.</summary>
        public float ShotSeconds(int shot) => Valid(shot) && _shots[shot].Count > 0 ? _shots[shot][_shots[shot].Count - 1].End : 0f;

        /// <summary>As falas da tomada, em ordem.</summary>
        public IReadOnlyList<Cue> Cues(int shot) => Valid(shot) ? _shots[shot] : (IReadOnlyList<Cue>)Array.Empty<Cue>();

        /// <summary>A primeira fala da tomada dita por speaker, ou null.</summary>
        public Cue First(int shot, string speaker)
        {
            foreach (var c in Cues(shot))
                if (c.Speaker == speaker) return c;
            return null;
        }

        /// <summary>Anda a voz: u é o tempo desde o começo da voz da tomada (negativo = ainda não começou).</summary>
        public void Step(int shot, float u)
        {
            Started = false;
            if (shot != _shot) { Stop(); _shot = shot; }
            var list = Valid(shot) ? _shots[shot] : null;
            var index = -1;
            if (list != null && u >= 0f)
                for (var i = 0; i < list.Count; i++)
                    if (u >= list[i].Start && u < list[i].End) { index = i; break; }
            if (index >= 0) LineTime = u - list[index].Start;
            if (index == _index) return;
            _index = index;
            Current = index >= 0 ? list[index] : null;
            if (_source != null && _source.isPlaying) _source.Stop();
            if (Current == null) return;
            Started = true;
            if (Current.Clip != null && _source != null)
            {
                _source.clip = Current.Clip;
                _source.time = 0f;
                _source.Play();
            }
        }

        /// <summary>Cala tudo (corte de tomada, pulo, fim).</summary>
        public void Stop()
        {
            if (_source != null && _source.isPlaying) _source.Stop();
            Current = null;
            Started = false;
            _index = -1;
            _shot = -1;
        }

        private bool Valid(int shot) => shot >= 0 && shot < _shots.Length;
    }
}
