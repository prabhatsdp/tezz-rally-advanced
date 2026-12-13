# Musafir Manual Playground

Open [Musafir Manual Playground](../../TezzRally/Assets/TezzRally/Scenes/TestLevels/MusafirManualPlayground.unity) in Unity. This scene uses the separate [Flash 72 Musafir Manual prefab](../../TezzRally/Assets/TezzRally/Prefabs/Vehicles/Vehicle_Flash72_01_MusafirManual.prefab) with the existing Flash 72 meshes and all seven real-scale test stations. The original Rally and Playground prefabs, their scenes, and the color showcase retain their existing assets.

| Action | Input |
|---|---|
| Accelerate | Up Arrow or right gamepad trigger |
| Brake, then reverse once nearly stopped | Down Arrow or left gamepad trigger |
| Steer | Left and Right arrows, gamepad stick, or a bound wheel axis |
| Upshift and downshift | E and Q, or right and left gamepad shoulder buttons |
| Rear handbrake | Space or west gamepad face button |
| Select a station | 1–7 or the HUD buttons |
| Reset at the current station | R |

## Inspector

The **Gearbox** starts with six forward gears. Choose **Forward Gears** to edit per-gear speed and pull. The speed fraction describes how much of the overall forward speed that gear can use under power. The pull multiplier controls how strongly it accelerates at the same throttle input. Remove the last row for five gears and set the new last gear's speed fraction to `1` if you want to retain the original top-speed ceiling. The HUD shows the active gear, pending shift, and estimated engine RPM.

The **Steering** section controls the full wheel angle, the high-speed steering fraction, and the speed at which that fraction takes full effect. Turning **Reduce Steering With Speed** off gives the configured angle at any speed, up to the Flash 72 rig's 32° clearance limit. **Customize This Vehicle** opens the existing suspension, brakes, mass, motor, and steering response settings. Hover over each tuning field for a plain-language explanation of what raising or lowering it does.

The **Steering Wheel** Input System binding defaults to the horizontal axis on devices Unity exposes as joysticks. If a wheel exposes a different axis, expand the action in the Manual Controller Inspector and replace the binding with that axis. The controller expects a centered range of −1 to +1. Use **Wheel Dead Zone** for center jitter and **Invert Wheel Steering** for a reversed axis. Pressing an arrow steering key takes priority while it is held. [Unity Input System bindings](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.19/manual/ActionBindings.html) · [Unity HID device support](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.19/manual/HID.html)

The manual controller shares the existing suspension and tire solver. It applies a separate speed ceiling and pull multiplier per forward gear, interrupts drive torque during a shift, and applies adjustable engine braking on throttle release. RPM is calculated from vehicle and driven-wheel speeds for the display.

## Play Mode checks

Unity 6000.6.9f1 verified shifting through all six gears, limiting a custom gearbox to five, the power pause during shifts, braking before reverse, and the effect of engine braking. The Flash 72 reached 33.5 km/h in first. A simulated analog wheel input produced 14.7° of steering, and keyboard input took priority. At about 79 km/h the default reduction gave 13.1°. Switching reduction off reached the configured 26° at the same speed. A physical wheel was unavailable for this check. [Manual controller validation](../../TezzRally/Assets/TezzRally/Scripts/Editor/Validation/MusafirManualValidation.cs)
