using UnityEngine;

namespace VrBento
{
    /// <summary>Uma fase da história: monta o mundo de um <see cref="Biome"/> e esconde os bichos.</summary>
    public sealed class BiomePhase : Phase
    {
        public Biome Biome { get; private set; }

        /// <summary>Mãos e HUD da criança, ligados antes de <see cref="Phase.Build"/>.</summary>
        public Hands Hands { get; set; }
        public Hud Hud { get; set; }

        /// <summary>Primeira missão do mundo (null se não tiver); os bichos só chamam depois dela.</summary>
        public Objective Objective { get; private set; }
        public bool Unlocked { get; private set; }
        public event System.Action UnlockedNow;

        private readonly System.Collections.Generic.Queue<(Mechanic mechanic, int count)> _missions =
            new System.Collections.Generic.Queue<(Mechanic, int)>();
        private System.Random _random;
        private Transform _head;
        private bool _quiet;
        private bool _firstMission = true;

        /// <summary>Próxima missão da fila; acabando, os bichos passam a chamar.</summary>
        private void NextMission()
        {
            if (_missions.Count == 0) { Unlock(!_quiet && !_firstMission); return; }
            var (mechanic, count) = _missions.Dequeue();
            Objective = Objective.Start(this, _random, _head, mechanic, count);
            Objective.Completed += NextMission;
            // A primeira missão é anunciada na chegada ao mundo; as seguintes, aqui.
            if (!_firstMission && !_quiet && mechanic == Mechanic.Catch) Narrator.Say("rede");
            _firstMission = false;
        }

        private readonly System.Collections.Generic.List<HiddenAnimal> _animals = new System.Collections.Generic.List<HiddenAnimal>();

        public override float PlayRadius => Biome.Radius;

        public static BiomePhase Create(Biome biome)
        {
            var phase = new GameObject(biome.Id).AddComponent<BiomePhase>();
            phase.Biome = biome;
            return phase;
        }

        protected override int BuildWorld(System.Random random, Transform player)
        {
            var camera = player.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Biome.Sky;
            Shader.SetGlobalColor("_VrFogColor", Biome.Sky);
            Shader.SetGlobalVector("_VrFogRange", new Vector4(Biome.FogNear, Biome.FogFar, 0f, 0f));

            var scenery = new GameObject("Scenery");
            scenery.transform.SetParent(transform, false);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(scenery.transform, false);
            ground.transform.localScale = new Vector3(8f, 1f, 8f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = LowPoly.Paint(Biome.Ground);
            Biome.Scenery(scenery.transform, random, Biome.Radius);
            StaticBatchingUtility.Combine(scenery);

            var ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = Biome.Ambience();
            ambience.loop = true;
            ambience.volume = Biome.AmbienceVolume;
            ambience.Play();

            var count = HideCreatures(random, player);
            _random = random;
            _head = player;
            if (Biome.Mechanic != Mechanic.None && Biome.Mechanic != Mechanic.Cold && Biome.Mechanic != Mechanic.Heat)
                _missions.Enqueue((Biome.Mechanic, Biome.MechanicCount));
            if (Biome.Catch > 0) _missions.Enqueue((Mechanic.Catch, Biome.Catch));
            NextMission();
            if (Biome.Mechanic == Mechanic.Cold || Biome.Mechanic == Mechanic.Heat) Hazard.Attach(this, random, player);
            return count;
        }

        private int HideCreatures(System.Random random, Transform player)
        {
            // Um bicho por fatia do mapa, para não ficarem amontoados.
            var creatures = Biome.Creatures;
            var slice = Mathf.PI * 2f / creatures.Length;
            for (var i = 0; i < creatures.Length; i++)
            {
                var angle = slice * (i + Placement.Range(random, 0.15f, 0.85f));
                var distance = Placement.Range(random, 7f, Biome.Radius - 3f);
                var body = BuildBody(creatures[i].Color);
                body.localPosition = new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                var animal = body.gameObject.AddComponent<HiddenAnimal>();
                animal.Setup(i, this, player, creatures[i].Call());
                _animals.Add(animal);
            }
            return creatures.Length;
        }

        /// <summary>Missão cumprida: os bichos passam a chamar e aparecem no radar.</summary>
        private void Unlock(bool announce)
        {
            if (Unlocked) return;
            Unlocked = true;
            foreach (var animal in _animals) if (!animal.Found) Track(animal.transform);
            if (announce) Narrator.Say("obj_ok");
            UnlockedNow?.Invoke();
        }

        /// <summary>Retoma um checkpoint: bichos que já entregaram a peça somem e a missão conta como cumprida.</summary>
        public void Restore(int foundMask, bool open)
        {
            if (!Unlocked && (open || foundMask != 0))
            {
                _quiet = true;
                _missions.Clear();
                if (Objective != null) Objective.ForceComplete();
                Unlock(false);
            }
            for (var i = 0; i < _animals.Count; i++)
            {
                if ((foundMask & (1 << i)) == 0) continue;
                Untrack(_animals[i].transform);
                Destroy(_animals[i].gameObject);
                Progress.MarkFound(i);
            }
        }

        private Transform BuildBody(Color color)
        {
            var root = new GameObject("Creature").transform;
            root.SetParent(transform, false);
            if (Biome.CreatureModel != null && Models.Place(Biome.CreatureModel, root, Vector3.zero, 0.9f, 0f, new Color(color.r, color.g, color.b, 0.75f)) != null)
                return root;
            LowPoly.Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.3f, 0f), Vector3.one * 0.5f, color);
            LowPoly.Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.65f, 0.1f), Vector3.one * 0.35f, color);
            foreach (var side in new[] { -0.08f, 0.08f })
            {
                LowPoly.Part(PrimitiveType.Sphere, root, new Vector3(side, 0.7f, 0.25f), Vector3.one * 0.09f, Color.white);
                LowPoly.Part(PrimitiveType.Sphere, root, new Vector3(side, 0.7f, 0.29f), Vector3.one * 0.045f, Color.black);
                LowPoly.Cone(root, new Vector3(side * 1.3f, 0.77f, 0.08f), new Vector3(0.12f, 0.18f, 0.12f), color);
            }
            return root;
        }
    }
}
