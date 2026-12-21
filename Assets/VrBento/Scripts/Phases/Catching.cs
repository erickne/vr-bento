using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBento
{
    /// <summary>
    /// Borboleta fujona: passeia pelo mundo e se afasta quando a criança chega perto. Só a rede pega
    /// (sem violência: ela vai para dentro de uma bolha e sai voando feliz).
    /// </summary>
    public sealed class Critter : MonoBehaviour
    {
        public static readonly List<Critter> All = new List<Critter>();

        private const float WanderSpeed = 0.8f;
        private const float FleeSpeed = 2.3f; // mais que andar (1,6) e menos que correr (3): dá para alcançar correndo
        private const float FleeDistance = 6f;

        private Transform _player;
        private float _radius;
        private Vector3 _goal;
        private float _height, _phase;
        private Transform _left, _right;

        public event Action<Critter> Caught;

        public static Critter Spawn(Transform parent, Vector3 position, Transform player, float radius, Color color)
        {
            var critter = new GameObject("Borboleta").AddComponent<Critter>();
            critter.transform.SetParent(parent, false);
            critter.transform.position = position;
            critter._player = player;
            critter._radius = radius;
            critter._height = UnityEngine.Random.Range(1f, 1.8f);
            critter._phase = UnityEngine.Random.value * 6f;
            critter._goal = position;
            LowPoly.Part(PrimitiveType.Capsule, critter.transform, Vector3.zero, new Vector3(0.07f, 0.14f, 0.07f), new Color(0.2f, 0.15f, 0.25f))
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            critter._left = Wing(critter.transform, -1f, color);
            critter._right = Wing(critter.transform, 1f, color);

            var voice = critter.gameObject.AddComponent<AudioSource>();
            voice.clip = SoundSynth.Call("critter", 1700f, 500f, 0.45f, 0.12f, 2f);
            voice.loop = true;
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 1f;
            voice.maxDistance = 14f;
            voice.volume = 0.35f;
            voice.Play();
            All.Add(critter);
            return critter;
        }

        private static Transform Wing(Transform body, float side, Color color)
        {
            var hinge = new GameObject("Asa").transform;
            hinge.SetParent(body, false);
            LowPoly.Part(PrimitiveType.Cube, hinge, new Vector3(side * 0.13f, 0f, 0f), new Vector3(0.26f, 0.01f, 0.2f), color);
            return hinge;
        }

        public void Catch()
        {
            AudioSource.PlayClipAtPoint(SoundSynth.Found(), transform.position);
            All.Remove(this);
            Caught?.Invoke(this);
            Destroy(gameObject);
        }

        private void OnDestroy() => All.Remove(this);

        private void Update()
        {
            var flap = Mathf.Sin(Time.time * 14f + _phase) * 40f;
            _left.localRotation = Quaternion.Euler(0f, 0f, -flap);
            _right.localRotation = Quaternion.Euler(0f, 0f, flap);

            var position = transform.position;
            var away = position - _player.position;
            away.y = 0f;
            Vector3 heading;
            float speed;
            if (away.magnitude < FleeDistance)
            {
                heading = away.normalized;
                speed = FleeSpeed;
            }
            else
            {
                if ((_goal - position).sqrMagnitude < 1f) _goal = Placement.Spot(new System.Random(Time.frameCount), 2f, _radius - 3f);
                heading = _goal - position;
                heading.y = 0f;
                heading.Normalize();
                speed = WanderSpeed;
            }
            position += heading * (speed * Time.deltaTime);
            // Não sai do mapa: se for empurrada para a borda, desliza de volta.
            var flat = new Vector3(position.x, 0f, position.z);
            if (flat.magnitude > _radius - 2f) flat = flat.normalized * (_radius - 2f);
            position = new Vector3(flat.x, _height + Mathf.Sin(Time.time * 2f + _phase) * 0.2f, flat.z);
            transform.position = position;
            if (heading.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(heading);
        }
    }

    /// <summary>Rede lançada: uma bolha que voa reto e leva a primeira borboleta que tocar.</summary>
    public sealed class CaptureNet : MonoBehaviour
    {
        private const float Speed = 11f;
        private const float Range = 9f;
        private const float Reach = 1.1f;

        private Vector3 _direction;
        private float _travelled;

        public static void Throw(Vector3 from, Vector3 direction)
        {
            var net = new GameObject("Rede").AddComponent<CaptureNet>();
            net.transform.position = from;
            net._direction = direction.normalized;
            LowPoly.Part(PrimitiveType.Sphere, net.transform, Vector3.zero, Vector3.one * 0.5f, new Color(0.7f, 0.9f, 1f));
            AudioSource.PlayClipAtPoint(SoundSynth.Note(330f), from, 0.6f);
        }

        private void Update()
        {
            var step = Speed * Time.deltaTime;
            transform.position += _direction * step;
            _travelled += step;
            transform.localScale = Vector3.one * (1f + _travelled * 0.15f);

            foreach (var critter in Critter.All.ToArray())
            {
                if (Vector3.Distance(critter.transform.position, transform.position) > Reach * transform.localScale.x) continue;
                critter.Catch();
                Destroy(gameObject);
                return;
            }
            if (_travelled > Range) Destroy(gameObject);
        }
    }

    /// <summary>Missão: pegar todas as borboletas com a rede.</summary>
    public sealed class CatchObjective : Objective
    {
        private int _left, _total;

        protected override void Build(int count)
        {
            _total = _left = count;
            var colors = World.Biome.Creatures;
            for (var i = 0; i < count; i++)
            {
                var critter = Critter.Spawn(World.transform, Spot(5f) + Vector3.up * 1.2f, Head, World.Biome.Radius, colors[i % colors.Length].Color);
                World.Track(critter.transform);
                critter.Caught += OnCaught;
            }
        }

        private void OnCaught(Critter critter)
        {
            World.Untrack(critter.transform);
            _left--;
            Narrator.Show($"Borboletas: {_total - _left}/{_total}", 3f);
            if (_left == 0) Finish();
        }

        protected override void Cleanup()
        {
            foreach (var critter in Critter.All.ToArray())
            {
                World.Untrack(critter.transform);
                Destroy(critter.gameObject);
            }
        }
    }
}
