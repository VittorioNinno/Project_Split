using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectSplit.Character.Editor.Tests
{
    // The scatter, the editor tools and the menu of the fragmented structure.
    public class FragmentedStructureEditorTests
    {
        private const string MenuPath = "GameObject/Project Split/Fragmented Structure";

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Selection.activeGameObject = null;
        }

        private static List<FragmentPiece> Row(int count)
        {
            var pieces = new List<FragmentPiece>();
            for (int i = 0; i < count; i++)
            {
                pieces.Add(new FragmentPiece { orderedPosition = new Vector3(i * 2f, 0f, 0f) });
            }

            return pieces;
        }

        // The scatter

        [Test]
        public void TheSameSeedGivesTheSameScatterAndAnotherSeedGivesAnother()
        {
            List<FragmentPiece> first = Row(6);
            List<FragmentPiece> second = Row(6);
            List<FragmentPiece> other = Row(6);

            FragmentScatter.Generate(first, 5, new Vector3(4f, 3f, 1f), 90f);
            FragmentScatter.Generate(second, 5, new Vector3(4f, 3f, 1f), 90f);
            FragmentScatter.Generate(other, 6, new Vector3(4f, 3f, 1f), 90f);

            bool differs = false;
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].scatteredPosition, second[i].scatteredPosition);
                Assert.AreEqual(first[i].scatteredRotation, second[i].scatteredRotation);
                differs |= first[i].scatteredPosition != other[i].scatteredPosition;
            }

            Assert.IsTrue(differs);
        }

        [Test]
        public void EveryPieceMovesAndTurnsAndStaysInsideTheSpread()
        {
            List<FragmentPiece> pieces = Row(20);
            var spread = new Vector3(4f, 3f, 1f);

            FragmentScatter.Generate(pieces, 11, spread, 90f);

            foreach (FragmentPiece fragment in pieces)
            {
                Vector3 move = fragment.scatteredPosition - fragment.orderedPosition;
                Assert.Greater(new Vector2(move.x, move.y).magnitude, 1f);
                Assert.LessOrEqual(Mathf.Abs(move.x), spread.x + 1e-4f);
                Assert.LessOrEqual(Mathf.Abs(move.y), spread.y + 1e-4f);
                Assert.LessOrEqual(Mathf.Abs(move.z), spread.z + 1e-4f);
                Assert.Greater(Quaternion.Angle(fragment.orderedRotation, fragment.scatteredRotation), 20f);
            }
        }

        // The tools

        [Test]
        public void TheMenuCreatesAStructureWithPiecesAScatterAndASilhouetteMaterial()
        {
            Assert.IsTrue(EditorApplication.ExecuteMenuItem(MenuPath));

            FragmentedStructure structure = Selection.activeGameObject.GetComponent<FragmentedStructure>();
            Assert.IsNotNull(structure);
            Assert.AreEqual(5, structure.Pieces.Count);
            Assert.IsNotNull(structure.SilhouetteMaterial);
            Assert.IsTrue(structure.GetComponent<Rigidbody>().isKinematic);
            Assert.AreEqual(0f, structure.transform.position.z, 1e-4f);
            Assert.AreEqual(0, FragmentedStructureTools.GetWarnings(structure).Count, "a new structure has nothing to warn about");

            foreach (FragmentPiece fragment in structure.Pieces)
            {
                Assert.IsNull(fragment.piece.GetComponent<Collider>());
                Assert.Greater((fragment.scatteredPosition - fragment.orderedPosition).magnitude, 0.5f);
            }
        }

        [Test]
        public void GeneratingTheScatterAgainGivesTheSameResultForTheSameSeed()
        {
            EditorApplication.ExecuteMenuItem(MenuPath);
            FragmentedStructure structure = Selection.activeGameObject.GetComponent<FragmentedStructure>();
            var before = new List<Vector3>();
            foreach (FragmentPiece fragment in structure.Pieces)
            {
                before.Add(fragment.scatteredPosition);
            }

            FragmentedStructureTools.GenerateScatter(structure);

            for (int i = 0; i < before.Count; i++)
            {
                Assert.AreEqual(before[i], structure.Pieces[i].scatteredPosition);
            }
        }

        [Test]
        public void ThePreviewShowsTheTwoStatesAndKeepsTheStoredPoses()
        {
            EditorApplication.ExecuteMenuItem(MenuPath);
            FragmentedStructure structure = Selection.activeGameObject.GetComponent<FragmentedStructure>();
            FragmentPiece first = structure.Pieces[0];
            Vector3 ordered = first.orderedPosition;
            Vector3 scattered = first.scatteredPosition;

            FragmentedStructureTools.Preview(structure, true);
            Assert.AreEqual(scattered, first.piece.localPosition);
            Assert.IsTrue(structure.PreviewScattered);

            FragmentedStructureTools.Preview(structure, false);
            Assert.AreEqual(ordered, first.piece.localPosition);
            Assert.IsFalse(structure.PreviewScattered);
            Assert.AreEqual(scattered, first.scatteredPosition);
        }

        [Test]
        public void ThePreviewCanBeUndone()
        {
            EditorApplication.ExecuteMenuItem(MenuPath);
            FragmentedStructure structure = Selection.activeGameObject.GetComponent<FragmentedStructure>();
            Vector3 ordered = structure.Pieces[0].orderedPosition;
            Undo.IncrementCurrentGroup();

            FragmentedStructureTools.Preview(structure, true);
            Undo.PerformUndo();

            Assert.AreEqual(ordered, structure.Pieces[0].piece.localPosition);
        }

        [Test]
        public void TheInspectorWarnsAboutSetupsThatCannotWork()
        {
            var empty = new GameObject("Empty", typeof(Rigidbody), typeof(FragmentedStructure));
            Assert.IsTrue(FragmentedStructureTools.GetWarnings(empty.GetComponent<FragmentedStructure>()).Exists(message => message.Contains("No pieces")));

            EditorApplication.ExecuteMenuItem(MenuPath);
            FragmentedStructure structure = Selection.activeGameObject.GetComponent<FragmentedStructure>();

            structure.Pieces[0].piece.gameObject.AddComponent<BoxCollider>();
            Assert.IsTrue(FragmentedStructureTools.GetWarnings(structure).Exists(message => message.Contains("own collider")));
            Object.DestroyImmediate(structure.Pieces[0].piece.GetComponent<Collider>());

            structure.Pieces[1].piece.localPosition += Vector3.up * 3f;
            Assert.IsTrue(FragmentedStructureTools.GetWarnings(structure).Exists(message => message.Contains("was moved")));
            structure.Pieces[1].piece.localPosition -= Vector3.up * 3f;

            var serialized = new SerializedObject(structure);
            serialized.FindProperty("silhouetteMaterial").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(FragmentedStructureTools.GetWarnings(structure).Exists(message => message.Contains("silhouette material")));

            var extra = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(extra.GetComponent<Collider>());
            extra.transform.SetParent(structure.transform, false);
            Assert.IsTrue(FragmentedStructureTools.GetWarnings(structure).Exists(message => message.Contains("number of children")));

            Object.DestroyImmediate(empty);
        }

        [Test]
        public void ThePiecesCannotBeScatteredWhileTheyAreShownScattered()
        {
            EditorApplication.ExecuteMenuItem(MenuPath);
            FragmentedStructure structure = Selection.activeGameObject.GetComponent<FragmentedStructure>();

            FragmentedStructureTools.Preview(structure, true);

            Assert.IsTrue(structure.PreviewScattered, "the inspector disables the button while this is set");
            Assert.AreEqual(0, FragmentedStructureTools.GetWarnings(structure).FindAll(message => message.Contains("was moved")).Count, "a scattered preview is not a moved piece");
        }

        [Test]
        public void TheWholeShapeIsBuiltFromTheMeshesOfThePieces()
        {
            EditorApplication.ExecuteMenuItem(MenuPath);
            FragmentedStructure structure = Selection.activeGameObject.GetComponent<FragmentedStructure>();

            var boxes = new List<(Vector3 center, Quaternion rotation, Vector3 size)>();
            structure.GetOrderedBoxes(boxes);

            Assert.AreEqual(5, boxes.Count);
            Assert.AreEqual(new Vector3(1.6f, 0.5f, 8f).x, boxes[0].size.x, 1e-4f);
            Assert.AreEqual(structure.Pieces[0].orderedPosition, boxes[0].center);
        }
    }
}
