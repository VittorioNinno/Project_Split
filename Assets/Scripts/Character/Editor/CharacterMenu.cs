using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectSplit.Character.Editor
{
    // Adds the GameObject > Project Split > Character command that builds a ready to use character.
    public static class CharacterMenu
    {
        private const string MenuPath = "GameObject/Project Split/Character";
        private const string ActionsAssetName = "PlayerControls";
        private const string WaveMaterialName = "StabilizeWave";
        private const string SilhouetteMaterialName = "FragmentSilhouette";

        [MenuItem(MenuPath, false, 10)]
        private static void CreateCharacter(MenuCommand command)
        {
            PersonalityDefinition[] personalities = PersonalityAssets.FindOrCreateAll();

            var character = new GameObject("Character", typeof(CapsuleCollider));
            Undo.RegisterCreatedObjectUndo(character, "Create Character");
            character.name = GameObjectUtility.GetUniqueNameForSibling(null, "Character");

            StageUtility.PlaceGameObjectInCurrentStage(character);
            GameObjectUtility.SetParentAndAlign(character, command.context as GameObject);
            character.transform.position = GetSpawnPosition();

            var capsule = character.GetComponent<CapsuleCollider>();
            capsule.height = personalities[0].capsuleHeight;
            capsule.radius = personalities[0].capsuleRadius;

            Renderer visual = CreateVisual(character);

            var body = Undo.AddComponent<Rigidbody>(character);
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            var input = Undo.AddComponent<CharacterInput>(character);
            AssignReference(input, "actionsAsset", FindActionsAsset());

            var abilities = Undo.AddComponent<CharacterAbilities>(character);

            var motor = Undo.AddComponent<CharacterMotor>(character);
            AssignReference(motor, "input", input);
            AssignReference(motor, "abilities", abilities);
            AssignReference(motor, "parameters", personalities[0].movementParams);

            Undo.AddComponent<FallRespawn>(character);

            AddStabilize(character, abilities);

            var personalityBody = Undo.AddComponent<PersonalityBody>(character);
            AssignReference(personalityBody, "motor", motor);
            AssignReference(personalityBody, "abilities", abilities);
            AssignReference(personalityBody, "initialPersonality", personalities[0]);

            var appearance = Undo.AddComponent<PersonalityAppearance>(character);
            AssignReference(appearance, "body", personalityBody);
            AssignReference(appearance, "visual", visual);

            var refusedReaction = Undo.AddComponent<SwitchRefusedReaction>(character);
            AssignReference(refusedReaction, "body", personalityBody);
            AssignReference(refusedReaction, "visual", visual.transform);

            var switcher = Undo.AddComponent<PersonalitySwitcher>(character);
            AssignReference(switcher, "input", input);
            AssignReference(switcher, "body", personalityBody);
            AssignPersonalities(switcher, personalities);

            Selection.activeGameObject = character;
        }

        // The emitter carries out Stabilize. Its wave is a child that draws a ring.
        private static void AddStabilize(GameObject character, CharacterAbilities abilities)
        {
            var waveObject = new GameObject("Stabilize Wave");
            Undo.RegisterCreatedObjectUndo(waveObject, "Create Character");
            waveObject.transform.SetParent(character.transform, false);

            var wave = Undo.AddComponent<StabilizeWave>(waveObject);
            string[] guids = AssetDatabase.FindAssets(WaveMaterialName + " t:Material");
            if (guids.Length > 0)
            {
                waveObject.GetComponent<LineRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            var emitter = Undo.AddComponent<StabilizeEmitter>(character);
            AssignReference(emitter, "abilities", abilities);
            AssignReference(emitter, "wave", wave);
        }

        // The visible capsule is a child without a collider, so its size can follow the personality.
        private static Renderer CreateVisual(GameObject character)
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.name = "Visual";
            Undo.RegisterCreatedObjectUndo(visual, "Create Character");
            visual.transform.SetParent(character.transform, false);
            return visual.GetComponent<Renderer>();
        }

        private static void AssignPersonalities(Object target, PersonalityDefinition[] personalities)
        {
            var serializedObject = new SerializedObject(target);
            SerializedProperty list = serializedObject.FindProperty("personalities");
            list.arraySize = personalities.Length;

            for (int i = 0; i < personalities.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = personalities[i];
            }

            serializedObject.ApplyModifiedProperties();
        }

        [MenuItem("GameObject/Project Split/Breakable Barrier", false, 11)]
        private static void CreateBarrier(MenuCommand command)
        {
            GameObject barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(barrier, "Create Breakable Barrier");
            barrier.name = GameObjectUtility.GetUniqueNameForSibling(null, "Breakable Barrier");

            StageUtility.PlaceGameObjectInCurrentStage(barrier);
            GameObjectUtility.SetParentAndAlign(barrier, command.context as GameObject);
            barrier.transform.position = GetSpawnPosition();
            barrier.transform.localScale = new Vector3(0.5f, 3f, 1f);

            var breakable = Undo.AddComponent<BreakableBarrier>(barrier);
            AssignRespawns(breakable);

            Selection.activeGameObject = barrier;
        }

        [MenuItem("GameObject/Project Split/Moving Platform", false, 12)]
        private static void CreateMovingPlatform(MenuCommand command)
        {
            GameObject platformObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(platformObject, "Create Moving Platform");
            platformObject.name = GameObjectUtility.GetUniqueNameForSibling(null, "Moving Platform");

            StageUtility.PlaceGameObjectInCurrentStage(platformObject);
            GameObjectUtility.SetParentAndAlign(platformObject, command.context as GameObject);
            platformObject.transform.position = GetSpawnPosition();
            platformObject.transform.localScale = new Vector3(4f, 0.5f, 8f);

            var platform = Undo.AddComponent<MovingPlatform>(platformObject);
            var body = platformObject.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            Selection.activeGameObject = platformObject;
        }

        [MenuItem("GameObject/Project Split/Fast Moving Platform", false, 12)]
        private static void CreateFastMovingPlatform(MenuCommand command)
        {
            var platformObject = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, "Fast Moving Platform"));
            Undo.RegisterCreatedObjectUndo(platformObject, "Create Fast Moving Platform");
            StageUtility.PlaceGameObjectInCurrentStage(platformObject);
            GameObjectUtility.SetParentAndAlign(platformObject, command.context as GameObject);
            platformObject.transform.position = GetSpawnPosition();

            var collider = Undo.AddComponent<BoxCollider>(platformObject);
            collider.size = new Vector3(6f, 0.5f, 8f);

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.name = "Visual";
            Undo.RegisterCreatedObjectUndo(visual, "Create Fast Moving Platform");
            visual.transform.SetParent(platformObject.transform, false);
            visual.transform.localScale = collider.size;

            var trailObject = new GameObject("Trail");
            Undo.RegisterCreatedObjectUndo(trailObject, "Create Fast Moving Platform");
            trailObject.transform.SetParent(platformObject.transform, false);
            var trail = trailObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/FastPlatformTrail.mat");

            var platform = Undo.AddComponent<MovingPlatform>(platformObject);
            var body = platformObject.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            var trailLook = Undo.AddComponent<FastPlatformTrail>(platformObject);
            AssignReference(trailLook, "platform", platform);
            AssignReference(trailLook, "trail", trail);

            var serialized = new SerializedObject(platform);
            serialized.FindProperty("speed").floatValue = 14f;
            serialized.FindProperty("pauseAtPoints").floatValue = 0f;
            serialized.FindProperty("gripSpeed").floatValue = 6f;
            serialized.FindProperty("stoppable").boolValue = true;
            serialized.FindProperty("stability.ownDuration").floatValue = 3f;
            serialized.FindProperty("stability.destabilizeDuration").floatValue = 0.8f;
            serialized.FindProperty("stability.settleDuration").floatValue = 0.15f;
            serialized.FindProperty("visual").objectReferenceValue = visual.transform;
            serialized.ApplyModifiedProperties();

            Selection.activeGameObject = platformObject;
        }

        [MenuItem("GameObject/Project Split/Unstable Platform", false, 13)]
        private static void CreateUnstablePlatform(MenuCommand command)
        {
            var platformObject = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, "Unstable Platform"));
            Undo.RegisterCreatedObjectUndo(platformObject, "Create Unstable Platform");
            StageUtility.PlaceGameObjectInCurrentStage(platformObject);
            GameObjectUtility.SetParentAndAlign(platformObject, command.context as GameObject);
            platformObject.transform.position = GetSpawnPosition();

            var collider = Undo.AddComponent<BoxCollider>(platformObject);
            collider.size = new Vector3(4f, 0.5f, 8f);

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.name = "Visual";
            Undo.RegisterCreatedObjectUndo(visual, "Create Unstable Platform");
            visual.transform.SetParent(platformObject.transform, false);
            visual.transform.localScale = collider.size;

            var platform = Undo.AddComponent<UnstablePlatform>(platformObject);
            AssignReference(platform, "visual", visual.transform);
            AssignReference(platform, "slopeReference", FindWalkableSlopeReference());

            Selection.activeGameObject = platformObject;
        }

        [MenuItem("GameObject/Project Split/Fragmented Structure", false, 14)]
        private static void CreateFragmentedStructure(MenuCommand command)
        {
            var structureObject = new GameObject(GameObjectUtility.GetUniqueNameForSibling(null, "Fragmented Structure"));
            Undo.RegisterCreatedObjectUndo(structureObject, "Create Fragmented Structure");
            StageUtility.PlaceGameObjectInCurrentStage(structureObject);
            GameObjectUtility.SetParentAndAlign(structureObject, command.context as GameObject);
            structureObject.transform.position = GetSpawnPosition();

            var pieceSize = new Vector3(1.6f, 0.5f, 2.5f);
            const int pieceCount = 5;
            for (int i = 0; i < pieceCount; i++)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(piece.GetComponent<Collider>());
                piece.name = "Piece " + (i + 1);
                Undo.RegisterCreatedObjectUndo(piece, "Create Fragmented Structure");
                piece.transform.SetParent(structureObject.transform, false);
                piece.transform.localScale = pieceSize;
                piece.transform.localPosition = new Vector3((i - (pieceCount - 1) * 0.5f) * pieceSize.x, 0f, 0f);
            }

            var body = Undo.AddComponent<Rigidbody>(structureObject);
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            var structure = Undo.AddComponent<FragmentedStructure>(structureObject);
            AssignReference(structure, "silhouetteMaterial", FindMaterial(SilhouetteMaterialName));
            FragmentedStructureTools.GenerateScatter(structure);

            Selection.activeGameObject = structureObject;
        }

        private static Material FindMaterial(string materialName)
        {
            string[] guids = AssetDatabase.FindAssets(materialName + " t:Material");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        // Any movement parameters asset gives the walkable slope, which the tilt of the platform must respect.
        private static MovementParams FindWalkableSlopeReference()
        {
            string[] guids = AssetDatabase.FindAssets("t:MovementParams");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<MovementParams>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        // The barrier listens to the respawn of the characters found in the scene.
        private static void AssignRespawns(BreakableBarrier barrier)
        {
            FallRespawn[] respawns = Object.FindObjectsByType<FallRespawn>();

            var serializedObject = new SerializedObject(barrier);
            SerializedProperty list = serializedObject.FindProperty("respawns");
            list.arraySize = respawns.Length;

            for (int i = 0; i < respawns.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = respawns[i];
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static Vector3 GetSpawnPosition()
        {
            SceneView sceneView = SceneView.lastActiveSceneView;
            Vector3 pivot = sceneView != null ? sceneView.pivot : Vector3.zero;

            // Gameplay happens on the X/Y plane, so the character is placed at depth 0.
            return new Vector3(pivot.x, pivot.y, 0f);
        }

        private static void AssignReference(Object target, string fieldName, Object value)
        {
            var serializedObject = new SerializedObject(target);
            serializedObject.FindProperty(fieldName).objectReferenceValue = value;
            serializedObject.ApplyModifiedProperties();
        }

        private static InputActionAsset FindActionsAsset()
        {
            string[] guids = AssetDatabase.FindAssets(ActionsAssetName + " t:InputActionAsset");
            if (guids.Length == 0)
            {
                Debug.LogError("No input actions asset named " + ActionsAssetName + " was found. Assign one to the Character Input component.");
                return null;
            }

            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
    }
}
