using System.Collections.Generic;
using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Frio (montanha) ou calor (deserto): longe de um abrigo o medidor sobe; cheio, o Bipe leva a
    /// criança ao último abrigo visitado. Os abrigos fazem barulho (fogueira estala, oásis pinga) para guiar.
    /// </summary>
    public sealed class Hazard : MonoBehaviour
    {
        private const float ShelterRadius = 4f;
        private const float LimitSeconds = 50f;

        private readonly List<Vector3> _shelters = new List<Vector3>();
        private readonly Exposure _exposure = new Exposure(LimitSeconds);
        private BiomePhase _world;
        private Transform _head;
        private PlayerRig _rig;
        private bool _cold;
        private Vector3 _last;

        public Exposure Exposure => _exposure;

        public static Hazard Attach(BiomePhase world, System.Random random, Transform head)
        {
            var hazard = world.gameObject.AddComponent<Hazard>();
            hazard._world = world;
            hazard._head = head;
            hazard._rig = head.GetComponentInParent<PlayerRig>();
            hazard._cold = world.Biome.Mechanic == Mechanic.Cold;
            hazard.Build(random);
            return hazard;
        }

        private void Build(System.Random random)
        {
            // Um abrigo na largada e três espalhados, cada um numa direção.
            _shelters.Add(new Vector3(2.5f, 0f, 0f));
            for (var i = 0; i < 3; i++)
            {
                var angle = (i + Placement.Range(random, 0.2f, 0.8f)) * Mathf.PI * 2f / 3f;
                _shelters.Add(new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Placement.Range(random, 8f, _world.Biome.Radius - 4f));
            }
            foreach (var spot in _shelters) (_cold ? (System.Action<Vector3>)Campfire : Oasis)(spot);
            _last = _shelters[0];
        }

        private void Campfire(Vector3 spot)
        {
            var fire = Anchor("Fogueira", spot);
            LowPoly.Cone(fire, new Vector3(0f, 0f, 0f), new Vector3(0.7f, 1f, 0.7f), new Color(1f, 0.45f, 0.1f));
            LowPoly.Cone(fire, new Vector3(0f, 0f, 0f), new Vector3(0.4f, 0.7f, 0.4f), new Color(1f, 0.9f, 0.3f));
            foreach (var yaw in new[] { 0f, 60f, 120f })
                LowPoly.Part(PrimitiveType.Cylinder, fire, new Vector3(0f, 0.08f, 0f), new Vector3(0.12f, 0.45f, 0.12f), new Color(0.35f, 0.2f, 0.1f))
                    .transform.localRotation = Quaternion.Euler(90f, yaw, 0f);
            Sound(fire, SoundSynth.Crackle());
        }

        private void Oasis(Vector3 spot)
        {
            var oasis = Anchor("Oasis", spot);
            LowPoly.Part(PrimitiveType.Cylinder, oasis, new Vector3(0f, 0.03f, 0f), new Vector3(3.2f, 0.03f, 3.2f), new Color(0.25f, 0.6f, 0.9f));
            Models.Place("tree_palm", oasis, new Vector3(1.8f, 0f, 0.4f), 4.5f);
            Sound(oasis, SoundSynth.Ambience("water", 0.2f, 0f, true));
        }

        private Transform Anchor(string name, Vector3 spot)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(_world.transform, false);
            anchor.localPosition = spot;
            return anchor;
        }

        private static void Sound(Transform at, AudioClip clip)
        {
            var source = at.gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2f;
            source.maxDistance = 30f;
            source.volume = 0.7f;
            source.Play();
        }

        private void Update()
        {
            var sheltered = false;
            foreach (var spot in _shelters)
            {
                var offset = _head.position - spot;
                offset.y = 0f;
                if (offset.magnitude > ShelterRadius) continue;
                sheltered = true;
                _last = spot;
            }
            var full = _exposure.Tick(Time.deltaTime, sheltered);
            if (_world.Hud != null) _world.Hud.SetMeter(_exposure.Fraction, _cold ? new Color(0.4f, 0.7f, 1f) : new Color(1f, 0.55f, 0.15f));
            if (!full) return;

            Narrator.Say(_cold ? "frio" : "calor");
            if (_rig != null) _rig.ResetTo(_last + new Vector3(0f, 0f, 1.5f), _world.Biome.Radius);
        }

        private void OnDestroy()
        {
            if (_world != null && _world.Hud != null) _world.Hud.SetMeter(0f, Color.white);
        }
    }
}
