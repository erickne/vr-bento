using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Zona de clima: uma caixa invisível no nível (caverna, interior, masmorra, bosque). Com a criança dentro, o visual do
    /// nível vira o de outro tema (luz, névoa, escuro com as luzinhas, céu) e a música e o ambiente trocam; ao sair, volta tudo.
    /// A caixa tem a base em y=0 local. Args: theme (cave), w, h, d (m), dark (0 a 1; padrão o do tema), music (tema da música;
    /// none mantém a do nível), ambience (none mantém).
    /// </summary>
    public sealed class MoodZone : MechanicBehaviour
    {
        private Vector3 _half;
        private MoodDirector _director;

        /// <summary>Tema do visual de dentro.</summary>
        public string Theme { get; private set; }
        /// <summary>Tema da música de dentro (null mantém a do nível).</summary>
        public string Music { get; private set; }
        /// <summary>Ambiente de dentro (null mantém o do nível).</summary>
        public string Ambience { get; private set; }
        /// <summary>Escuro de dentro, 0 a 1.</summary>
        public float Dark { get; private set; }
        /// <summary>Volume da caixa, em m³ (a menor caixa que contém a criança ganha).</summary>
        public float Volume => _half.x * _half.z * _half.y * 8f;

        protected override void OnInit(Params args)
        {
            Theme = args.GetString("theme", "cave").Trim().ToLowerInvariant();
            _half = new Vector3(Mathf.Max(1f, args.GetFloat("w", 10f)) * 0.5f, Mathf.Max(1f, args.GetFloat("h", 5f)) * 0.5f,
                Mathf.Max(1f, args.GetFloat("d", 10f)) * 0.5f);
            Dark = Mathf.Clamp01(args.GetFloat("dark", LevelTheme.For(Theme).Dark));
            var music = args.GetString("music", Theme).Trim().ToLowerInvariant();
            Music = music == "none" || music.Length == 0 ? null : music;
            var ambience = args.GetString("ambience", Theme).Trim().ToLowerInvariant();
            Ambience = ambience == "none" || ambience.Length == 0 ? null : ambience;
            var root = Game.LevelRoot != null ? Game.LevelRoot : transform.root;
            _director = MoodDirector.For(Game, root.gameObject);
            _director.Add(this);
        }

        /// <summary>O ponto está dentro da caixa?</summary>
        public bool Contains(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            return Mathf.Abs(p.x) <= _half.x && Mathf.Abs(p.z) <= _half.z && p.y >= 0f && p.y <= _half.y * 2f;
        }

        private void OnDestroy()
        {
            if (_director != null) _director.Remove(this);
        }
    }
}
