using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Os serviços de uma partida. Criado pelo App e entregue a cada mecânica no SpawnContext.
    /// Não é estático de propósito: cada teste monta o seu.
    /// </summary>
    public sealed class GameContext
    {
        public GameContext()
        {
            Events = new EventBus();
            Inventory = new Inventory(Events);
            Mechanics = new MechanicRegistry();
            Items = new ItemBelt(Events);
            Pause = new GamePause(() => LevelRoot);
        }

        public EventBus Events { get; }
        public Inventory Inventory { get; }
        public MechanicRegistry Mechanics { get; }
        /// <summary>O cinto de itens de uso (bolha, mochila a jato, armas de brinquedo).</summary>
        public ItemBelt Items { get; }
        /// <summary>Pausa do mundo das cenas de história (sem Time.timeScale): mecânicas e projéteis param.</summary>
        public GamePause Pause { get; }
        /// <summary>O diretor das cenas (cartão 113: a entrada dos chefões toca por ele). Null nos testes sem App.</summary>
        public CutsceneDirector Cutscenes { get; set; }
        /// <summary>Os corações da fase (cartão 119). Null nos testes sem App: aí um golpe volta ao ponto seguro, como antes.</summary>
        public Lives Lives { get; set; }
        /// <summary>O dono das trocas de tela (cartão 122). Null (ou desligado) nos testes sem App: o trabalho roda na hora.</summary>
        public ScreenTransition Transition { get; set; }
        public IAudio Audio { get; set; } = new NullAudio();
        public IInput Input { get; set; }
        public IPlayer Player { get; set; }
        public ICameraRig Camera { get; set; }
        /// <summary>Raiz do nível atual. Destruí-la remove o nível inteiro.</summary>
        public Transform LevelRoot { get; set; }
    }
}
