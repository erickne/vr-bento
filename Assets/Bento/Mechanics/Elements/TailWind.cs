namespace Bento.Mechanics
{
    /// <summary>Túnel de vento a favor ("tailwind"): sopra para +z local e empurra no ar, alongando os pulos.</summary>
    public sealed class TailWind : WindTunnel
    {
        protected override bool Tail => true;
    }
}
