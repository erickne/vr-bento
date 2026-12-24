namespace Bento.Mechanics
{
    /// <summary>Fogueira de enfeite com roda de pedras ("bonfire"): só luz e estalo, não queima e não é missão.</summary>
    public sealed class Bonfire : FirePot
    {
        protected override Shape Kind => Shape.Camp;
    }
}
