using UnityEngine;
using UnityEngine.InputSystem;

namespace TezzRally
{
    [RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    [AddComponentMenu("TezzRally/Musafir Chase Camera")]
    public sealed class MusafirChaseCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(1)] private float followDistance = 6.1f;
        [SerializeField, Min(.2f)] private float followHeight = 2.8f;
        [SerializeField, Min(1)] private float orbitSpeed = 100f;
        [SerializeField, Min(1)] private float pitchSpeed = 62f;
        [SerializeField, Min(1)] private float response = 7f;

        private Vector3 heading = Vector3.forward;
        private float orbitInput, pitchInput, pitchOffset;

        private const float AimHeight = .68f;
        private const float MaximumElevation = 86f;

        private float DefaultElevation => Mathf.Atan2(followHeight - AimHeight, followDistance) * Mathf.Rad2Deg;
        public float Elevation => DefaultElevation + pitchOffset;
        public float OrbitAngle { get; private set; }

        public void Configure(Transform followTarget) => target = followTarget;

        private void Update()
        {
            var keyboard = Keyboard.current;
            orbitInput = 0;
            pitchInput = 0;
            if (keyboard == null)
                return;

            pitchInput = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
            orbitInput = (keyboard.aKey.isPressed ? 1 : 0) - (keyboard.dKey.isPressed ? 1 : 0);
        }

        private void LateUpdate() => StepCamera(Time.unscaledDeltaTime);

        public void StepCamera(float deltaTime)
        {
            if (!target)
                return;

            Vector3 planar = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            if (planar.sqrMagnitude > .01f)
                heading = planar.normalized;

            OrbitAngle = Mathf.Repeat(OrbitAngle + orbitInput * orbitSpeed * deltaTime + 180, 360) - 180;
            pitchOffset = Mathf.Clamp(pitchOffset + pitchInput * pitchSpeed * deltaTime, 0,
                Mathf.Max(0, MaximumElevation - DefaultElevation));
            float blend = 1 - Mathf.Exp(-response * deltaTime);
            Pose pose = CameraPose(target.position);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, pose.position, blend),
                Quaternion.Slerp(transform.rotation, pose.rotation, blend));
        }

        public void SnapBehind(Vector3 position, Vector3 forward)
        {
            OrbitAngle = 0;
            pitchOffset = 0;
            orbitInput = 0;
            pitchInput = 0;
            heading = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (heading.sqrMagnitude < .01f)
                heading = Vector3.forward;
            var camera = GetComponent<Camera>();
            camera.orthographic = false;
            Pose pose = CameraPose(position);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private Pose CameraPose(Vector3 position)
        {
            Vector3 behind = Quaternion.AngleAxis(OrbitAngle, Vector3.up) * heading;
            Vector3 pivot = position + Vector3.up * AimHeight;
            Vector3 offset = -behind * followDistance + Vector3.up * (followHeight - AimHeight);
            Vector3 viewpoint = pivot + Quaternion.AngleAxis(pitchOffset, Vector3.Cross(Vector3.up, behind)) * offset;
            Vector3 aim = pivot + heading * (.7f * Mathf.Cos(Elevation * Mathf.Deg2Rad));
            return new Pose(viewpoint, Quaternion.LookRotation(aim - viewpoint, Vector3.up));
        }
    }
}
