using System;
using System.Collections;
using System.Collections.Generic;
using Bento.Core;
using Bento.Core.Testing;
using Bento.Mechanics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Bento.Tests
{
    /// <summary>Ajudas dos testes de vilões do cartão 61: chão, jogo, criança caindo na cabeça, sons gravados.</summary>
    public sealed class VillainsKit : IDisposable
    {
        public readonly GameContext Game;
        public readonly FakePlayer Player;
        public readonly RecordingAudio Audio = new RecordingAudio();
        private readonly GameObject _floor;
        private readonly List<GameObject> _extra = new List<GameObject>();

        public VillainsKit(int difficulty = 1)
        {
            Game = TestKit.Game(out Player, out _, new Vector3(0f, 0f, 60f));
            Game.Audio = Audio;
            _floor = TestKit.Floor(160f);
            VillainMechanics.Register(Game.Mechanics);
            if (!Game.Mechanics.Has("heart")) BasicMechanics.Register(Game.Mechanics);
            if (difficulty > 0) Game.Inventory.Add(Difficulty.SaveKind, difficulty);
            Player.RespawnPoint = new Vector3(0f, 0f, 60f);
        }

        public void Dispose()
        {
            foreach (var go in _extra) if (go != null) Object.Destroy(go);
            Object.Destroy(_floor);
            Object.Destroy(Game.LevelRoot.gameObject);
            Object.Destroy(Player.Body.gameObject);
        }

        public T Spawn<T>(string name, Vector3 at, string args = "", float yaw = 0f) where T : Component =>
            Game.Mechanics.Spawn(name, TestKit.At(Game, at, args, yaw)).GetComponent<T>();

        public GameObject Wall(Vector3 center, Vector3 size)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = center;
            wall.transform.localScale = size;
            _extra.Add(wall);
            Physics.SyncTransforms();
            return wall;
        }

        public void PlayerAt(float x, float z, float y = 0f) => Player.Teleport(new Vector3(x, y, z), 0f);

        public int Shots() => Game.LevelRoot.GetComponentsInChildren<VillainShot>().Length;

        public int Marks()
        {
            var n = 0;
            foreach (Transform t in Game.LevelRoot) if (t.name == "TargetMark") n++;
            return n;
        }

        public static IEnumerator Until(Func<bool> done, float maxS)
        {
            for (var t = 0f; t < maxS && !done(); t += Time.deltaTime) yield return null;
        }

        /// <summary>A criança cai em cima da cabeça até um golpe contar (ou passar da cabeça); depois vai para longe.</summary>
        public IEnumerator StompOn(Baddie b, float topM = -1f)
        {
            var hits = b.HitsLeft;
            var at = b.transform.position;
            var top = at.y + (topM > 0f ? topM : b.HeightM);
            Player.Grounded = false;
            for (var y = top + 0.6f; y > top - 0.7f && b != null && b.HitsLeft == hits && b.State != BaddieState.Captured; y -= 0.08f)
            {
                Player.Velocity = new Vector3(0f, -6f, 0f);
                Player.Body.position = new Vector3(at.x, y, at.z);
                yield return null;
            }
            Player.Grounded = true;
            Player.Velocity = Vector3.zero;
            PlayerAt(at.x, at.z + 30f);
        }

        /// <summary>Bolha até ir para a mochila (com espera do atordoamento entre uma e outra).</summary>
        public IEnumerator BubbleUntilBeaten(Baddie b, int max = 12)
        {
            for (var i = 0; i < max && b != null && b.State != BaddieState.Captured; i++)
            {
                ((IBubbleTarget)b).OnBubbleHit();
                yield return null;
            }
        }
    }

    /// <summary>Som falso que guarda o nome de tudo que tocou.</summary>
    public sealed class RecordingAudio : IAudio
    {
        public readonly List<string> Played = new List<string>();
        public void Play(string cue, Vector3? at = null, float volume = 1f) => Played.Add(cue);
        public int Count(string cue) { var n = 0; foreach (var c in Played) if (c == cue) n++; return n; }
    }
}
