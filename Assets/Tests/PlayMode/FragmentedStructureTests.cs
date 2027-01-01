using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectSplit.Character.Tests
{
    // Play mode tests for the fragmented structure: the chaos, the reassembly, the solid time, the warning and the push out.
    public class FragmentedStructureTests : PersonalityTestFixture
    {
        private static readonly Vector3 PieceSize = new Vector3(1.6f, 0.5f, 2.5f);

        private StabilizeAbility stabilize;

        [SetUp]
        public void CreateStabilize()
        {
            stabilize = ScriptableObject.CreateInstance<StabilizeAbility>();
            stabilize.radius = 6f;
            stabilize.duration = 2f;
            stabilize.cooldown = 1f;
            stabilize.waveDuration = 0.35f;
            createdAssets.Add(stabilize);

            perfectionist.abilities = new AbilityDefinition[] { stabilize };
        }

        // The chaos

        [UnityTest]
        public IEnumerator InTheChaosThePiecesAreScatteredTurnedAndWithoutCollision()
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 5);
            yield return null;

            Assert.AreEqual(StabilityState.Unstable, structure.State);
            Assert.IsFalse(structure.IsSolid);

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                Assert.Greater((fragment.piece.localPosition - fragment.orderedPosition).magnitude, 1f, "the piece is scattered");
                Assert.Greater(Quaternion.Angle(fragment.piece.localRotation, fragment.orderedRotation), 20f, "the piece is turned");
            }

            foreach (Collider collider in structure.SolidColliders)
            {
                Assert.IsFalse(collider.enabled);
            }

            Assert.IsFalse(Physics.Raycast(new Vector3(0f, 9f, 0f), Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore), "a falling character would go through");
        }

        [UnityTest]
        public IEnumerator InTheChaosThePiecesFloatAroundInsteadOfStandingStill()
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 3);
            yield return null;
            Vector3 before = structure.Pieces[0].piece.localPosition;

            yield return new WaitForSeconds(0.5f);

            Assert.Greater((structure.Pieces[0].piece.localPosition - before).magnitude, 0.02f);
        }

        // The solid time

        [UnityTest]
        public IEnumerator ItBecomesSolidOnlyWhenTheReassemblyIsFinishedAndTheTimeStartsThen()
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 5);
            yield return null;

            structure.Stabilize(2f);
            int frames = 0;
            while (structure.State != StabilityState.Stable && frames < 200)
            {
                yield return new WaitForFixedUpdate();
                frames++;

                if (structure.State == StabilityState.Settling)
                {
                    Assert.IsFalse(structure.IsSolid, "not solid while the pieces are flying");
                    Assert.AreEqual(0f, structure.StableTimeLeft, "the time has not started");
                    foreach (Collider collider in structure.SolidColliders)
                    {
                        Assert.IsFalse(collider.enabled);
                    }
                }
            }

            Assert.AreEqual(StabilityState.Stable, structure.State);
            Assert.IsTrue(structure.IsSolid);
            Assert.AreEqual(2f, structure.StableTimeLeft, 0.05f, "the time starts when the structure is whole");

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                Assert.AreEqual(0f, (fragment.piece.localPosition - fragment.orderedPosition).magnitude, 1e-4f, "every piece is in place");
            }

            foreach (Collider collider in structure.SolidColliders)
            {
                Assert.IsTrue(collider.enabled);
            }

            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 9f, 0f), Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore));
            Assert.AreEqual(5.25f, hit.point.y, 0.01f);
        }

        [UnityTest]
        public IEnumerator TheReassemblyTakesAboutTheConfiguredTime([Values(0.2f, 0.4f, 0.8f)] float settleDuration)
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 3, settleDuration);
            yield return null;

            structure.Stabilize(3f);
            float start = Time.time;
            for (int i = 0; i < 300 && !structure.IsSolid; i++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.AreEqual(settleDuration, Time.time - start, 0.08f);
        }

        [UnityTest]
        public IEnumerator StabilizingAgainWhileSolidStartsTheTimeAgain()
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 3);
            yield return null;
            structure.Stabilize(2f);
            yield return StepsUntilTrue(() => structure.IsSolid, 200);
            yield return new WaitForSeconds(0.8f);
            float before = structure.StableTimeLeft;

            structure.Stabilize(2f);

            Assert.Less(before, 1.4f);
            Assert.AreEqual(2f, structure.StableTimeLeft, 0.05f);
            Assert.IsTrue(structure.IsSolid);
        }

        [UnityTest]
        public IEnumerator TheStructureCanHaveItsOwnDurationInsteadOfTheOneOfTheAbility()
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 3);
            structure.Stability.ownDuration = 7f;
            yield return null;

            structure.Stabilize(2f);
            yield return StepsUntilTrue(() => structure.IsSolid, 200);

            Assert.AreEqual(7f, structure.StableTimeLeft, 0.05f);
        }

        // The warning and the end

        [UnityTest]
        public IEnumerator BeforeTheEndItWarnsLikeAnUnstablePlatformThenScattersAndLosesCollision()
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 4);
            structure.Stability.destabilizeDuration = 0.5f;
            yield return null;

            structure.Stabilize(2.5f);
            yield return StepsUntilTrue(() => structure.IsSolid, 200);
            yield return null;
            Color stableColor = PieceColor(structure);
            Assert.IsFalse(structure.IsWarning);
            Vector3 placed = structure.Pieces[0].piece.localPosition;
            Assert.AreEqual(0f, (placed - structure.Pieces[0].orderedPosition).magnitude, 1e-4f, "a stable structure does not shake");

            yield return StepsUntilTrue(() => structure.IsWarning, 200);
            Assert.AreEqual(1f, structure.StableTimeLeft, 0.1f, "the warning is the last second");

            float largestShake = 0f;
            bool colorChanged = false;
            for (int frame = 0; frame < 40 && structure.IsWarning; frame++)
            {
                yield return null;
                largestShake = Mathf.Max(largestShake, (structure.Pieces[0].piece.localPosition - structure.Pieces[0].orderedPosition).magnitude);
                Color color = PieceColor(structure);
                colorChanged |= Mathf.Abs(color.r - stableColor.r) + Mathf.Abs(color.g - stableColor.g) + Mathf.Abs(color.b - stableColor.b) > 0.05f;
                Assert.IsTrue(structure.IsSolid, "it keeps its collision during the warning");
            }

            Assert.IsTrue(colorChanged, "the color flashes");
            Assert.Greater(largestShake, 0.005f, "the look shakes");

            yield return StepsUntilTrue(() => structure.State == StabilityState.Destabilizing, 200);
            Assert.IsFalse(structure.IsSolid, "the collision goes away when the pieces start to scatter");
            foreach (Collider collider in structure.SolidColliders)
            {
                Assert.IsFalse(collider.enabled);
            }

            yield return StepsUntilTrue(() => structure.State == StabilityState.Unstable, 200);
            Assert.Greater((structure.Pieces[0].piece.localPosition - structure.Pieces[0].orderedPosition).magnitude, 0.5f, "the pieces are scattered again");
        }

        // The silhouette

        [UnityTest]
        public IEnumerator InTheChaosAFaintSilhouetteShowsTheFinalShapeAndFadesWhenTheStructureIsWhole()
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 4);
            yield return null;

            Assert.AreEqual(4, structure.Silhouettes.Count);
            for (int i = 0; i < structure.Silhouettes.Count; i++)
            {
                Transform ghost = structure.Silhouettes[i].transform;
                Assert.AreEqual(0f, (ghost.localPosition - structure.Pieces[i].orderedPosition).magnitude, 1e-4f, "the silhouette is at the ordered pose");
                Assert.IsNull(ghost.GetComponent<Collider>());
            }

            float chaosAlpha = SilhouetteAlpha(structure);
            Assert.Greater(chaosAlpha, 0.05f, "it can be seen");
            Assert.Less(chaosAlpha, 0.5f, "but it is faint");

            structure.Stabilize(2f);
            yield return StepsUntilTrue(() => structure.IsSolid, 200);
            yield return null;

            Assert.AreEqual(0f, SilhouetteAlpha(structure), 0.01f);
        }

        // The reach of Stabilize

        [UnityTest]
        public IEnumerator StabilizeFindsTheStructureWhileItHasNoCollisionAndCountsItOnce()
        {
            Floor();
            FragmentedStructure near = BuildStructure(new Vector3(8f, 1.5f, 0f), 5);
            FragmentedStructure far = BuildStructure(new Vector3(30f, 1.5f, 0f), 5);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();

            yield return PressAbility();
            yield return Steps(3);

            Assert.AreNotEqual(StabilityState.Unstable, near.State, "the reach area lets the ability find it");
            Assert.AreEqual(StabilityState.Unstable, far.State);
            Assert.AreEqual(1, stabilizeEmitter.LastCount, "one structure, although it has many colliders");
        }

        // A character in the way

        [UnityTest]
        public IEnumerator ACharacterInTheSpaceIsPushedOutWhenTheStructureBecomesSolid()
        {
            Floor();
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 1f, 0f), 2, 0.3f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            bool squeezed = false;
            motor.Squeezed += () => squeezed = true;

            structure.Stabilize(5f);
            yield return StepsUntilTrue(() => structure.IsSolid, 200);
            yield return Steps(10);

            Assert.IsFalse(squeezed, "there was room to be pushed out");
            Assert.IsFalse(Overlaps(structure), "the character is free, not inside the structure");
            Assert.IsTrue(structure.IsSolid);
        }

        [UnityTest]
        public IEnumerator ACharacterThatCannotBePushedOutIsSqueezedInsteadOfTrapped()
        {
            Floor();
            // A closed corridor: a low ceiling and walls at both ends of the structure.
            Box(new Vector3(0f, 3.4f, 0f), new Vector3(20f, 2f, 8f));
            Box(new Vector3(-7.7f, 2f, 0f), new Vector3(1f, 4f, 8f));
            Box(new Vector3(7.7f, 2f, 0f), new Vector3(1f, 4f, 8f));
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 1.1f, 0f), 9, 0.3f);
            CreatePersonalityPlayer(new Vector3(0f, 1.05f, 0f), perfectionist);
            yield return Settle();
            bool squeezed = false;
            motor.Squeezed += () => squeezed = true;

            structure.Stabilize(5f);
            yield return StepsUntilTrue(() => structure.IsSolid, 200);
            yield return Steps(10);

            Assert.IsTrue(squeezed, "the motor reports that it cannot free the character");
        }

        // Helpers

        // The depth

        [UnityTest]
        public IEnumerator InTheChaosEveryPieceStaysBehindOrInFrontOfThePlayPlaneWhileItFloats()
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 8);
            float halfDepth = structure.Scatter.characterHalfDepth;

            for (int frame = 0; frame < 120; frame++)
            {
                yield return null;

                foreach (FragmentPiece fragment in structure.Pieces)
                {
                    Bounds box = fragment.piece.GetComponent<Renderer>().bounds;
                    Assert.IsTrue(box.max.z <= -halfDepth || box.min.z >= halfDepth, fragment.piece.name + " crossed the play plane at frame " + frame);
                }
            }
        }

        [UnityTest]
        public IEnumerator TheReassemblyAlignsInThePlaneBeforeSlidingAndTheScatterSlidesOutFirst()
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 6, 1.2f);
            structure.Stability.destabilizeDuration = 1.2f;
            yield return null;
            FragmentPiece fragment = structure.Pieces[0];
            int aligning = 0;
            int sliding = 0;

            structure.Stabilize(2.5f);
            while (structure.State == StabilityState.Settling)
            {
                yield return null;
                CheckMovementOrder(structure, fragment, ref aligning, ref sliding);
            }

            Assert.Greater(aligning, 3, "the reassembly has a part spent aligning");
            Assert.Greater(sliding, 3, "the reassembly has a part spent sliding");

            yield return StepsUntilTrue(() => structure.State == StabilityState.Destabilizing, 400);
            aligning = 0;
            sliding = 0;
            while (structure.State == StabilityState.Destabilizing)
            {
                yield return null;
                CheckMovementOrder(structure, fragment, ref aligning, ref sliding);
            }

            Assert.Greater(aligning, 3, "the scatter has a part spent spreading");
            Assert.Greater(sliding, 3, "the scatter has a part spent moving out along Z");
        }

        // While the structure is less scattered than the slide share, the piece is aligned and only moves along Z.
        // Above it, the piece is out of the plane, at its scattered depth apart from the floating.
        private static void CheckMovementOrder(FragmentedStructure structure, FragmentPiece fragment, ref int aligning, ref int sliding)
        {
            float slide = structure.Scatter.slideShare;
            float instability = structure.Instability;
            Vector3 position = fragment.piece.localPosition;

            if (instability > slide + 0.1f)
            {
                aligning++;
                Assert.AreEqual(fragment.scatteredPosition.z, position.z, structure.Floating + 0.02f, "it stays out of the plane while the plane movement goes on");
            }
            else if (instability < slide - 0.1f)
            {
                sliding++;
                Assert.AreEqual(0f, ((Vector2)position - (Vector2)fragment.orderedPosition).magnitude, 0.03f, "it is aligned while it slides along Z");
                Assert.AreEqual(0f, Quaternion.Angle(fragment.piece.localRotation, fragment.orderedRotation), 2f);
            }
        }

        // The colors

        [UnityTest]
        public IEnumerator TheFragmentsStayColdInTheChaosWhenWholeAndInTheWarningAndNeverOrange()
        {
            FragmentedStructure structure = BuildStructure(new Vector3(0f, 5f, 0f), 4);
            structure.Stability.destabilizeDuration = 0.5f;
            yield return null;
            AssertCold(PieceColor(structure), "in the chaos");

            structure.Stabilize(2.5f);
            yield return StepsUntilTrue(() => structure.IsSolid, 200);
            yield return null;
            AssertCold(PieceColor(structure), "when whole");

            yield return StepsUntilTrue(() => structure.IsWarning, 200);
            for (int frame = 0; frame < 40 && structure.IsWarning; frame++)
            {
                yield return null;
                AssertCold(PieceColor(structure), "in the warning");
            }
        }

        private static void AssertCold(Color color, string moment)
        {
            Color.RGBToHSV(color, out float hue, out float saturation, out _);
            Assert.GreaterOrEqual(hue, 0.45f, "the color is not cold " + moment);
            Assert.LessOrEqual(hue, 0.7f, "the color is not cold " + moment);
            Assert.Greater(saturation, 0.05f, moment);
        }

        private FragmentedStructure BuildStructure(Vector3 center, int pieceCount, float settleDuration = 0.4f)
        {
            var root = new GameObject("TestFragmentedStructure");
            root.SetActive(false);
            root.transform.position = center;
            root.AddComponent<Rigidbody>();
            var structure = root.AddComponent<FragmentedStructure>();

            var pieces = new List<FragmentPiece>();
            for (int i = 0; i < pieceCount; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(cube.GetComponent<Collider>());
                cube.transform.SetParent(root.transform, false);
                cube.transform.localScale = PieceSize;
                cube.transform.localPosition = new Vector3((i - (pieceCount - 1) * 0.5f) * PieceSize.x, 0f, 0f);
                pieces.Add(new FragmentPiece { piece = cube.transform, orderedPosition = cube.transform.localPosition });
            }

            structure.Scatter.seed = 7;
            FragmentScatter.Generate(pieces, structure.Scatter, structure.Floating, ScatterSurroundings.Empty);
            SetField(structure, "pieces", pieces);
            structure.Stability.settleDuration = settleDuration;

            var silhouette = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            createdAssets.Add(silhouette);
            SetField(structure, "silhouetteMaterial", silhouette);

            root.SetActive(true);
            created.Add(root);
            return structure;
        }

        private IEnumerator PressAbility()
        {
            AbilityButton(true);
            yield return Steps(2);
            AbilityButton(false);
            yield return Steps(1);
        }

        private IEnumerator StepsUntilTrue(System.Func<bool> condition, int maxFrames)
        {
            for (int frame = 0; frame < maxFrames && !condition(); frame++)
            {
                yield return new WaitForFixedUpdate();
            }

            Assert.IsTrue(condition(), "The condition was not met in time.");
        }

        private static Color PieceColor(FragmentedStructure structure)
        {
            var block = new MaterialPropertyBlock();
            structure.Pieces[0].piece.GetComponent<Renderer>().GetPropertyBlock(block);
            return block.GetColor("_BaseColor");
        }

        private static float SilhouetteAlpha(FragmentedStructure structure)
        {
            var block = new MaterialPropertyBlock();
            structure.Silhouettes[0].GetPropertyBlock(block);
            return block.GetColor("_BaseColor").a;
        }

        private bool Overlaps(FragmentedStructure structure)
        {
            var capsule = player.GetComponent<CapsuleCollider>();
            foreach (Collider solid in structure.SolidColliders)
            {
                if (Physics.ComputePenetration(capsule, capsule.transform.position, capsule.transform.rotation, solid, solid.transform.position, solid.transform.rotation, out _, out float distance) && distance > 0.01f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
