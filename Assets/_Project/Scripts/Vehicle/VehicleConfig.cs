using System;
using UnityEngine;

namespace VelocityX.Vehicle
{
    public enum CarClass : byte { Street = 0, Sport = 1, Supercar = 2, Hypercar = 3 }
    public enum UpgradeType : byte { Engine = 0, Tires = 1, Nitro = 2, Suspension = 3 }
    public enum Drivetrain : byte { RWD = 0, FWD = 1, AWD = 2 }

    /// <summary>
    /// Data-driven vehicle archetype. Four distinct cars are authored as JSON and converted
    /// to ScriptableObject assets by Editor/ConfigAssetBuilder.
    /// </summary>
    [CreateAssetMenu(fileName = "CarConfig", menuName = "VelocityX/Vehicle Config")]
    public sealed class VehicleConfig : ScriptableObject
    {
        [Header("Identity")]
        public int CarId;
        public string DisplayName = "Velocity GT";
        public string Subtitle = "Street / Balanced";
        public CarClass CarClass = CarClass.Sport;
        public Drivetrain Drivetrain = Drivetrain.RWD;
        public int Price;
        public int UnlockReputation;

        [Header("Mass & Dimensions")]
        public float Mass = 1380f;
        public float Wheelbase = 2.72f;
        public float TrackWidth = 1.62f;
        public float WheelRadius = 0.35f;
        public float WheelWidth = 0.26f;
        public float BodyLength = 4.55f;
        public float BodyWidth = 1.92f;
        public float BodyHeight = 1.28f;
        public float CenterOfMassHeight = -0.28f;
        public float Downforce = 22f;

        [Header("Engine & Gearbox")]
        public AnimationCurve TorqueCurve = new AnimationCurve(
            new Keyframe(0f, 0.35f), new Keyframe(0.25f, 0.78f),
            new Keyframe(0.65f, 1f), new Keyframe(1f, 0.86f));
        public float PeakTorque = 520f;
        public float IdleRpm = 900f;
        public float RedlineRpm = 7600f;
        public float[] GearRatios = { 3.45f, 2.15f, 1.52f, 1.16f, 0.92f, 0.75f };
        public float FinalDrive = 3.6f;
        public float DrivetrainEfficiency = 0.88f;
        public float ShiftUpRpm = 7100f;
        public float ShiftDownRpm = 2400f;
        public float ShiftDuration = 0.18f;

        [Header("Suspension & Steering")]
        public float SuspensionSpring = 42000f;
        public float SuspensionDamper = 4200f;
        public float SuspensionTravel = 0.28f;
        public float MaxSteerAngle = 32f;
        public float SteerSpeed = 3.4f;
        public float AntiRollBar = 18000f;
        public float CamberAngle = -1.2f;

        [Header("Tires & Brakes")]
        public float FrontGrip = 1.18f;
        public float RearGrip = 1.12f;
        public float LateralSlipPeak = 0.13f;
        public float LateralSlipFalloff = 0.72f;
        public float BrakeTorque = 4600f;
        public float HandbrakeTorque = 7200f;
        public float RollingResistance = 0.018f;
        public float DragCoefficient = 0.32f;

        [Header("Nitro")]
        public float NitroForce = 9200f;
        public float NitroCapacity = 100f;
        public float NitroDrainPerSec = 26f;
        public float NitroRegenPerSec = 4.5f;
        public float NitroDriftRegen = 14f;

        [Header("Damage")]
        public float DamageResistance = 1f;
        public float TirePunctureThreshold = 7000f;
        public float TireBlowoutThreshold = 13500f;
        public float WheelDetachThreshold = 21500f;
        public float StructuralIntegrity = 100f;

        [Header("Visuals")]
        public Color DefaultPaint = new Color(0.78f, 0.07f, 0.12f, 1f);
        public Color[] PaintSwatches = { new Color(0.78f, 0.07f, 0.12f), new Color(0.05f, 0.3f, 0.85f),
            new Color(0.95f, 0.65f, 0.05f), new Color(0.12f, 0.12f, 0.14f), new Color(0.92f, 0.93f, 0.95f),
            new Color(0.08f, 0.55f, 0.34f), new Color(0.55f, 0.12f, 0.72f), new Color(0.96f, 0.35f, 0.08f) };
        public int SpoilerStyle; // 0 none, 1 lip, 2 GT wing
        public float HeadlightIntensity = 6f;

        public float EstimatedTopSpeedKmh
        {
            get
            {
                float wheelRad = Mathf.Max(0.2f, WheelRadius);
                float ratio = GearRatios != null && GearRatios.Length > 0 ? GearRatios[GearRatios.Length - 1] : 0.8f;
                float wheelRpm = RedlineRpm / (ratio * Mathf.Max(0.5f, FinalDrive));
                return wheelRpm * 2f * Mathf.PI * wheelRad * 60f / 1000f;
            }
        }

        public float EstimatedAccelIndex => PeakTorque * DrivetrainEfficiency / Mathf.Max(500f, Mass) * 1000f;
    }

    [Serializable]
    public sealed class VehicleStats
    {
        public float TopSpeed;
        public float Acceleration;
        public float Handling;
        public float Braking;
        public float Nitro;
        public float Durability;
    }
}
