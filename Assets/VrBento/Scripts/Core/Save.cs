using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Checkpoint: em que mundo a criança está, quais bichos já entregaram a peça, se a primeira
    /// missão do mundo já foi cumprida e onde ela estava. Guardado a cada peça coletada.
    /// </summary>
    public static class Save
    {
        private const string WorldKey = "world", MaskKey = "found", OpenKey = "open", XKey = "cx", ZKey = "cz";

        public static int World => PlayerPrefs.GetInt(WorldKey, 0);

        public static bool HasCheckpoint => PlayerPrefs.GetInt(MaskKey, 0) != 0 || PlayerPrefs.GetInt(OpenKey, 0) != 0;
        public static int Mask => PlayerPrefs.GetInt(MaskKey, 0);
        public static bool Open => PlayerPrefs.GetInt(OpenKey, 0) != 0;
        public static Vector3 Position => new Vector3(PlayerPrefs.GetFloat(XKey, 0f), 0f, PlayerPrefs.GetFloat(ZKey, 0f));

        public static void Checkpoint(int world, int mask, bool open, Vector3 position)
        {
            PlayerPrefs.SetInt(WorldKey, world);
            PlayerPrefs.SetInt(MaskKey, mask);
            PlayerPrefs.SetInt(OpenKey, open ? 1 : 0);
            PlayerPrefs.SetFloat(XKey, position.x);
            PlayerPrefs.SetFloat(ZKey, position.z);
            PlayerPrefs.Save();
        }

        /// <summary>Mundo novo (ou terminado): sem checkpoint.</summary>
        public static void StartWorld(int world) => Checkpoint(world, 0, false, Vector3.zero);
    }
}
