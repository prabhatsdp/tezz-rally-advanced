using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TezzRally
{
    [DisallowMultipleComponent]
    public sealed class MusafirWindshieldWipers : MonoBehaviour
    {
        [Serializable]
        private struct Blade
        {
            public Transform pivot;
            public Transform sweepPose;
        }

        [SerializeField, Tooltip("Each blade has its own hinge and an authored sweep-end pose sharing the same parent.")]
        private Blade[] blades = Array.Empty<Blade>();
        [SerializeField, Tooltip("Press once to start wiping, then again to finish the current wipe and return to park.")]
        private Key toggleKey = Key.J;
        [SerializeField, Min(.1f), Tooltip("Seconds for one complete sweep out and back. Increase it for slower wipers.")]
        private float cycleSeconds = 1.25f;

        private Quaternion[] parked;
        private float phase;
        private bool toggleHeld;

        public bool Wiping { get; private set; }
        public bool IsParked => phase == 0;

        private void Awake()
        {
            parked = new Quaternion[blades.Length];
            for (int i = 0; i < blades.Length; i++)
                if (blades[i].pivot) parked[i] = blades[i].pivot.localRotation;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            bool pressed = keyboard != null && toggleKey != Key.None && keyboard[toggleKey].isPressed;
            if (pressed && !toggleHeld)
                SetWiping(!Wiping);
            toggleHeld = pressed;
            Advance(Time.deltaTime);
        }

        public void SetWiping(bool wiping) => Wiping = wiping;

        public void Advance(float seconds)
        {
            if (parked == null || seconds <= 0 || (!Wiping && IsParked)) return;

            float next = phase + seconds / Mathf.Max(.1f, cycleSeconds);
            phase = Wiping ? Mathf.Repeat(next, 1) : next >= 1 ? 0 : next;
            ApplyPose();
        }

        private void OnDisable()
        {
            if (parked == null) return;
            Wiping = false;
            phase = 0;
            ApplyPose();
        }

        private void ApplyPose()
        {
            float sweep = .5f - .5f * Mathf.Cos(2 * Mathf.PI * phase);
            for (int i = 0; i < blades.Length; i++)
            {
                var blade = blades[i];
                if (blade.pivot && blade.sweepPose)
                    blade.pivot.localRotation = Quaternion.Slerp(parked[i], blade.sweepPose.localRotation, sweep);
            }
        }
    }
}
