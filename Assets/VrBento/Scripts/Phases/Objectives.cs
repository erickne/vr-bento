using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBento
{
    public enum Mechanic { None, Fruits, Crystals, Sequence, Cold, Heat, Catch }

    /// <summary>
    /// Primeira missão de um mundo: enquanto não termina, os bichos ficam quietos. Cada tipo é uma
    /// mecânica diferente (coletar, acender com a lanterna, repetir uma melodia).
    /// </summary>
    public abstract class Objective : MonoBehaviour
    {
        protected BiomePhase World;
        protected Transform Head;
        protected System.Random Random;
        private bool _done;

        public event Action Completed;

        /// <summary>Para o teste e para retomar um checkpoint.</summary>
        public void ForceComplete() => Finish();

        protected void Finish()
        {
            if (_done) return;
            _done = true;
            Cleanup();
            Completed?.Invoke();
        }

        /// <summary>Tira do mapa e do radar o que sobrou (também ao cumprir a missão à força).</summary>
        protected virtual void Cleanup() { }

        protected abstract void Build(int count);

        public static Objective Start(BiomePhase world, System.Random random, Transform head, Mechanic mechanic, int count)
        {
            Objective objective;
            switch (mechanic)
            {
                case Mechanic.Catch: objective = world.gameObject.AddComponent<CatchObjective>(); break;
                case Mechanic.Fruits: objective = world.gameObject.AddComponent<FruitsObjective>(); break;
                case Mechanic.Crystals: objective = world.gameObject.AddComponent<CrystalsObjective>(); break;
                case Mechanic.Sequence: objective = world.gameObject.AddComponent<SequenceObjective>(); break;
                default: return null;
            }
            objective.World = world;
            objective.Head = head;
            objective.Random = random;
            objective.Build(count);
            return objective;
        }

        protected Vector3 Spot(float min) => Placement.Spot(Random, min, World.Biome.Radius - 3f);

        protected float FlatDistance(Vector3 point)
        {
            var offset = Head.position - point;
            offset.y = 0f;
            return offset.magnitude;
        }
    }

    /// <summary>Coletar frutas espalhadas.</summary>
    public sealed class FruitsObjective : Objective
    {
        private readonly List<Transform> _fruits = new List<Transform>();
        private int _total;

        protected override void Build(int count)
        {
            _total = count;
            for (var i = 0; i < count; i++)
            {
                var fruit = new GameObject("Fruit").transform;
                fruit.SetParent(World.transform, false);
                fruit.localPosition = Spot(5f);
                LowPoly.Part(PrimitiveType.Sphere, fruit, new Vector3(0f, 0.35f, 0f), Vector3.one * 0.4f, new Color(0.9f, 0.15f, 0.15f));
                LowPoly.Part(PrimitiveType.Cylinder, fruit, new Vector3(0f, 0.58f, 0f), new Vector3(0.04f, 0.06f, 0.04f), new Color(0.4f, 0.25f, 0.1f));
                LowPoly.Cone(fruit, new Vector3(0.06f, 0.62f, 0f), new Vector3(0.12f, 0.1f, 0.06f), new Color(0.2f, 0.7f, 0.2f));
                _fruits.Add(fruit);
                World.Track(fruit);
            }
        }

        private void Update()
        {
            for (var i = _fruits.Count - 1; i >= 0; i--)
            {
                var fruit = _fruits[i];
                fruit.Rotate(0f, 80f * Time.deltaTime, 0f);
                if (FlatDistance(fruit.position) > 1f) continue;
                AudioSource.PlayClipAtPoint(SoundSynth.Found(), Head.position);
                World.Untrack(fruit);
                Destroy(fruit.gameObject);
                _fruits.RemoveAt(i);
                Narrator.Show($"Frutas: {_total - _fruits.Count}/{_total}", 3f);
            }
            if (_fruits.Count == 0) Finish();
        }

        protected override void Cleanup()
        {
            foreach (var fruit in _fruits)
            {
                World.Untrack(fruit);
                Destroy(fruit.gameObject);
            }
            _fruits.Clear();
        }
    }

    /// <summary>Acender cristais apontando a lanterna para eles por um tempinho.</summary>
    public sealed class CrystalsObjective : Objective
    {
        private const float GazeSeconds = 2f;
        private const float GazeAngle = 9f;
        private const float GazeRange = 12f;
        private static readonly Color Off = new Color(0.25f, 0.35f, 0.5f), On = new Color(0.6f, 1f, 1f);

        private readonly List<Transform> _crystals = new List<Transform>();
        private float[] _charge;
        private bool[] _lit;

        protected override void Build(int count)
        {
            _charge = new float[count];
            _lit = new bool[count];
            for (var i = 0; i < count; i++)
            {
                var crystal = new GameObject("Crystal").transform;
                crystal.SetParent(World.transform, false);
                crystal.localPosition = Spot(6f);
                LowPoly.Cone(crystal, Vector3.zero, new Vector3(0.5f, 1.3f, 0.5f), Off);
                _crystals.Add(crystal);
                World.Track(crystal);
            }
        }

        private void Update()
        {
            var lantern = World.Hands != null && World.Hands.Current == Tool.Lanterna;
            var lit = 0;
            for (var i = 0; i < _crystals.Count; i++)
            {
                if (_lit[i]) { lit++; continue; }
                var toCrystal = _crystals[i].position + Vector3.up * 0.6f - Head.position;
                var aimed = lantern && toCrystal.magnitude < GazeRange && Vector3.Angle(Head.forward, toCrystal) < GazeAngle;
                _charge[i] = aimed ? _charge[i] + Time.deltaTime : Mathf.Max(0f, _charge[i] - Time.deltaTime);
                // Cresce um pouco enquanto carrega, para a criança ver que está funcionando.
                _crystals[i].localScale = Vector3.one * (1f + 0.25f * Mathf.Clamp01(_charge[i] / GazeSeconds));
                if (_charge[i] < GazeSeconds) continue;

                _lit[i] = true;
                lit++;
                foreach (var part in _crystals[i].GetComponentsInChildren<MeshRenderer>()) part.sharedMaterial = LowPoly.Paint(On);
                AudioSource.PlayClipAtPoint(SoundSynth.Found(), _crystals[i].position);
                World.Untrack(_crystals[i]);
                Narrator.Show($"Cristais: {lit}/{_crystals.Count}", 3f);
            }
            if (lit == _crystals.Count) Finish();
        }

        protected override void Cleanup()
        {
            foreach (var crystal in _crystals) World.Untrack(crystal);
        }
    }

    /// <summary>Quatro bolinhas coloridas tocam uma melodia; é preciso pisar nelas na mesma ordem.</summary>
    public sealed class SequenceObjective : Objective
    {
        private const int Pads = 4;
        private const float StepSeconds = 0.9f;
        private static readonly float[] Pitch = { 523f, 659f, 784f, 1047f };
        private static readonly Color[] Colors =
        {
            new Color(0.9f, 0.25f, 0.25f), new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.85f, 0.4f), new Color(0.3f, 0.5f, 1f),
        };

        private readonly Transform[] _pads = new Transform[Pads];
        private SequenceGame _game;
        private int _on = -1;
        private bool _playing;
        private float _glow;

        protected override void Build(int count)
        {
            for (var i = 0; i < Pads; i++)
            {
                var angle = i * Mathf.PI * 2f / Pads + Mathf.PI * 0.25f;
                var pad = new GameObject("Pad").transform;
                pad.SetParent(World.transform, false);
                pad.localPosition = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 5f;
                LowPoly.Part(PrimitiveType.Cylinder, pad, new Vector3(0f, 0.05f, 0f), new Vector3(1.4f, 0.05f, 1.4f), Colors[i]);
                _pads[i] = pad;
                World.Track(pad);
            }
            var order = new int[count];
            for (var i = 0; i < count; i++) order[i] = Random.Next(Pads);
            _game = new SequenceGame(order);
            StartCoroutine(Play(2.5f));
        }

        private System.Collections.IEnumerator Play(float delay)
        {
            _playing = true;
            yield return new WaitForSeconds(delay);
            foreach (var pad in _game.Order)
            {
                Light(pad);
                yield return new WaitForSeconds(StepSeconds);
            }
            _playing = false;
        }

        private void Light(int pad)
        {
            _on = pad;
            _glow = 0.6f;
            AudioSource.PlayClipAtPoint(SoundSynth.Note(Pitch[pad]), _pads[pad].position);
        }

        private int _standing = -1;

        private void Update()
        {
            // A bolinha acesa incha e volta ao normal.
            _glow = Mathf.Max(0f, _glow - Time.deltaTime);
            for (var i = 0; i < Pads; i++)
                _pads[i].localScale = Vector3.one * (i == _on && _glow > 0f ? 1.3f : 1f);

            if (PlayerInput.UsePressed && !_playing)
            {
                StopAllCoroutines();
                StartCoroutine(Play(0.3f));
            }
            if (_playing) return;

            var near = -1;
            for (var i = 0; i < Pads; i++)
                if (FlatDistance(_pads[i].position) < 1f) near = i;
            if (near == _standing) return;
            _standing = near;
            if (near < 0) return;

            Light(near);
            switch (_game.Press(near))
            {
                case PadResult.Wrong:
                    AudioSource.PlayClipAtPoint(SoundSynth.Buzz(), Head.position);
                    Narrator.Say("errou");
                    StartCoroutine(Play(2f));
                    break;
                case PadResult.Complete:
                    Finish();
                    break;
            }
        }

        protected override void Cleanup()
        {
            StopAllCoroutines();
            _playing = true;
            foreach (var pad in _pads) World.Untrack(pad);
        }
    }
}
