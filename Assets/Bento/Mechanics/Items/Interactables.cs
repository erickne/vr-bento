using Bento.Core;

namespace Bento.Mechanics
{
    /// <summary>Pergunta se há algo para interagir por perto; o App liga o botão de toque com isso.</summary>
    public static class Interactables
    {
        public static bool AnyNear(GameContext game)
        {
            if (game == null || game.LevelRoot == null) return false;
            foreach (var chest in game.LevelRoot.GetComponentsInChildren<Chest>())
                if (chest.PlayerNear) return true;
            foreach (var workshop in game.LevelRoot.GetComponentsInChildren<Workshop>())
                if (workshop.PlayerNear) return true;
            return false;
        }
    }
}
