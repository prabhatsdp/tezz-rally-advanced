using UnityEngine;
using UnityEngine.InputSystem;

namespace TezzRally
{
    [RequireComponent(typeof(Camera)), DisallowMultipleComponent]
    public sealed class MusafirInspectionCamera : MonoBehaviour
    {
        public enum View { Orbit, Chase, Cockpit }

        [SerializeField] private Transform target;
        [SerializeField] private LayerMask terrainLayers;
        [SerializeField, Min(1)] private float horizontalSpeed = 100;
        [SerializeField, Min(1)] private float verticalSpeed = 62;
        [SerializeField, Min(.01f), Tooltip("Higher values let the exterior camera catch up more slowly when the car moves.")]
        private float followSmoothTime = .18f;
        [SerializeField, Min(.01f), Tooltip("Higher values let the exterior camera catch up more slowly when the car turns.")]
        private float turnSmoothTime = .34f;
        [SerializeField, Tooltip("Distance in metres from the vehicle before you use the scroll wheel."), Min(.03f)]
        private float startingDistance = 4.5f;
        [SerializeField, Tooltip("Percent of the current distance added per scroll tick on the way out. Larger values cover distance faster. Hold Shift for finer steps."), Range(1, 60)]
        private float zoomStepPercent = 6;
        [SerializeField, Min(1)] private float chaseDistance = 5.2f;
        [SerializeField, Tooltip("Driver eye position in metres relative to the visible body, so ride height does not change the seating position.")]
        private Vector3 cockpitEye = new Vector3(-.285f, 1.51f, -.16f);
        [SerializeField, Range(0, 30)] private float cockpitTilt = 12;

        private const float AimHeight = .68f;
        private const float StartingElevation = 18;
        private const float MinDistance = .03f;
        private const float MaxDistance = 150;
        private const float GroundClearance = .03f;
        private const float VehicleProbeDistance = 8;
        private Camera optics;
        private Transform bodyVisual;
        private Renderer[] vehicleRenderers;
        private readonly float[] focalLengths = new float[3];
        private Vector3 followPosition, followVelocity;
        private Quaternion cockpitAim;
        private float settledRoll, cockpitGlance;
        private float heading, turnVelocity;
        private float azimuth, elevation = StartingElevation;
        private float orbitAzimuth, orbitElevation = StartingElevation;
        private float horizontalInput, verticalInput, currentDistance, exteriorRadius;
        private bool recenterHeld, cycleHeld, cockpitRollReady;

        public float ZoomDistance { get; private set; }
        public float FocalLength => Lens.focalLength;
        public View Mode { get; private set; }
        private Camera Lens => optics ? optics : (optics = GetComponent<Camera>());

        public bool IsCockpitFor(Transform vehicle) =>
            Mode == View.Cockpit && target && (target == vehicle || vehicle.IsChildOf(target));

        public void Configure(Transform followTarget, LayerMask ground)
        {
            target = followTarget;
            bodyVisual = null;
            terrainLayers = ground;
            vehicleRenderers = null;
            ConfigureLens();
            SetFocalLength(24);
        }

        private void Awake()
        {
            ConfigureLens();
            focalLengths[(int)View.Orbit] = FocalLength;
            focalLengths[(int)View.Chase] = 28;
            focalLengths[(int)View.Cockpit] = 18;
            ZoomDistance = currentDistance = Mathf.Clamp(startingDistance, MinDistance, MaxDistance);
            if (target) SnapBehind(target.position, target.forward);
        }

        private void ConfigureLens()
        {
            Lens.orthographic = false;
            Lens.usePhysicalProperties = true;
            Lens.sensorSize = new Vector2(36, 24);
            Lens.gateFit = Camera.GateFitMode.Vertical;
            Lens.nearClipPlane = .01f;
        }

        public void SetFocalLength(float millimeters) => Lens.focalLength = Mathf.Max(1, millimeters);

        public void SetMode(View mode)
        {
            if (Mode == mode) return;
            focalLengths[(int)Mode] = FocalLength;
            Mode = mode;
            SetFocalLength(focalLengths[(int)mode]);
            if (target)
            {
                ResetTracking(target.position, target.forward);
                PlaceCamera(0, true);
            }
        }

        private void Update()
        {
            var keys = Keyboard.current;
            verticalInput = Axis(keys?.wKey.isPressed == true, keys?.sKey.isPressed == true);
            horizontalInput = Axis(keys?.aKey.isPressed == true, keys?.dKey.isPressed == true);

            bool cycle = keys?.vKey.isPressed == true;
            if (cycle && !cycleHeld)
            {
                SetMode(Mode switch
                {
                    View.Orbit => View.Chase,
                    View.Chase => View.Cockpit,
                    _ => View.Orbit
                });
            }
            cycleHeld = cycle;

            bool recenter = keys?.cKey.isPressed == true;
            bool recenterPressed = recenter && !recenterHeld;
            recenterHeld = recenter;
            if (recenterPressed && target)
            {
                if (Mode == View.Orbit)
                    ZoomDistance = currentDistance = Mathf.Clamp(startingDistance, MinDistance, MaxDistance);
                SnapBehind(target.position, target.forward);
                return;
            }

            if (Mode != View.Orbit || Mouse.current == null) return;
            float scroll = Mouse.current.scroll.y.ReadValue();
            if (InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange &&
                (Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.WindowsPlayer))
                scroll /= 120;
            if (keys?.shiftKey.isPressed == true) scroll *= .25f;
            ZoomDistance = Mathf.Clamp(ZoomDistance * Mathf.Pow(1 + zoomStepPercent * .01f, -scroll), MinDistance, MaxDistance);
        }

        private static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

        private void LateUpdate() => StepCamera(Time.unscaledDeltaTime);

        public void StepCamera(float deltaTime)
        {
            if (!target || deltaTime <= 0) return;

            followPosition = Vector3.SmoothDamp(followPosition, target.position, ref followVelocity, followSmoothTime,
                Mathf.Infinity, deltaTime);
            heading = Mathf.SmoothDampAngle(heading, HeadingOf(target.forward, heading), ref turnVelocity,
                turnSmoothTime, Mathf.Infinity, deltaTime);
            if (Mode == View.Orbit)
            {
                azimuth = Mathf.Repeat(azimuth + horizontalInput * horizontalSpeed * deltaTime, 360);
                elevation = Mathf.Repeat(elevation + verticalInput * verticalSpeed * deltaTime, 360);
                float blend = 1 - Mathf.Exp(-18 * deltaTime);
                orbitAzimuth = Mathf.LerpAngle(orbitAzimuth, azimuth, blend);
                orbitElevation = Mathf.LerpAngle(orbitElevation, elevation, blend);
                currentDistance = Mathf.Lerp(currentDistance, ZoomDistance, 1 - Mathf.Exp(-16 * deltaTime));
            }
            PlaceCamera(deltaTime, false);
        }

        public void SnapBehind(Vector3 position, Vector3 forward)
        {
            if (!target) return;

            azimuth = orbitAzimuth = horizontalInput = verticalInput = 0;
            elevation = orbitElevation = StartingElevation;
            ResetTracking(position, forward);
            PlaceCamera(0, true);
        }

        private void ResetTracking(Vector3 position, Vector3 forward)
        {
            followPosition = position;
            followVelocity = Vector3.zero;
            heading = HeadingOf(forward, heading);
            turnVelocity = 0;
        }

        private static float HeadingOf(Vector3 forward, float fallback) =>
            forward.x * forward.x + forward.z * forward.z > .01f
                ? Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg : fallback;

        private void PlaceCamera(float deltaTime, bool snap)
        {
            if (Mode == View.Cockpit)
            {
                if (!bodyVisual) bodyVisual = target.Find("Visual") ?? target;
                Vector3 eye = bodyVisual.TransformPoint(cockpitEye);
                transform.SetPositionAndRotation(eye, CockpitRotation(deltaTime, snap));
                return;
            }

            PositionExterior(deltaTime, snap);
        }

        private Quaternion CockpitRotation(float deltaTime, bool snap)
        {
            cockpitGlance = snap ? 0 : Mathf.Lerp(cockpitGlance, -horizontalInput * 43, 1 - Mathf.Exp(-10 * deltaTime));
            Quaternion targetAim = target.rotation * Quaternion.Euler(cockpitTilt, cockpitGlance, 0);
            cockpitAim = snap ? targetAim : Quaternion.RotateTowards(targetAim,
                Quaternion.Slerp(cockpitAim, targetAim, 1 - Mathf.Exp(-12 * deltaTime)), 8);

            Vector3 forward = cockpitAim * Vector3.forward;
            Vector3 horizonUp = Vector3.ProjectOnPlane(Vector3.up, forward);
            if (horizonUp.sqrMagnitude < .10f)
            {
                cockpitRollReady = false;
                return cockpitAim;
            }

            float roll = Vector3.SignedAngle(horizonUp, cockpitAim * Vector3.up, forward);
            if (snap || !cockpitRollReady)
            {
                settledRoll = roll;
                cockpitRollReady = true;
            }
            settledRoll = Mathf.LerpAngle(settledRoll, roll, 1 - Mathf.Exp(-9 * deltaTime));
            // Cancel a small part of quick roll changes about the view axis. A sustained lean flows through.
            float correction = Mathf.Clamp(Mathf.DeltaAngle(roll, settledRoll) * .24f, -2, 2);
            return cockpitAim * Quaternion.AngleAxis(correction, Vector3.forward);
        }

        private void PositionExterior(float deltaTime, bool snap)
        {
            vehicleRenderers ??= target.GetComponentsInChildren<Renderer>();
            bool orbit = Mode == View.Orbit;
            float distance = orbit ? currentDistance : chaseDistance;
            float angle = orbit ? orbitAzimuth : 0;
            float pitch = orbit ? orbitElevation : StartingElevation;
            // A close inspection should stay attached to the panel instead of drifting through it.
            float followBlend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 2.5f, distance));
            Vector3 livePivot = target.position + Vector3.up * AimHeight;
            Vector3 pivot = Vector3.Lerp(target.position, followPosition, followBlend) + Vector3.up * AimHeight;
            Vector3 behind = Quaternion.AngleAxis(heading + angle, Vector3.up) * Vector3.back;
            float radians = pitch * Mathf.Deg2Rad;
            Vector3 outward = behind * Mathf.Cos(radians) + Vector3.up * Mathf.Sin(radians);
            float shell = VehicleSurfaceDistance(livePivot, outward);
            // Different panels enter the view ray in a turn. Ease their effect on the camera arm at driving distances.
            exteriorRadius = snap ? shell : Mathf.Lerp(exteriorRadius, shell, 1 - Mathf.Exp(-10 * deltaTime));
            Vector3 view = pivot + outward * (Mathf.Lerp(shell, exteriorRadius, followBlend) + distance);
            view = AboveTerrain(view, livePivot);
            Vector3 offset = view - livePivot;
            Vector3 adjusted = offset.sqrMagnitude > .00001f ? offset.normalized : outward;

            // A ground-level correction can change the viewing ray near a bumper or skid plate.
            if (Vector3.Dot(adjusted, outward) < .999f || Vector3.Dot(pivot - livePivot, outward) < 0)
            {
                float safeRadius = VehicleSurfaceDistance(livePivot, adjusted) + MinDistance;
                if (offset.magnitude < safeRadius)
                    view = AboveTerrain(livePivot + adjusted * safeRadius, livePivot);
            }

            Vector3 sightline = pivot - view;
            Vector3 look = sightline.sqrMagnitude > .00001f ? sightline.normalized : -outward;
            Vector3 up = Mathf.Abs(Vector3.Dot(look, Vector3.up)) > .9995f ? behind : Vector3.up;
            Quaternion rotation = Quaternion.LookRotation(look, up);
            float rotationBlend = snap ? 1 : 1 - Mathf.Exp(-24 * deltaTime);
            transform.SetPositionAndRotation(view, Quaternion.Slerp(transform.rotation, rotation, rotationBlend));
        }

        private Vector3 AboveTerrain(Vector3 position, Vector3 pivot)
        {
            float originHeight = Mathf.Max(position.y, pivot.y) + 12;
            var rayStart = new Vector3(position.x, originHeight, position.z);
            float reach = originHeight - Mathf.Min(position.y, pivot.y) + GroundClearance;
            // Beyond the edge of the test lanes, use the ground under the truck as the floor.
            if (Physics.Raycast(rayStart, Vector3.down, out var floor, reach, terrainLayers, QueryTriggerInteraction.Ignore) ||
                Physics.Raycast(new Vector3(pivot.x, originHeight, pivot.z), Vector3.down, out floor, reach,
                    terrainLayers, QueryTriggerInteraction.Ignore))
                position.y = Mathf.Max(position.y, floor.point.y + GroundClearance);
            return position;
        }

        private float VehicleSurfaceDistance(Vector3 pivot, Vector3 direction)
        {
            var ray = new Ray(pivot + direction * VehicleProbeDistance, -direction);
            float nearest = VehicleProbeDistance;
            foreach (var renderer in vehicleRenderers)
            {
                if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                // Body colliders are inset in places. Use oriented render bounds for close camera placement.
                Matrix4x4 local = renderer.worldToLocalMatrix;
                Vector3 localDirection = local.MultiplyVector(ray.direction);
                float directionScale = localDirection.magnitude;
                if (directionScale < .00001f) continue;
                var localRay = new Ray(local.MultiplyPoint3x4(ray.origin), localDirection);
                if (renderer.localBounds.IntersectRay(localRay, out float distance) && distance >= 0)
                    nearest = Mathf.Min(nearest, distance / directionScale);
            }
            return VehicleProbeDistance - nearest;
        }
    }
}
