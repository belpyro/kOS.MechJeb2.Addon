using System;
using kOS.MechJeb2.Addon.Utils;
using kOS.MechJeb2.Addon.Wrapeers;
using kOS.Safe;
using kOS.Safe.Encapsulation;
using kOS.Safe.Exceptions;
using kOS.Safe.Execution;
using kOS.Safe.Utilities;
using kOS.Safe.Encapsulation.Suffixes;
using System.Collections.Generic;
using System.IO;

public static class IntegrationTests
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
    private static Structure Call(Structure wrapper, string suffix, params Structure[] arguments)
    {
        // Use the installed kOS CPU stack and suffix invocation protocol, without running a game.
        var cpu = new CPU(new SafeSharedObjects());
        cpu.PushArgumentStack(new KOSArgMarkerType());
        foreach (var argument in arguments) cpu.PushArgumentStack(argument);
        var result = wrapper.GetSuffix(suffix, false);
        result.Invoke(cpu);
        Check(cpu.GetArgumentStackSize() == 0, "suffix consumes its argument stack: " + suffix);
        return result.Value;
    }
    public static void Main(string[] arguments)
    {
        SafeHouse.Init(new FixtureRuntimeConfig(), new VersionInfo(1, 6, 0, 1), "", false, Directory.GetCurrentDirectory());
        object current = new IntegrationCore();
        var first = (IntegrationCore)current;
        var ascent = new AscentAutopilotControl(() => current);
        var psg = new MechJebPsgWrapper(ascent, () => current);
        var smart = new MechJebSmartAssWrapper(() => current);
        psg.Initialize();
        smart.Initialize();
        Check((bool)(BooleanValue)Call(psg, "SETTARGET", new ScalarIntValue(180000), new ScalarIntValue(220000), new ScalarDoubleValue(51.6)), "PSG target suffix returns success");
        Check(first.PSGSimulation.PeriapsisAltitude.Val == 180000 && first.PSGSimulation.ApoapsisAltitude.Val == 220000 && first.AscentSettings.DesiredInclination.Val == 51.6, "installed argument marshalling preserves PSG order and values");
        Reject(() => Call(psg, "SETTARGET", new ScalarIntValue(180000), new ScalarIntValue(220000)), "argument count checked by installed kOS suffix machinery");
        Call(smart, "SETSURFACE", new ScalarIntValue(90), new ScalarIntValue(5), new ScalarIntValue(-10));
        Check(first.SmartASS.srfHdg.Val == 90 && first.SmartASS.srfPit.Val == 5 && first.SmartASS.srfRol.Val == -10, "installed argument marshalling preserves surface angles");
        psg.SetSuffix("ENABLED", new BooleanValue(true), false);
        Check(psg.Enabled && ascent.Owned && smart.Control.State == "AUTO" && !smart.Control.Active, "PSG takeover reports SmartASS AUTO immediately");
        Reject(() => Call(smart, "SETSURFACE", new ScalarIntValue(100), new ScalarIntValue(10), new ScalarIntValue(0)), "SmartASS command cannot retake PSG steering");
        Reject(() => Call(psg, "SETTARGET", new ScalarIntValue(200000), new ScalarIntValue(200000), new ScalarIntValue(0)), "engaged ascent locks PSG edits");
        var deactivations = first.Attitude.DeactivateCalls;
        Call(smart, "DISENGAGE");
        Check(psg.Enabled && first.Attitude.DeactivateCalls == deactivations && !smart.Control.Enabled, "SmartASS stop leaves active PSG alone");
        var gui = new object();
        first.Psg.Users.Add(gui);
        psg.SetSuffix("ENABLED", new BooleanValue(false), false);
        Check(psg.Enabled && !ascent.Owned && first.Psg.Users.Contains(gui), "GUI ascent survives addon stop");
        Reject(() => Call(smart, "SETADVANCED", new StringValue("ORBIT"), new StringValue("UP")), "GUI ascent also blocks SmartASS");
        first.Psg.Users.Remove(gui);
        Call(smart, "SETADVANCED", new StringValue("ORBIT"), new StringValue("UP"));
        Check(smart.Control.Active && smart.Control.Target == "ADVANCED", "SmartASS starts after the last ascent user releases control");
        Call(smart, "OFF");
        current = new IntegrationCore();
        var second = (IntegrationCore)current;
        Call(psg, "SETTARGET", new ScalarIntValue(300000), new ScalarIntValue(300000), new ScalarIntValue(-28));
        Call(smart, "SETANGLES", new ScalarIntValue(270), new ScalarIntValue(0), new ScalarIntValue(0));
        Check(second.PSGSimulation.PeriapsisAltitude.Val == 300000 && first.PSGSimulation.PeriapsisAltitude.Val == 180000 && second.SmartASS.srfHdg.Val == 270 && first.SmartASS.srfHdg.Val == 90, "both wrappers follow a changed vessel core");
        Call(smart, "OFF");
        Check(!second.SmartASS.target.Equals(SmartFixtureTarget.ADVANCED) && !smart.Control.Active, "handoff scenario ends with SmartASS off");
        Console.WriteLine("PASS: " + _checks + " integration checks using installed kOS argument stacks and managed MechJeb fixtures.");
    }
}
public sealed class FixtureRuntimeConfig : Structure, IConfig
{
    public int InstructionsPerUpdate { get; set; } = 10000;
    public bool UseCompressedPersistence { get; set; }
    public bool ShowStatistics { get; set; }
    public bool StartOnArchive { get; set; }
    public bool ObeyHideUI { get; set; }
    public bool EnableSafeMode { get; set; } = true;
    public bool VerboseExceptions { get; set; }
    public bool EnableTelnet { get; set; }
    public int TelnetPort { get; set; }
    public bool AudibleExceptions { get; set; }
    public string TelnetIPAddrString { get; set; }
    public bool UseBlizzyToolbarOnly { get; set; }
    public int TerminalFontDefaultSize { get; set; }
    public string TerminalFontName { get; set; }
    public double TerminalBrightness { get; set; }
    public int TerminalDefaultWidth { get; set; }
    public int TerminalDefaultHeight { get; set; }
    public bool AllowClobberBuiltIns { get; set; }
    public bool SuppressAutopilot { get; set; } = true;
    public DateTime TimeStamp => DateTime.MinValue;
    public bool DebugEachOpcode { get; set; }
    public void SaveConfig() => throw new NotSupportedException("Tests do not write runtime configuration.");
    public IList<ConfigKey> GetConfigKeys() => new List<ConfigKey>();
}
public sealed class IntegrationCore : SmartFixtureCore
{
    public FixtureSimulation PSGSimulation = new FixtureSimulation();
    public FixtureStageStats StageStats = new FixtureStageStats();
    public FixtureAutopilot PSGAutopilot => Psg;
}
