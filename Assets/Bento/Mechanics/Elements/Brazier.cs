namespace Bento.Mechanics
{
    /// <summary>Braseiro de pé com fogo grande ("brazier"). signal= acende só quando o sinal chega.</summary>
    public sealed class Brazier : FirePot
    {
        protected override Shape Kind => Shape.Bowl;
    }
}
