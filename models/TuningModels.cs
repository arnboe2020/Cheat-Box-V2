namespace BetterCheatboxV2.Models
{
    /// <summary>
    /// Target tuning guide mode shown in the F9 Tuning Monitor HUD.
    /// </summary>
    public enum TuningGoalMode
    {
        Inspection = 0,
        Power = 1
    }

    /// <summary>
    /// Snapshot of Satsuma engine, drivetrain, and suspension telemetry for the F9 HUD.
    /// </summary>
    public class LiveTuningReadout
    {
        public bool VehicleFound;
        public string VehicleName = "SATSUMA";

        public float SpeedKmh;
        public string Gear = "N";
        public float Rpm;
        public float FinalDriveRatio;

        public float EngineTemp;
        public float OilPressure;

        public bool HasBatteryData;
        public float BatteryCharge;
        public float BatteryMaxCharge;
        public bool BatteryDeadFlag;

        public bool HasCamshaftData;
        public float CamshaftAngleDeg;

        public bool HasDistributorData;
        public float DistributorAngleDeg;

        public bool HasCarburetorData;
        public float CarburetorAfr;

        public bool HasAlternatorBeltData;
        public float AlternatorBeltTension;

        public bool HasRockerData;
        public readonly float[] IntakeValves = new float[4];
        public readonly float[] ExhaustValves = new float[4];

        public bool HasSuspensionData;
        public float FrontSpringRate;
        public float FrontAntiRoll;
        public float FrontBump;
        public float FrontRebound;
        public float FrontTravel;
        public float FrontCamber;
        public float RearSpringRate;
        public float RearAntiRoll;
        public float RearBump;
        public float RearRebound;
        public float RearTravel;
        public float RearCamber;
    }
}
