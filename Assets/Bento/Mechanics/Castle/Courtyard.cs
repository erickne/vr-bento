using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Pátio: chão de pedra com poço (balde que balança), montes de feno, barris, barraca com toldo, boneco de treino
    /// e estandartes que tremulam. Args: w, d (m), look. O meio fica livre para moedas e bichos.
    /// </summary>
    public sealed class Courtyard : CastlePiece
    {
        protected override void Make(Params args)
        {
            var w = Mathf.Max(6f, args.GetFloat("w", 20f));
            var d = Mathf.Max(6f, args.GetFloat("d", 20f));
            var g = Site.Art;
            Site.Cube(new Vector3(0f, 0.01f, 0f), new Vector3(w, 0.03f, d), Style.Floor, 0f, g);
            for (var i = 0; i < 10; i++)
            {
                var x = (CastleKit.Hash(i, 11) - 0.5f) * w * 0.9f;
                var z = (CastleKit.Hash(i, 13) - 0.5f) * d * 0.9f;
                Site.Cube(new Vector3(x, 0.025f, z), new Vector3(1.2f, 0.03f, 1.2f), Style.Vary(Style.Floor, 0.6f), 45f * i, g);
            }
            Site.Pad(new Vector3(0f, 0.02f, 0f), w, d, "courtyard");

            // Poço com telhadinho e balde balançando.
            var well = new Vector3(-w * 0.25f, 0f, d * 0.2f);
            Site.Shape(PrimitiveType.Cylinder, well + Vector3.up * 0.45f, new Vector3(1.8f, 0.45f, 1.8f), Style.Wall, 0f, g);
            Site.Shape(PrimitiveType.Cylinder, well + Vector3.up * 0.91f, new Vector3(1.3f, 0.02f, 1.3f), Style.Water, 0f, g);
            Site.Solid(well + Vector3.up * 0.45f, new Vector3(1.6f, 0.9f, 1.6f));
            foreach (var x in new[] { -0.8f, 0.8f }) Site.Cube(well + new Vector3(x, 1.5f, 0f), new Vector3(0.12f, 1.4f, 0.12f), Style.Wood, 0f, g);
            var wellRoof = Art.Cone(g, well + Vector3.up * 2.2f, new Vector3(2.4f, 0.9f, 1.6f), Style.Roof);
            wellRoof.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            Site.Hull(wellRoof);   // telhadinho firme: dá para pular em cima
            var bucket = new GameObject("Bucket").transform;
            bucket.SetParent(Site.Live, false);
            bucket.localPosition = well + Vector3.up * 2.1f;
            Art.Part(PrimitiveType.Cube, bucket, new Vector3(0f, -0.4f, 0f), new Vector3(0.03f, 0.8f, 0.03f), Style.Trim);
            Art.Part(PrimitiveType.Cylinder, bucket, new Vector3(0f, -0.9f, 0f), new Vector3(0.3f, 0.15f, 0.3f), Style.Wood);
            var swing = bucket.gameObject.AddComponent<CastleMotion>();
            swing.Mode = CastleMotion.Kind.Swing; swing.Axis = Vector3.forward; swing.Speed = 0.5f; swing.Amount = 8f;

            // Feno, barris e uma barraca com toldo listrado.
            var hay = new Color(0.92f, 0.80f, 0.40f);
            Site.Block(new Vector3(w * 0.3f, 0.45f, d * 0.3f), new Vector3(1.6f, 0.9f, 1f), hay, 10f);
            Site.Block(new Vector3(w * 0.3f + 0.3f, 1.25f, d * 0.3f), new Vector3(1.2f, 0.7f, 0.9f), hay, -5f);
            for (var i = 0; i < 3; i++)
            {
                var at = new Vector3(w * 0.36f - i * 0.8f, 0.5f, -d * 0.3f);
                Site.Shape(PrimitiveType.Cylinder, at, new Vector3(0.7f, 0.5f, 0.7f), Style.Wood, 0f, g);
                Site.Solid(at, new Vector3(0.6f, 1f, 0.6f));
            }
            var stall = new Vector3(-w * 0.3f, 0f, -d * 0.25f);
            Site.Block(stall + new Vector3(0f, 0.5f, 0f), new Vector3(2.4f, 1f, 1f), Style.Wood);
            foreach (var x in new[] { -1.1f, 1.1f }) Site.Cube(stall + new Vector3(x, 1.25f, -0.45f), new Vector3(0.1f, 2.5f, 0.1f), Style.Wood, 0f, g);
            for (var i = 0; i < 4; i++)
            {
                var awning = Site.Cube(stall + new Vector3(-0.9f + i * 0.6f, 2.5f, -0.2f), new Vector3(0.6f, 0.06f, 1.6f), i % 2 == 0 ? Style.Flag : Color.white, 0f, g);
                awning.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
                Site.Hull(awning);   // toldo firme
            }
            foreach (var k in new[] { 0, 1, 2 })
                Site.Shape(PrimitiveType.Sphere, stall + new Vector3(-0.7f + k * 0.7f, 1.12f, 0f), Vector3.one * 0.3f,
                    k == 1 ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.9f, 0.3f, 0.25f), 0f, g);

            // Boneco de treino que balança.
            var dummy = new GameObject("Dummy").transform;
            dummy.SetParent(Site.Live, false);
            dummy.localPosition = new Vector3(w * 0.1f, 0f, -d * 0.05f);
            Art.Part(PrimitiveType.Cylinder, dummy, new Vector3(0f, 0.8f, 0f), new Vector3(0.15f, 0.8f, 0.15f), Style.Wood);
            Art.Part(PrimitiveType.Sphere, dummy, new Vector3(0f, 1.4f, 0f), new Vector3(0.6f, 0.7f, 0.5f), hay);
            Art.Part(PrimitiveType.Cube, dummy, new Vector3(0f, 1.3f, 0f), new Vector3(1.2f, 0.12f, 0.12f), Style.Wood);
            Art.Part(PrimitiveType.Sphere, dummy, new Vector3(0f, 1.95f, 0f), Vector3.one * 0.4f, hay);
            var wob = dummy.gameObject.AddComponent<CastleMotion>();
            wob.Mode = CastleMotion.Kind.Swing; wob.Axis = Vector3.right; wob.Speed = 0.7f; wob.Amount = 5f;
            Site.Solid(new Vector3(w * 0.1f, 0.9f, -d * 0.05f), new Vector3(0.5f, 1.8f, 0.5f));

            // Estandartes nos cantos.
            for (var i = 0; i < 2; i++)
            {
                var flag = new GameObject("Banner" + i).transform;
                flag.SetParent(Site.Live, false);
                flag.localPosition = new Vector3((i == 0 ? -1f : 1f) * w * 0.4f, 0f, d * 0.42f);
                flag.gameObject.AddComponent<CastleFlag>().Build(3.4f, 1.2f, 0.8f, Style.Flag, Style.Wood);
            }
        }
    }
}
