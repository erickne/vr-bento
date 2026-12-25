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
        /// <summary>O nome registrado de cada peça de Spawned, na mesma ordem (as cenas acham atores por ele).</summary>
        public List<string> SpawnedTypes = new List<string>();
        /// <summary>Os argumentos de cada peça de Spawned ("chave=valor;..."), na mesma ordem.</summary>
        public List<string> SpawnedArgs = new List<string>();
    }
}
