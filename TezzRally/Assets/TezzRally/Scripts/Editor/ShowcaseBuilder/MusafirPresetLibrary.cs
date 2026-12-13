using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Axles = TezzRally.MusafirVehiclePreset.DriveAxles;

namespace TezzRally.Editor
{
    internal static class MusafirPresetLibrary
    {
        internal static MusafirVehiclePreset[] LoadOrCreate(string folder)
        {
            var rally = AssetDatabase.LoadAssetAtPath<MusafirVehiclePreset>(folder + "Musafir_Flash72_Rally.asset");
            if (!rally)
                throw new FileNotFoundException("Build the Flash 72 rally preset before setting up the preset library.");

            if (rally.DisplayName == rally.name)
            {
                rally.SetDisplayName("Rally");
                EditorUtility.SetDirty(rally);
            }

            return new[]
            {
                rally,
                Preset(folder, "Circuit", "Circuit", p =>
                {
                    p.mass = 1200;
                    p.centerOfMass = new Vector3(0,.46f,-.045f);
                    p.frontWeight = .48f;
                    p.bumpTravel = .084f;
                    p.droopTravel = .10f;
                    p.springRate = 51000;
                    p.compressionDamping = 4100;
                    p.reboundDamping = 4700;
                    p.lowSpeedSteer = 23;
                    p.highSpeedSteer = 5;
                    p.fullSteeringReductionSpeed = 31;
                    p.brakeForce = 18200;
                    p.driveAxles = Axles.Rear;
                    p.driveForce = 13000;
                    p.forwardSpeed = 45;
                    p.lateralStiffness = 5100;
                    p.downforceAt100Kph = 550;
                }),
                Preset(folder, "Formula", "Formula-style", p =>
                {
                    p.mass = 790;
                    p.centerOfMass = new Vector3(0,.37f,-.07f);
                    p.frontWeight = .45f;
                    p.bumpTravel = .059f;
                    p.droopTravel = .075f;
                    p.springRate = 62000;
                    p.compressionDamping = 4750;
                    p.reboundDamping = 5200;
                    p.lowSpeedSteer = 20;
                    p.highSpeedSteer = 3.7f;
                    p.fullSteeringReductionSpeed = 38;
                    p.steeringResponse = 6;
                    p.frontBrakeBias = .58f;
                    p.brakeForce = 20500;
                    p.handbrakeForce = 0;
                    p.driveAxles = Axles.Rear;
                    p.driveForce = 15000;
                    p.forwardSpeed = 63;
                    p.reverseSpeed = 4.5f;
                    p.lateralStiffness = 7400;
                    p.downforceAt100Kph = 2400;
                }),
                Preset(folder, "SandDune", "Sand / Dune", p =>
                {
                    p.mass = 1070;
                    p.centerOfMass = new Vector3(0,.52f,-.04f);
                    p.frontWeight = .47f;
                    p.bumpTravel = .21f;
                    p.droopTravel = .24f;
                    p.springRate = 22000;
                    p.compressionDamping = 2100;
                    p.reboundDamping = 2750;
                    p.lowSpeedSteer = 30;
                    p.highSpeedSteer = 12;
                    p.fullSteeringReductionSpeed = 23;
                    p.brakeForce = 11900;
                    p.driveAxles = Axles.All;
                    p.driveForce = 10500;
                    p.forwardSpeed = 31;
                    p.lateralStiffness = 2650;
                }),
                Preset(folder, "RockCrawler", "Off-road / Rock Crawler", p =>
                {
                    p.mass = 1470;
                    p.centerOfMass = new Vector3(0,.51f,.05f);
                    p.frontWeight = .52f;
                    p.bumpTravel = .23f;
                    p.droopTravel = .26f;
                    p.springRate = 23500;
                    p.compressionDamping = 2450;
                    p.reboundDamping = 3200;
                    p.minimumGroundDot = .27f;
                    p.lowSpeedSteer = 31;
                    p.highSpeedSteer = 17;
                    p.fullSteeringReductionSpeed = 9;
                    p.steeringResponse = 2.7f;
                    p.brakeForce = 16300;
                    p.driveAxles = Axles.All;
                    p.driveForce = 11500;
                    p.forwardSpeed = 9;
                    p.reverseSpeed = 4;
                    p.lateralStiffness = 4300;
                }),
                Preset(folder, "Explorer", "Explorer", p =>
                {
                    p.mass = 1350;
                    p.centerOfMass = new Vector3(0,.51f,.035f);
                    p.bumpTravel = .18f;
                    p.droopTravel = .21f;
                    p.springRate = 23500;
                    p.compressionDamping = 2350;
                    p.reboundDamping = 3200;
                    p.lowSpeedSteer = 25;
                    p.highSpeedSteer = 10;
                    p.fullSteeringReductionSpeed = 18;
                    p.steeringResponse = 2.6f;
                    p.brakeForce = 12500;
                    p.driveAxles = Axles.All;
                    p.driveForce = 7400;
                    p.forwardSpeed = 22;
                    p.reverseSpeed = 5.5f;
                    p.lateralStiffness = 3150;
                })
            };
        }

        private static MusafirVehiclePreset Preset(string folder, string id, string label,
                                                   Action<MusafirVehiclePreset> tune)
        {
            string path = folder + "Musafir_" + id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<MusafirVehiclePreset>(path);
            if (existing)
                return existing;

            var preset = ScriptableObject.CreateInstance<MusafirVehiclePreset>();
            preset.SetDisplayName(label);
            tune(preset);
            AssetDatabase.CreateAsset(preset, path);
            return preset;
        }
    }
}
