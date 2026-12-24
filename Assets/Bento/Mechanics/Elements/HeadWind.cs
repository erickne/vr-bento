namespace Bento.Mechanics
{
    /// <summary>Túnel de vento contra ("headwind"): sopra para -z local e deixa a criança lenta lá dentro.</summary>
    public sealed class HeadWind : WindTunnel
    {
        protected override bool Tail => false;
    }
}
