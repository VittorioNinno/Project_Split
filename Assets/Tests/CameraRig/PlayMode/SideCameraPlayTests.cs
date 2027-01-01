using System.Collections;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ProjectSplit.Character;

namespace ProjectSplit.CameraRig.Tests
{
    // Plays the prototype room and checks the camera together with the real character.
    public class SideCameraPlayTests
    {
        private const string ScenePath = "Assets/Scenes/PrototypeRoom.unity";

        private GameObject player;
        private CharacterMotor motor;
        private PersonalityBody personalityBody;
        private Camera viewCamera;
        private SideCameraBody cameraBody;

        [UnitySetUp]
        public IEnumerator LoadRoom()
        {
            AsyncOperation loading = EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            while (!loading.isDone)
            {
                yield return null;
            }

            player = GameObject.Find("Player");
            motor = player.GetComponent<CharacterMotor>();
            personalityBody = player.GetComponent<PersonalityBody>();
            viewCamera = Camera.main;
            cameraBody = Object.FindAnyObjectByType<SideCameraBody>();

            yield return WaitUntilGrounded();
        }

        // The room is unloaded so that the next tests start in an empty scene.
        [UnityTearDown]
        public IEnumerator UnloadRoom()
        {
            Scene room = SceneManager.GetSceneByPath(ScenePath);
            Scene empty = SceneManager.CreateScene("Empty");
            SceneManager.SetActiveScene(empty);

            if (room.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(room);
            }
        }

        [UnityTest]
        public IEnumerator TheCameraFollowsTheCharacterFromTheFirstFrame()
        {
            Assert.IsNotNull(viewCamera.GetComponent<CinemachineBrain>());
            Assert.Less(Mathf.Abs(viewCamera.transform.position.x - player.transform.position.x), 6f);
            yield return null;
            Assert.Less(Mathf.Abs(viewCamera.transform.position.x - player.transform.position.x), 6f);
        }

        [UnityTest]
        public IEnumerator AfterARespawnTheCameraIsPlacedAtOnce()
        {
            motor.Teleport(new Vector3(100f, 1.03f, 0f));
            yield return new WaitForSeconds(0.5f);
            yield return WaitUntilCameraIsNear(100f);

            // Far below the respawn height, so the next physics step sends the character back.
            motor.Teleport(new Vector3(100f, -20f, 0f));
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;

            float startX = player.transform.position.x;
            Assert.Less(startX, 90f, "The character must have respawned.");
            Assert.Less(Mathf.Abs(viewCamera.transform.position.x - startX), 15f, "The camera must not travel across the room.");
        }

        [UnityTest]
        public IEnumerator SwitchingPersonalityDoesNotMoveTheCamera()
        {
            yield return new WaitForSeconds(1f);
            float before = viewCamera.transform.position.y;
            float feetBefore = cameraBody.Subject.State.FeetPosition.y;

            PersonalityDefinition protector = AssetDatabase.LoadAssetAtPath<PersonalityDefinition>("Assets/Data/Personalities/Protector.asset");
            Assert.IsTrue(personalityBody.TrySwitchTo(protector));

            float largestChange = 0f;
            for (int frame = 0; frame < 20; frame++)
            {
                yield return null;
                largestChange = Mathf.Max(largestChange, Mathf.Abs(viewCamera.transform.position.y - before));
            }

            Assert.AreEqual(feetBefore, cameraBody.Subject.State.FeetPosition.y, 0.05f, "The camera follows the feet, and a switch keeps them in place.");
            Assert.Less(largestChange, 0.05f);
        }

        private IEnumerator WaitUntilGrounded()
        {
            for (int frame = 0; frame < 200 && !motor.IsGrounded; frame++)
            {
                yield return null;
            }

            Assert.IsTrue(motor.IsGrounded);
        }

        private IEnumerator WaitUntilCameraIsNear(float x)
        {
            for (int frame = 0; frame < 300 && Mathf.Abs(viewCamera.transform.position.x - x) > 12f; frame++)
            {
                yield return null;
            }

            Assert.Less(Mathf.Abs(viewCamera.transform.position.x - x), 12f);
        }
    }
}
