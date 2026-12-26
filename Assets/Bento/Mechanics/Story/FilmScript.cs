using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// O roteiro de um filme de história (capítulo ou final): quantas tomadas, o mínimo de cada uma e o que acontece
    /// nela. O StoryFilm cuida do resto (relógio, vozes, barras, pular, câmera, balões, devolver a fase como estava).
    /// </summary>
    public abstract class FilmScript
    {
        /// <summary>O filme que está passando este roteiro (as ajudas de cena moram nele).</summary>
        public StoryFilm Film { get; internal set; }

        /// <summary>Quantas tomadas.</summary>
        public abstract int Shots { get; }

        /// <summary>Segundos mínimos da tomada (ela cresce com as falas dela).</summary>
        public abstract float MinSeconds(int shot);

        /// <summary>A primeira fala da tomada entra este tanto depois do corte.</summary>
        public virtual float VoiceLead(int shot) => 0.35f;

        /// <summary>Tempo de imagem depois das falas da tomada (além do respiro de sempre).</summary>
        public virtual float After(int shot) => 0f;

        /// <summary>O filme precisa da nave da fase (a maioria fica em volta dela).</summary>
        public virtual bool NeedsRocket => true;

        /// <summary>Monta o cenário e os atores (no começo, com a fase já aberta).</summary>
        public abstract void Setup();

        /// <summary>Corte para a tomada shot.</summary>
        public abstract void Enter(int shot);

        /// <summary>Um passo da tomada: u = segundos desde o corte. Ponha a câmera com Film.Aim.</summary>
        public abstract void Tick(int shot, float u, float dt);

        /// <summary>Depois da pose do quadro (cabeças, olhares); a câmera já está no lugar.</summary>
        public virtual void Late(Camera cam) { }

        /// <summary>Desmonta o que o roteiro mudou fora do cenário do filme (o cenário em si o StoryFilm apaga).</summary>
        public virtual void Teardown() { }
    }
}
