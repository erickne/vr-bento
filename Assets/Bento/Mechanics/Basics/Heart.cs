namespace Bento.Mechanics
{
    /// <summary>Atalho de Collectible com kind=heart (devolve um coração no normal e no difícil).</summary>
    public sealed class Heart : Collectible
    {
        protected override string FixedKind => "heart";
    }
}
