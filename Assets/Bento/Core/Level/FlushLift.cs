using UnityEngine;

namespace Bento.Core
{
    /// <summary>
    /// Tampo de peça rente ao chão (cartão 91): duas faces na mesma altura piscam (z-fighting). Depois que as peças
    /// nascem, todo tampo deitado que ficou na altura do chão da célula sobe um centímetro.
    /// </summary>
    public static class FlushLift
    {
        /// <summary>m de diferença até a qual o tampo conta como "na mesma altura" do chão.</summary>
        public const float FlushM = 0.005f;
        /// <summary>m que o tampo sobe: some o pisca e ninguém vê o degrau.</summary>
        public const float LiftM = 0.01f;

        /// <summary>Sobe os tampos rentes ao chão de todas as peças do nível; devolve quantos subiram.</summary>
        public static int Apply(LevelDef def, LevelInstance level)
        {
            var lifted = 0;
            foreach (var piece in level.Spawned)
            {
                if (piece == null) continue;
                foreach (var f in piece.GetComponentsInChildren<MeshFilter>())
                {
                    var r = f.GetComponent<Renderer>();
                    if (f.sharedMesh == null || r == null || !r.enabled) continue;
                    var t = f.transform;
                    if (Vector3.Dot(t.up, Vector3.up) < 0.999f) continue;
                    var b = f.sharedMesh.bounds;
                    var top = level.Root.InverseTransformPoint(t.TransformPoint(new Vector3(b.center.x, b.max.y, b.center.z)));
                    var c = Mathf.RoundToInt(top.x / def.cell + (def.Columns - 1) * 0.5f);
                    var row = Mathf.RoundToInt((def.Rows - 1) * 0.5f - top.z / def.cell);
                    if (def.HeightAt(row, c) < 0 || def.IsWater(row, c)) continue;
                    if (Mathf.Abs(top.y - TerrainMesher.TopY(def, row, c)) >= FlushM) continue;
                    t.position += Vector3.up * LiftM;
                    lifted++;
                }
            }
            if (lifted > 0) Physics.SyncTransforms();
            return lifted;
        }
    }
}
