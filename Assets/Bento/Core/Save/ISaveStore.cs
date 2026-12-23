namespace Bento.Core
{
    /// <summary>Onde os perfis ficam guardados (um por slot).</summary>
    public interface ISaveStore
    {
        SaveData Load(int slot);
        void Save(int slot, SaveData data);
        void Delete(int slot);
        bool Exists(int slot);
    }
}
