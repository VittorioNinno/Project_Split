using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectSplit.Character.Editor.Tests
{
    // The scatter of a fragmented structure along Z: in front of or behind the play plane, clear of everything, and repeatable.
    public class FragmentDepthTests
    {
        private static readonly Vector3 PieceSize = new Vector3(2f, 0.5f, 2.5f);

        private GameObject root;
        private FragmentedStructure structure;
        private readonly List<Collider> scenery = new List<Collider>();

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scenery.Clear();
        }

        private void BuildStructure(int pieceCount, bool withScenery, int seed = 3, float behindShare = 0.8f)
        {
            root = new GameObject("Structure", typeof(Rigidbody));
            structure = root.AddComponent<FragmentedStructure>();
            structure.Scatter.seed = seed;
            structure.Scatter.behindShare = behindShare;

            for (int i = 0; i < pieceCount; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(cube.GetComponent<Collider>());
                cube.name = "Piece " + i;
                cube.transform.SetParent(root.transform, false);
                cube.transform.localScale = PieceSize;
                cube.transform.localPosition = new Vector3((i - (pieceCount - 1) * 0.5f) * PieceSize.x, 0f, 0f);
            }

            if (withScenery)
            {
                float half = pieceCount * PieceSize.x * 0.5f;
                AddScenery("Left Bank", new Vector3(-half - 3f, 0f, 0f), new Vector3(6f, 0.5f, 8f));
                AddScenery("Right Bank", new Vector3(half + 3f, 0f, 0f), new Vector3(6f, 0.5f, 8f));
                AddScenery("Floor", new Vector3(0f, -6f, 0f), new Vector3(60f, 1f, 8f));
                AddScenery("Wall", new Vector3(half + 8f, 5f, 0f), new Vector3(1f, 20f, 8f));
            }

            FragmentedStructureTools.GenerateScatter(structure);
        }

        private void AddScenery(string name, Vector3 position, Vector3 size)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = position;
            cube.transform.localScale = size;
            scenery.Add(cube.GetComponent<Collider>());
        }

        // The box that a renderer takes up when its piece is at a pose, measured by Unity and not by the scatter code.
        private static Bounds MeasuredBox(FragmentPiece fragment, Vector3 position, Quaternion rotation)
        {
            fragment.piece.localPosition = position;
            fragment.piece.localRotation = rotation;
            return fragment.piece.GetComponent<Renderer>().bounds;
        }

        // The depth

        [Test]
        public void NoPieceIsEverOnThePlayPlaneNotEvenWhileItFloats()
        {
            BuildStructure(13, withScenery: true);
            float halfDepth = structure.Scatter.characterHalfDepth;

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                Bounds box = MeasuredBox(fragment, fragment.scatteredPosition, fragment.scatteredRotation);
                bool behind = box.max.z + structure.Floating <= -halfDepth;
                bool inFront = box.min.z - structure.Floating >= halfDepth;

                Assert.IsTrue(behind || inFront, fragment.piece.name + " reaches " + box.min.z + " to " + box.max.z);
            }
        }

        [Test]
        public void AboutEightPiecesInTenAreBehindAndTheShareCanBeConfigured()
        {
            BuildStructure(10, withScenery: true);
            Assert.AreEqual(8, CountBehind());

            Object.DestroyImmediate(root);
            BuildStructure(10, withScenery: true, behindShare: 0.5f);
            Assert.AreEqual(5, CountBehind());
        }

        private int CountBehind()
        {
            int behind = 0;
            foreach (FragmentPiece fragment in structure.Pieces)
            {
                behind += fragment.scatteredPosition.z < 0f ? 1 : 0;
            }

            return behind;
        }

        [Test]
        public void PiecesInFrontStayBelowTheStructureOrWellAboveTheHeads()
        {
            BuildStructure(13, withScenery: true);
            float bottom = float.MaxValue;
            float top = float.MinValue;

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                Bounds whole = MeasuredBox(fragment, fragment.orderedPosition, fragment.orderedRotation);
                bottom = Mathf.Min(bottom, whole.min.y);
                top = Mathf.Max(top, whole.max.y);
            }

            int inFront = 0;
            foreach (FragmentPiece fragment in structure.Pieces)
            {
                if (fragment.scatteredPosition.z <= 0f)
                {
                    continue;
                }

                inFront++;
                Bounds box = MeasuredBox(fragment, fragment.scatteredPosition, fragment.scatteredRotation);
                bool below = box.max.y + structure.Floating <= bottom;
                bool above = box.min.y - structure.Floating >= top + structure.Scatter.characterHeight;
                Assert.IsTrue(below || above, fragment.piece.name + " covers the way of a character.");
            }

            Assert.Greater(inFront, 0, "the test needs pieces in front");
        }

        // Pieces do not cross

        [Test]
        public void PiecesNeverInterpenetrateEachOtherOrTheSceneryWhileTheyAlignAndFloat()
        {
            BuildStructure(13, withScenery: true);
            var probes = new List<BoxCollider>();

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                fragment.TryGetLocalBox(out Vector3 center, out Vector3 size);
                var probe = new GameObject("Probe").AddComponent<BoxCollider>();
                probe.center = center;
                probe.size = size;
                probes.Add(probe);
            }

            // The check itself must see a crossing when there is one.
            probes[0].transform.SetPositionAndRotation(scenery[2].transform.position, Quaternion.identity);
            Assert.IsTrue(Penetrates(probes[0], scenery[2]), "the control piece inside the floor must be seen");
            probes[1].transform.SetPositionAndRotation(probes[2].transform.position, probes[2].transform.rotation);
            Assert.IsTrue(Penetrates(probes[1], probes[2]), "two pieces in the same place must be seen");

            var random = new System.Random(1);
            float amplitude = structure.Floating;

            for (float instability = 1f; instability >= structure.Scatter.slideShare; instability -= 0.01f)
            {
                var drifts = new Vector3[probes.Count];
                for (int i = 0; i < probes.Count; i++)
                {
                    FragmentPiece fragment = structure.Pieces[i];
                    fragment.Evaluate(instability, structure.Scatter.slideShare, out Vector3 position, out Quaternion rotation);
                    FragmentPiece.GetProgress(instability, structure.Scatter.slideShare, out float plane, out _);
                    Vector3 drift = new Vector3(Signed(random), Signed(random), Signed(random)) * (amplitude * plane);
                    probes[i].transform.SetPositionAndRotation(position + drift, rotation);
                    drifts[i] = drift;
                }

                for (int a = 0; a < probes.Count; a++)
                {
                    for (int b = a + 1; b < probes.Count; b++)
                    {
                        Assert.IsFalse(Penetrates(probes[a], probes[b], structure.Scatter.pieceOverlap), "pieces " + a + " and " + b + " cross too much at instability " + instability);
                    }

                    foreach (Collider other in scenery)
                    {
                        Assert.IsFalse(Penetrates(probes[a], other), "piece " + a + " crosses " + other.name + " at instability " + instability);
                    }
                }
            }
        }

        private static float Signed(System.Random random)
        {
            return (float)(random.NextDouble() * 2.0 - 1.0);
        }

        private static bool Penetrates(Collider first, Collider second, float allowed = 0f)
        {
            return Physics.ComputePenetration(first, first.transform.position, first.transform.rotation,
                second, second.transform.position, second.transform.rotation, out _, out float distance) && distance > allowed + 0.02f;
        }

        // The movement

        [Test]
        public void TheReassemblyAlignsInThePlaneBeforeItSlidesInAndTheScatterDoesTheReverse()
        {
            BuildStructure(5, withScenery: false);
            FragmentPiece fragment = structure.Pieces[0];
            float slide = structure.Scatter.slideShare;

            // Putting together: the instability goes down. Until the slide share, the depth stays and the plane moves.
            float previousDepth = float.MaxValue;
            for (float instability = 1f; instability > slide; instability -= 0.02f)
            {
                fragment.Evaluate(instability, slide, out Vector3 position, out _);
                Assert.AreEqual(fragment.scatteredPosition.z, position.z, 1e-4f, "it stays out of the plane while it aligns");
            }

            fragment.Evaluate(slide, slide, out Vector3 aligned, out Quaternion alignedRotation);
            Assert.AreEqual(fragment.orderedPosition.x, aligned.x, 1e-3f);
            Assert.AreEqual(fragment.orderedPosition.y, aligned.y, 1e-3f);
            Assert.AreEqual(0f, Quaternion.Angle(fragment.orderedRotation, alignedRotation), 0.1f);

            // Then it only slides along Z.
            for (float instability = slide; instability >= 0f; instability -= 0.02f)
            {
                fragment.Evaluate(instability, slide, out Vector3 position, out Quaternion rotation);
                Assert.AreEqual(fragment.orderedPosition.x, position.x, 1e-3f, "no X/Y movement while it slides");
                Assert.AreEqual(fragment.orderedPosition.y, position.y, 1e-3f);
                Assert.AreEqual(0f, Quaternion.Angle(fragment.orderedRotation, rotation), 0.1f);
                Assert.LessOrEqual(Mathf.Abs(position.z), previousDepth + 1e-4f);
                previousDepth = Mathf.Abs(position.z);
            }

            // Scattering is the same path the other way: first out in Z, then away in the plane.
            fragment.Evaluate(slide, slide, out Vector3 start, out _);
            fragment.Evaluate(slide * 0.5f, slide, out Vector3 halfway, out _);
            Assert.AreEqual(start.x, halfway.x, 1e-3f);
            Assert.Greater(Mathf.Abs(halfway.z), Mathf.Abs(fragment.orderedPosition.z) + 0.1f);
        }

        // The repeat

        [Test]
        public void TheSameSeedAndSceneryGiveTheSameScatterAgain()
        {
            BuildStructure(13, withScenery: true);
            var first = new List<(Vector3, Quaternion)>();
            foreach (FragmentPiece fragment in structure.Pieces)
            {
                first.Add((fragment.scatteredPosition, fragment.scatteredRotation));
            }

            FragmentedStructureTools.GenerateScatter(structure);

            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].Item1, structure.Pieces[i].scatteredPosition);
                Assert.AreEqual(first[i].Item2, structure.Pieces[i].scatteredRotation);
            }
        }

        [Test]
        public void TheDepthDependsOnTheSceneryAroundSoPiecesNeverEndInsideIt()
        {
            BuildStructure(13, withScenery: false);
            float withoutScenery = Mathf.Abs(structure.Pieces[0].scatteredPosition.z);
            Object.DestroyImmediate(root);

            BuildStructure(13, withScenery: true);
            float withScenery = 0f;
            foreach (FragmentPiece fragment in structure.Pieces)
            {
                withScenery = Mathf.Max(withScenery, Mathf.Abs(fragment.scatteredPosition.z));
            }

            Assert.Greater(withScenery, withoutScenery, "banks 8 deep next to the pieces push some of them farther out");
        }

        // The limits

        [Test]
        public void NoPieceGoesFartherThanTheDepthLimitsBehindAndInFront()
        {
            BuildStructure(13, withScenery: true);
            ScatterSettings settings = structure.Scatter;

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                float z = fragment.scatteredPosition.z;
                Assert.GreaterOrEqual(z, -settings.maxDepthBehind - 1e-3f, fragment.piece.name);
                Assert.LessOrEqual(z, settings.maxDepthFront + 1e-3f, fragment.piece.name);
            }
        }

        [Test]
        public void TheLimitsCanBeConfigured()
        {
            BuildStructure(10, withScenery: false);
            structure.Scatter.maxDepthBehind = 4f;
            structure.Scatter.maxDepthFront = 2.5f;

            FragmentedStructureTools.GenerateScatter(structure);

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                Assert.GreaterOrEqual(fragment.scatteredPosition.z, -4f - 1e-3f);
                Assert.LessOrEqual(fragment.scatteredPosition.z, 2.5f + 1e-3f);
            }
        }

        [Test]
        public void WhenThePiecesDoNotFitTheSpreadGrowsBeforeAnythingElse()
        {
            BuildStructure(13, withScenery: false);
            structure.Scatter.spread = new Vector2(0.5f, 0.5f);
            structure.Scatter.maxDepthBehind = 3.2f;
            structure.Scatter.maxDepthFront = 2.7f;

            structure.Scatter.maxSpreadGrowth = 1f;
            bool fitsWithoutGrowth = FragmentedStructureTools.GenerateScatter(structure);

            structure.Scatter.maxSpreadGrowth = 40f;
            structure.Scatter.maxPlaneDistance = 40f;
            bool fitsWithGrowth = FragmentedStructureTools.GenerateScatter(structure);

            Assert.IsFalse(fitsWithoutGrowth, "the pieces cannot fit in the first spread");
            Assert.IsTrue(fitsWithGrowth, "a wider spread makes room");

            float widest = 0f;
            foreach (FragmentPiece fragment in structure.Pieces)
            {
                widest = Mathf.Max(widest, Mathf.Abs(fragment.scatteredPosition.x - fragment.orderedPosition.x));
                Assert.GreaterOrEqual(fragment.scatteredPosition.z, -3.2f - 1e-3f);
                Assert.LessOrEqual(fragment.scatteredPosition.z, 2.7f + 1e-3f);
            }

            Assert.Greater(widest, 0.5f, "the pieces went farther than the starting spread");
        }

        [Test]
        public void TheInspectorWarnsWhenThePiecesDoNotFitEvenWithTheLargestSpread()
        {
            BuildStructure(13, withScenery: false);
            structure.Scatter.spread = new Vector2(0.5f, 0.5f);
            structure.Scatter.maxDepthBehind = 3.2f;
            structure.Scatter.maxDepthFront = 2.7f;
            structure.Scatter.maxSpreadGrowth = 1f;

            Assert.IsFalse(FragmentedStructureTools.GenerateScatter(structure));

            Assert.IsTrue(FragmentedStructureTools.GetWarnings(structure).Exists(message => message.Contains("does not fit")));
        }

        [Test]
        public void ThePiecesInFrontStayAtLeastTheClearanceAwayFromTheCamera()
        {
            BuildStructure(13, withScenery: true);
            structure.Scatter.maxDepthFront = 6f;
            float cameraDistance = 10f;
            var found = FragmentedStructureTools.CollectChildPieces(structure);
            foreach (FragmentPiece fragment in found)
            {
                fragment.orderedPosition = fragment.piece.localPosition;
                fragment.orderedRotation = fragment.piece.localRotation;
            }

            FragmentScatter.Generate(found, structure.Scatter, structure.Floating, new ScatterSurroundings { obstacles = FragmentedStructureTools.CollectObstacles(structure, found), cameraDistance = cameraDistance });

            int inFront = 0;
            foreach (FragmentPiece fragment in found)
            {
                if (fragment.scatteredPosition.z <= 0f)
                {
                    continue;
                }

                inFront++;
                Bounds box = MeasuredBox(fragment, fragment.scatteredPosition, fragment.scatteredRotation);
                Assert.LessOrEqual(box.max.z + structure.Floating, cameraDistance - structure.Scatter.cameraClearance + 1e-3f, fragment.piece.name + " is too near the camera");
            }

            Assert.Greater(inFront, 0);
        }

        // Overlap, distance in the plane and the camera view

        [Test]
        public void PiecesOutOfThePlaneMayCrossALittleWhichNeedsLessDepthOverall()
        {
            BuildStructure(13, withScenery: false);
            float totalWithOverlap = 0f;
            float totalWithout = 0f;

            for (int seed = 1; seed <= 6; seed++)
            {
                structure.Scatter.seed = seed;
                structure.Scatter.pieceOverlap = 0.3f;
                FragmentedStructureTools.GenerateScatter(structure);
                totalWithOverlap += TotalDepth();

                structure.Scatter.pieceOverlap = 0f;
                FragmentedStructureTools.GenerateScatter(structure);
                totalWithout += TotalDepth();
            }

            Assert.Less(totalWithOverlap, totalWithout);
        }

        private float TotalDepth()
        {
            float total = 0f;
            foreach (FragmentPiece fragment in structure.Pieces)
            {
                total += Mathf.Abs(fragment.scatteredPosition.z);
            }

            return total;
        }

        [Test]
        public void TheScenerySeesNoCrossingEvenThoughPiecesMayCrossEachOther()
        {
            BuildStructure(13, withScenery: true);
            structure.Scatter.pieceOverlap = 0.5f;
            FragmentedStructureTools.GenerateScatter(structure);

            var found = new List<FragmentPiece>(structure.Pieces);
            var obstacles = FragmentedStructureTools.CollectObstacles(structure, found);
            foreach (FragmentPiece fragment in found)
            {
                fragment.TryGetLocalBox(out Vector3 localCenter, out Vector3 size);
                Bounds end = FragmentScatter.BoundsAt(fragment.scatteredPosition, fragment.scatteredRotation, localCenter, size);
                foreach (Bounds obstacle in obstacles)
                {
                    Assert.IsFalse(FragmentScatter.Overlap(end, obstacle, 0.01f), fragment.piece.name + " crosses the scenery.");
                }
            }
        }

        [Test]
        public void NoPieceGoesFartherThanTheDistanceInThePlaneAndTheInspectorWarnsWhenOneDoes()
        {
            BuildStructure(13, withScenery: false);
            structure.Scatter.spread = new Vector2(20f, 20f);
            structure.Scatter.maxPlaneDistance = 4f;
            structure.Scatter.maxSpreadGrowth = 1f;
            Assert.IsTrue(FragmentedStructureTools.GenerateScatter(structure));

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                Assert.LessOrEqual(((Vector2)fragment.scatteredPosition - (Vector2)fragment.orderedPosition).magnitude, 4f + 1e-3f, fragment.piece.name);
            }

            Assert.IsFalse(FragmentedStructureTools.GetWarnings(structure).Exists(message => message.Contains("does not fit")));

            var serialized = new UnityEditor.SerializedObject(structure);
            UnityEditor.SerializedProperty element = serialized.FindProperty("pieces").GetArrayElementAtIndex(1);
            Vector3 moved = element.FindPropertyRelative("scatteredPosition").vector3Value + new Vector3(9f, 0f, 0f);
            element.FindPropertyRelative("scatteredPosition").vector3Value = moved;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.IsTrue(FragmentedStructureTools.GetWarnings(structure).Exists(message => message.Contains("Piece 1") && message.Contains("does not fit")));
        }

        [Test]
        public void EveryPieceIsInViewOfACameraFrameWhenOneIsGiven()
        {
            BuildStructure(13, withScenery: false);
            var found = FragmentedStructureTools.CollectChildPieces(structure);
            foreach (FragmentPiece fragment in found)
            {
                fragment.orderedPosition = fragment.piece.localPosition;
                fragment.orderedRotation = fragment.piece.localRotation;
            }

            CameraFrame frame = CameraFrame.Create(Vector2.zero, 24f, 40f, 16f / 9f);
            bool fits = FragmentScatter.Generate(found, structure.Scatter, structure.Floating, new ScatterSurroundings { frame = frame });

            Assert.IsTrue(fits);
            foreach (FragmentPiece fragment in found)
            {
                Bounds box = MeasuredBox(fragment, fragment.scatteredPosition, fragment.scatteredRotation);
                box.Expand(structure.Floating * 2f);
                Assert.IsTrue(frame.Contains(box, 0f), fragment.piece.name + " is out of the view.");
            }
        }

        [Test]
        public void AFrameTooSmallForThePiecesMakesThemNotFit()
        {
            BuildStructure(13, withScenery: false);
            var found = FragmentedStructureTools.CollectChildPieces(structure);
            foreach (FragmentPiece fragment in found)
            {
                fragment.orderedPosition = fragment.piece.localPosition;
                fragment.orderedRotation = fragment.piece.localRotation;
            }

            CameraFrame frame = CameraFrame.Create(Vector2.zero, 24f, 10f, 16f / 9f);

            Assert.IsFalse(FragmentScatter.Generate(found, structure.Scatter, structure.Floating, new ScatterSurroundings { frame = frame }));
        }

        [Test]
        public void TheCameraFrameKnowsWhatIsInViewInPerspective()
        {
            CameraFrame frame = CameraFrame.Create(new Vector2(10f, 5f), 20f, 40f, 16f / 9f);
            float halfHeight = 20f * Mathf.Tan(20f * Mathf.Deg2Rad);

            Assert.IsTrue(frame.Contains(new Vector3(10f, 5f, 0f), 0f));
            Assert.IsTrue(frame.Contains(new Vector3(10f, 5f + halfHeight * 0.99f, 0f), 0f));
            Assert.IsFalse(frame.Contains(new Vector3(10f, 5f + halfHeight * 1.01f, 0f), 0f));
            Assert.IsFalse(frame.Contains(new Vector3(10f, 5f + halfHeight * 0.99f, 0f), 0.05f), "the margin shrinks the view");
            Assert.IsTrue(frame.Contains(new Vector3(10f, 5f + halfHeight * 1.01f, 10f), 0f), "a point farther from the camera sees more");
            Assert.IsFalse(frame.Contains(new Vector3(10f, 5f, -20f), 0f), "a point at the camera is not in view");
            Assert.IsFalse(default(CameraFrame).IsValid);
        }

        // The inspector

        [Test]
        public void TheInspectorWarnsWhenAPieceTouchesThePlayPlane()
        {
            BuildStructure(5, withScenery: false);
            Assert.IsFalse(FragmentedStructureTools.GetWarnings(structure).Exists(message => message.Contains("play plane")));

            var serialized = new UnityEditor.SerializedObject(structure);
            UnityEditor.SerializedProperty element = serialized.FindProperty("pieces").GetArrayElementAtIndex(2);
            Vector3 position = element.FindPropertyRelative("scatteredPosition").vector3Value;
            position.z = 0.2f;
            element.FindPropertyRelative("scatteredPosition").vector3Value = position;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.IsTrue(FragmentedStructureTools.GetWarnings(structure).Exists(message => message.Contains("Piece 2") && message.Contains("play plane")));
        }
    }
}
