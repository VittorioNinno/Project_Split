using System.Collections.Generic;
using UnityEngine;

namespace ProjectSplit.Character
{
    // A bridge, a stair or a platform made of pieces. In the chaos the pieces float around, turned and without collision,
    // and a faint silhouette shows where they belong. When it is stabilized the pieces fly to their place, and only when they
    // are all there the structure becomes solid and the stable time starts. Before the time ends it warns like an unstable
    // platform, then the pieces scatter again and the collision goes away.
    // It is a kinematic platform that does not move, so a character in the way is pushed out with the rules of the platforms.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Level/Fragmented Structure")]
    public class FragmentedStructure : KinematicPlatform, IStabilizable
    {
        [Header("Pieces")]
        [Tooltip("The pieces and their poses. The editor fills the list and the scattered poses.")]
        [SerializeField] private List<FragmentPiece> pieces = new List<FragmentPiece>();

        [Header("Scatter")]
        [SerializeField] private ScatterSettings scatter = new ScatterSettings();

        [Tooltip("Set by the editor while the pieces are shown scattered. The scatter cannot be generated then.")]
        [SerializeField] private bool previewScattered;

        [Header("Stability")]
        [SerializeField] private StabilitySettings stability = new StabilitySettings(0.4f, 0.8f, 1f);

        [Header("Chaos")]
        [Tooltip("How far the pieces drift around their scattered pose, in units.")]
        [Min(0f)]
        [SerializeField] private float driftAmplitude = 0.25f;

        [Tooltip("How fast the pieces drift. 1 is a slow, calm drift.")]
        [Min(0.01f)]
        [SerializeField] private float driftSpeed = 0.7f;

        [Header("Silhouette")]
        [Tooltip("Material of the faint copy of each piece at its ordered pose. Without it the shape is not shown in the chaos.")]
        [SerializeField] private Material silhouetteMaterial;

        [Tooltip("How visible the silhouette is in the chaos, from 0 to 1. It fades out as the structure is put together.")]
        [Range(0f, 1f)]
        [SerializeField] private float silhouetteOpacity = 0.2f;

        [Header("Look")]
        [SerializeField] private StabilityLook look = new StabilityLook
        {
            unstableColor = new Color(0.25f, 0.5f, 0.95f),
            stableColor = new Color(0.45f, 0.85f, 1f),
            warningColor = new Color(0.9f, 1f, 1f),
        };

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly List<Collider> solidColliders = new List<Collider>();
        private readonly List<Renderer> silhouettes = new List<Renderer>();
        private StabilityCycle cycle;
        private Renderer[] pieceRenderers;
        private MaterialPropertyBlock propertyBlock;
        private Collider reachArea;

        public IReadOnlyList<FragmentPiece> Pieces => pieces;
        public ScatterSettings Scatter => scatter;

        // How far a piece floats around its pose in the chaos, in units: the drift and the shake of the warning.
        public float Floating => driftAmplitude + look.warningShake;

        public bool PreviewScattered => previewScattered;
        public Material SilhouetteMaterial => silhouetteMaterial;
        public StabilitySettings Stability => stability;
        public StabilityState State => cycle.State;

        // True while the structure has collision: from the moment it is whole until the stable time ends.
        public bool IsSolid { get; private set; }

        // How scattered the structure is, from 0 (whole) to 1 (fully scattered).
        public float Instability => cycle.Instability;

        // Seconds left of the stable time. It is 0 while the structure is not stable.
        public float StableTimeLeft => cycle.StableTimeLeft;

        // True in the last seconds of the stable time.
        public bool IsWarning => cycle.IsWarning;

        // The colliders of the whole structure, one for each piece. They are enabled only while the structure is solid.
        public IReadOnlyList<Collider> SolidColliders => solidColliders;

        // The always active trigger that lets Stabilize find the structure while it has no collision.
        public Collider ReachArea => reachArea;

        // The faint copies of the pieces.
        public IReadOnlyList<Renderer> Silhouettes => silhouettes;

        public bool AcceptsStabilize => true;

        // Stabilizes the structure for the given time, which starts when it is whole.
        // Using it on a structure that is already stable starts the time again.
        public void Stabilize(float duration)
        {
            cycle.Stabilize(stability.ResolveDuration(duration));
        }

        // The box of every piece when the structure is whole, relative to the structure.
        public void GetOrderedBoxes(List<(Vector3 center, Quaternion rotation, Vector3 size)> boxes)
        {
            boxes.Clear();

            foreach (FragmentPiece fragment in pieces)
            {
                if (fragment.TryGetOrderedBox(out Vector3 center, out Quaternion rotation, out Vector3 size))
                {
                    boxes.Add((center, rotation, size));
                }
            }
        }

        protected override void Awake()
        {
            base.Awake();

            cycle = new StabilityCycle(stability);
            cycle.StateChanged += OnStateChanged;
            propertyBlock = new MaterialPropertyBlock();

            BuildSolidColliders();
            BuildReachArea();
            BuildSilhouettes();

            pieceRenderers = CollectPieceRenderers();
            PlacePieces(1f);
        }

        protected override void Plan(float deltaTime, out Vector2 position, out float angle)
        {
            cycle.Advance(deltaTime);
            position = Origin;
            angle = 0f;
        }

        private void Update()
        {
            PlacePieces(cycle.Instability);
            StabilityLook.Paint(pieceRenderers, propertyBlock, look.GetColor(cycle, Time.time));
            FadeSilhouettes();
        }

        private void OnStateChanged(StabilityState state)
        {
            if (state == StabilityState.Stable)
            {
                // The pieces are put exactly in place before the collision appears.
                PlaceExactly();
                SetSolid(true);
            }
            else if (state == StabilityState.Destabilizing || state == StabilityState.Settling)
            {
                SetSolid(false);
            }
        }

        private void SetSolid(bool solid)
        {
            IsSolid = solid;

            foreach (Collider collider in solidColliders)
            {
                collider.enabled = solid;
            }

            Physics.SyncTransforms();
        }

        private void PlaceExactly()
        {
            foreach (FragmentPiece fragment in pieces)
            {
                fragment.Place(0f, scatter.slideShare);
            }
        }

        // Places the pieces between the whole and the scattered state. In the chaos they drift and, in the warning, they shake.
        private void PlacePieces(float instability)
        {
            Vector3 shake = look.GetShake(cycle, Time.time);

            for (int i = 0; i < pieces.Count; i++)
            {
                FragmentPiece fragment = pieces[i];
                if (fragment.piece == null)
                {
                    continue;
                }

                fragment.Evaluate(instability, scatter.slideShare, out Vector3 position, out Quaternion rotation);
                FragmentPiece.GetProgress(instability, scatter.slideShare, out float planeProgress, out _);
                fragment.piece.localPosition = position + Drift(i) * planeProgress + shake;
                fragment.piece.localRotation = rotation;
            }
        }

        private Vector3 Drift(int index)
        {
            float t = Time.time * driftSpeed;
            return new Vector3(
                Mathf.Sin(t + index * 2.1f),
                Mathf.Sin(t * 1.3f + index * 3.7f),
                Mathf.Sin(t * 0.7f + index * 1.3f)) * driftAmplitude;
        }

        // One collider for each piece, at the whole pose, enabled only while the structure is solid.
        private void BuildSolidColliders()
        {
            var boxes = new List<(Vector3 center, Quaternion rotation, Vector3 size)>();
            GetOrderedBoxes(boxes);

            for (int i = 0; i < boxes.Count; i++)
            {
                var solid = new GameObject("Solid " + i);
                solid.transform.SetParent(transform, false);
                solid.transform.localPosition = boxes[i].center;
                solid.transform.localRotation = boxes[i].rotation;

                var box = solid.AddComponent<BoxCollider>();
                box.size = boxes[i].size;
                box.enabled = false;
                solidColliders.Add(box);
            }
        }

        // A box around the whole structure, as a trigger, so the reach of Stabilize does not depend on the collision.
        private void BuildReachArea()
        {
            var boxes = new List<(Vector3 center, Quaternion rotation, Vector3 size)>();
            GetOrderedBoxes(boxes);
            if (boxes.Count == 0)
            {
                return;
            }

            Bounds bounds = new Bounds(boxes[0].center, Vector3.zero);
            foreach ((Vector3 center, Quaternion rotation, Vector3 size) box in boxes)
            {
                foreach (Vector3 corner in Corners(box.size))
                {
                    bounds.Encapsulate(box.center + box.rotation * corner);
                }
            }

            var area = new GameObject("Reach Area");
            area.transform.SetParent(transform, false);
            var trigger = area.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = bounds.center;
            trigger.size = bounds.size;
            reachArea = trigger;
        }

        private static IEnumerable<Vector3> Corners(Vector3 size)
        {
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        yield return Vector3.Scale(size * 0.5f, new Vector3(x, y, z));
                    }
                }
            }
        }

        private void BuildSilhouettes()
        {
            if (silhouetteMaterial == null)
            {
                return;
            }

            foreach (FragmentPiece fragment in pieces)
            {
                if (fragment.piece == null || !fragment.piece.TryGetComponent(out MeshFilter filter))
                {
                    continue;
                }

                var ghost = new GameObject(fragment.piece.name + " Silhouette");
                ghost.transform.SetParent(transform, false);
                ghost.transform.localPosition = fragment.orderedPosition;
                ghost.transform.localRotation = fragment.orderedRotation;
                ghost.transform.localScale = fragment.piece.localScale;

                ghost.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var ghostRenderer = ghost.AddComponent<MeshRenderer>();
                ghostRenderer.sharedMaterial = silhouetteMaterial;
                ghostRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ghostRenderer.receiveShadows = false;
                silhouettes.Add(ghostRenderer);
            }
        }

        private Renderer[] CollectPieceRenderers()
        {
            var found = new List<Renderer>();

            foreach (FragmentPiece fragment in pieces)
            {
                if (fragment.piece != null)
                {
                    found.AddRange(fragment.piece.GetComponentsInChildren<Renderer>());
                }
            }

            return found.ToArray();
        }

        // The silhouette is strongest in the chaos and fades away while the structure is put together.
        private void FadeSilhouettes()
        {
            if (silhouettes.Count == 0)
            {
                return;
            }

            Color color = silhouetteMaterial.HasProperty(BaseColorId) ? silhouetteMaterial.GetColor(BaseColorId) : Color.white;
            color.a *= silhouetteOpacity * cycle.Instability;
            propertyBlock.SetColor(BaseColorId, color);
            propertyBlock.SetColor(ColorId, color);

            foreach (Renderer ghost in silhouettes)
            {
                ghost.SetPropertyBlock(propertyBlock);
            }
        }
    }
}
