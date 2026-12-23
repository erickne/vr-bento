namespace Bento.Mechanics
{
    /// <summary>Atalho de Collectible com kind=gear (uma engrenagem laranja).</summary>
    public sealed class Gear : Collectible
    {
        protected override string FixedKind => "gear";
    }
}
