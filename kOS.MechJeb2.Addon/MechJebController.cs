using System.Collections.Generic;
using kOS.MechJeb2.Addon.Utils;
using kOS.MechJeb2.Addon.Core;
using kOS.MechJeb2.Addon.Wrapeers;

namespace kOS.MechJeb2.Addon
{
    public class MechJebController
    {
        private readonly Dictionary<WrapperTypes, IBaseWrapper> _wrappers;

        private MechJebController()
        {
            _wrappers = new Dictionary<WrapperTypes, IBaseWrapper>()
            {
                { WrapperTypes.Core, new MechJebCoreWrapper() },
                { WrapperTypes.Ascent, new MechJebAscentWrapper() },
                { WrapperTypes.Vessel, new VesselStateWrapper() },
                { WrapperTypes.Info, new MechJebInfoItemsWrapper() },
                { WrapperTypes.Planner, new MechJebManeuverPlannerWrapper() },
                { WrapperTypes.Node, new MechJebNodeExecutorWrapper() },
                { WrapperTypes.StageStats, new MechJebStageStatsWrapper() },
                { WrapperTypes.SmartAss, new MechJebSmartAssWrapper(() => BaseWrapper.CurrentCore) },
            };
            _wrappers.Add(WrapperTypes.Psg,
                new MechJebPsgWrapper(((MechJebAscentWrapper)_wrappers[WrapperTypes.Ascent]).Control,
                    () => BaseWrapper.CurrentCore));
        }

        private static MechJebController _instance;

        public static MechJebController Instance => _instance ??= new MechJebController();

        public bool IsAvailable
        {
            get
            {
                var core = BaseWrapper.CurrentCore;
                return core != null && RuntimeBinding.Read<bool>(core, "running");
            }
        }

        private T GetWrapper<T>(WrapperTypes kind) where T : class, IBaseWrapper
        {
            var wrapper = (T)_wrappers[kind];
            wrapper.Initialize();
            return wrapper;
        }

        public MechJebSmartAssWrapper SmartAss => GetWrapper<MechJebSmartAssWrapper>(WrapperTypes.SmartAss);
        public MechJebStageStatsWrapper StageStats => GetWrapper<MechJebStageStatsWrapper>(WrapperTypes.StageStats);
        public MechJebPsgWrapper Psg => GetWrapper<MechJebPsgWrapper>(WrapperTypes.Psg);

        public MechJebCoreWrapper Core => GetWrapper<MechJebCoreWrapper>(WrapperTypes.Core);
        public MechJebAscentWrapper AscentWrapper => GetWrapper<MechJebAscentWrapper>(WrapperTypes.Ascent);
        public VesselStateWrapper VesselState => GetWrapper<VesselStateWrapper>(WrapperTypes.Vessel);
        public MechJebInfoItemsWrapper InfoItems => GetWrapper<MechJebInfoItemsWrapper>(WrapperTypes.Info);
        public MechJebManeuverPlannerWrapper ManeuverPlanner => GetWrapper<MechJebManeuverPlannerWrapper>(WrapperTypes.Planner);
        public MechJebNodeExecutorWrapper NodeExecutor => GetWrapper<MechJebNodeExecutorWrapper>(WrapperTypes.Node);
    }

    internal enum WrapperTypes
    {
        Info,
        Vessel,
        Ascent,
        Core,
        Planner,
        Node,
        Psg,
        SmartAss,
        StageStats
    }
}
