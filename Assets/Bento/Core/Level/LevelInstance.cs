using System.Collections.Generic;
using UnityEngine;

namespace Bento.Core
{
    /// <summary>Um nível já montado na cena.</summary>
    public sealed class LevelInstance
    {
        public LevelDef Def;
        public Transform Root;
        public Vector3 SpawnPoint;
        public float SpawnYaw;
        /// <summary>Caixa do chão, em metros.</summary>
        public Bounds Bounds;
        /// <summary>O que nasceu pelo registro de mecânicas.</summary>
        public List<GameObject> Spawned = new List<GameObject>();
    }
}
