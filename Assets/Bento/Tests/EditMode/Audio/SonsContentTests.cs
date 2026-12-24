using System;
using System.Linq;
using System.Reflection;
using Bento.Core;
using Bento.Mechanics;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    /// <summary>Cartão 85: todo tipo de vilão tem som de reparar, avisar, apanhar, ficar preso e ir para a mochila.</summary>
    public class SonsContentTests
    {
        private static readonly string[] Kinds = { "notice", "warn", "hit", "trapped", "defeat" };

        [Test]
        public void TodoVilaoTemSonsDeReacao()
        {
            var click = CueLibrary.Samples(Cue.UiTap);
            var types = typeof(Baddie).Assembly.GetTypes().Where(t => typeof(Baddie).IsAssignableFrom(t) && !t.IsAbstract).ToList();
            Assert.Greater(types.Count, 40);
            var voiceProp = typeof(Baddie).GetProperty("Voice", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(voiceProp, "Baddie.Voice");
            var go = new GameObject("sons-content");
            try
            {
                foreach (var t in types)
                {
                    var b = (Baddie)go.AddComponent(t);
                    var voice = (string)voiceProp.GetValue(b);
                    UnityEngine.Object.DestroyImmediate(b);
                    Assert.IsFalse(string.IsNullOrEmpty(voice), t.Name);
                    foreach (var k in Kinds)
                    {
                        var cue = "voice_" + voice + "_" + k;
                        var d = CueLibrary.Samples(cue);
                        Assert.IsNotNull(d, t.Name + ": " + cue + " sem som");
                        Assert.AreNotEqual(click, d, t.Name + ": " + cue + " caiu no clique");
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
            Assert.IsNotNull(CueLibrary.Samples(Cue.VillainCaptured));
            Assert.IsNotNull(CueLibrary.Samples("voice_chaser_notice"), "Villain (chaser/patrol) usa a voz chaser");
        }
    }
}
