using UnityEngine;

namespace ProjectSplit.Character
{
    // Shows the active personality: the body color and the size of the visible capsule.
    [DisallowMultipleComponent]
    [AddComponentMenu("Project Split/Character/Personality Appearance")]
    public class PersonalityAppearance : MonoBehaviour
    {
        private const string ColorProperty = "_BaseColor";

        [Header("References")]
        [Tooltip("Body whose personality is shown.")]
        [SerializeField] private PersonalityBody body;

        [Tooltip("Renderer of the visible capsule. It should be a child without a collider.")]
        [SerializeField] private Renderer visual;

        private MaterialPropertyBlock propertyBlock;

        private void Awake()
        {
            if (body == null || visual == null)
            {
                Debug.LogError("PersonalityAppearance needs a body and a renderer. The component was disabled.", this);
                enabled = false;
                return;
            }

            propertyBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            body.Applied += Show;

            if (body.Current != null)
            {
                Show(body.Current);
            }
        }

        private void OnDisable()
        {
            body.Applied -= Show;
        }

        private void Show(PersonalityDefinition personality)
        {
            // The visible capsule mesh is 2 units tall with a radius of 0.5.
            float diameter = personality.capsuleRadius * 2f;
            visual.transform.localScale = new Vector3(diameter, personality.capsuleHeight * 0.5f, diameter);

            visual.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(ColorProperty, personality.color);
            visual.SetPropertyBlock(propertyBlock);
        }
    }
}
