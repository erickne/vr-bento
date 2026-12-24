namespace Bento.Mechanics
{
    /// <summary>Tocha de pé, fincada no chão, que ilumina em volta ("standtorch"). Enfeite: não queima.</summary>
    public sealed class StandTorch : FirePot
    {
        protected override Shape Kind => Shape.Pole;
    }
}
