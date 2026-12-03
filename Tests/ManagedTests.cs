using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using kOS.MechJeb2.Addon.Utils;
using kOS.MechJeb2.Addon.Wrapeers;
using kOS.Safe.Encapsulation;
using kOS.Safe.Exceptions;

public static class ManagedTests
{
    private static int _checks;
    private static void Check(bool condition, string message)
    {
        _checks++;
        if (!condition) throw new Exception("FAILED: " + message);
    }
    private static void Reject(Action action, string message)
    {
        try { action(); } catch (KOSException) { _checks++; return; }
        throw new Exception("FAILED: expected a kOS error: " + message);
    }
    private static double Number(Structure wrapper, string name) => Convert.ToDouble(wrapper.GetSuffix(name, false).Value.ToString(), System.Globalization.CultureInfo.InvariantCulture);

    public static void Main(string[] arguments)
    {
        object current = new FixtureCore();
        var first = (FixtureCore)current;
        var control = new AscentAutopilotControl(() => current);
        var psg = new MechJebPsgWrapper(control, () => current);
        psg.Initialize();
        Check(control.Mode == "CLASSIC", "initial mode");
        Reject(() => control.SetMode("SMARTASS"), "unknown mode rejected");
        control.SetMode("pvg");
        Check(control.Mode == "PSG" && first.AscentSettings.ModeWrites == 1, "PVG alias uses native mode setter");
        var other = new object();
        first.PSGAutopilot.Users.Add(other);
        Reject(() => control.SetMode("CLASSIC"), "mode change blocked during someone else's ascent");
        control.SetEnabled(false);
        Check(first.PSGAutopilot.Users.Count == 1, "stop does not clear foreign users");
        first.PSGAutopilot.Users.Remove(other);
        psg.Enabled = true;
        Check(psg.Enabled && control.Owned && first.PSGAutopilot.Users.Count == 1, "engagement uses Users.Add");
        psg.Enabled = true;
        Check(first.PSGAutopilot.Users.Count == 1, "engagement is idempotent");
        first.PSGAutopilot.Users.Clear();
        first.PSGAutopilot.Users.Add(other);
        Check(!control.Owned, "ownership detects GUI clearing the addon's token");
        first.PSGAutopilot.Users.Remove(other);
        psg.Enabled = true;
        Reject(() => psg.SetTarget(100, 200, 30), "active ascent locks target");
        first.PSGAutopilot.Users.Add(other);
        psg.Enabled = false;
        Check(psg.Enabled && !control.Owned && first.PSGAutopilot.Users.Count == 1, "foreign ownership survives addon stop");
        first.PSGAutopilot.Users.Remove(other);
        Check(psg.SetTarget(180000, 220000, 51.6), "target configured");
        Check(first.PSGSimulation.PeriapsisAltitude.Val == 180000 && first.PSGSimulation.ApoapsisAltitude.Val == 220000 && first.AscentSettings.DesiredInclination.Val == 51.6, "target units are metres and degrees");
        var flushes = first.PSGSimulation.Flushes;
        Reject(() => psg.SetTarget(250000, 100000, 0), "apoapsis below periapsis");
        foreach (var invalid in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1.0 })
            Reject(() => psg.SetTarget(invalid, 0, 0), "invalid periapsis");
        Reject(() => psg.SetTarget(100, 200, 181), "inclination out of range");
        Check(first.PSGSimulation.PeriapsisAltitude.Val == 180000 && first.PSGSimulation.Flushes == flushes, "invalid target is atomic");
        Reject(() => psg.SetTarget(145000, 0, -28), "zero apoapsis is not a circular sentinel in Dev 2128");
        Check(psg.SetTarget(145000, 145000, -28), "equal apsides select a circular orbit");
        Reject(() => psg.SetSuffix("APOAPSIS", new ScalarDoubleValue(140000), false), "individual apoapsis respects periapsis");
        first.PSGSimulation.PlanLocked = true;
        Reject(() => psg.SetTarget(100, 200, 0), "locked plan");
        Reject(() => psg.UpdatePlan(), "locked plan cannot request a stage rebuild");
        Reject(() => psg.SetSuffix("PITCHRATE", new ScalarDoubleValue(1), false), "locked setting suffix");
        first.PSGSimulation.PlanLocked = false;
        psg.SetSuffix("PITCHRATE", new ScalarDoubleValue(0.7), false);
        Check(first.AscentSettings.PitchRate.Val == 0.7, "pitch settings suffix");
        Reject(() => psg.SetSuffix("PITCHRATE", new ScalarDoubleValue(double.NaN), false), "NaN suffix value");
        psg.SetSuffix("ARGP", new ScalarDoubleValue(90), false);
        psg.SetSuffix("FPA", new ScalarDoubleValue(-5), false);
        Check(Math.Abs(first.PSGSimulation.ArgP.Val - Math.PI / 2) < 1e-12 && Math.Abs(Number(psg, "ARGP") - 90) < 1e-12, "argument of periapsis converts degrees to native radians");
        Check(Math.Abs(first.PSGSimulation.FPA.Val + 5 * Math.PI / 180) < 1e-12 && Math.Abs(Number(psg, "FPA") + 5) < 1e-12, "flight-path angle unit conversion");
        psg.SetSuffix("FIXLAN", new BooleanValue(true), false);
        Check(first.AscentSettings.LaunchingToLan && !first.AscentSettings.LaunchingToPlane && !first.AscentSettings.LaunchingToMatchLan, "manual LAN constraint clears conflicting target-plane selection");
        psg.SetSuffix("MAXCOAST", new ScalarDoubleValue(100), false);
        psg.SetSuffix("MINCOAST", new ScalarDoubleValue(20), false);
        Reject(() => psg.SetSuffix("MINCOAST", new ScalarDoubleValue(200), false), "minimum coast exceeds maximum");
        Reject(() => psg.SetSuffix("MAXCOAST", new ScalarDoubleValue(10), false), "maximum coast below minimum");
        Check(Number(psg, "PERIAPSIS") == 145000, "target suffix read");
        Reject(() => psg.GetSuffix("TGO", false), "guidance number requires solution");
        first.PSGAutopilot.HasSolution = true;
        Check(Number(psg, "TGO") == 42, "guidance telemetry");
        Check(psg.GetSuffix("LASTERROR", false).Value.ToString() == "", "null optimizer error normalized");
        Check(psg.GetSuffixNames().Count() >= 45, "PSG API registered");
        psg.Enabled = true;
        current = new FixtureCore();
        psg.Enabled = true;
        var second = (FixtureCore)current;
        Check(first.PSGAutopilot.Users.Count == 0 && second.PSGAutopilot.Users.Count == 1, "vessel change releases old ownership");
        psg.Enabled = false;
        psg.SetTarget(300, 400, 40);
        Check(second.PSGSimulation.PeriapsisAltitude.Val == 300 && first.PSGSimulation.PeriapsisAltitude.Val == 145000, "fresh core target, no captured vessel");
        Check((bool)RuntimeBinding.Call(first.PSGSimulation, "ResetPlan") && (bool)RuntimeBinding.Call(second.PSGSimulation, "ResetPlan"), "open method delegates target each instance");
        Check(first.PSGSimulation.Resets == 1 && second.PSGSimulation.Resets == 1, "method cache does not capture first instance");
        Check(psg.UpdatePlan() && psg.ResetPlan() && second.StageStats.Requests == 2, "plan methods request fresh stage stats without an open MechJeb window");
        var ascent = new MechJebAscentWrapper(() => second);
        ascent.Initialize();
        ascent.SetSuffix("TURNSTARTALTITUDE", new ScalarDoubleValue(1300), false);
        Check(second.Classic.TurnStartAltitude.Val == 1300, "classic settings moved out of AscentSettings");
        ascent.SetSuffix("HOTSTAGING", new BooleanValue(true), false);
        Check(second.AscentSettings.StagingRules.HotStaging && !second.Staging.HotStaging, "ascent uses own staging rules");
        ascent.SetSuffix("LIMITQA", new ScalarDoubleValue(12000), false);
        Check(second.AscentSettings.ThrustLimits.MaxDynamicPressure.Val == 12000 && second.Thrust.MaxDynamicPressure.Val != 12000, "ascent uses own thrust limits");
        ascent.SetSuffix("AUTOWARP", new BooleanValue(false), false);
        Check(!second.AscentSettings.Autowarp && second.Node.Autowarp, "ascent auto-warp is independent of node executor");
        Reject(() => ascent.SetSuffix("DROPSOLIDSLEADTIME", new ScalarDoubleValue(2), false), "seconds never reinterpreted as TWR fraction");
        ascent.SetSuffix("DROPSOLIDSTWRPCT", new ScalarDoubleValue(0.5), false);
        Check(second.AscentSettings.StagingRules.DropSolidsTwrPct.Val == 0.5, "new solid booster threshold");
        var vessel = new VesselStateWrapper(() => second);
        vessel.Initialize();
        Check(vessel.LocalG(second.VesselState) == 9.81 && vessel.VesselHeading(second.VesselState) == 90 && vessel.AtmosphericDensityGrams(second.VesselState) == 1200, "renamed vessel telemetry");
        var info = new MechJebInfoItemsWrapper(() => second);
        info.Initialize();
        Check(info.AtmosphericPressurekPA(second.Info) == 101.325 && info.TotalDeltaVVaccum(second.Info) == 9000, "case and spelling aliases");
        Check(info.AtmosphericDrag(second.Info) == 12 && info.DragCoefficient(second.Info) == 0.4, "drag sourced from current vessel state");
        Check(info.TimeToImpact(second.Info).StartsWith("Unavailable:") && info.SuicideBurnCountdown(second.Info).StartsWith("Unavailable:"), "removed predictions explicitly unavailable");
        current = null;
        Reject(() => { var state = control.Mode; }, "missing core has a clear error");
        Console.WriteLine("PASS: " + _checks + " managed regression checks against installed kOS structures.");
    }
}

public enum FixtureMode { CLASSIC, PSG }
public sealed class Editable { public double Val { get; set; } public Editable(double value = 0) { Val = value; } }
public sealed class EditableInteger { public int Val { get; set; } }
public sealed class FixturePool : List<object>
{
    public new void Add(object user) { if (!Contains(user)) base.Add(user); }
    public new void Remove(object user) { base.Remove(user); }
}
public class FixtureAutopilot
{
    public readonly FixturePool Users = new FixturePool();
    public bool Enabled { get => Users.Count != 0; set => throw new Exception("Use the user pool."); }
}
public sealed class FixtureClassic : FixtureAutopilot
{
    public bool AutoPath, SkipCircularization, CorrectiveSteering, LimitAoA;
    public Editable TurnStartAltitude = new Editable(), TurnStartVelocity = new Editable(), TurnEndAltitude = new Editable(),
        TurnEndAngle = new Editable(), TurnShapeExponent = new Editable(), CorrectiveSteeringGain = new Editable(),
        MaxAoA = new Editable(), AOALimitFadeoutPressure = new Editable();
}
public sealed class FixturePsg : FixtureAutopilot
{
    public bool HasSolution, IsCoasting, IsTerminal, IsFinished, ShouldDrawTrajectory;
    public Editable UllageLeadTime = new Editable();
    public double Tgo => 42;
    public double Vgo => 900;
    public double CurrentPhaseTgo => 20;
    public double Pitch => 80;
    public double Heading => 90;
    public string GuidanceStatus => "test guidance";
    public string State => "BURNING";
}
public sealed class FixtureSimulation
{
    public bool PlanLocked, BurnoutAltitudeFlag, ArgPFlag, AutoAero;
    public Editable PeriapsisAltitude = new Editable(), ApoapsisAltitude = new Editable(), LAN = new Editable(), ArgP = new Editable(),
        BurnoutAltitude = new Editable(), FPA = new Editable(), MinCoast = new Editable(), MaxCoast = new Editable(),
        MinDeltaV = new Editable(), OptimizerPauseTime = new Editable(), PreStageTime = new Editable(), LimitQa = new Editable(),
        Cd = new Editable(), Aref = new Editable();
    public string State => "READY";
    public string LastFailureMessage;
    public int Flushes, Resets;
    public void FlushSolution() { Flushes++; }
    public bool ResetPlan() { Resets++; return true; }
    public bool UpdateLogicalPlan() { return true; }
}
public sealed class FixtureRules
{
    public bool HotStaging { get; set; }
    public bool DropSolids { get; set; }
    public EditableInteger AutostageLimit = new EditableInteger();
    public Editable AutostagePreDelay = new Editable(), AutostagePostDelay = new Editable(), FairingMaxAerothermalFlux = new Editable(),
        FairingMaxDynamicPressure = new Editable(), FairingMinAltitude = new Editable(), HotStagingLeadTime = new Editable(),
        DropSolidsTwrPct = new Editable(), ClampAutoStageThrustPct = new Editable();
}
public sealed class FixtureLimits
{
    public Editable MaxDynamicPressure = new Editable();
    public bool LimitDynamicPressure { get; set; }
    public bool LimitToPreventOverheats { get; set; }
}
public sealed class FixtureSettings
{
    private readonly FixtureCore _core;
    private FixtureMode _mode;
    public int ModeWrites;
    public int AscentTypeInteger => (int)_mode;
    public FixtureMode AscentType { get => _mode; set { ModeWrites++; _mode = value; _core.Classic.Users.Clear(); _core.PSGAutopilot.Users.Clear(); } }
    public FixtureSettings(FixtureCore core) { _core = core; }
    public FixtureRules StagingRules = new FixtureRules();
    public FixtureLimits ThrustLimits = new FixtureLimits();
    public Editable DesiredOrbitAltitude = new Editable(), DesiredInclination = new Editable(), PitchRate = new Editable(),
        PitchStartHeight = new Editable(), VerticalRoll = new Editable(), TurnRoll = new Editable(), RollAltitude = new Editable();
    public bool Autostage { get; set; }
    public bool Autowarp = true, AutoDeployAntennas, AutoDeploySolarPanels, ForceRoll;
    public bool LaunchingToLan, LaunchingToPlane = true, LaunchingToMatchLan = true;
}
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method)]
public sealed class ValueInfoItemAttribute : Attribute { }
public sealed class FixtureState
{
    [ValueInfoItem] public double LocalGravity = 9.81;
    [ValueInfoItem] public double Heading = 90;
    [ValueInfoItem] public double AtmosphericDensityInGrams = 1200;
    public double DragForce = 12, DragCoefficient = 0.4;
}
public sealed class FixtureInfo
{
    public FixtureState VesselState;
    [ValueInfoItem] public double AtmosphericPressurekPa() => 101.325;
    [ValueInfoItem] public double TotalDeltaVVacuum() => 9000;
}
public sealed class FixtureNode { public bool Autowarp = true; }
public sealed class FixtureStageStats { public int Requests; public void RequestUpdate() { Requests++; } }
public sealed class FixtureCore
{
    public FixtureClassic Classic = new FixtureClassic();
    public FixturePsg PSGAutopilot = new FixturePsg();
    public FixtureSimulation PSGSimulation = new FixtureSimulation();
    public FixtureSettings AscentSettings;
    public FixtureNode Node = new FixtureNode();
    public FixtureStageStats StageStats = new FixtureStageStats();
    public FixtureRules Staging = new FixtureRules();
    public FixtureLimits Thrust = new FixtureLimits();
    public FixtureState VesselState = new FixtureState();
    public FixtureInfo Info;
    public FixtureAutopilot Ascent => AscentSettings.AscentType == FixtureMode.PSG ? (FixtureAutopilot)PSGAutopilot : Classic;
    public FixtureCore() { AscentSettings = new FixtureSettings(this); Info = new FixtureInfo { VesselState = VesselState }; }
    public object GetComputerModule(string name) => name == "MechJebModuleAscentClassicAutopilot" ? (object)Classic : Info;
}
