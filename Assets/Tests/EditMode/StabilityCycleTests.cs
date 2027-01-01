using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace ProjectSplit.Character.Editor.Tests
{
    // The cycle of instability that the unstable platform and the fragmented structure share.
    public class StabilityCycleTests
    {
        private const float Step = 0.02f;

        private static void Run(StabilityCycle cycle, float seconds)
        {
            for (float time = 0f; time < seconds; time += Step)
            {
                cycle.Advance(Step);
            }
        }

        private static StabilityCycle NewCycle(float settle = 0.4f, float destabilize = 0.8f, float warning = 1f)
        {
            return new StabilityCycle(new StabilitySettings(settle, destabilize, warning));
        }

        [Test]
        public void ItStartsUnstableAndGoesThroughTheWholeCycle()
        {
            StabilityCycle cycle = NewCycle();
            Assert.AreEqual(StabilityState.Unstable, cycle.State);
            Assert.AreEqual(1f, cycle.Instability, 1e-6f);

            cycle.Stabilize(2f);
            Assert.AreEqual(StabilityState.Settling, cycle.State);

            Run(cycle, 0.5f);
            Assert.AreEqual(StabilityState.Stable, cycle.State);
            Assert.AreEqual(0f, cycle.Instability, 1e-6f);

            Run(cycle, 2.2f);
            Assert.AreEqual(StabilityState.Destabilizing, cycle.State);

            Run(cycle, 1f);
            Assert.AreEqual(StabilityState.Unstable, cycle.State);
        }

        [Test]
        public void TheStableTimeStartsWhenTheOrderedPositionIsReached()
        {
            StabilityCycle cycle = NewCycle(settle: 0.4f);
            cycle.Stabilize(2f);
            Run(cycle, 0.2f);
            Assert.AreEqual(0f, cycle.StableTimeLeft, "no time while settling");

            Run(cycle, 0.3f);
            Assert.AreEqual(StabilityState.Stable, cycle.State);
            Assert.AreEqual(2f, cycle.StableTimeLeft, 0.2f);
        }

        [Test]
        public void StabilizingAgainStartsTheTimeAgain()
        {
            StabilityCycle cycle = NewCycle();
            cycle.Stabilize(2f);
            Run(cycle, 1.5f);
            float before = cycle.StableTimeLeft;

            cycle.Stabilize(2f);

            Assert.Less(before, 1.5f);
            Assert.AreEqual(2f, cycle.StableTimeLeft, 1e-6f);
        }

        [Test]
        public void ItWarnsInTheLastSecondsOnly()
        {
            StabilityCycle cycle = NewCycle(warning: 1f);
            cycle.Stabilize(3f);
            Run(cycle, 0.6f);
            Assert.IsFalse(cycle.IsWarning);
            Assert.AreEqual(0f, cycle.WarningProgress);

            Run(cycle, 2.1f);
            Assert.IsTrue(cycle.IsWarning);
            Assert.Greater(cycle.WarningProgress, 0f);
            Assert.LessOrEqual(cycle.WarningProgress, 1f);
        }

        [Test]
        public void ItRaisesTheNewStateWhenTheStateChanges()
        {
            StabilityCycle cycle = NewCycle();
            var states = new System.Collections.Generic.List<StabilityState>();
            cycle.StateChanged += states.Add;

            cycle.Stabilize(1f);
            Run(cycle, 3f);

            CollectionAssert.AreEqual(
                new[] { StabilityState.Settling, StabilityState.Stable, StabilityState.Destabilizing, StabilityState.Unstable },
                states);
        }

        [Test]
        public void TheOwnDurationOfAnObjectReplacesTheOneOfTheAbility()
        {
            var settings = new StabilitySettings(0.4f, 0.8f, 1f);
            Assert.AreEqual(4f, settings.ResolveDuration(4f));

            settings.ownDuration = 9f;
            Assert.AreEqual(9f, settings.ResolveDuration(4f));
        }

        [Test]
        public void TheLookShowsDifferentColorsAndShakesOnlyDuringTheWarning()
        {
            var look = new StabilityLook();
            StabilityCycle cycle = NewCycle(warning: 1f);

            Color unstable = look.GetColor(cycle, 0f);
            Assert.AreEqual(Vector3.zero, look.GetShake(cycle, 0f));

            cycle.Stabilize(3f);
            Run(cycle, 1f);
            Color stable = look.GetColor(cycle, 0f);
            Assert.AreNotEqual(unstable, stable);
            Assert.AreEqual(Vector3.zero, look.GetShake(cycle, 0.3f));

            Run(cycle, 1.8f);
            Assert.IsTrue(cycle.IsWarning);
            Assert.Greater(look.GetShake(cycle, 0.3f).magnitude, 0f);
            Assert.AreNotEqual(stable, look.GetColor(cycle, 0.04f));
        }

        [Test]
        public void BothStabilizableObjectsUseTheSameCycleAndLookInsteadOfTheirOwnCopy()
        {
            foreach (Type type in new[] { typeof(UnstablePlatform), typeof(FragmentedStructure) })
            {
                Assert.IsTrue(typeof(IStabilizable).IsAssignableFrom(type), type.Name);
                Assert.IsNotNull(type.GetField("cycle", BindingFlags.Instance | BindingFlags.NonPublic), type.Name + " keeps a StabilityCycle.");
                Assert.AreEqual(typeof(StabilityCycle), type.GetField("cycle", BindingFlags.Instance | BindingFlags.NonPublic).FieldType);
                Assert.AreEqual(typeof(StabilityLook), type.GetField("look", BindingFlags.Instance | BindingFlags.NonPublic).FieldType);
                Assert.AreEqual(typeof(StabilitySettings), type.GetField("stability", BindingFlags.Instance | BindingFlags.NonPublic).FieldType);

                foreach (string duplicated in new[] { "settleDuration", "destabilizeDuration", "warningTime", "warningShake", "warningFlashRate", "stableColor", "unstableColor", "warningColor" })
                {
                    Assert.IsNull(type.GetField(duplicated, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public), type.Name + " must not declare " + duplicated + " again.");
                }
            }
        }
    }
}
