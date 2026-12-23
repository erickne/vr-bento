using System;
using Bento.Core;
using NUnit.Framework;
using UnityEngine;

namespace Bento.Tests
{
    public class SessionClockTests
    {
        private DateTime _now;
        private readonly DateTime _day1 = new DateTime(2031, 3, 4, 10, 0, 0);
        private readonly DateTime _day2 = new DateTime(2031, 3, 5, 0, 5, 0);

        [SetUp]
        public void SetUp()
        {
            _now = _day1;
            Clean();
        }

        [TearDown]
        public void TearDown() => Clean();

        private void Clean()
        {
            PlayerPrefs.DeleteKey(SessionClock.DayKey(_day1));
            PlayerPrefs.DeleteKey(SessionClock.DayKey(_day2));
            PlayerPrefs.DeleteKey(SessionClock.LimitKey);
        }

        private SessionClock Make() => new SessionClock(() => _now);

        [Test]
        public void CountsOnlyWhilePlaying()
        {
            var clock = Make();
            clock.Tick(5f);
            Assert.AreEqual(0f, clock.TodaySeconds);

            clock.Playing = true;
            clock.Tick(5f);
            clock.Playing = false;
            clock.Tick(5f);

            Assert.AreEqual(5f, clock.TodaySeconds, 0.001f);
            Assert.AreEqual(5f, clock.SessionSeconds, 0.001f);
        }

        [Test]
        public void NewDayResetsToday()
        {
            var clock = Make();
            clock.Playing = true;
            clock.Tick(100f);
            _now = _day2;
            clock.Tick(1f);

            Assert.AreEqual(1f, clock.TodaySeconds, 0.001f);
            Assert.AreEqual(101f, clock.SessionSeconds, 0.001f);
            Assert.AreEqual(100f, PlayerPrefs.GetFloat(SessionClock.DayKey(_day1)), 0.001f);
        }

        [Test]
        public void OverLimitAfterTenMinutes()
        {
            var clock = Make();
            clock.Playing = true;
            clock.LimitMinutes = 10;
            clock.Tick(599f);
            Assert.IsFalse(clock.OverLimit);
            clock.Tick(2f);
            Assert.IsTrue(clock.OverLimit);
            clock.LimitMinutes = 0;
            Assert.IsFalse(clock.OverLimit);
        }

        [Test]
        public void FlushSavesAndNewClockReadsIt()
        {
            var clock = Make();
            clock.Playing = true;
            clock.Tick(12f);
            Assert.IsFalse(PlayerPrefs.HasKey(SessionClock.DayKey(_day1)));
            clock.Flush();

            Assert.AreEqual(12f, PlayerPrefs.GetFloat(SessionClock.DayKey(_day1)), 0.001f);
            Assert.AreEqual(12f, Make().TodaySeconds, 0.001f);
        }

        [Test]
        public void SavesByItselfEveryThirtySeconds()
        {
            var clock = Make();
            clock.Playing = true;
            clock.Tick(29f);
            Assert.IsFalse(PlayerPrefs.HasKey(SessionClock.DayKey(_day1)));
            clock.Tick(2f);
            Assert.AreEqual(31f, PlayerPrefs.GetFloat(SessionClock.DayKey(_day1)), 0.001f);
        }

        [Test]
        public void LimitIsClampedAndRemembered()
        {
            var clock = Make();
            clock.LimitMinutes = 500;
            Assert.AreEqual(SessionClock.MaxLimitMinutes, clock.LimitMinutes);
            clock.LimitMinutes = -10;
            Assert.AreEqual(0, clock.LimitMinutes);
            clock.LimitMinutes = 30;
            Assert.AreEqual(30, Make().LimitMinutes);
        }
    }
}
