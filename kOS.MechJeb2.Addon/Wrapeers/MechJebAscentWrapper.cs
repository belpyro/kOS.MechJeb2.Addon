using System;
using kOS.MechJeb2.Addon.Attributes;
using kOS.MechJeb2.Addon.Core;
using kOS.MechJeb2.Addon.Utils;
using kOS.Safe.Encapsulation;
using kOS.Safe.Encapsulation.Suffixes;
using kOS.Safe.Exceptions;
using kOS.Safe.Utilities;

namespace kOS.MechJeb2.Addon.Wrapeers
{
    [KOSNomenclature("AscentWrapper")]
    public class MechJebAscentWrapper : BaseWrapper, IMechJebAscentWrapper
    {
        internal AscentAutopilotControl Control { get; }
        public MechJebAscentWrapper() : this(null) { }
        public MechJebAscentWrapper(Func<object> coreProvider) : base(coreProvider)
        {
            Control = new AscentAutopilotControl(() => MasterMechJeb);
        }
        private object ClassicAutopilot => MasterMechJeb.GetComputedModule("MechJebModuleAscentClassicAutopilot");
        private Func<object, object> _ascentSettingsGetter;
        
        private object AscentSettings => _ascentSettingsGetter(MasterMechJeb);
        private object StagingController => RuntimeBinding.Read<object>(AscentSettings, "StagingRules");
        private object ThrustController => RuntimeBinding.Read<object>(AscentSettings, "ThrustLimits");

        protected override void BindObject()
        {
            var masterMechJeb = MasterMechJeb;
            _ascentSettingsGetter = Member(masterMechJeb, "AscentSettings").GetField<object>();

            var ascentSettings = AscentSettings;
            var classicAutopilot = ClassicAutopilot;
            var stagingController = StagingController;
            var thrustController = ThrustController;

            (GetDesiredAltitudeDouble, SetDesiredAltitude) =
                BindEditable<double>(ascentSettings, "DesiredOrbitAltitude");

            GetAutoPath = Member(classicAutopilot, "AutoPath").GetField<bool>();
            SetAutoPath = Member(classicAutopilot, "AutoPath").SetField<bool>();

            GetAscentTypeInteger = Member(ascentSettings, "AscentTypeInteger").GetField<int>();

            (GetTurnStartAltitudeDouble, SetTurnStartAltitude) =
                BindEditable<double>(classicAutopilot, "TurnStartAltitude");

            GetAutostage = Member(ascentSettings, "Autostage").GetProp<bool>();
            SetAutostage = Member(ascentSettings, "Autostage").SetProp<bool>();

            (GetTurnStartVelocityDouble, SetTurnStartVelocity) =
                BindEditable<double>(classicAutopilot, "TurnStartVelocity");
            (GetTurnEndAltitudeDouble, SetTurnEndAltitude) = BindEditable<double>(classicAutopilot, "TurnEndAltitude");
            (GetTurnEndAngleDouble, SetTurnEndAngle) = BindEditable<double>(classicAutopilot, "TurnEndAngle");
            (GetTurnShapeExponentDouble, SetTurnShapeExponent) =
                BindEditable<double>(classicAutopilot, "TurnShapeExponent");

            GetAutoDeployAntennas = Member(ascentSettings, "AutoDeployAntennas").GetField<bool>();
            SetAutoDeployAntennas = Member(ascentSettings, "AutoDeployAntennas").SetField<bool>();

            GetAutodeploySolarPanels = Member(ascentSettings, "AutodeploySolarPanels").GetField<bool>();
            SetAutodeploySolarPanels = Member(ascentSettings, "AutodeploySolarPanels").SetField<bool>();

            GetSkipCircularization = Member(classicAutopilot, "SkipCircularization").GetField<bool>();
            SetSkipCircularization = Member(classicAutopilot, "SkipCircularization").SetField<bool>();

            (GetAutostageLimit, SetAutostageLimit) = BindEditable<int>(stagingController, "AutostageLimit");
            (GetAutostagePreDelay, SetAutostagePreDelay) =
                BindEditable<double>(stagingController, "AutostagePreDelay");
            (GetAutostagePostDelay, SetAutostagePostDelay) =
                BindEditable<double>(stagingController, "AutostagePostDelay");
            (GetFairingMaxAerothermalFlux, SetFairingMaxAerothermalFlux) =
                BindEditable<double>(stagingController, "FairingMaxAerothermalFlux");
            (GetFairingMaxDynamicPressure, SetFairingMaxDynamicPressure) =
                BindEditable<double>(stagingController, "FairingMaxDynamicPressure");
            (GetFairingMinAltitude, SetFairingMinAltitude) =
                BindEditable<double>(stagingController, "FairingMinAltitude");

            GetHotStaging = Member(stagingController, "HotStaging").GetField<bool>();
            SetHotStaging = Member(stagingController, "HotStaging").SetField<bool>();

            (GetHotStagingLeadTime, SetHotStagingLeadTime) =
                BindEditable<double>(stagingController, "HotStagingLeadTime");

            GetDropSolids = Member(stagingController, "DropSolids").GetField<bool>();
            SetDropSolids = Member(stagingController, "DropSolids").SetField<bool>();

            (GetDropSolidsTwrPct, SetDropSolidsTwrPct) =
                BindEditable<double>(stagingController, "DropSolidsTwrPct");
            (GetClampAutoStageThrustPct, SetClampAutoStageThrustPct) =
                BindEditable<double>(stagingController, "ClampAutoStageThrustPct");

            // --- NEW: Desired inclination (EditableDoubleMult DesiredInclination)
            (GetDesiredInclinationDouble, SetDesiredInclination) =
                BindEditable<double>(ascentSettings, "DesiredInclination");
            // --- NEW: Corrective steering
            GetCorrectiveSteering = Member(classicAutopilot, "CorrectiveSteering").GetField<bool>();
            SetCorrectiveSteering = Member(classicAutopilot, "CorrectiveSteering").SetField<bool>();

            (GetCorrectiveSteeringGainDouble, SetCorrectiveSteeringGain) =
                BindEditable<double>(classicAutopilot, "CorrectiveSteeringGain");

            // --- NEW: Roll settings
            (GetVerticalRollDouble, SetVerticalRoll) =
                BindEditable<double>(ascentSettings, "VerticalRoll");

            (GetTurnRollDouble, SetTurnRoll) =
                BindEditable<double>(ascentSettings, "TurnRoll");

            (GetRollAltitudeDouble, SetRollAltitude) =
                BindEditable<double>(ascentSettings, "RollAltitude");

            GetForceRoll = Member(ascentSettings, "ForceRoll").GetField<bool>();
            SetForceRoll = Member(ascentSettings, "ForceRoll").SetField<bool>();
            // --- NEW: AoA & Q limits
            GetLimitAoA = Member(classicAutopilot, "LimitAoA").GetField<bool>();
            SetLimitAoA = Member(classicAutopilot, "LimitAoA").SetField<bool>();

            (GetMaxAoADouble, SetMaxAoA) =
                BindEditable<double>(classicAutopilot, "MaxAoA");

            (GetAoALimitFadeoutPressureDouble, SetAoALimitFadeoutPressure) =
                BindEditable<double>(classicAutopilot, "AOALimitFadeoutPressure");

            (GetLimitQaDouble, SetLimitQa) =
                BindEditable<double>(thrustController, "MaxDynamicPressure");

            GetLimitQaEnabled = Member(thrustController, "LimitDynamicPressure").GetField<bool>();
            SetLimitQaEnabled = Member(thrustController, "LimitDynamicPressure").SetField<bool>();

            GetLimitToPreventOverheats = Member(thrustController, "LimitToPreventOverheats").GetField<bool>();
            SetLimitToPreventOverheats = Member(thrustController, "LimitToPreventOverheats").SetField<bool>();

            GetAutoWarp = Member(ascentSettings, "Autowarp").GetField<bool>();
            SetAutoWarp = Member(ascentSettings, "Autowarp").SetField<bool>();
        }

        protected override void InitializeSuffixes()
        {
            AddSuffix("ENABLED",
                new SetSuffix<BooleanValue>(() => Enabled, value => Enabled = value, "Is Ascent autopilot enable?"));
            AddSuffix(new[] { "DESIREDALTITUDE", "DSRALT" },
                new SetSuffix<ScalarDoubleValue>(() => GetDesiredAltitudeDouble(AscentSettings),
                    value => SetDesiredAltitude(AscentSettings, value),
                    "Desired Altitude"));
            AddSuffix(new[] { "TURNSTARTALTITUDE", "STARTALT" },
                new SetSuffix<ScalarDoubleValue>(() => GetTurnStartAltitudeDouble(ClassicAutopilot),
                    value => SetTurnStartAltitude(ClassicAutopilot, value),
                    "Turn Start Altitude"));
            AddSuffix(new[] { "TURNSTARTVELOCITY", "STARTV" },
                new SetSuffix<ScalarDoubleValue>(() => GetTurnStartVelocityDouble(ClassicAutopilot),
                    value => SetTurnStartVelocity(ClassicAutopilot, value),
                    "Turn Start Velocity"));
            AddSuffix(new[] { "TURNENDALTITUDE", "ENDALT" },
                new SetSuffix<ScalarDoubleValue>(() => GetTurnEndAltitudeDouble(ClassicAutopilot),
                    value => SetTurnEndAltitude(ClassicAutopilot, value),
                    "Turn End Altitude"));
            AddSuffix(new[] { "TURNENDANGLE", "ENDANG" },
                new SetSuffix<ScalarDoubleValue>(() => GetTurnEndAngleDouble(ClassicAutopilot),
                    value => SetTurnEndAngle(ClassicAutopilot, value),
                    "Turn End Angle"));
            AddSuffix(new[] { "TURNSHAPEEXPONENT", "TSHAPEEXP" },
                new ClampSetSuffix<ScalarDoubleValue>(
                    () => GetTurnShapeExponentDouble(ClassicAutopilot),
                    value => SetTurnShapeExponent(ClassicAutopilot, value), min: 0, max: 1,
                    stepIncrement: 0f,
                    "Turn Shape Exponent"));
            AddSuffix(new[] { "AUTOPATH" },
                new SetSuffix<BooleanValue>(() => GetAutoPath(ClassicAutopilot),
                    value => SetAutoPath(ClassicAutopilot, value), "Automatic Altitude Turn"));
            AddSuffix(new[] { "AUTOSTAGE" },
                new SetSuffix<BooleanValue>(() => GetAutostage(AscentSettings),
                    value => SetAutostage(AscentSettings, value), "Auto Stage Status"));
            AddSuffix(new[] { "ASCENTTYPE", "ASCTYPE" },
                new SetSuffix<StringValue>(() => Control.Mode, value => Control.SetMode(value.ToString())));
            AddSuffix(new[] { "AUTODEPLOYANTENNAS", "AUTODANT" },
                new SetSuffix<BooleanValue>(() => GetAutoDeployAntennas(AscentSettings),
                    value => SetAutoDeployAntennas(AscentSettings, value),
                    "Automatically deploy antennas after launch"));
            AddSuffix(new[] { "AUTODEPLOYSOLARPANELS", "AUTODSOL" },
                new SetSuffix<BooleanValue>(() => GetAutodeploySolarPanels(AscentSettings),
                    value => SetAutodeploySolarPanels(AscentSettings, value),
                    "Automatically deploy solar panels after launch"));
            AddSuffix(new[] { "SKIPCIRCULARIZATION", "SKIPCIRC" },
                new SetSuffix<BooleanValue>(() => GetSkipCircularization(ClassicAutopilot),
                    value => SetSkipCircularization(ClassicAutopilot, value),
                    "Skip circularization burn at apoapsis"));

            // --- Autostage settings (staging controller) ---
            AddSuffix(new[] { "AUTOSTAGELIMIT", "ASTGLIM" },
                new SetSuffix<ScalarIntValue>(
                    () => GetAutostageLimit(StagingController),
                    value => SetAutostageLimit(StagingController, value),
                    "Maximum number of stages to auto-stage"));

            AddSuffix(new[] { "AUTOSTAGEPREDELAY", "ASTGPRE" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetAutostagePreDelay(StagingController),
                    value => SetAutostagePreDelay(StagingController, value),
                    "Delay before staging (seconds)"));

            AddSuffix(new[] { "AUTOSTAGEPOSTDELAY", "ASTGPOST" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetAutostagePostDelay(StagingController),
                    value => SetAutostagePostDelay(StagingController, value),
                    "Delay after staging (seconds)"));

            // Fairing jettison conditions
            AddSuffix(new[] { "FAIRINGMAXDYNAMICPRESSURE", "FMAXQ" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetFairingMaxDynamicPressure(StagingController),
                    value => SetFairingMaxDynamicPressure(StagingController, value),
                    "Maximum dynamic pressure for fairing jettison"));

            AddSuffix(new[] { "FAIRINGMINALTITUDE", "FMINALT" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetFairingMinAltitude(StagingController),
                    value => SetFairingMinAltitude(StagingController, value),
                    "Minimum altitude for fairing jettison"));

            AddSuffix(new[] { "FAIRINGMAXAEROTHERMALFLUX", "FMAXFLUX" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetFairingMaxAerothermalFlux(StagingController),
                    value => SetFairingMaxAerothermalFlux(StagingController, value),
                    "Maximum aerothermal flux for fairing jettison"));

            // Hot staging
            AddSuffix(new[] { "HOTSTAGING", "HOTSTAGE" },
                new SetSuffix<BooleanValue>(
                    () => GetHotStaging(StagingController),
                    value => SetHotStaging(StagingController, value),
                    "Enable hot staging"));
            AddSuffix(new[] { "HOTSTAGINGLEADTIME", "HOTLEAD" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetHotStagingLeadTime(StagingController),
                    value => SetHotStagingLeadTime(StagingController, value),
                    "Hot staging lead time (seconds)"));

            // Drop solids
            AddSuffix(new[] { "DROPSOLIDS", "DRPSLD" },
                new SetSuffix<BooleanValue>(
                    () => GetDropSolids(StagingController),
                    value => SetDropSolids(StagingController, value),
                    "Enable dropping of solid boosters"));
            AddSuffix(new[] { "DROPSOLIDSLEADTIME", "SLDSLEAD" },
                new SetSuffix<ScalarDoubleValue>(
                    () => throw new KOSException("DROPSOLIDSLEADTIME is unavailable in this MechJeb version. Use DROPSOLIDSTWRPCT, a dimensionless fraction."),
                    value => throw new KOSException("DROPSOLIDSLEADTIME cannot be converted to a TWR fraction. Use DROPSOLIDSTWRPCT.")));
            AddSuffix(new[] { "DROPSOLIDSTWRPCT", "SLDSTWR" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetDropSolidsTwrPct(StagingController),
                    value =>
                    {
                        RuntimeBinding.RequireFinite(value, 0, 1, "DROPSOLIDSTWRPCT");
                        SetDropSolidsTwrPct(StagingController, value);
                    },
                    "Booster TWR threshold fraction for dropping solids"));

            // Available thrust fraction required to release launch clamps.
            AddSuffix(new[] { "CLAMPAUTOSTAGETHRUSTPCT", "CLAMPTHRUST" },
                new ClampSetSuffix<ScalarDoubleValue>(
                    () => GetClampAutoStageThrustPct(StagingController),
                    value => SetClampAutoStageThrustPct(StagingController, value),
                    min: 0, max: 1, stepIncrement: 0f,
                    "Available thrust fraction required to release launch clamps (0 to 1)"));
            // --- Classic orbit target: inclination ---
            AddSuffix(new[] { "DESIREDINCLINATION", "INC" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetDesiredInclinationDouble(AscentSettings),
                    value => SetDesiredInclination(AscentSettings, value),
                    "Desired orbital inclination (degrees)"));

            // --- Corrective steering ---
            AddSuffix(new[] { "CORRECTIVESTEERING", "CSTEER" },
                new SetSuffix<BooleanValue>(
                    () => GetCorrectiveSteering(ClassicAutopilot),
                    value => SetCorrectiveSteering(ClassicAutopilot, value),
                    "Enable classic corrective steering"));

            AddSuffix(new[] { "CORRECTIVESTEERINGGAIN", "CSTEERGAIN" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetCorrectiveSteeringGainDouble(ClassicAutopilot),
                    value => SetCorrectiveSteeringGain(ClassicAutopilot, value),
                    "Corrective steering gain"));

            // --- Roll profile ---
            AddSuffix(new[] { "FORCEROLL", "FROLL" },
                new SetSuffix<BooleanValue>(
                    () => GetForceRoll(AscentSettings),
                    value => SetForceRoll(AscentSettings, value),
                    "Force roll during ascent"));

            AddSuffix(new[] { "VERTICALROLL", "VROLL" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetVerticalRollDouble(AscentSettings),
                    value => SetVerticalRoll(AscentSettings, value),
                    "Roll angle during vertical ascent (degrees)"));

            AddSuffix(new[] { "TURNROLL", "TROLL" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetTurnRollDouble(AscentSettings),
                    value => SetTurnRoll(AscentSettings, value),
                    "Roll angle during gravity turn (degrees)"));

            AddSuffix(new[] { "ROLLALTITUDE", "ROLLALT" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetRollAltitudeDouble(AscentSettings),
                    value => SetRollAltitude(AscentSettings, value),
                    "Altitude at which roll is applied"));

            // --- AoA & Q limits ---
            AddSuffix(new[] { "LIMITAOA", "LIMAOA" },
                new SetSuffix<BooleanValue>(
                    () => GetLimitAoA(ClassicAutopilot),
                    value => SetLimitAoA(ClassicAutopilot, value),
                    "Enable angle-of-attack limit"));

            AddSuffix(new[] { "MAXAOA", "MAXAOA" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetMaxAoADouble(ClassicAutopilot),
                    value => SetMaxAoA(ClassicAutopilot, value),
                    "Maximum angle of attack (degrees)"));

            AddSuffix(new[] { "AOALIMITFADEOUTPRESSURE", "AOAFADEQ" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetAoALimitFadeoutPressureDouble(ClassicAutopilot),
                    value => SetAoALimitFadeoutPressure(ClassicAutopilot, value),
                    "Pressure at which AoA limit fades out"));

            AddSuffix(new[] { "LIMITQA", "LIMQA" },
                new SetSuffix<ScalarDoubleValue>(
                    () => GetLimitQaDouble(ThrustController),
                    value => SetLimitQa(ThrustController, value),
                    "Dynamic pressure limit (Q)"));

            AddSuffix(new[] { "LIMITQAENABLED", "LIMQAEN" },
                new SetSuffix<BooleanValue>(
                    () => GetLimitQaEnabled(ThrustController),
                    value => SetLimitQaEnabled(ThrustController, value),
                    "Enable dynamic pressure limit (Q)"));

            // --- Thrust controller safety limits ---
            AddSuffix(new[] { "LIMITTOPREVENTOVERHEATS", "LIMOVHT" },
                new SetSuffix<BooleanValue>(
                    () => GetLimitToPreventOverheats(ThrustController),
                    value => SetLimitToPreventOverheats(ThrustController, value),
                    "Limit thrust to prevent engine overheating"));

            // --- Node executor auto-warp ---
            AddSuffix(new[] { "AUTOWARP", "AWARP" },
                new SetSuffix<BooleanValue>(
                    () => GetAutoWarp(AscentSettings),
                    value => SetAutoWarp(AscentSettings, value),
                    "Enable automatic time warp for maneuver execution"));
        }

        public override string context() => nameof(MechJebAscentWrapper);

        public BooleanValue Enabled
        {
            get => Control.Enabled;
            set => Control.SetEnabled(value);
        }

        public int AscentType => GetAscentTypeInteger(AscentSettings);


        private Func<object, double> GetDesiredAltitudeDouble { get; set; }

        private Action<object, double> SetDesiredAltitude { get; set; }

        private Func<object, bool> GetAutoPath { get; set; }
        private Action<object, bool> SetAutoPath { get; set; }

        private Func<object, int> GetAscentTypeInteger { get; set; }

        public Action<object, bool> SetAutoWarp { get; set; }

        public Func<object, bool> GetAutoWarp { get; set; }

        //Autostage
        private Func<object, bool> GetAutostage { get; set; }
        private Action<object, bool> SetAutostage { get; set; }

        //TurnStartAltitude EditableDoubleMult
        private Func<object, double> GetTurnStartAltitudeDouble { get; set; }

        private Action<object, double> SetTurnStartAltitude { get; set; }

        //TurnStartVelocity EditableDoubleMult
        private Func<object, double> GetTurnStartVelocityDouble { get; set; }

        private Action<object, double> SetTurnStartVelocity { get; set; }

        //TurnEndAltitude 
        private Func<object, double> GetTurnEndAltitudeDouble { get; set; }

        private Action<object, double> SetTurnEndAltitude { get; set; }

        //TurnEndAngle
        private Func<object, double> GetTurnEndAngleDouble { get; set; }

        private Action<object, double> SetTurnEndAngle { get; set; }

        //TurnShapeExponent
        private Func<object, double> GetTurnShapeExponentDouble { get; set; }
        private Action<object, double> SetTurnShapeExponent { get; set; }

        //AutodeploySolarPanels
        private Func<object, bool> GetAutodeploySolarPanels { get; set; }

        private Action<object, bool> SetAutodeploySolarPanels { get; set; }

        //AutoDeployAntennas
        private Func<object, bool> GetAutoDeployAntennas { get; set; }
        private Action<object, bool> SetAutoDeployAntennas { get; set; }

        //SkipCircularization
        private Func<object, bool> GetSkipCircularization { get; set; }
        private Action<object, bool> SetSkipCircularization { get; set; }

        // Autostage limit (EditableInt AutostageLimit)
        public Func<object, int> GetAutostageLimit { get; set; }
        public Action<object, int> SetAutostageLimit { get; set; }

        // Delays (EditableDouble AutostagePreDelay / AutostagePostDelay)
        public Func<object, double> GetAutostagePreDelay { get; set; }
        public Action<object, double> SetAutostagePreDelay { get; set; }

        public Func<object, double> GetAutostagePostDelay { get; set; }
        public Action<object, double> SetAutostagePostDelay { get; set; }

        // Fairing conditions (EditableDoubleMult.*.Val)
        public Func<object, double> GetFairingMaxDynamicPressure { get; set; }
        public Action<object, double> SetFairingMaxDynamicPressure { get; set; }

        public Func<object, double> GetFairingMinAltitude { get; set; }
        public Action<object, double> SetFairingMinAltitude { get; set; }

        public Func<object, double> GetFairingMaxAerothermalFlux { get; set; }
        public Action<object, double> SetFairingMaxAerothermalFlux { get; set; }

        // Hot staging (bool HotStaging + EditableDouble HotStagingLeadTime)
        public Func<object, bool> GetHotStaging { get; set; }
        public Action<object, bool> SetHotStaging { get; set; }

        public Func<object, double> GetHotStagingLeadTime { get; set; }
        public Action<object, double> SetHotStagingLeadTime { get; set; }

        // Drop solids (bool DropSolids + EditableDouble DropSolidsLeadTime)
        public Func<object, bool> GetDropSolids { get; set; }
        public Action<object, bool> SetDropSolids { get; set; }

        public Func<object, double> GetDropSolidsTwrPct { get; set; }
        public Action<object, double> SetDropSolidsTwrPct { get; set; }

        // Clamp AutoStage Thrust (EditableDouble ClampAutoStageThrustPct)
        public Func<object, double> GetClampAutoStageThrustPct { get; set; }
        public Action<object, double> SetClampAutoStageThrustPct { get; set; }

        // Desired inclination
        private Func<object, double> GetDesiredInclinationDouble { get; set; }
        private Action<object, double> SetDesiredInclination { get; set; }

        // Corrective steering
        private Func<object, bool> GetCorrectiveSteering { get; set; }
        private Action<object, bool> SetCorrectiveSteering { get; set; }

        private Func<object, double> GetCorrectiveSteeringGainDouble { get; set; }
        private Action<object, double> SetCorrectiveSteeringGain { get; set; }

        // Roll settings
        private Func<object, bool> GetForceRoll { get; set; }
        private Action<object, bool> SetForceRoll { get; set; }

        private Func<object, double> GetVerticalRollDouble { get; set; }
        private Action<object, double> SetVerticalRoll { get; set; }

        private Func<object, double> GetTurnRollDouble { get; set; }
        private Action<object, double> SetTurnRoll { get; set; }

        private Func<object, double> GetRollAltitudeDouble { get; set; }
        private Action<object, double> SetRollAltitude { get; set; }

        // AoA & Q limits
        private Func<object, bool> GetLimitAoA { get; set; }
        private Action<object, bool> SetLimitAoA { get; set; }

        private Func<object, double> GetMaxAoADouble { get; set; }
        private Action<object, double> SetMaxAoA { get; set; }

        private Func<object, double> GetAoALimitFadeoutPressureDouble { get; set; }
        private Action<object, double> SetAoALimitFadeoutPressure { get; set; }

        private Func<object, double> GetLimitQaDouble { get; set; }
        private Action<object, double> SetLimitQa { get; set; }

        private Func<object, bool> GetLimitQaEnabled { get; set; }
        private Action<object, bool> SetLimitQaEnabled { get; set; }

        //LimitToPreventOverheats
        private Func<object, bool> GetLimitToPreventOverheats { get; set; }
        private Action<object, bool> SetLimitToPreventOverheats { get; set; }

        //Helpers
        private (Func<object, T> get, Action<object, T> set)
            BindEditable<T>(object settings, string fieldName)
            => BindOrMissing<(Func<object, T>, Action<object, T>)>(settings, fieldName, () =>
            {
                var getter = RuntimeBinding.Getter<object>(settings, fieldName);
                var editable = getter(settings);
                var getValue = Reflect.On(editable).Property(Constants.EditableDoubleValueName).AsGetter<T>();
                var setValue = Reflect.On(editable).Property(Constants.EditableDoubleValueName).AsSetter<T>();
                return (context => getValue(getter(context)), (context, value) => setValue(getter(context), value));
            }, error => (_ => throw new KOSException(error), (_, __) => throw new KOSException(error)));
    }
}
