using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Base das construções grandes: cria o canteiro (CastleBuild) com a paleta do argumento look e chama Make.
    /// Guarda pisos, passagens e um caminho de exemplo para o teste de alcance e para o piloto dos testes.
    /// </summary>
    public abstract class CastlePiece : MechanicBehaviour
    {
        /// <summary>O canteiro desta peça (pisos, passagens, caminho e contagem de colisores).</summary>
        public CastleBuild Site { get; private set; }

        /// <summary>Estilo quando o nível não diz look.</summary>
        protected virtual string DefaultLook => "light";

        protected CastleStyle Style => Site.Style;

        protected override void OnInit(Params args)
        {
            Site = new CastleBuild(transform, Game, CastleStyle.For(args.GetString("look", ""), DefaultLook));
            Make(args);
            // Cartão 98: o que é parado e nunca esmaece vira uma malha por cor (uma construção grande eram centenas
            // de peças para desenhar). Os colisores moram em outros objetos e não mudam.
            if (Vida.On) Art.Merge(Site.Art);
        }

        /// <summary>Monta a peça.</summary>
        protected abstract void Make(Params args);

        /// <summary>Cria outra peça como filha, em coordenadas desta peça.</summary>
        protected T Child<T>(string name, Vector3 local, float yaw, string args) where T : MechanicBehaviour
        {
            var ctx = new SpawnContext
            {
                Game = Game, Parent = transform, Position = transform.TransformPoint(local),
                Yaw = transform.eulerAngles.y + yaw, Args = new Params(args)
            };
            return MechanicBehaviour.Create<T>(ctx, name).GetComponent<T>();
        }

        /// <summary>Todos os pisos desta peça e das filhas.</summary>
        public List<CastlePad> AllPads()
        {
            var list = new List<CastlePad>();
            foreach (var p in GetComponentsInChildren<CastlePiece>(true)) if (p.Site != null) list.AddRange(p.Site.Pads);
            return list;
        }

        /// <summary>Todas as passagens desta peça e das filhas.</summary>
        public List<CastleLink> AllLinks()
        {
            var list = new List<CastleLink>();
            foreach (var p in GetComponentsInChildren<CastlePiece>(true)) if (p.Site != null) list.AddRange(p.Site.Links);
            return list;
        }

        /// <summary>Quantos objetos e colisores a peça criou, com as filhas (para conferir o custo).</summary>
        public (int objects, int colliders) Cost()
        {
            var objects = GetComponentsInChildren<Transform>(true).Length;
            var colliders = GetComponentsInChildren<Collider>(true).Length;
            return (objects, colliders);
        }
    }
}
