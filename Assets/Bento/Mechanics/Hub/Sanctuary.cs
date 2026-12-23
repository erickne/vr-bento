using System.Collections.Generic;
using Bento.Core;
using UnityEngine;

namespace Bento.Mechanics
{
    /// <summary>
    /// Santuário da nave: os bichos já salvos passeiam soltos (só o visual, sem colisor, sem captura)
    /// e os vilões capturados dormem pequenos numa bolha sobre um pedestal. Lê o inventário uma vez, ao nascer.
    /// O chão do santuário é plano: os bichos ficam na altura da peça.
    /// </summary>
    public sealed class Sanctuary : MechanicBehaviour
    {
        public const string AlbumPrefix = "album:";
        public const string VillainPrefix = "villain:";
        public static readonly string[] Species =
            { "bunny", "fox", "squirrel", "hedgehog", "frog", "bat", "mole", "bird", "duck", "turtle", "goat", "penguin" };
        public static readonly string[] VillainLooks = { "deer", "hooded", "alien", "rival" };

        private const float DefaultRadiusM = 8f;        // m
        private const float WalkSpeedMps = 0.7f;        // m/s: passeio devagar
        private const float TurnRate = 6f;              // por segundo, suavização da virada
        private const float PauseMinS = 1f;             // s parado entre passeios
        private const float PauseMaxS = 3f;
        private const float EdgeMarginM = 1f;           // m: os bichos não chegam na borda do raio
        private const float GreetRangeM = 1.5f;         // m: a criança chegou perto de um bicho
        private const float GreetCooldownS = 3f;        // s entre pulinhos do mesmo bicho
        private const float HopSeconds = 0.5f;          // s
        private const float HopHeightM = 0.5f;          // m
        private const float VillainScale = 0.4f;
        private const float PedestalRadiusM = 0.45f;    // m
        private const float PedestalHeightM = 0.5f;     // m
        private const float VillainRingM = 2.5f;        // m: distância dos pedestais ao centro
        private const float BubbleDiameterM = 1.1f;     // m

        private sealed class Animal
        {
            public Transform Root, Visual;
            public CreatureLook Look;
            public Vector3 Target;
            public float Pause, Cooldown, HopClock = -1f;
        }

        private readonly List<Animal> _animals = new List<Animal>();
        private float _radius;

        /// <summary>Quantas espécies salvas estão passeando.</summary>
        public int Animals { get; private set; }
        /// <summary>Quantos vilões capturados estão nos pedestais.</summary>
        public int Villains { get; private set; }

        protected override void OnInit(Params args)
        {
            _radius = args.GetFloat("radius", DefaultRadiusM);
            for (var i = 0; i < Species.Length; i++)
                if (Game.Inventory.Get(AlbumPrefix + Species[i]) > 0) AddAnimal(Species[i], i);
            Animals = _animals.Count;
            var ring = 0;
            foreach (var look in VillainLooks)
                if (Game.Inventory.Get(VillainPrefix + look) > 0) AddVillain(look, ring++);
            Villains = ring;
        }

        private void AddAnimal(string species, int index)
        {
            var animal = new Animal { Root = new GameObject("Animal_" + species).transform };
            animal.Root.SetParent(transform, false);
            animal.Visual = new GameObject("Visual").transform;
            animal.Visual.SetParent(animal.Root, false);
            animal.Look = CreatureLook.Build(animal.Visual, species, ColorOf(species));
            animal.Root.localPosition = RandomSpot();
            animal.Root.localRotation = Quaternion.Euler(0f, index * 67f, 0f);
            animal.Target = animal.Root.localPosition;
            animal.Pause = Random.Range(0f, PauseMaxS);
            _animals.Add(animal);
        }

        private void AddVillain(string look, int slot)
        {
            // Os pedestais ficam em arco na frente do centro, longe de onde os bichos nascem por acaso.
            var angle = (slot - 1.5f) * 0.7f;
            var at = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * VillainRingM;
            var root = new GameObject("Villain_" + look).transform;
            root.SetParent(transform, false);
            root.localPosition = at;
            root.localRotation = Quaternion.LookRotation(-at.normalized);
            Art.Part(PrimitiveType.Cylinder, root, new Vector3(0f, PedestalHeightM * 0.5f, 0f),
                new Vector3(PedestalRadiusM * 2f, PedestalHeightM * 0.5f, PedestalRadiusM * 2f), new Color(0.75f, 0.72f, 0.68f));
            var holder = new GameObject("Holder").transform;
            holder.SetParent(root, false);
            holder.localPosition = new Vector3(0f, PedestalHeightM, 0f);
            holder.localScale = Vector3.one * VillainScale;
            var villain = VillainLook.Build(holder, look);
            villain.SetEyesClosed(true);
            // O diâmetro é pedido no espaço do holder (escala 0,4): em metros do mundo fica BubbleDiameterM.
            VillainLook.BuildBubble(holder, BubbleDiameterM / VillainScale, villain.HeightM * 0.5f);
        }

        private Vector3 RandomSpot()
        {
            var p = Random.insideUnitCircle * Mathf.Max(0f, _radius - EdgeMarginM);
            return new Vector3(p.x, 0f, p.y);
        }

        private void Update()
        {
            foreach (var animal in _animals)
            {
                Wander(animal);
                Greet(animal);
            }
        }

        private void Wander(Animal a)
        {
            var pos = a.Root.localPosition;
            var to = a.Target - pos;
            to.y = 0f;
            if (to.sqrMagnitude < 0.05f * 0.05f)
            {
                a.Pause -= Time.deltaTime;
                if (a.Pause <= 0f)
                {
                    a.Target = RandomSpot();
                    a.Pause = Random.Range(PauseMinS, PauseMaxS);
                }
                return;
            }
            var step = Mathf.Min(to.magnitude, WalkSpeedMps * Time.deltaTime);
            a.Root.localPosition = pos + to.normalized * step;
            var face = Quaternion.LookRotation(transform.TransformDirection(to.normalized), Vector3.up);
            a.Root.rotation = Quaternion.Slerp(a.Root.rotation, face, 1f - Mathf.Exp(-TurnRate * Time.deltaTime));
        }

        private void Greet(Animal a)
        {
            a.Cooldown -= Time.deltaTime;
            if (a.HopClock >= 0f)
            {
                a.HopClock += Time.deltaTime;
                var t = a.HopClock / HopSeconds;
                if (t >= 1f)
                {
                    a.HopClock = -1f;
                    a.Visual.localPosition = Vector3.zero;
                    a.Look.SetHappy(false);
                }
                else a.Visual.localPosition = Vector3.up * (Mathf.Sin(t * Mathf.PI) * HopHeightM);
                return;
            }
            if (a.Cooldown > 0f || !PlayerWithin(a.Root.position, GreetRangeM)) return;
            a.Cooldown = GreetCooldownS;
            a.HopClock = 0f;
            a.Look.SetHappy(true);
            Game.Audio?.Play(Cue.PowerUp, a.Root.position);
        }

        private static Color ColorOf(string species)
        {
            switch (species)
            {
                case "bunny": return new Color(0.96f, 0.96f, 0.96f);
                case "fox": return new Color(0.95f, 0.5f, 0.12f);
                case "squirrel": return new Color(0.7f, 0.42f, 0.22f);
                case "hedgehog": return new Color(0.55f, 0.4f, 0.3f);
                case "frog": return new Color(0.3f, 0.75f, 0.3f);
                case "bat": return new Color(0.4f, 0.3f, 0.5f);
                case "mole": return new Color(0.45f, 0.38f, 0.4f);
                case "bird": return new Color(0.25f, 0.55f, 0.95f);
                case "duck": return new Color(1f, 0.85f, 0.25f);
                case "turtle": return new Color(0.4f, 0.65f, 0.4f);
                case "goat": return new Color(0.92f, 0.9f, 0.85f);
                case "penguin": return new Color(0.2f, 0.25f, 0.35f);
                default: return new Color(0.8f, 0.6f, 0.9f);
            }
        }
    }
}
