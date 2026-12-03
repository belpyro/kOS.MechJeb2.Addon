using System;
using System.Collections.Generic;
using System.Linq;
using kOS.MechJeb2.Addon.Utils;
using kOS.MechJeb2.Addon.Wrapeers;
using kOS.Safe.Encapsulation;
using kOS.Safe.Exceptions;

public static class SmartAssTests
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
    public static void Main(string[] arguments)
    {
        object current = new SmartFixtureCore();
        var first = (SmartFixtureCore)current;
        var wrapper = new MechJebSmartAssWrapper(() => current);
        wrapper.Initialize();
        var smart = wrapper.Control;
        Check(!smart.Enabled && !smart.Active && smart.State == "OFF", "SmartASS is off despite its logic module being enabled");
        Reject(() => smart.Engage(), "OFF needs an explicit target");
        foreach (var invalid in new[] { "AUTO", "4", "UNKNOWN", "", "PROGRADE,RETROGRADE" })
            Reject(() => smart.SelectTarget(invalid), "unknown/numeric/read-only target rejected");
        Check(first.SmartASS.Engages == 0, "invalid targets have no side effects");
        smart.SelectTarget("prograde");
        Check(smart.Enabled && smart.Active && smart.Target == "PROGRADE" && smart.Mode == "ORBITAL", "native prograde engaged");
        Check(first.Attitude.Users.Count == 1 && first.Attitude.Users.Contains(first.SmartASS), "native SmartASS owns its attitude request");
        Check(first.SmartASS.LastReset, "target selection resets PID");
        Check(first.SmartASS.Dirty, "target changes request native settings persistence");
        first.SmartASS.Dirty = false;
        smart.SetFlag("forceRol", true);
        Check(first.SmartASS.Dirty, "flag changes request native settings persistence");
        smart.SetNumber("rol", 35);
        Check(first.SmartASS.rol.Val == 35 && first.SmartASS.srfRol.Val == 0, "generic fixed roll is separate from surface roll");
        Check(!first.SmartASS.LastReset, "parameter updates do not reset PID each time");
        smart.SetSurface(125, 12, -30);
        Check(first.SmartASS.srfHdg.Val == 125 && first.SmartASS.srfPit.Val == 12 && first.SmartASS.srfRol.Val == -30, "surface angles remain degrees");
        Check(first.SmartASS.forcePitch && first.SmartASS.forceYaw && first.SmartASS.forceRol && smart.Target == "SURFACE" && smart.Mode == "SURFACE", "surface command explicitly controls all axes");
        var calls = first.SmartASS.Engages;
        var heading = first.SmartASS.srfHdg.Val;
        foreach (var value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1.0, 361.0 })
            Reject(() => smart.SetSurface(value, 10, 0), "invalid heading");
        Reject(() => smart.SetSurface(10, 91, 0), "invalid pitch");
        Reject(() => smart.SetSurface(10, 0, 181), "invalid roll");
        Check(first.SmartASS.Engages == calls && first.SmartASS.srfHdg.Val == heading && smart.Target == "SURFACE", "input validation precedes mutations");
        wrapper.SetSuffix("HEADING", new ScalarDoubleValue(200), false);
        Check(first.SmartASS.srfHdg.Val == 200 && !first.SmartASS.LastReset, "surface suffix reapplies without PID reset");
        wrapper.SetSuffix("SMOOTHCONTROL", new BooleanValue(true), false);
        wrapper.SetSuffix("SLEWRATE", new ScalarDoubleValue(15), false);
        Check(first.SmartASS.smoothControl && first.SmartASS.degreesPerSecond.Val == 15, "smooth turn controls");
        Reject(() => wrapper.SetSuffix("SLEWRATE", new ScalarDoubleValue(0), false), "zero slew rate rejected");
        first.SmartASS.degreesPerSecond.Val = double.NaN;
        calls = first.SmartASS.Engages;
        heading = first.SmartASS.srfHdg.Val;
        Reject(() => smart.SetSurface(45, 10, 5), "saved invalid slew rate rejected before surface edits");
        Reject(() => smart.SetSurfaceVelocity(15, 5, 0), "saved invalid slew rate rejected before velocity edits");
        Check(first.SmartASS.Engages == calls && first.SmartASS.srfHdg.Val == heading && first.SmartASS.srfVelYaw.Val == 0, "slew validation is atomic");
        first.SmartASS.degreesPerSecond.Val = 15;
        smart.SetSurfaceVelocity(-15, 5, 25);
        Check(smart.Target == "SURFACE_PROGRADE" && first.SmartASS.srfVelYaw.Val == -15 && first.SmartASS.srfVelPit.Val == 5 && first.SmartASS.srfVelRol.Val == 25, "surface velocity offsets");
        smart.SelectTarget("SURFACE_RETROGRADE");
        Check(smart.Mode == "SURFACE", "surface retrograde family");
        smart.SetAdvanced("orbit", "up");
        Check(smart.Target == "ADVANCED" && smart.Mode == "ADVANCED" && first.SmartASS.advReference == SmartFixtureReference.ORBIT && first.SmartASS.advDirection == SmartFixtureDirection.UP, "advanced reference/direction");
        Reject(() => smart.SetAdvanced("2", "UP"), "numeric references rejected");
        Reject(() => smart.SetAdvanced("ORBIT", "DIAGONAL"), "unknown direction");
        first.Target.Target = null;
        first.Target.TargetOrbit = null;
        first.Node.HasNode = false;
        Reject(() => smart.SelectTarget("TARGET_PLUS"), "target required");
        Reject(() => smart.SelectTarget("RELATIVE_PLUS"), "target orbit required");
        Reject(() => smart.SelectTarget("NODE"), "maneuver node required");
        Reject(() => smart.SetAdvanced("MANEUVER_NODE", "FORWARD"), "advanced maneuver reference requires node");
        Reject(() => smart.SetEnum("advReference", "TARGET"), "advanced enum update checks new reference before writing");
        Check(first.SmartASS.advReference == SmartFixtureReference.ORBIT && smart.Target == "ADVANCED", "invalid reference leaves settings intact");
        first.Target.Target = new object();
        first.Target.TargetOrbit = new object();
        first.Node.HasNode = true;
        foreach (var target in smart.Targets.ToArray())
        {
            smart.SelectTarget(target);
            Check(smart.Target == target, "supported native target: " + target);
        }
        smart.Stop();
        var pilot = new AscentAutopilotControl(() => current);
        pilot.SetMode("PSG");
        pilot.SetEnabled(true);
        Reject(() => smart.SelectTarget("PROGRADE"), "PSG ownership is protected before its attitude tick");
        smart.SetNumber("srfHdg", 75);
        Check(first.SmartASS.srfHdg.Val == 75 && !smart.Enabled, "inactive settings can be prepared without engaging against PSG");
        smart.Stop();
        Check(pilot.Enabled && first.Psg.Users.Count == 1, "SmartASS stop does not stop PSG");
        pilot.SetEnabled(false);
        smart.SelectTarget("KILLROT");
        var foreign = new object();
        first.Attitude.Users.Add(foreign);
        Check(smart.State == "AUTO" && !smart.Active, "live foreign owner reports AUTO without waiting for UI update");
        calls = first.Attitude.DeactivateCalls;
        Reject(() => smart.SelectTarget("RETROGRADE"), "foreign attitude owner protected");
        Reject(() => smart.SetSurface(30, 20, 10), "surface command cannot steal attitude");
        Reject(() => smart.SetNumber("rol", 10), "active setting cannot steal attitude");
        smart.Stop();
        Check(first.Attitude.Users.Count == 1 && first.Attitude.Users.Contains(foreign) && first.Attitude.DeactivateCalls == calls, "OFF never invokes global clear with foreign users");
        first.Attitude.Users.Remove(foreign);
        first.Node.Enabled = true;
        Reject(() => smart.SelectTarget("PROGRADE"), "node execution protected even before it acquires attitude");
        smart.Stop();
        Check(first.Node.Enabled, "SmartASS stop does not abort node execution");
        first.Node.Enabled = false;
        first.SmartASS.TechLocked = true;
        Reject(() => smart.SelectTarget("PROGRADE"), "technology lock respected");
        Reject(() => smart.SetFlag("forceRol", true), "locked configuration rejected");
        smart.Stop();
        first.SmartASS.TechLocked = false;
        smart.SetSurface(90, 0, 0);
        first.DeactivateControl = true;
        Check(smart.Enabled && !smart.Active && smart.State == "BLOCKED", "avionics/control suspension reported");
        Reject(() => smart.SelectTarget("PROGRADE"), "control suspension respected");
        smart.Stop();
        Check(first.DeactivateControl, "OFF does not alter the external control lock");
        first.DeactivateControl = false;
        smart.SelectTarget("PROGRADE");
        calls = first.SmartASS.Engages;
        current = new SmartFixtureCore();
        var second = (SmartFixtureCore)current;
        smart.SelectTarget("RETROGRADE");
        Check(second.SmartASS.target == SmartFixtureTarget.RETROGRADE && first.SmartASS.target == SmartFixtureTarget.PROGRADE && first.SmartASS.Engages == calls, "fresh core used after vessel switch; previous vessel left alone");
        Check((bool)wrapper.HasSuffix(new StringValue("SETADVANCED")) && (bool)wrapper.HasSuffix(new StringValue("SETSURFACE")) && (bool)wrapper.HasSuffix(new StringValue("ENABLED")), "kOS SmartASS suffixes registered");
        Check(wrapper.GetSuffix("TARGET", false).Value.ToString() == "RETROGRADE", "kOS target suffix reflects current vessel");
        wrapper.SetSuffix("ENABLED", new BooleanValue(false), false);
        Check(!smart.Enabled && second.Attitude.DeactivateCalls == 1, "standalone OFF performs native cleanup");
        Reject(() => wrapper.SetSuffix("ENABLED", new BooleanValue(true), false), "enable after OFF requires target selection");
        current = null;
        Reject(() => { var state = smart.State; }, "missing core has a clear kOS error");
        Console.WriteLine("PASS: " + _checks + " SmartASS regression checks, including PSG/node arbitration and native OFF isolation.");
    }
}

public enum SmartFixtureMode { ORBITAL, SURFACE, TARGET, ADVANCED, AUTO }
public enum SmartFixtureTarget { OFF, KILLROT, NODE, SURFACE, PROGRADE, RETROGRADE, NORMAL_PLUS, NORMAL_MINUS, RADIAL_PLUS, RADIAL_MINUS,
    RELATIVE_PLUS, RELATIVE_MINUS, TARGET_PLUS, TARGET_MINUS, PARALLEL_PLUS, PARALLEL_MINUS, ADVANCED, AUTO,
    SURFACE_PROGRADE, SURFACE_RETROGRADE, HORIZONTAL_PLUS, HORIZONTAL_MINUS, VERTICAL_PLUS }
public enum SmartFixtureReference { INERTIAL, INERTIAL_COT, ORBIT, ORBIT_HORIZONTAL, SURFACE_NORTH, SURFACE_NORTH_COT,
    SURFACE_VELOCITY, TARGET, RELATIVE_VELOCITY, TARGET_ORIENTATION, MANEUVER_NODE, MANEUVER_NODE_COT, SUN, SURFACE_HORIZONTAL }
public enum SmartFixtureDirection { FORWARD, BACK, UP, DOWN, RIGHT, LEFT }
public sealed class SmartFixtureSettings
{
    private readonly SmartFixtureCore _core;
    private FixtureMode _mode;
    public SmartFixtureSettings(SmartFixtureCore core) { _core = core; }
    public Editable DesiredInclination = new Editable();
    public FixtureMode AscentType { get => _mode; set { _mode = value; _core.Classic.Users.Clear(); _core.Psg.Users.Clear(); } }
}
public sealed class SmartFixtureNode { public bool Enabled, HasNode = true; }
public sealed class SmartFixtureTargetController { public object Target = new object(), TargetOrbit = new object(); }
public sealed class SmartFixtureAttitude
{
    private readonly SmartFixtureCore _core;
    public FixturePool Users = new FixturePool();
    public int DeactivateCalls;
    public SmartFixtureAttitude(SmartFixtureCore core) { _core = core; }
    private bool ReferenceAvailable(SmartFixtureReference reference)
    {
        if (reference == SmartFixtureReference.TARGET || reference == SmartFixtureReference.TARGET_ORIENTATION) return _core.Target.Target != null;
        if (reference == SmartFixtureReference.RELATIVE_VELOCITY) return _core.Target.TargetOrbit != null;
        if (reference == SmartFixtureReference.MANEUVER_NODE || reference == SmartFixtureReference.MANEUVER_NODE_COT) return _core.Node.HasNode;
        return true;
    }
}
public sealed class SmartFixtureModule
{
    private readonly SmartFixtureCore _core;
    public bool Dirty, TechLocked, forceRol, forcePitch = true, forceYaw = true, autoDisableSmartASS = true, smoothControl;
    public bool LastReset;
    public int Engages;
    public SmartFixtureTarget target = SmartFixtureTarget.OFF;
    public SmartFixtureMode mode = SmartFixtureMode.ORBITAL;
    public SmartFixtureReference advReference = SmartFixtureReference.SUN;
    public SmartFixtureDirection advDirection = SmartFixtureDirection.DOWN;
    public Editable srfHdg = new Editable(90), srfPit = new Editable(90), srfRol = new Editable(),
        srfVelYaw = new Editable(), srfVelPit = new Editable(), srfVelRol = new Editable(), rol = new Editable(), degreesPerSecond = new Editable(10);
    public SmartFixtureModule(SmartFixtureCore core) { _core = core; }
    public void Engage(bool resetPid)
    {
        Engages++;
        LastReset = resetPid;
        if (target == SmartFixtureTarget.OFF)
        {
            _core.Attitude.Users.Clear();
            _core.Attitude.DeactivateCalls++;
            return;
        }
        _core.Attitude.Users.Add(this);
        if (mode != SmartFixtureMode.SURFACE) smoothControl = false;
    }
}
public class SmartFixtureCore
{
    public FixtureAutopilot Classic = new FixtureAutopilot(), Psg = new FixtureAutopilot();
    public SmartFixtureNode Node = new SmartFixtureNode();
    public SmartFixtureTargetController Target = new SmartFixtureTargetController();
    public SmartFixtureSettings AscentSettings;
    public SmartFixtureAttitude Attitude;
    public SmartFixtureModule SmartASS;
    public bool DeactivateControl;
    public FixtureAutopilot Ascent => AscentSettings.AscentType == FixtureMode.PSG ? Psg : Classic;
    public SmartFixtureCore() { AscentSettings = new SmartFixtureSettings(this); Attitude = new SmartFixtureAttitude(this); SmartASS = new SmartFixtureModule(this); }
}
