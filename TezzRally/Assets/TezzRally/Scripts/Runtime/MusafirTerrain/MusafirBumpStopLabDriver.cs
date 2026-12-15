using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TezzRally
{
    /// <summary>Driving input, station shortcuts and preset selection for the MVP course.</summary>
    public sealed class MusafirBumpStopLabDriver : MonoBehaviour
    {
        [SerializeField] private MusafirBumpStopLabVehicleController vehicle;
        [SerializeField] private MusafirInspectionCamera chaseCamera;
        [SerializeField] private MusafirVehiclePreset[] presets = Array.Empty<MusafirVehiclePreset>();
        [SerializeField] private MusafirMvpDriver.Station[] stations = Array.Empty<MusafirMvpDriver.Station>();
        [SerializeField] private bool showWheelTelemetry;
        [SerializeField] private string vehicleDisplayName = "Flash 72";
        private int stationIndex;
        private bool presetKeyHeld;
        private bool shiftUpHeld;
        private bool shiftDownHeld;
        private bool transmissionSwitchHeld;
        private bool rangeKeyHeld;
        private bool lockKeyHeld;
        private bool resetKeyHeld;
        private static readonly int[] FocalLengths = { 18, 24, 50, 80, 100 };
        private static readonly string[] CameraModes = { "Orbit", "Chase", "Cockpit" };

        public MusafirBumpStopLabVehicleController Vehicle => vehicle;
        public MusafirMvpDriver.Station[] Stations => stations;

        public System.Collections.Generic.IReadOnlyList<MusafirVehiclePreset> Presets => presets;

        public void Configure(MusafirBumpStopLabVehicleController controller, MusafirInspectionCamera camera, MusafirMvpDriver.Station[] starts,
                              MusafirVehiclePreset[] availablePresets, bool wheelTelemetry = false)
        {
            vehicle = controller;
            stations = starts;
            showWheelTelemetry = wheelTelemetry;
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
                if (keyboard.digit8Key.wasPressedThisFrame) ResetAt(7);
                if (keyboard.digit9Key.wasPressedThisFrame) ResetAt(8);
                if (keyboard.digit0Key.wasPressedThisFrame) ResetAt(9);
                bool range = keyboard.lKey.isPressed;
                bool locks = keyboard.kKey.isPressed;
                if (range && !rangeKeyHeld) vehicle.ToggleRange();
                if (locks && !lockKeyHeld)
                {
                    bool enable = !(vehicle.FrontLocked && vehicle.RearLocked && vehicle.CenterLocked);
                    vehicle.SetLocks(enable, enable, enable);
                }
                rangeKeyHeld = range;
                lockKeyHeld = locks;
            }
            bool resetKey = keyboard?.rKey.isPressed == true;
            bool resetPressed = resetKey && !resetKeyHeld;
            resetKeyHeld = resetKey;
            if (resetPressed ||
                (pad != null && pad.startButton.wasPressedThisFrame) || vehicle.transform.position.y < -4)
                ResetAt(stationIndex);

            bool presetPressed = keyboard != null && keyboard.pKey.isPressed;
            if (presetPressed && !presetKeyHeld)
                NextPreset();
            presetKeyHeld = presetPressed;

            var transmission = vehicle as MusafirBumpStopLabController;
            float wheelSteer = transmission ? transmission.ReadSteeringWheel() : 0;
            float steer = wheelSteer != 0 ? wheelSteer : pad != null ? pad.leftStick.x.ReadValue() : 0;
            if (transmission)
            {
                bool modeSwitch = transmission.ShowTransmissionSwitch &&
                    (keyboard?.tKey.isPressed == true || pad?.rightStickButton.isPressed == true);
                if (modeSwitch && !transmissionSwitchHeld) transmission.ToggleTransmissionMode();
                transmissionSwitchHeld = modeSwitch;
                bool up = keyboard?.eKey.isPressed == true || pad?.rightShoulder.isPressed == true;
                bool down = keyboard?.qKey.isPressed == true || pad?.leftShoulder.isPressed == true;
                bool shiftUp = up && !shiftUpHeld;
                bool shiftDown = down && !shiftDownHeld;
                shiftUpHeld = up;
                shiftDownHeld = down;
                if (shiftUp != shiftDown)
                    transmission.ShiftBy(shiftUp ? 1 : -1);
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
            if (keyboard?.bKey.isPressed == true)
            {
                brake = 1;
                drive = 0;
            }
            else if (drive * vehicle.ForwardSpeed < -.35f)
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
                chaseCamera.SnapBehind(vehicle.transform.position, spawn.forward);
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
            var transmission = vehicle as MusafirBumpStopLabController;
            int panelHeight = 161 + (stationRows - 1) * 25 + (showWheelTelemetry ? 130 : 0) + (transmission ? 74 : 0)
                + (chaseCamera ? 72 : 0);
            GUILayout.BeginArea(new Rect(12, 12, Mathf.Min(showWheelTelemetry ? 470 : 398, Screen.width - 24), panelHeight), GUI.skin.box);
            GUILayout.Label($"{vehicleDisplayName}  |  {Mathf.Abs(vehicle.ForwardSpeed) * 3.6f:0} km/h  |  " +
                $"{(vehicle.CurrentSurfaceName ?? "Air")}  |  {vehicle.GroundedWheels}/{vehicle.WheelCount} contact");
            for (int row = 0; row < stations.Length; row += 3)
            {
                GUILayout.BeginHorizontal();
                for (int i = row; i < Mathf.Min(stations.Length, row + 3); i++)
                    if (GUILayout.Button($"{(i + 1) % 10}  {stations[i].label}"))
                        ResetAt(i);
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            string presetName = vehicle.Preset ? vehicle.Preset.DisplayName : "Unassigned";
            GUILayout.Label(vehicle.UsesCustomTuning ? $"Custom tune ({presetName})" : $"Preset: {presetName}");
            if (presets.Length > 1 && GUILayout.Button("Next preset (P)"))
                NextPreset();
            GUILayout.EndHorizontal();
            GUILayout.Label("↑ throttle  ↓ brake/reverse  B brake  Space handbrake");
            if (chaseCamera)
            {
                int mode = GUILayout.Toolbar((int)chaseCamera.Mode, CameraModes);
                chaseCamera.SetMode((MusafirInspectionCamera.View)mode);
                GUILayout.Label("V switches view  •  C recenters");
                if (chaseCamera.Mode == MusafirInspectionCamera.View.Orbit)
                    GUILayout.Label("WASD orbit  •  Scroll zoom  •  Shift + scroll fine zoom");
                if (chaseCamera.Mode == MusafirInspectionCamera.View.Cockpit)
                    GUILayout.Label("Hold A / D to look toward the side mirrors");
                GUILayout.BeginHorizontal();
                GUILayout.Label(chaseCamera.Mode == MusafirInspectionCamera.View.Orbit
                    ? $"{chaseCamera.ZoomDistance:0.00} m   ·   {chaseCamera.FocalLength:0.#} mm"
                    : $"{chaseCamera.FocalLength:0.#} mm");
                foreach (int focalLength in FocalLengths)
                    if (GUILayout.Button(focalLength.ToString()))
                        chaseCamera.SetFocalLength(focalLength);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("Gamepad: stick, triggers, X handbrake, D-pad lanes");
            if (transmission)
            {
                string gear = transmission.IsReversing ? "R" : transmission.IsShifting
                    ? $"{transmission.SelectedForwardGear} → {transmission.RequestedForwardGear}"
                    : transmission.SelectedForwardGear.ToString();
                bool automatic = transmission.Mode == MusafirBumpStopLabController.TransmissionMode.Automatic;
                string shiftHint = automatic ? "" : "   |   Q down · E up";
                string mode = automatic ? "Auto" : "Manual";
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Gear {gear}   |   {transmission.EngineRpm:0} RPM{shiftHint}");
                if (transmission.ShowTransmissionSwitch)
                {
                    if (GUILayout.Button($"{mode} (T)", GUILayout.Width(82))) transmission.ToggleTransmissionMode();
                }
                else if (automatic) GUILayout.Label(mode);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(vehicle.LowRange ? "Low range (L)" : "High range (L)")) vehicle.ToggleRange();
                bool front = GUILayout.Toggle(vehicle.FrontLocked, "Front lock");
                bool rear = GUILayout.Toggle(vehicle.RearLocked, "Rear lock");
                bool center = GUILayout.Toggle(vehicle.CenterLocked, "Center lock");
                if (front != vehicle.FrontLocked || rear != vehicle.RearLocked || center != vehicle.CenterLocked)
                    vehicle.SetLocks(front, rear, center);
                GUILayout.EndHorizontal();
                GUILayout.Label("K toggle all locks · keys 8 / 9 / 0 mud, clay, gravel");
            }
            if (showWheelTelemetry)
            {
                GUILayout.Label("R resets and applies Suspension Fit changes");
                GUILayout.Label("Front left / right, rear left / right  ·  Negative travel = compression");
                GUILayout.BeginHorizontal();
                for (int i = 0; i < vehicle.WheelCount; i++)
                {
                    string contact = !vehicle.IsWheelGrounded(i) ? "Air" : vehicle.IsWheelBrakeLocked(i) ? "Lock" : "On";
                    GUILayout.Label($"{contact} {vehicle.GetWheelRpm(i):0} rpm\n" +
                        $"{vehicle.GetWheelTravel(i) * 100:+0.0;-0.0;0.0} cm\n" +
                        $"Long {vehicle.GetWheelSlip(i):P0}  Side {vehicle.GetWheelSideSlip(i):P0}\n" +
                        (vehicle.IsWheelOnBumpStop(i) ? "Bump Stop" : " "));
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();
            GUI.backgroundColor = color;
        }
    }
}
