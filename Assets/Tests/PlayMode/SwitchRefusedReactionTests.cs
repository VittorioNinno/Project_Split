using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // The character shakes for a moment when a switch is refused for lack of room.
    public class SwitchRefusedReactionTests : PersonalityTestFixture
    {
        private SwitchRefusedReaction reaction;
        private Transform capsule;

        [UnityTest]
        public IEnumerator ARefusedSwitchShakesTheCapsuleAndPutsItBack()
        {
            yield return StartUnderALowCeiling();

            Assert.IsFalse(personalityBody.TrySwitchTo(perfectionist));
            Assert.IsTrue(reaction.IsReacting);

            float widest = 0f;
            for (int frame = 0; frame < 25; frame++)
            {
                yield return null;
                widest = Mathf.Max(widest, Mathf.Abs(capsule.localPosition.x));
            }

            Assert.Greater(widest, 0.02f, "The capsule moves sideways.");

            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(reaction.IsReacting);
            Assert.AreEqual(Vector3.zero, capsule.localPosition, "The capsule is back in place.");
        }

        [UnityTest]
        public IEnumerator AnAcceptedSwitchDoesNotShakeTheCapsule()
        {
            Floor();
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            BuildReaction();
            yield return SettleAndResetCounters();

            Assert.IsTrue(personalityBody.TrySwitchTo(perfectionist));
            yield return null;
            Assert.IsFalse(reaction.IsReacting);
        }

        [UnityTest]
        public IEnumerator AReactionWithoutABodyIsDisabledWithAnError()
        {
            var reactionObject = new GameObject("Reaction");
            created.Add(reactionObject);
            reactionObject.SetActive(false);
            var built = reactionObject.AddComponent<SwitchRefusedReaction>();

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("needs a body and a visual"));
            reactionObject.SetActive(true);
            yield return null;

            Assert.IsFalse(built.enabled);
        }

        private IEnumerator StartUnderALowCeiling()
        {
            Floor();
            Box(new Vector3(0f, 2f, 0f), new Vector3(20f, 1f, 8f));
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), child);
            BuildReaction();
            yield return SettleAndResetCounters();
        }

        private void BuildReaction()
        {
            capsule = player.GetComponentInChildren<MeshRenderer>().transform;

            var reactionObject = new GameObject("Reaction");
            created.Add(reactionObject);
            reactionObject.SetActive(false);
            reaction = reactionObject.AddComponent<SwitchRefusedReaction>();
            SetField(reaction, "body", personalityBody);
            SetField(reaction, "visual", capsule);
            reactionObject.SetActive(true);
        }
    }
}
