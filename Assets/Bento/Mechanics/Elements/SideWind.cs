namespace Bento.Mechanics
{
    /// <summary>Vento de lado constante ("sidewind"): a rajada sem pausa (off=0 se o nível não disser).</summary>
    public sealed class SideWind : Gust
    {
        protected override float DefaultOff => 0f;
    }
}
