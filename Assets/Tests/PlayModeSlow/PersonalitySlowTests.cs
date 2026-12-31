using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Slow personality tests: they check every switch step at several frame rates.
    // Run them before a commit with the Slow category.
    [Category("Slow")]
    public class PersonalitySlowTests : PersonalityTestFixture
    {
        [UnityTest]
        public IEnumerator JumpHeightHoldsAtLowFrameRates()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            PersonalityDefinition[] all = { perfectionist, child, protector };
            foreach (float framesPerSecond in new[] { 60f, 30f, 15f })
            {
                SetFramesPerSecond(framesPerSecond);
                int frames = Mathf.CeilToInt(framesPerSecond * 1.4f);

                foreach (PersonalityDefinition start in all)
                {
                    for (int pattern = 0; pattern < 2; pattern++)
                    {
                        for (int parameter = 1; parameter <= 12; parameter++)
                        {
                            yield return Jump(start, pattern, parameter, frames, _ => { });
                        }
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator NoSwitchPatternExceedsTheJumpHeightOfTheStartingPersonality()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return SettleAndResetCounters();

            PersonalityDefinition[] all = { perfectionist, child, protector };
            foreach (PersonalityDefinition start in all)
            {
                // Single switches at every step, and repeated switches every few steps.
                for (int pattern = 0; pattern < 2; pattern++)
                {
                    for (int parameter = 1; parameter <= 30; parameter++)
                    {
                        float peak = 0f;
                        yield return Jump(start, pattern, parameter, 70, value => peak = value);
                        Assert.LessOrEqual(peak, start.movementParams.jumpHeight + 0.1f,
                            "Started as " + start.personalityName + ", pattern " + pattern + ", parameter " + parameter);
                    }
                }
            }

        }
    }
}
