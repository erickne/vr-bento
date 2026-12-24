namespace Bento.Mechanics
{
    /// <summary>Poste com lampião de luz calma ("lamppost"). Enfeite: não queima.</summary>
    public sealed class LampPost : FirePot
    {
        protected override Shape Kind => Shape.Lamp;
    }
}
