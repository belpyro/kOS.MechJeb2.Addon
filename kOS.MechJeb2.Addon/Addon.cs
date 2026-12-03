using System.Reflection;
using kOS.AddOns;
using kOS.MechJeb2.Addon.Wrapeers;
using kOS.Safe.Encapsulation;
using kOS.Safe.Encapsulation.Suffixes;
using kOS.Safe.Utilities;
using KSPBuildTools;

// ReSharper disable PossibleNullReferenceException

namespace kOS.MechJeb2.Addon
{
    [kOSAddon("MJ")]
    [KOSNomenclature("MJAddon")]
    public class Addon : Suffixed.Addon
    {
        public Addon(SharedObjects shared) : base(shared)
        {
            RegisterInitializer(InitializeSuffixes);
        }

        public override BooleanValue Available()
        {
            Log.Debug("MJAddon.Available() called");
            return MechJebController.Instance.IsAvailable;
        }

        private void InitializeSuffixes()
        {
            Log.Debug("Initializing kOS suffixes for MJAddon");
            AddSuffix("CORE",
                new NoArgsSuffix<MechJebCoreWrapper>(() =>
                    MechJebController.Instance.Core
                ));
            AddSuffix(new[] { "VESSEL", "VESSELINFO" },
                new NoArgsSuffix<VesselStateWrapper>(() => MechJebController.Instance.VesselState
                ));
            AddSuffix(new[] { "ASCENT", "ASCENTGUIDANCE" }, new NoArgsSuffix<MechJebAscentWrapper>(() =>
                MechJebController.Instance.AscentWrapper
            ));
            AddSuffix(new[] { "PSG", "PVG", "PSGASCENT" }, new NoArgsSuffix<MechJebPsgWrapper>(() =>
                MechJebController.Instance.Psg));
            AddSuffix(new[] { "SMARTASS", "SMARTACS" }, new NoArgsSuffix<MechJebSmartAssWrapper>(() =>
                MechJebController.Instance.SmartAss));
            AddSuffix(new[] { "INFO" }, new NoArgsSuffix<MechJebInfoItemsWrapper>(() =>
                MechJebController.Instance.InfoItems
            ));
            AddSuffix(new[] { "PLANNER", "MANEUVERPLANNER" }, new NoArgsSuffix<MechJebManeuverPlannerWrapper>(() =>
                MechJebController.Instance.ManeuverPlanner
            ));
            AddSuffix(new[] { "NODE", "NODEEXECUTOR" }, new NoArgsSuffix<MechJebNodeExecutorWrapper>(() =>
                MechJebController.Instance.NodeExecutor
            ));
            AddSuffix("STAGEDELTAV",
                new OneArgsSuffix<FuelStatsPairValue, ScalarValue>(
                    idx => MechJebController.Instance.StageStats.GetStage(idx),
                    "Returns vacuum/atmosphere FuelStats for the given fuel-flow stage index"));
            AddSuffix(new[] { "STAGESTATS", "SS" }, new NoArgsSuffix<MechJebStageStatsWrapper>(() =>
                MechJebController.Instance.StageStats
            ));
            AddSuffix("VERSION",
                new NoArgsSuffix<VersionInfo>(GetVersionInfo,
                    "Returns the kOS.MechJeb2.Addon version (major.minor.patch.build)."));
        }

        private VersionInfo GetVersionInfo()
        {
            var asm = Assembly.GetExecutingAssembly();
            var ver = asm.GetName().Version;
            return new VersionInfo(ver.Major, ver.Minor, ver.Build, ver.Revision);
        }
    }
}
