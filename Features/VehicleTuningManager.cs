using System;
using System.Reflection;
using BetterCheatboxV2.Models;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BetterCheatboxV2.Features
{
    /// <summary>
    /// Reads live Satsuma telemetry for the F9 Tuning Monitor HUD.
    /// Caches component and FSM references with throttled rebinding to minimize per-frame overhead.
    /// </summary>
    public class VehicleTuningManager
    {
        public LiveTuningReadout Readout { get; private set; }
        public TuningGoalMode GoalMode { get; set; }

        private GameObject satsumaGo;
        private Rigidbody satsumaRb;
        private Component drivetrain;
        private FieldInfo dtRpmField;
        private FieldInfo dtGearField;
        private FieldInfo dtVeloField;
        private FieldInfo dtFinalDriveField;

        private FsmFloat gearRatioFsm;
        private FsmFloat engineTempFsm;
        private FsmFloat oilPressureFsm;

        private FsmFloat batteryChargeFsm;
        private FsmBool batteryDeadFsm;

        private FsmFloat camshaftAngleFsm;
        private FsmFloat distributorAngleFsm;
        private FsmFloat carbAfrFsm;
        private FsmFloat beltTensionFsm;

        private readonly FsmFloat[] intakeValveFsms = new FsmFloat[4];
        private readonly FsmFloat[] exhaustValveFsms = new FsmFloat[4];
        private bool rockerBound;

        private FsmFloat frontSpringFsm;
        private FsmFloat frontAntiRollFsm;
        private FsmFloat frontBumpFsm;
        private FsmFloat frontReboundFsm;
        private FsmFloat rearSpringFsm;
        private FsmFloat rearAntiRollFsm;
        private FsmFloat rearBumpFsm;
        private FsmFloat rearReboundFsm;

        private float nextBindCheckTime;
        private const float RebindIntervalSeconds = 1.5f;

        public VehicleTuningManager()
        {
            Readout = new LiveTuningReadout();
            GoalMode = TuningGoalMode.Inspection; // Starts in Lindell Inspection mode
        }

        public void ToggleGoalMode()
        {
            GoalMode = GoalMode == TuningGoalMode.Inspection
                ? TuningGoalMode.Power
                : TuningGoalMode.Inspection;
        }

        public void Update(bool hudOpen)
        {
            if (!hudOpen)
                return;

            float now = Time.unscaledTime;
            if (satsumaGo == null || now >= nextBindCheckTime)
            {
                nextBindCheckTime = now + RebindIntervalSeconds;
                EnsureBound();
            }

            if (satsumaGo == null)
            {
                Readout.VehicleFound = false;
                Readout.VehicleName = "SATSUMA(557kg, 248)";
                return;
            }

            Readout.VehicleFound = true;
            Readout.VehicleName = satsumaGo.name;

            UpdateDrivetrainTelemetry();
            UpdateEngineTelemetry();
            UpdateTuningPartsTelemetry();
            UpdateSuspensionTelemetry();
        }

        private void EnsureBound()
        {
            if (satsumaGo == null)
                satsumaGo = GameObject.Find("SATSUMA(557kg, 248)");

            if (satsumaGo == null)
                return;

            if (satsumaRb == null)
                satsumaRb = satsumaGo.GetComponent<Rigidbody>();

            if (drivetrain == null)
                BindDrivetrain();

            if (gearRatioFsm == null)
                gearRatioFsm = FindFsmFloatInPaths(new[] { "Database/DatabaseMechanics/Gearbox", "SATSUMA(557kg, 248)/CarSimulation/Gearbox" }, new[] { "FinalGear", "GearRatio", "Ratio" });

            if (engineTempFsm == null)
                engineTempFsm = FindFsmFloatInPaths(new[] { "Database/DatabaseMechanics/Cooling", "Database/DatabaseMechanics/Coolant", "SATSUMA(557kg, 248)/CarSimulation/Engine", "SATSUMA(557kg, 248)/CarSimulation/Cooling" }, new[] { "EngineTemp", "WaterTemp", "CoolantTemp", "Temp" });

            if (oilPressureFsm == null)
                oilPressureFsm = FindFsmFloatInPaths(new[] { "Database/DatabaseMechanics/Oilpan", "SATSUMA(557kg, 248)/CarSimulation/Engine", "SATSUMA(557kg, 248)/CarSimulation/Oil" }, new[] { "OilPressure", "Pressure" });

            if (batteryChargeFsm == null)
            {
                PlayMakerFSM battFsm = FindPartFsm(new[] { "battery(Clone)", "Database/DatabaseMechanics/Battery" });
                if (battFsm != null)
                {
                    batteryChargeFsm = FindAnyFloat(battFsm, new[] { "CurrentCharge", "Charge", "Voltage" });
                    batteryDeadFsm = FindAnyBool(battFsm, new[] { "Dead", "Damaged" });
                }
            }

            if (camshaftAngleFsm == null)
                camshaftAngleFsm = FindFsmFloatInPaths(new[] { "camshaft gear(Clone)", "Database/DatabaseMechanics/CamshaftGear" }, new[] { "Angle", "Rotation", "Timing", "Offset" });

            if (distributorAngleFsm == null)
                distributorAngleFsm = FindFsmFloatInPaths(new[] { "distributor(Clone)", "Database/DatabaseMechanics/Distributor" }, new[] { "SparkTiming", "Timing", "Angle", "Advance" });

            if (carbAfrFsm == null)
                carbAfrFsm = FindFsmFloatInPaths(new[] { "carburator(Clone)", "twin carburators(Clone)", "racing carburators(Clone)", "Database/DatabaseMechanics/Carburator", "SATSUMA(557kg, 248)/CarSimulation/Engine" }, new[] { "AirFuelRatio", "AFR", "Mixture", "FuelMixture" });

            if (beltTensionFsm == null)
                beltTensionFsm = FindFsmFloatInPaths(new[] { "alternator(Clone)", "fan belt(Clone)", "Database/DatabaseMechanics/Alternator" }, new[] { "BeltTension", "Tension", "Adjustment", "Tightness" });

            if (!rockerBound)
                BindRockerShaft();

            if (frontSpringFsm == null)
                BindSuspension();
        }

        private void BindDrivetrain()
        {
            drivetrain = satsumaGo.GetComponent("Drivetrain");
            if (drivetrain == null)
                return;

            Type t = drivetrain.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            dtRpmField = t.GetField("rpm", flags);
            dtGearField = t.GetField("gear", flags);
            dtVeloField = t.GetField("velo", flags);
            dtFinalDriveField = t.GetField("finalDriveRatio", flags) ?? t.GetField("ratio", flags);
        }

        private void BindRockerShaft()
        {
            PlayMakerFSM rockerFsm = FindPartFsm(new[] { "rocker shaft(Clone)", "Database/DatabaseMechanics/RockerShaft" });
            if (rockerFsm == null)
                return;

            string[][] inCandidates = new string[][]
            {
                new[] { "Cyl1In", "Intake1", "In1", "Valve1" },
                new[] { "Cyl2In", "Intake2", "In2", "Valve3" },
                new[] { "Cyl3In", "Intake3", "In3", "Valve5" },
                new[] { "Cyl4In", "Intake4", "In4", "Valve7" }
            };
            string[][] exCandidates = new string[][]
            {
                new[] { "Cyl1Ex", "Exhaust1", "Ex1", "Valve2" },
                new[] { "Cyl2Ex", "Exhaust2", "Ex2", "Valve4" },
                new[] { "Cyl3Ex", "Exhaust3", "Ex3", "Valve6" },
                new[] { "Cyl4Ex", "Exhaust4", "Ex4", "Valve8" }
            };

            bool anyFound = false;
            for (int i = 0; i < 4; i++)
            {
                intakeValveFsms[i] = FindAnyFloat(rockerFsm, inCandidates[i]);
                exhaustValveFsms[i] = FindAnyFloat(rockerFsm, exCandidates[i]);
                if (intakeValveFsms[i] != null || exhaustValveFsms[i] != null)
                    anyFound = true;
            }

            rockerBound = anyFound;
        }

        private void BindSuspension()
        {
            PlayMakerFSM frontFsm = FindPartFsm(new[] { "rally strut fl(Clone)", "strut fl(Clone)", "Database/DatabaseMechanics/SuspensionFront" });
            if (frontFsm != null)
            {
                frontSpringFsm = FindAnyFloat(frontFsm, new[] { "SpringRate", "Spring" });
                frontAntiRollFsm = FindAnyFloat(frontFsm, new[] { "AntiRoll", "ARB" });
                frontBumpFsm = FindAnyFloat(frontFsm, new[] { "Bump", "BumpDamping" });
                frontReboundFsm = FindAnyFloat(frontFsm, new[] { "Rebound", "ReboundDamping" });
            }

            PlayMakerFSM rearFsm = FindPartFsm(new[] { "rally shock absorber(Clone)", "shock absorber(Clone)", "Database/DatabaseMechanics/SuspensionRear" });
            if (rearFsm != null)
            {
                rearSpringFsm = FindAnyFloat(rearFsm, new[] { "SpringRate", "Spring" });
                rearAntiRollFsm = FindAnyFloat(rearFsm, new[] { "AntiRoll", "ARB" });
                rearBumpFsm = FindAnyFloat(rearFsm, new[] { "Bump", "BumpDamping" });
                rearReboundFsm = FindAnyFloat(rearFsm, new[] { "Rebound", "ReboundDamping" });
            }
        }

        private void UpdateDrivetrainTelemetry()
        {
            float speedMs = 0f;
            if (dtVeloField != null && drivetrain != null)
                speedMs = Convert.ToSingle(dtVeloField.GetValue(drivetrain));
            else if (satsumaRb != null)
                speedMs = satsumaRb.velocity.magnitude;

            Readout.SpeedKmh = Mathf.Abs(speedMs) * 3.6f;

            if (drivetrain != null)
            {
                if (dtRpmField != null)
                    Readout.Rpm = Convert.ToSingle(dtRpmField.GetValue(drivetrain));

                if (dtGearField != null)
                {
                    int gearIndex = Convert.ToInt32(dtGearField.GetValue(drivetrain));
                    Readout.Gear = FormatGear(gearIndex);
                }

                if (dtFinalDriveField != null)
                    Readout.FinalDriveRatio = Convert.ToSingle(dtFinalDriveField.GetValue(drivetrain));
                else if (gearRatioFsm != null)
                    Readout.FinalDriveRatio = gearRatioFsm.Value;
            }
            else if (gearRatioFsm != null)
            {
                Readout.FinalDriveRatio = gearRatioFsm.Value;
            }
        }

        private void UpdateEngineTelemetry()
        {
            if (engineTempFsm != null)
                Readout.EngineTemp = engineTempFsm.Value;

            if (oilPressureFsm != null)
                Readout.OilPressure = oilPressureFsm.Value;

            Readout.HasBatteryData = batteryChargeFsm != null;
            if (batteryChargeFsm != null)
                Readout.BatteryCharge = batteryChargeFsm.Value;
            Readout.BatteryDeadFlag = batteryDeadFsm != null && batteryDeadFsm.Value;
        }

        private void UpdateTuningPartsTelemetry()
        {
            Readout.HasCamshaftData = camshaftAngleFsm != null;
            if (camshaftAngleFsm != null)
                Readout.CamshaftAngleDeg = camshaftAngleFsm.Value;

            Readout.HasDistributorData = distributorAngleFsm != null;
            if (distributorAngleFsm != null)
                Readout.DistributorAngleDeg = distributorAngleFsm.Value;

            Readout.HasCarburetorData = carbAfrFsm != null;
            if (carbAfrFsm != null)
                Readout.CarburetorAfr = carbAfrFsm.Value;

            Readout.HasAlternatorBeltData = beltTensionFsm != null;
            if (beltTensionFsm != null)
                Readout.AlternatorBeltTension = beltTensionFsm.Value;

            Readout.HasRockerData = rockerBound;
            if (rockerBound)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (intakeValveFsms[i] != null)
                        Readout.IntakeValves[i] = intakeValveFsms[i].Value;
                    if (exhaustValveFsms[i] != null)
                        Readout.ExhaustValves[i] = exhaustValveFsms[i].Value;
                }
            }
        }

        private void UpdateSuspensionTelemetry()
        {
            bool hasFront = frontBumpFsm != null || frontSpringFsm != null;
            bool hasRear = rearBumpFsm != null || rearSpringFsm != null;
            Readout.HasSuspensionData = hasFront || hasRear;

            if (frontSpringFsm != null) Readout.FrontSpringRate = frontSpringFsm.Value;
            if (frontAntiRollFsm != null) Readout.FrontAntiRoll = frontAntiRollFsm.Value;
            if (frontBumpFsm != null) Readout.FrontBump = frontBumpFsm.Value;
            if (frontReboundFsm != null) Readout.FrontRebound = frontReboundFsm.Value;

            if (rearSpringFsm != null) Readout.RearSpringRate = rearSpringFsm.Value;
            if (rearAntiRollFsm != null) Readout.RearAntiRoll = rearAntiRollFsm.Value;
            if (rearBumpFsm != null) Readout.RearBump = rearBumpFsm.Value;
            if (rearReboundFsm != null) Readout.RearRebound = rearReboundFsm.Value;
        }

        private static string FormatGear(int gearIndex)
        {
            switch (gearIndex)
            {
                case 0: return "R";
                case 1: return "N";
                default: return (gearIndex - 1).ToString();
            }
        }

        private static PlayMakerFSM FindPartFsm(string[] objectPaths)
        {
            for (int i = 0; i < objectPaths.Length; i++)
            {
                GameObject go = GameObject.Find(objectPaths[i]);
                if (go == null) continue;

                PlayMakerFSM[] fsms = go.GetComponents<PlayMakerFSM>();
                if (fsms != null && fsms.Length > 0)
                    return fsms[0];
            }
            return null;
        }

        private static FsmFloat FindFsmFloatInPaths(string[] objectPaths, string[] varNames)
        {
            for (int i = 0; i < objectPaths.Length; i++)
            {
                GameObject go = GameObject.Find(objectPaths[i]);
                if (go == null) continue;

                PlayMakerFSM[] fsms = go.GetComponents<PlayMakerFSM>();
                for (int f = 0; f < fsms.Length; f++)
                {
                    FsmFloat found = FindAnyFloat(fsms[f], varNames);
                    if (found != null)
                        return found;
                }
            }
            return null;
        }

        private static FsmFloat FindAnyFloat(PlayMakerFSM fsm, string[] names)
        {
            if (fsm == null) return null;
            for (int i = 0; i < names.Length; i++)
            {
                FsmFloat val = fsm.FsmVariables.FindFsmFloat(names[i]);
                if (val != null)
                    return val;
            }
            return null;
        }

        private static FsmBool FindAnyBool(PlayMakerFSM fsm, string[] names)
        {
            if (fsm == null) return null;
            for (int i = 0; i < names.Length; i++)
            {
                FsmBool val = fsm.FsmVariables.FindFsmBool(names[i]);
                if (val != null)
                    return val;
            }
            return null;
        }
    }
}
