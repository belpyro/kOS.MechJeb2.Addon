using System;
using System.Collections.Generic;
using System.IO;
using kOS.MechJeb2.Addon.Utils;
using kOS.MechJeb2.Addon.Wrapeers;
using kOS.Safe;
using kOS.Safe.Encapsulation;
using kOS.Safe.Execution;
using kOS.Safe.Exceptions;
using kOS.Safe.Utilities;
using MechJebLib.FuelFlowSimulation;
using MechJebLib.Primitives;

public static class Issue15Tests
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
    private static Structure Call(Structure wrapper, string name)
    {
        var cpu = new CPU(new SafeSharedObjects());
        cpu.PushArgumentStack(new KOSArgMarkerType());
        var result = wrapper.GetSuffix(name, false);
        result.Invoke(cpu);
        Check(cpu.GetArgumentStackSize() == 0, "installed stack consumed: " + name);
        return result.Value;
    }
    private static bool Ready(Structure wrapper) => (bool)(BooleanValue)Call(wrapper, "STAGEDVREADY");
    private static double DeltaV(Structure wrapper, string name = "STAGEDELTAVVAC") => (double)(ScalarValue)Call(wrapper, name);

    public static void Main(string[] arguments)
    {
        SafeHouse.Init(new FixtureRuntimeConfig(), new VersionInfo(1, 6, 0, 1), "", false, Directory.GetCurrentDirectory());
        object current = new Issue15Core();
        var first = (Issue15Core)current;
        var module = first.StageStats;
        var monitor = new StageStatsMonitor(value =>
        {
            var stats = (Issue15Module)value;
            return new StageStatsContext(stats.Vessel, stats.Stage, stats.Now, stats.StageSynchronized);
        });
        var info = new MechJebInfoItemsWrapper(() => current, monitor);
        var statsWrapper = new MechJebStageStatsWrapper(() => current, null, monitor);
        info.Initialize();
        statsWrapper.Initialize();
        Check(!Ready(info), "empty async startup is not ready");
        foreach (var name in new[] { "STAGEDELTAVVAC", "SDV", "STAGEDELTAVATM", "SDVATM", "STAGEDELTAVATMVAC", "SDVSTR" })
            Reject(() => Call(info, name), "unavailable data is not zero: " + name);
        module.Publish(101, 1500, 1300);
        Check(Ready(info) && (bool)(BooleanValue)Call(statsWrapper, "READY"), "both wrappers share one freshness barrier");
        var requests = module.Requests;
        Check(DeltaV(info) == 1500 && module.Requests == requests + 1, "one publication request per numeric read, with no second invalidation");
        Check(DeltaV(info, "SDVATM") == 1300 && Call(info, "SDVSTR").ToString() == "1300, 1500", "aliases and formatted pair use validated data");
        Check(first.Info.NativeReads == 0, "unsafe native Info Item getters are not invoked a second time");

        // The global stage changes in the same tick, before vessel-state time advances.
        module.Stage--;
        Check(!Ready(info), "same-tick stage change invalidates a previously ready snapshot");
        Reject(() => DeltaV(info), "old positive delta-v is also rejected after staging");
        module.Publish(101, 0, 0);
        module.Now = 102;
        for (var poll = 0; poll < 200; poll++)
            if (Ready(info)) throw new Exception("A pre-stage snapshot became ready because of a fixed poll count.");
        Check(!Ready(info), "late completion of a pre-stage zero remains pending after 200 polls");
        Reject(() => DeltaV(info), "the issue's premature zero condition cannot reach the script");
        module.Publish(103, 1200, 1100);
        Check(Ready(info) && DeltaV(info) == 1200, "new post-stage publication becomes readable");
        module.Publish(104, 0, 0);
        Check(Ready(info) && DeltaV(info) == 0, "a valid exhausted stage can report genuine zero");

        Check((bool)(BooleanValue)Call(info, "REFRESHSTAGEDV"), "explicit refresh acknowledges a request");
        Check(!Ready(info) && !(bool)(BooleanValue)Call(statsWrapper, "READY"), "explicit refresh invalidates both wrappers");
        Reject(() => DeltaV(info), "same-timestamp zero is rejected after explicit refresh");
        module.Publish(105, 0, 0);
        Check(Ready(info) && DeltaV(info) == 0, "refresh does not require an arbitrary positive delta-v");

        module.Now = 106;
        module._vesselModified = true;
        Check(!Ready(info), "native vessel rebuild invalidates a snapshot without a stage-number change");
        module.Now = 107;
        Check(!Ready(info), "pending rebuild remains pending as time advances");
        module.Publish(107, 1000, 900);
        Check(Ready(info), "a persistent dirty flag does not continuously move the barrier");
        module.Now = 108;
        module._vesselModified = true;
        module.OnRequest = () => module._vesselModified = false;
        Check(!Ready(info), "a started rebuild clearing its dirty flag is not completion");
        module.OnRequest = null;
        module.Publish(108, 500, 400);
        Check(!Ready(info), "same-tick input is conservatively rejected");
        module.Publish(109, 500, 400);
        Check(Ready(info), "completed later input is accepted");

        Call(statsWrapper, "REFRESH");
        module.Publish(110, 500, 400);
        module.AtmoT = 109;
        Check(!Ready(info), "vacuum alone cannot make the common snapshot ready");
        module.AtmoT = 110;
        Check(Ready(info), "both snapshots must pass the barrier");
        module.Now = module.VacT = 111;
        Check(!Ready(info), "different input epochs cannot form a ready pair even when both pass the barrier");
        module.VacT = 110;
        foreach (var invalid in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1.0, 112.0 })
        {
            module.VacT = invalid;
            Check(!Ready(info), "invalid, old or future timestamp rejected");
        }
        module.VacT = 110;
        module.VacStats.Clear();
        module.AtmoStats.Clear();
        module._lastFailure = "Fixture simulation failure";
        Check(!Ready(info), "failed native publication is not readiness even when its old timestamps pass the barrier");
        Reject(() => DeltaV(info), "failed native simulation is not fuel exhaustion");
        module.Publish(111, double.NaN, 400);
        Reject(() => DeltaV(info), "non-finite native delta-v rejected");
        module.VacStats[0].DeltaV = -1;
        Reject(() => DeltaV(info), "negative native delta-v rejected");
        module.Publish(112, 600, 500);

        module.OnRequest = () =>
        {
            module.Stage--;
            module.Publish(113, 0, 0);
        };
        Check(!Ready(info), "a stage change during the publication request is revalidated afterwards");
        module.OnRequest = null;
        Reject(() => DeltaV(info), "the newly observed same-tick zero cannot bypass the barrier");
        module.Publish(114, 650, 550);
        Check(Ready(info), "a later coherent publication recovers after a change during the request");

        module.Vessel = new object();
        Check(!Ready(info), "a changed vessel on the same core invalidates the snapshot");
        module.Publish(115, 700, 600);
        Check(Ready(info) && DeltaV(info) == 700, "new vessel data is accepted after publication");
        module.Now = 5;
        Check(!Ready(info), "clock rewind rejects results from the abandoned future");
        module.Publish(6, 800, 700);
        Check(Ready(info) && DeltaV(info) == 800, "rewind recovery does not wait for the old future timestamp");

        current = new Issue15Core();
        var second = (Issue15Core)current;
        Check(!Ready(info), "a new core has its own startup barrier");
        second.StageStats.Publish(101, 900, 800);
        Check(Ready(info) && DeltaV(info) == 900 && module.VacStats[0].DeltaV == 800, "bound INFO delegates follow the current core");
        second.StageStats.Now = 102;
        second.StageStats.StageSynchronized = false;
        Check(!Ready(info), "a lagging vessel stage cache cannot produce readiness");
        second.StageStats.Publish(103, 950, 850);
        Check(!Ready(info), "a result built while the stage cache lags is not readable");
        second.StageStats.StageSynchronized = true;
        Check(!Ready(info), "cache resynchronization requires a newer input snapshot too");
        Reject(() => DeltaV(info), "late completion from the mismatched stage cannot bypass resynchronization");
        second.StageStats.Publish(104, 1000, 900);
        Check(Ready(info) && DeltaV(info) == 1000, "post-synchronization publication is accepted");
        second.StageStats.Publish(105, 0, 0);
        second.StageStats.VacStats.Clear();
        second.StageStats.AtmoStats.Clear();
        Check(Ready(info) && DeltaV(info) == 0 && DeltaV(info, "SDVATM") == 0, "fresh successful empty results preserve native genuine-zero semantics");
        Check(Call(info, "SDVSTR").ToString() == "0, 0", "empty successful pair is formatted consistently");
        second.StageStats._lastFailure = "Fixture simulation failure";
        Check(!Ready(info), "a failure with unchanged timestamps cannot masquerade as an empty successful result");
        Reject(() => DeltaV(info), "failed empty results never reach the zero comparison");
        second.StageStats.Publish(106, 1100, 1000);
        Check(Ready(info) && DeltaV(info) == 1100, "successful publication recovers after failure");
        second.StageStats.Now = -50;
        Check(!Ready(info), "signed universal-time rewind rejects the old future");
        second.StageStats.Publish(-49, 1200, 1100);
        Check(Ready(info) && DeltaV(info) == 1200, "finite negative universal times retain valid ordering");
        second.StageStats.Now = double.NaN;
        Reject(() => Ready(info), "invalid flight time fails explicitly");
        second.StageStats = null;
        Reject(() => Ready(info), "missing statistics module fails explicitly");
        Console.WriteLine("PASS: " + _checks + " issue #15 checks, including 200 delayed-publication polls, same-tick staging, refresh, failed results and changed cores; no live staging.");
    }
}

public sealed class Issue15Core
{
    public Issue15Module StageStats = new Issue15Module();
    public readonly Issue15Info Info = new Issue15Info();
    public object GetComputerModule(string name) => Info;
}
public sealed class Issue15Info
{
    public int NativeReads;
    [ValueInfoItem] public double StageDeltaVVacuum() { NativeReads++; return 0; }
    [ValueInfoItem] public double StageDeltaVAtmosphere() { NativeReads++; return 0; }
    [ValueInfoItem] public string StageDeltaVAtmosphereAndVac() { NativeReads++; return "0, 0"; }
}
public sealed class Issue15Module
{
    public object Vessel = new object();
    public int Stage = 4, Requests;
    public double Now = 100, VacT, AtmoT;
    public bool _vesselModified;
    public string _lastFailure;
    public bool StageSynchronized = true;
    public readonly List<FuelStats> VacStats = new List<FuelStats>(), AtmoStats = new List<FuelStats>();
    public V3 VacR, AtmoR, VacV, AtmoV, VacU, AtmoU;
    public Action OnRequest;
    public void RequestUpdate() { Requests++; OnRequest?.Invoke(); }
    public void Publish(double time, double vacuum, double atmosphere)
    {
        Now = VacT = AtmoT = time;
        VacStats.Clear(); AtmoStats.Clear();
        VacStats.Add(new FuelStats { DeltaV = vacuum, KSPStage = Stage });
        AtmoStats.Add(new FuelStats { DeltaV = atmosphere, KSPStage = Stage });
        _vesselModified = false;
        _lastFailure = null;
    }
}
