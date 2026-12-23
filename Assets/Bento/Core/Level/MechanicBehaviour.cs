using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Base de toda mecânica colocada no nível. Padrão de uso, numa classe estática da mecânica:
    /// <code>registry.Register("spring", c => MechanicBehaviour.Create&lt;Spring&gt;(c, "Spring"));</code>
    /// A mecânica percebe a criança por distância (PlayerWithin), não por gatilhos de física:
    /// é previsível e fácil de testar.
    /// </summary>
    public abstract class MechanicBehaviour : MonoBehaviour
    {
        protected GameContext Game { get; private set; }
        protected Params Args { get; private set; }

        /// <summary>Cria o objeto na posição e rotação do contexto e chama OnInit.</summary>
        public static GameObject Create<T>(SpawnContext context, string name) where T : MechanicBehaviour
        {
            var go = new GameObject(name);
            go.transform.SetParent(context.Parent, false);
            go.transform.SetPositionAndRotation(context.Position, Quaternion.Euler(0f, context.Yaw, 0f));
            var mechanic = go.AddComponent<T>();
            mechanic.Game = context.Game;
            mechanic.Args = context.Args ?? Params.Empty;
            mechanic.OnInit(mechanic.Args);
            return go;
        }

        /// <summary>Monta o visual e lê os argumentos. Chamado uma vez, antes do primeiro Update.</summary>
        protected abstract void OnInit(Params args);

        /// <summary>Verdadeiro se ir até esta peça agora ajuda a cumprir o objetivo (o guia aponta para ela).</summary>
        public virtual bool Answers(string goal) => false;
        /// <summary>Se esta peça serve ao objetivo mas ainda falta algo, o objetivo que vem antes (senão null).</summary>
        public virtual string NeedsFirst(string goal) => null;
        /// <summary>Entre as peças que respondem, a de maior prioridade ganha, depois a mais perto.</summary>
        public virtual int GoalPriority => 0;

        protected IPlayer Player => Game?.Player;

        /// <summary>A criança (centro do corpo) está a menos de radius metros do ponto? Falso se não há criança.</summary>
        protected bool PlayerWithin(Vector3 point, float radius) =>
            Player != null && (Player.Center - point).sqrMagnitude <= radius * radius;

        /// <summary>O mesmo, medido a partir da posição deste objeto.</summary>
        protected bool PlayerWithin(float radius) => PlayerWithin(transform.position, radius);

        /// <summary>A criança (centro do corpo) está dentro da caixa local deste objeto?</summary>
        protected bool PlayerInsideBox(Vector3 localCenter, Vector3 size)
        {
            if (Player == null) return false;
            var local = transform.InverseTransformPoint(Player.Center) - localCenter;
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.y) <= size.y * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f;
        }
    }
}
