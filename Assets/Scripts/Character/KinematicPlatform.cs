using UnityEngine;

namespace ProjectSplit.Character
{
    // Base of the platforms that move on their own and carry characters. A platform plans its move in FixedUpdate
    // before the characters do, so a character can follow it within the same step. The pose it plans is exposed
    // because its collider only gets there after the physics step.
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Rigidbody))]
    public abstract class KinematicPlatform : MonoBehaviour
    {
        private Rigidbody body;
        private Quaternion baseRotation;
        private Vector2 previousPosition;

        // The kinematic body that moves the platform.
        public Rigidbody Body => body;

        // Where the platform will be when the current physics step ends.
        public Vector2 PlannedPosition { get; private set; }

        // Rotation around the Z axis, in degrees, that the platform will have when the current physics step ends.
        public float PlannedAngle { get; private set; }

        public Quaternion PlannedRotation => Quaternion.Euler(0f, 0f, PlannedAngle) * baseRotation;

        // How far the platform moves in the current physics step.
        public Vector2 Delta { get; private set; }

        // How much the platform turns in the current physics step, in degrees.
        public float AngleDelta { get; private set; }

        // Speed of the platform in the current physics step, in units per second.
        public Vector2 Velocity { get; private set; }

        // False while the platform is too fast to stand on. It is still solid, but it is not ground: it carries no one
        // and gives no speed to a jump.
        public virtual bool CarriesCharacters => true;

        // Where the platform starts, fixed when the scene begins.
        protected Vector3 Origin { get; private set; }

        // How far a point fixed on the platform moves in the current physics step, turning included.
        public Vector2 DeltaAt(Vector2 point)
        {
            if (Mathf.Approximately(AngleDelta, 0f))
            {
                return Delta;
            }

            Vector2 offset = point - previousPosition;
            Vector2 turned = Quaternion.Euler(0f, 0f, AngleDelta) * offset;
            return Delta + (turned - offset);
        }

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            Origin = transform.position;
            baseRotation = transform.rotation;
            PlannedPosition = Origin;
            previousPosition = Origin;
        }

        // Gives the position and the angle the platform must have at the end of the step.
        protected abstract void Plan(float deltaTime, out Vector2 position, out float angle);

        private void FixedUpdate()
        {
            float deltaTime = Time.fixedDeltaTime;
            previousPosition = PlannedPosition;
            float previousAngle = PlannedAngle;

            Plan(deltaTime, out Vector2 position, out float angle);

            PlannedPosition = position;
            PlannedAngle = angle;
            Delta = position - previousPosition;
            AngleDelta = angle - previousAngle;
            Velocity = Delta / deltaTime;

            body.MovePosition(new Vector3(position.x, position.y, Origin.z));
            body.MoveRotation(PlannedRotation);
        }

        private void Reset()
        {
            var resetBody = GetComponent<Rigidbody>();
            resetBody.isKinematic = true;
            resetBody.useGravity = false;
            resetBody.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }
}
