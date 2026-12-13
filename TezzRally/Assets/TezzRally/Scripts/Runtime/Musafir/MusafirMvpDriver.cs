using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TezzRally
{
    /// <summary>Driving input, station shortcuts and preset selection for the MVP course.</summary>
    public sealed class MusafirMvpDriver : MonoBehaviour
    {
        [Serializable]
        public sealed class Station
        {
            public string label;
            public Transform spawn;
        }

        [SerializeField] private MusafirVehicleController vehicle;
        [SerializeField] private MusafirChaseCamera chaseCamera;
        [SerializeField] private MusafirVehiclePreset[] presets = Array.Empty<MusafirVehiclePreset>();
        [SerializeField] private Station[] stations = Array.Empty<Station>();
        [SerializeField] private bool showWheelTelemetry;
        private int stationIndex;
        private bool presetKeyHeld;
        private bool shiftUpHeld;
        private bool shiftDownHeld;

        public MusafirVehicleController Vehicle => vehicle;
        public Station[] Stations => stations;

        public System.Collections.Generic.IReadOnlyList<MusafirVehiclePreset> Presets => presets;

        public void Configure(MusafirVehicleController controller, MusafirChaseCamera camera, Station[] starts,
                              MusafirVehiclePreset[] availablePresets, bool wheelTelemetry = false)
        {
            vehicle = controller;
            stations = starts;
            showWheelTelemetry = wheelTelemetry;
            ConfigurePresets(camera, availablePresets);
        }

        public void ConfigurePresets(MusafirChaseCamera camera, MusafirVehiclePreset[] availablePresets)
        {
            chaseCamera = camera;
            presets = availablePresets;
        }

        private void Start()
        {
            if (stations.Length != 0)
                ResetAt(0);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if ((keyboard != null && keyboard.digit1Key.wasPressedThisFrame) ||
                (pad != null && pad.dpad.left.wasPressedThisFrame))
                ResetAt(0);
            if ((keyboard != null && keyboard.digit2Key.wasPressedThisFrame) ||
                (pad != null && pad.dpad.up.wasPressedThisFrame))
                ResetAt(1);
            if ((keyboard != null && keyboard.digit3Key.wasPressedThisFrame) ||
                (pad != null && pad.dpad.right.wasPressedThisFrame))
                ResetAt(2);
            if (keyboard != null)
            {
                if (keyboard.digit4Key.wasPressedThisFrame) ResetAt(3);
                if (keyboard.digit5Key.wasPressedThisFrame) ResetAt(4);
                if (keyboard.digit6Key.wasPressedThisFrame) ResetAt(5);
                if (keyboard.digit7Key.wasPressedThisFrame) ResetAt(6);
            }
            if ((keyboard != null && keyboard.rKey.wasPressedThisFrame) ||
                (pad != null && pad.startButton.wasPressedThisFrame) || vehicle.transform.position.y < -4)
                ResetAt(stationIndex);

            bool presetPressed = keyboard != null && keyboard.pKey.isPressed;
            if (presetPressed && !presetKeyHeld)
                NextPreset();
            presetKeyHeld = presetPressed;

            var manual = vehicle as MusafirManualVehicleController;
            float wheelSteer = manual ? manual.ReadSteeringWheel() : 0;
            float steer = wheelSteer != 0 ? wheelSteer : pad != null ? pad.leftStick.x.ReadValue() : 0;
            if (manual)
            {
                bool up = keyboard?.eKey.isPressed == true || pad?.rightShoulder.isPressed == true;
                bool down = keyboard?.qKey.isPressed == true || pad?.leftShoulder.isPressed == true;
                bool shiftUp = up && !shiftUpHeld;
                bool shiftDown = down && !shiftDownHeld;
                shiftUpHeld = up;
                shiftDownHeld = down;
                if (shiftUp != shiftDown)
                    manual.ShiftBy(shiftUp ? 1 : -1);
            }
            float forward = pad != null ? pad.rightTrigger.ReadValue() : 0;
            float back = pad != null ? pad.leftTrigger.ReadValue() : 0;
            bool park = pad != null && pad.buttonWest.isPressed;
            if (keyboard != null)
            {
                float keys = (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0);
                if (keys != 0)
                    steer = keys;
                if (keyboard.upArrowKey.isPressed)
                    forward = 1;
                if (keyboard.downArrowKey.isPressed)
                    back = 1;
                park |= keyboard.spaceKey.isPressed;
            }

            float drive = forward - back;
            float brake = Mathf.Min(forward, back);
            if (drive * vehicle.ForwardSpeed < -.35f)
            {
                brake = Mathf.Max(brake, Mathf.Abs(drive));
                drive = 0;
            }

            vehicle.SetDriverInput(steer, drive, brake, park);
        }

        public void ResetAt(int index)
        {
            if (index < 0 || index >= stations.Length)
                return;

            stationIndex = index;
            Transform spawn = stations[index].spawn;
            vehicle.ResetPose(spawn.position, spawn.rotation);
            if (chaseCamera)
                chaseCamera.SnapBehind(spawn.position, spawn.forward);
        }

        public void NextPreset()
        {
            if (presets.Length == 0)
                return;
            int index = (Array.IndexOf(presets, vehicle.Preset) + 1) % presets.Length;
            vehicle.ApplyPreset(presets[index]);
            ResetAt(stationIndex);
        }

        private void OnGUI()
        {
            if (!vehicle || stations.Length == 0)
                return;

            var color = GUI.backgroundColor;
            GUI.backgroundColor = new Color(.20f, .25f, .32f, .92f);
            int stationRows = (stations.Length + 2) / 3;
            var manual = vehicle as MusafirManualVehicleController;
            int panelHeight = 161 + (stationRows - 1) * 25 + (showWheelTelemetry ? 72 : 0) + (manual ? 44 : 0);
            GUILayout.BeginArea(new Rect(12, 12, Mathf.Min(showWheelTelemetry ? 470 : 398, Screen.width - 24), panelHeight), GUI.skin.box);
            GUILayout.Label($"Flash 72  |  {Mathf.Abs(vehicle.ForwardSpeed) * 3.6f:0} km/h  |  " +
                $"{(vehicle.CurrentSurface ? vehicle.CurrentSurface.surfaceName : "Air")}  |  {vehicle.GroundedWheels}/{vehicle.WheelCount} contact");
            for (int row = 0; row < stations.Length; row += 3)
            {
                GUILayout.BeginHorizontal();
                for (int i = row; i < Mathf.Min(stations.Length, row + 3); i++)
                    if (GUILayout.Button($"{i + 1}  {stations[i].label}"))
                        ResetAt(i);
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            string presetName = vehicle.Preset ? vehicle.Preset.DisplayName : "Unassigned";
            GUILayout.Label(vehicle.UsesCustomTuning ? $"Custom tune ({presetName})" : $"Preset: {presetName}");
            if (presets.Length > 1 && GUILayout.Button("Next preset (P)"))
                NextPreset();
            GUILayout.EndHorizontal();
            GUILayout.Label("Arrows drive   •   Space handbrake   •   R reset");
            GUILayout.Label("Camera: W / S orbit up / down   •   A / D orbit left / right");
            GUILayout.Label("Gamepad: stick, triggers, X handbrake, D-pad lanes");
            if (manual)
            {
                string gear = manual.IsReversing ? "R" : manual.IsShifting
                    ? $"{manual.SelectedForwardGear} → {manual.RequestedForwardGear}"
                    : manual.SelectedForwardGear.ToString();
                GUILayout.Label($"Gear {gear}   |   {manual.EngineRpm:0} RPM   |   Q downshift · E upshift");
                GUILayout.Label("Gamepad shoulders shift · Down Arrow brakes, then reverses");
            }
            if (showWheelTelemetry)
            {
                GUILayout.Label("Wheel order: front left / right, rear left / right");
                GUILayout.BeginHorizontal();
                for (int i = 0; i < vehicle.WheelCount; i++)
                    GUILayout.Label($"{(vehicle.IsWheelGrounded(i) ? "On" : "Air")} {vehicle.GetWheelRpm(i):0} rpm\n" +
                        $"{vehicle.GetWheelTravel(i) * 100:+0.0;-0.0;0.0} cm");
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
            GUI.backgroundColor = color;
        }
    }
}
