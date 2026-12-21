using UnityEngine;

namespace VrBento
{
    /// <summary>Bandeirinha de checkpoint, plantada onde a criança ganhou uma peça ou cumpriu a missão.</summary>
    public static class Flag
    {
        public static void Plant(Transform parent, Vector3 position, Color color)
        {
            var flag = new GameObject("Checkpoint").transform;
            flag.SetParent(parent, false);
            flag.position = new Vector3(position.x, 0f, position.z);
            LowPoly.Part(PrimitiveType.Cylinder, flag, new Vector3(0f, 0.6f, 0f), new Vector3(0.05f, 0.6f, 0.05f), new Color(0.9f, 0.9f, 0.9f));
            LowPoly.Part(PrimitiveType.Cube, flag, new Vector3(0.25f, 1.05f, 0f), new Vector3(0.5f, 0.3f, 0.03f), color);
        }
    }
}
