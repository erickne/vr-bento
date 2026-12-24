namespace Bento.Mechanics
{
    /// <summary>Tocha de parede que dança e ilumina ("torch"). signal= acende só quando o sinal chega.</summary>
    public sealed class Torch : FirePot
    {
        protected override Shape Kind => Shape.Wall;
    }
}
