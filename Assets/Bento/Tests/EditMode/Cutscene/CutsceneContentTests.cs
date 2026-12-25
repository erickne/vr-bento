using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>As cenas de história das duas historinhas apontam para fases, missões, áudios e adereços que existem.</summary>
    public class CutsceneContentTests
    {
        private static readonly string[] Stories = { "nave-do-bipe", "espaco" };

        private static CutsceneBook Book(string story)
        {
            var asset = Resources.Load<TextAsset>(Cutscene.Path(story));
            Assert.IsNotNull(asset, $"falta {Cutscene.Path(story)}.json");
            return CutsceneBook.FromJson(asset.text);
        }

        [Test]
        public void EverySceneHitsARealLevelAndMission([ValueSource(nameof(Stories))] string story)
        {
            var book = Book(story);
            Assert.Greater(book.scenes.Length, 0);
            var ids = new HashSet<string>();
            foreach (var s in book.scenes)
            {
                Assert.IsTrue(ids.Add(s.id), $"id repetido {s.id}");
                var level = LevelLoader.Load(story, s.level);
                Assert.IsNotNull(level, $"{s.id}: fase {s.level} não existe");
                CollectionAssert.Contains(Cutscene.Triggers, s.trigger, s.id);
                if (s.trigger == Cutscene.MissionStart || s.trigger == Cutscene.MissionEnd)
                    Assert.IsTrue(level.missions.Any(m => m.id == s.mission), $"{s.id}: missão {s.mission} não existe em {s.level}");
                if (s.trigger == Cutscene.Event) Assert.IsFalse(string.IsNullOrEmpty(s.@event), s.id);
            }
        }

        [Test]
        public void ShotsActionsAndPropsUseTheVocabulary([ValueSource(nameof(Stories))] string story)
        {
            foreach (var s in Book(story).scenes)
            {
                Assert.Greater(s.shots.Length, 0, s.id);
                foreach (var shot in s.shots) CollectionAssert.Contains(Cutscene.Shots, shot.type, s.id);
                var names = new HashSet<string>();
                foreach (var a in s.actions.OrderBy(a => a.at))
                {
                    CollectionAssert.Contains(Cutscene.Actions, a.act, s.id);
                    if (a.act == Cutscene.ActSpawn)
                    {
                        CollectionAssert.Contains(StoryProps.Kinds, a.prop, $"{s.id}: adereço {a.prop}");
                        names.Add(a.name);
                    }
                    foreach (var spec in new[] { a.actor, a.target })
                        if (spec != null && spec.StartsWith("prop:"))
                            CollectionAssert.Contains(names, spec.Substring(5), $"{s.id}: {spec} antes de nascer");
                }
                foreach (var shot in s.shots)
                    if (shot.target.StartsWith("prop:")) CollectionAssert.Contains(names, shot.target.Substring(5), $"{s.id}: tomada em {shot.target}");
            }
        }

        [Test]
        public void EveryVoiceClipExists([ValueSource(nameof(Stories))] string story)
        {
            foreach (var s in Book(story).scenes)
                Assert.IsTrue(File.Exists($"Assets/Bento/Resources/{Narration.ClipPath(story, s.Clip)}.mp3"), $"falta o áudio {s.Clip}");
        }

        [Test]
        public void AllTwentyFiveScenesAndOnlyTheSmokeHandReplacesTheOutro()
        {
            var all = Stories.SelectMany(st => Book(st).scenes).ToArray();
            Assert.AreEqual(25, all.Length);
            CollectionAssert.AreEqual(new[] { "cena-mao-de-fumaca" }, all.Where(s => s.replacesOutro).Select(s => s.id).ToArray());
            var bunny = all.Single(s => s.id == "cena-coelhinho");
            Assert.AreEqual(Cutscene.Event, bunny.trigger);
            Assert.AreEqual("collect:mask", bunny.@event, "a capa caindo é o Hooded publicando a máscara");
        }

        [Test]
        public void UnknownPropIsLeftToTheDirector()
        {
            Assert.IsNull(StoryProps.Build("nao-existe", null));
        }

        [Test]
        public void NoTimeScaleInTheCutsceneCode()
        {
            var files = Directory.GetFiles("Assets/Bento/Core/Cutscene", "*.cs").Concat(new[] { "Assets/Bento/Core/Game/GamePause.cs" });
            foreach (var f in files) StringAssert.DoesNotContain("timeScale", File.ReadAllText(f), f);
        }

        [Test]
        public void ShotPosesAreFiniteAndLookAtTheTarget()
        {
            var hero = new Vector3(1f, 1f, 2f);
            var target = hero + new Vector3(3f, 0f, 10f);
            foreach (var type in Cutscene.Shots)
                for (var u = 0f; u <= 1f; u += 0.25f)
                {
                    var p = CutsceneCamera.Shot(type, u, hero, Vector3.forward, hero + Vector3.up, target);
                    Assert.IsFalse(float.IsNaN(p.position.x) || float.IsNaN(p.rotation.w), type);
                }
            var close = CutsceneCamera.Shot(Cutscene.ShotCloseup, 1f, hero, Vector3.forward, hero, target);
            var look = (target + Vector3.up * CutsceneCamera.TargetLookUpM - close.position).normalized;
            Assert.Greater(Vector3.Dot(close.rotation * Vector3.forward, look), 0.99f, "o close olha o alvo");
        }
    }
}
