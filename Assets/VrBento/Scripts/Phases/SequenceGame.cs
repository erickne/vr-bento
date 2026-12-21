namespace VrBento
{
    public enum PadResult { Wrong, Right, Complete }

    /// <summary>Jogo de melodia: pisar nas bolinhas na ordem tocada. Errou, recomeça do primeiro.</summary>
    public sealed class SequenceGame
    {
        private readonly int[] _order;
        private int _step;

        public SequenceGame(int[] order) { _order = order; }

        public int[] Order => _order;

        public PadResult Press(int pad)
        {
            if (pad != _order[_step]) { _step = 0; return PadResult.Wrong; }
            _step++;
            if (_step < _order.Length) return PadResult.Right;
            _step = 0;
            return PadResult.Complete;
        }
    }

    /// <summary>
    /// Frio ou calor: sobe enquanto a criança está longe de um abrigo (fogueira, oásis) e cai perto dele.
    /// Ao encher, ela é levada ao último abrigo; nunca "perde", só volta.
    /// </summary>
    public sealed class Exposure
    {
        private const float RecoverSpeed = 3f;

        public Exposure(float limitSeconds) { Limit = limitSeconds; }

        public float Limit { get; }
        public float Level { get; private set; }
        public float Fraction => Level / Limit;

        /// <returns>true quando encheu (e zera).</returns>
        public bool Tick(float seconds, bool sheltered)
        {
            Level = sheltered ? System.Math.Max(0f, Level - seconds * RecoverSpeed) : Level + seconds;
            if (Level < Limit) return false;
            Level = 0f;
            return true;
        }
    }
}
