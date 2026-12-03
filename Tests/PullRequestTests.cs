using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using kOS.MechJeb2.Addon.Utils;
using kOS.MechJeb2.Addon.Wrapeers;
using kOS.Safe;
using kOS.Safe.Encapsulation;
using kOS.Safe.Exceptions;
using kOS.Safe.Execution;
using kOS.Safe.Utilities;
using MechJebLib.FuelFlowSimulation;
using MechJebLib.Primitives;

public static class PullRequestTests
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
    private static Structure Call(Structure wrapper, string name, params Structure[] arguments)
    {
        var cpu = new CPU(new SafeSharedObjects());
        cpu.PushArgumentStack(new KOSArgMarkerType());
        // Inject non-finite negative-test arguments past the CPU guard to exercise addon validation too.
        // The CPU also rearranges the stack during Invoke; restore its guard after the test call.
        var safeMode = SafeHouse.Config.EnableSafeMode;
        try
        {
            if (arguments.OfType<ScalarValue>().Any(value => double.IsNaN((double)value) || double.IsInfinity((double)value)))
                SafeHouse.Config.EnableSafeMode = false;
            foreach (var argument in arguments) cpu.PushArgumentStack(argument);
            var result = wrapper.GetSuffix(name, false);
            result.Invoke(cpu);
            Check(cpu.GetArgumentStackSize() == 0, "installed suffix stack consumed: " + name);
            return result.Value;
        }
        finally { SafeHouse.Config.EnableSafeMode = safeMode; }
    }
    private static ScalarValue Num(double value) => new ScalarDoubleValue(value);
    private static StringValue Text(string value) => new StringValue(value);
    private static double Read(Structure value, string name) => (double)(ScalarValue)Call(value, name);

    public static void Main(string[] arguments)
    {
        SafeHouse.Init(new FixtureRuntimeConfig(), new VersionInfo(1, 6, 0, 1), "", false, Directory.GetCurrentDirectory());
        Planner();
        StageStatistics();
        OptionalBindings();
        AscentMenu();
        Console.WriteLine("PASS: " + _checks + " PR regression checks using installed kOS suffix stacks and native FuelStats values; no game controls invoked.");
    }

    private static void Planner()
    {
        object current = new PlannerFixture.Core();
        var first = (PlannerFixture.Core)current;
        var wrapper = new MechJebManeuverPlannerWrapper(() => current, name =>
        {
            switch (name)
            {
                case "MuMech.MechJebModuleManeuverPlanner": return typeof(PlannerFixture.Planner);
                case "MuMech.ComputerModule": return typeof(PlannerFixture.Module);
                case "MuMech.VesselState": return typeof(PlannerFixture.State);
                case "MuMech.VesselExtensions": return typeof(PlannerFixture.Placement);
                default: throw new Exception("Unexpected native type: " + name);
            }
        });
        wrapper.Initialize();
        var operations = PlannerFixture.Planner.Operations;
        Check(((ListValue)Call(wrapper, "OPERATIONIDS")).Any(item => item.ToString() == "OperationLan"), "stable class identifiers exposed");
        Check(!((ListValue)Call(wrapper, "OPERATIONS")).Any(item => item.ToString() == "OperationLan"), "display names remain separate");
        var cases = new[]
        {
            new PlannerCase("CHANGEPE", "OperationPeriapsis", new Structure[] { Num(120000), Text("APOAPSIS") }, "NewPeA", 120000),
            new PlannerCase("CHANGEAP", "OperationApoapsis", new Structure[] { Num(220000), Text("PERIAPSIS") }, "NewApA", 220000),
            new PlannerCase("CIRCULARIZE", "OperationCircularize", new Structure[] { Text("APOAPSIS") }),
            new PlannerCase("ELLIPTICIZE", "OperationEllipticize", new Structure[] { Num(130000), Num(240000), Text("APOAPSIS") }, "NewApA", 240000),
            new PlannerCase("SEMIMAJOR", "OperationSemiMajor", new Structure[] { Num(900000), Text("PERIAPSIS") }, "NewSma", 900000),
            new PlannerCase("ECCENTRICITY", "OperationEccentricity", new Structure[] { Num(0.2), Text("APOAPSIS") }, "NewEcc", 0.2),
            new PlannerCase("LONGITUDE", "OperationLongitude", new Structure[] { Num(-70), Text("APOAPSIS") }),
            new PlannerCase("LAN", "OperationLan", new Structure[] { Num(120), Text("PERIAPSIS") }),
            new PlannerCase("PLANE", "OperationPlane", new Structure[] { Text("REL_NEAREST_AD") }),
            new PlannerCase("KILLRELVEL", "OperationKillRelVel", new Structure[] { Text("CLOSEST_APPROACH") }),
            new PlannerCase("CHANGEINCLINATION", "OperationInclination", new Structure[] { Num(51.6), Text("EQ_NEAREST_AD") }, "NewInc", 51.6),
            new PlannerCase("LAMBERT", "OperationLambert", new Structure[] { Num(3600), Text("X_FROM_NOW") }, "InterceptInterval", 3600),
            new PlannerCase("CHANGEPETIMED", "OperationPeriapsis", new Structure[] { Num(150000), Text("X_FROM_NOW"), Num(31) }, "NewPeA", 150000, 31),
            new PlannerCase("CHANGEAPTIMED", "OperationApoapsis", new Structure[] { Num(250000), Text("X_FROM_NOW"), Num(32) }, "NewApA", 250000, 32),
            new PlannerCase("CIRCULARIZETIMED", "OperationCircularize", new Structure[] { Text("X_FROM_NOW"), Num(33) }, null, 0, 33),
            new PlannerCase("ELLIPTICIZETIMED", "OperationEllipticize", new Structure[] { Num(160000), Num(260000), Text("X_FROM_NOW"), Num(34) }, "NewPeA", 160000, 34),
            new PlannerCase("SEMIMAJORTIMED", "OperationSemiMajor", new Structure[] { Num(950000), Text("X_FROM_NOW"), Num(35) }, "NewSma", 950000, 35),
            new PlannerCase("ECCENTRICITYTIMED", "OperationEccentricity", new Structure[] { Num(0.3), Text("X_FROM_NOW"), Num(36) }, "NewEcc", 0.3, 36),
            new PlannerCase("KILLRELVELTIMED", "OperationKillRelVel", new Structure[] { Text("X_FROM_NOW"), Num(37) }, null, 0, 37),
            new PlannerCase("CHANGEINCLINATIONTIMED", "OperationInclination", new Structure[] { Num(-28), Text("X_FROM_NOW"), Num(38) }, "NewInc", -28, 38),
            new PlannerCase("LAMBERTTIMED", "OperationLambert", new Structure[] { Num(7200), Text("X_FROM_NOW"), Num(39) }, "InterceptInterval", 7200, 39)
        };
        foreach (var scenario in cases)
        {
            PlannerFixture.Placement.Nodes.Clear();
            Check((bool)(BooleanValue)Call(wrapper, scenario.Suffix, scenario.Arguments), "planner success: " + scenario.Suffix);
            var operation = operations.Single(item => item.GetType().Name == scenario.Operation);
            Check(PlannerFixture.Placement.Nodes.Count == 1 && ReferenceEquals(operation.LastOrbit, first.Module.Orbit) && ReferenceEquals(operation.LastTarget, first.Target), "current orbit, target and native node placement: " + scenario.Suffix);
            if (scenario.Field != null)
                Check(RuntimeBinding.Read<double>(RuntimeBinding.Editable(operation, scenario.Field), "Val") == scenario.Value, "native editable units and argument order: " + scenario.Suffix);
            if (scenario.Delay.HasValue)
                Check(operation._timeSelector.LeadTime.Val == scenario.Delay && operation._timeSelector.Selected == "X_FROM_NOW", "explicit delay: " + scenario.Suffix);
        }
        var elliptic = operations.OfType<PlannerFixture.OperationEllipticize>().Single();
        Check(elliptic.NewPeA.Val == 160000 && elliptic.NewApA.Val == 260000, "four-argument suffix preserves both apsides");
        Reject(() => Call(wrapper, "ELLIPTICIZETIMED", Num(1), Num(2), Text("X_FROM_NOW")), "four-argument arity is checked");
        var longitude = operations.OfType<PlannerFixture.OperationLongitude>().Single();
        Check(longitude.SeenLongitude == -70 && !longitude.LongitudeOverride.HasValue && first.Target.targetLongitude == 17, "native override used and restored without touching target longitude");
        var circularize = operations.OfType<PlannerFixture.OperationCircularize>().Single();
        Call(wrapper, "CIRCULARIZETIMED", Text("x_from_now"), Num(45));
        Call(wrapper, "CIRCULARIZE", Text("X_FROM_NOW"));
        Check(circularize._timeSelector.LeadTime.Val == 45, "legacy X_FROM_NOW retains native GUI delay");
        PlannerFixture.Placement.Nodes.Clear();
        foreach (var bad in new[] { -1.0, double.NaN, double.PositiveInfinity })
            Reject(() => Call(wrapper, "CIRCULARIZETIMED", Text("X_FROM_NOW"), Num(bad)), "invalid explicit delay");
        Reject(() => Call(wrapper, "CIRCULARIZETIMED", Text("APOAPSIS"), Num(10)), "delay rejected for non-X_FROM_NOW");
        Reject(() => Call(wrapper, "CIRCULARIZE", Text("1")), "numeric enum text rejected");
        Reject(() => Call(wrapper, "CIRCULARIZE", Text("UNKNOWN")), "unknown time reference rejected");
        Reject(() => Call(wrapper, "PLANE", Text("X_FROM_NOW")), "known enum unavailable for operation rejected");
        Reject(() => Call(wrapper, "CHANGEAP", Num(double.NaN), Text("APOAPSIS")), "non-finite editable rejected");
        Check(PlannerFixture.Placement.Nodes.Count == 0, "invalid inputs place no nodes");
        circularize.Result = new ArrayList();
        Check(!(bool)(BooleanValue)Call(wrapper, "CIRCULARIZE", Text("PERIAPSIS")), "empty native result returns false");
        circularize.Result = null;
        circularize.Error = "fixture solver failure";
        Reject(() => Call(wrapper, "CIRCULARIZE", Text("PERIAPSIS")), "native operation error is reported");
        circularize.Error = "";
        Check(!(bool)(BooleanValue)Call(wrapper, "CIRCULARIZE", Text("PERIAPSIS")), "null result without error returns false");
        circularize.Result = new ArrayList { new PlannerFixture.Node(), new PlannerFixture.Node { UT = double.NaN } };
        Reject(() => Call(wrapper, "CIRCULARIZE", Text("PERIAPSIS")), "bad second node rejects whole result");
        Check(PlannerFixture.Placement.Nodes.Count == 0, "node batch validated before first placement");
        circularize.Result = new ArrayList { new PlannerFixture.Node { dV = new PlannerFixture.Delta { x = double.NaN } } };
        Reject(() => Call(wrapper, "CIRCULARIZE", Text("PERIAPSIS")), "non-finite delta-v rejected");
        circularize.Result = new ArrayList { new PlannerFixture.Node { UT = 1 } };
        Reject(() => Call(wrapper, "CIRCULARIZE", Text("PERIAPSIS")), "past native node rejected");
        longitude.LongitudeOverride = 44;
        longitude.Error = "fixture error";
        longitude.Result = null;
        Reject(() => Call(wrapper, "LONGITUDE", Num(80), Text("APOAPSIS")), "longitude solver failure");
        Check(longitude.LongitudeOverride == 44 && first.Target.targetLongitude == 17, "longitude override restored after failure");
        circularize.Result = new ArrayList { new PlannerFixture.Node(), new PlannerFixture.Node { UT = 1200 } };
        current = new PlannerFixture.Core();
        Call(wrapper, "CIRCULARIZE", Text("PERIAPSIS"));
        Check(PlannerFixture.Placement.Nodes.Count == 2 && PlannerFixture.Placement.Nodes.All(node => ReferenceEquals(node, ((PlannerFixture.Core)current).Module.Vessel)), "all native nodes use changed vessel");
        current = null;
        Reject(() => Call(wrapper, "CIRCULARIZE", Text("PERIAPSIS")), "missing current core rejected");
    }

    private static void StageStatistics()
    {
        object current = new StatsCore();
        var first = (StatsCore)current;
        var wrapper = new MechJebStageStatsWrapper(() => current, value => new Vector3d { x = value.x + 10, y = value.y + 20, z = value.z + 30 });
        wrapper.Initialize();
        Check(Read(wrapper, "STAGECOUNT") == 1, "segment count is common vacuum/atmosphere extent");
        var pair = (FuelStatsPairValue)Call(wrapper, "STAGEDELTAV", Num(0));
        var vacuum = Call(pair, "VACUUM");
        var atmo = Call(pair, "ATMO");
        Check(Read(pair, "STAGE") == 0 && Read(vacuum, "KSPSTAGE") == 4, "segment index differs from native KSP stage number");
        Check(Read(vacuum, "DELTAV") == 900 && Read(atmo, "DELTAV") == 700, "separate atmospheric and vacuum values");
        Check(Read(vacuum, "MAXACCEL") == 20 && Read(vacuum, "RESOURCEMASS") == 5, "native numeric computed properties exposed");
        Check(Read(vacuum, "RCSULLAGETIME") == 9 && Read(vacuum, "CONTROLLABLEMASS") == 12, "all current numeric native fields exposed");
        Check(!vacuum.GetSuffixNames().Any(item => item.ToString() == "ENGINESIGNATURES"), "non-numeric native properties excluded");
        Check(Read(wrapper, "VACT") == 100 && Read(wrapper, "ATMOT") == 90 && first.StageStats.Requests >= 8, "reads request updates and expose snapshot age");
        var vector = (kOS.Suffixed.Vector)Call(wrapper, "VACR");
        Check(vector.X == 11 && vector.Y == 23 && vector.Z == 32, "V3 xzy swizzle precedes world rotation");
        foreach (var suffix in new[] { "ATMOR", "VACV", "ATMOV", "VACU", "ATMOU" })
            Check(Call(wrapper, suffix) is kOS.Suffixed.Vector, "snapshot vector suffix: " + suffix);
        foreach (var bad in new[] { -1.0, 0.5, 1, double.NaN, double.PositiveInfinity, (double)int.MaxValue + 1 })
            Reject(() => Call(wrapper, "STAGEDELTAV", Num(bad)), "invalid/missing segment rejected");
        first.StageStats.VacStats[0].DeltaV = 950;
        Check(Read(vacuum, "DELTAV") == 950, "FuelStats value is a live view");
        current = new StatsCore();
        ((StatsCore)current).StageStats.VacStats[0].DeltaV = 1234;
        Check(Read(vacuum, "DELTAV") == 1234 && first.StageStats.VacStats[0].DeltaV == 950, "retained view follows current core without capturing old vessel");
        ((StatsCore)current).StageStats.VacStats.Clear();
        Check(Read(wrapper, "STAGECOUNT") == 0, "empty new simulation handled");
        Reject(() => Read(vacuum, "DELTAV"), "retained segment no longer exists");
        ((StatsCore)current).StageStats = null;
        Reject(() => Read(wrapper, "STAGECOUNT"), "missing statistics module rejected");
    }

    private static void OptionalBindings()
    {
        var target = new BindingFixture();
        var probe = new BindingProbe(() => target);
        probe.Initialize();
        Check(probe.Good(target) == 7, "missing optional bindings leave unrelated fields usable");
        Reject(() => probe.AbsentGet(target), "missing field getter reports error when called");
        Reject(() => probe.AbsentSet(target, 1), "missing field setter reports error when called");
        Reject(() => probe.AbsentPropGet(target), "missing property getter reports error when called");
        Reject(() => probe.AbsentPropSet(target, 1), "missing property setter reports error when called");
        Reject(() => probe.Required(), "required missing member still fails immediately");
        var failed = false;
        try { probe.WrongType(); } catch (InvalidOperationException) { failed = true; }
        Check(failed, "type conversion defects are not swallowed as optional-member errors");
    }

    private static void AscentMenu()
    {
        object current = new MenuCore();
        var first = (MenuCore)current;
        var control = new AscentAutopilotControl(() => current);
        control.SetMode("PVG");
        Check(control.Mode == "PSG" && first.Menu._lastPSGSettingsEnabled, "PVG alias synchronizes native PSG GUI flag");
        first.Menu._lastPSGSettingsEnabled = false;
        control.SetMode("PSG");
        Check(first.Menu._lastPSGSettingsEnabled && first.AscentSettings.ModeWrites == 1, "same-mode request repairs GUI flag without mode setter");
        control.SetEnabled(true);
        Reject(() => control.SetMode("CLASSIC"), "mode change while owned ascent active rejected");
        Check(control.Owned && first.Menu._lastPSGSettingsEnabled && control.Mode == "PSG", "rejected change preserves GUI mode and ownership");
        control.SetEnabled(false);
        control.SetMode("CLASSIC");
        Check(!first.Menu._lastPSGSettingsEnabled, "classic mode clears GUI PSG flag");
        current = new MenuCore();
        control.SetMode("PSG");
        Check(((MenuCore)current).Menu._lastPSGSettingsEnabled && !first.Menu._lastPSGSettingsEnabled, "GUI synchronization follows current vessel core");
    }
}

public sealed class PlannerCase
{
    public string Suffix, Operation, Field;
    public Structure[] Arguments;
    public double Value;
    public double? Delay;
    public PlannerCase(string suffix, string operation, Structure[] arguments, string field = null, double value = 0, double? delay = null)
    { Suffix = suffix; Operation = operation; Arguments = arguments; Field = field; Value = value; Delay = delay; }
}

namespace PlannerFixture
{
    public enum TimeReference { X_FROM_NOW, APOAPSIS, PERIAPSIS, ALTITUDE, REL_NEAREST_AD, REL_HIGHEST_AD, REL_ASCENDING, REL_DESCENDING, CLOSEST_APPROACH, EQ_NEAREST_AD, EQ_HIGHEST_AD, EQ_ASCENDING, EQ_DESCENDING }
    public sealed class Selector
    {
        public readonly TimeReference[] _allowedTimeRef;
        public int _currentTimeRef;
        public Editable LeadTime = new Editable();
        public Selector(string names) { _allowedTimeRef = names.Split('|').Select(name => (TimeReference)Enum.Parse(typeof(TimeReference), name)).ToArray(); }
        public string Selected => _allowedTimeRef[_currentTimeRef].ToString();
    }
    public class Operation
    {
        public readonly Selector _timeSelector;
        public Editable NewPeA = new Editable(), NewApA = new Editable(), NewSma = new Editable(), NewEcc = new Editable(), NewInc = new Editable(), InterceptInterval = new Editable();
        public double? LongitudeOverride, SeenLongitude;
        public IList Result = new ArrayList { new Node() };
        public string Error = "";
        public object LastOrbit, LastTarget;
        public Operation()
        {
            // Timing sets from the pinned Dev #2128 source, not a permissive union of enum values.
            var common = "APOAPSIS|PERIAPSIS|X_FROM_NOW|ALTITUDE";
            switch (GetType().Name)
            {
                case "OperationApoapsis": common += "|EQ_DESCENDING|EQ_ASCENDING"; break;
                case "OperationEllipticize": common = "APOAPSIS|X_FROM_NOW|ALTITUDE"; break;
                case "OperationLongitude": common = "APOAPSIS|PERIAPSIS"; break;
                case "OperationLan": common = "APOAPSIS|PERIAPSIS|X_FROM_NOW"; break;
                case "OperationInclination": common += "|EQ_HIGHEST_AD|EQ_NEAREST_AD|EQ_ASCENDING|EQ_DESCENDING"; break;
                case "OperationPlane": common = "REL_HIGHEST_AD|REL_NEAREST_AD|REL_ASCENDING|REL_DESCENDING"; break;
                case "OperationKillRelVel": common = "CLOSEST_APPROACH|X_FROM_NOW"; break;
                case "OperationLambert": common = "X_FROM_NOW"; break;
            }
            _timeSelector = new Selector(common);
        }
        public IList MakeNodes(object orbit, double time, object target)
        { LastOrbit = orbit; LastTarget = target; SeenLongitude = LongitudeOverride; return Result; }
        public string GetName() => "Localized display name";
        public string GetErrorMessage() => Error;
    }
    public sealed class OperationPeriapsis : Operation { }
    public sealed class OperationApoapsis : Operation { }
    public sealed class OperationCircularize : Operation { }
    public sealed class OperationEllipticize : Operation { }
    public sealed class OperationSemiMajor : Operation { }
    public sealed class OperationEccentricity : Operation { }
    public sealed class OperationLongitude : Operation { }
    public sealed class OperationLan : Operation { }
    public sealed class OperationPlane : Operation { }
    public sealed class OperationKillRelVel : Operation { }
    public sealed class OperationInclination : Operation { }
    public sealed class OperationLambert : Operation { }
    public sealed class Planner
    {
        private static readonly object[] _operation = { new OperationPeriapsis(), new OperationApoapsis(), new OperationCircularize(), new OperationEllipticize(), new OperationSemiMajor(), new OperationEccentricity(), new OperationLongitude(), new OperationLan(), new OperationPlane(), new OperationKillRelVel(), new OperationInclination(), new OperationLambert() };
        public static IEnumerable<Operation> Operations => _operation.Cast<Operation>();
    }
    public sealed class Target { public double targetLongitude = 17; }
    public sealed class State { public double Time = 100; }
    public sealed class Module
    {
        public Core Core;
        public object Vessel { get; } = new object();
        public object Orbit { get; } = new object();
        public State VesselState { get; } = new State();
    }
    public sealed class Core
    {
        public Target Target = new Target();
        public Module Module;
        public Core() { Module = new Module { Core = this }; }
        public object GetComputerModule(string name) => Module;
    }
    public sealed class Delta { public double x = 1, y = 2, z = 3; }
    public sealed class Node { public double UT = 1000; public Delta dV = new Delta(); }
    public static class Placement
    {
        public static readonly List<object> Nodes = new List<object>();
        public static object PlaceManeuverNode(object vessel, object orbit, Delta deltaV, double ut) { Nodes.Add(vessel); return new object(); }
    }
}
public sealed class StatsCore { public StatsModule StageStats = new StatsModule(); }
public sealed class StatsModule
{
    public List<FuelStats> VacStats = new List<FuelStats> { new FuelStats { DeltaV = 900, KSPStage = 4, StartMass = 10, EndMass = 5, Thrust = 100, RcsUllageTime = 9, ControllableMass = 12 }, new FuelStats { KSPStage = 4 } };
    public List<FuelStats> AtmoStats = new List<FuelStats> { new FuelStats { DeltaV = 700, KSPStage = 4 } };
    public double VacT = 100, AtmoT = 90;
    public V3 VacR = new V3(1, 2, 3), AtmoR = new V3(1, 2, 3), VacV = new V3(1, 2, 3), AtmoV = new V3(1, 2, 3), VacU = new V3(1, 2, 3), AtmoU = new V3(1, 2, 3);
    public int Requests;
    public void RequestUpdate() { Requests++; }
}
public sealed class BindingFixture { public double Good = 7; public string Wrong = "invalid"; }
public sealed class BindingProbe : BaseWrapper
{
    public Func<object, double> Good, AbsentGet, AbsentPropGet;
    public Action<object, double> AbsentSet, AbsentPropSet;
    public BindingProbe(Func<object> provider) : base(provider) { }
    protected override void BindObject()
    {
        Good = Member(MasterMechJeb, "Good").GetField<double>();
        AbsentGet = Member(MasterMechJeb, "Absent").GetField<double>();
        AbsentSet = Member(MasterMechJeb, "Absent").SetField<double>();
        AbsentPropGet = Member(MasterMechJeb, "AbsentProp").GetProp<double>();
        AbsentPropSet = Member(MasterMechJeb, "AbsentProp").SetProp<double>();
    }
    public void Required() => RuntimeBinding.Read<double>(MasterMechJeb, "Absent");
    public void WrongType() => Member(MasterMechJeb, "Wrong").GetField<double>();
    protected override void InitializeSuffixes() { }
    public override string context() => "BindingProbe";
}
public sealed class Menu { public bool _lastPSGSettingsEnabled; }
public sealed class MenuCore : FixtureCore
{
    public Menu Menu = new Menu();
    public new object GetComputerModule(string name) => name == "MechJebModuleAscentMenu" ? Menu : base.GetComputerModule(name);
}
