using System;
using kOS.MechJeb2.Addon.Utils;
using kOS.Safe.Encapsulation;
using kOS.Safe.Encapsulation.Suffixes;
using kOS.Safe.Exceptions;
using kOS.Safe.Utilities;

namespace kOS.MechJeb2.Addon.Wrapeers
{
    [KOSNomenclature("PsgAscentWrapper")]
    public class MechJebPsgWrapper : BaseWrapper
    {
        private readonly AscentAutopilotControl _control;
        private readonly Func<object> _core;
        private object Settings => RuntimeBinding.Read<object>(_core(), "AscentSettings");
        private object Simulation => RuntimeBinding.Read<object>(_core(), "PSGSimulation");
        private object Autopilot => RuntimeBinding.Read<object>(_core(), "PSGAutopilot");

        public MechJebPsgWrapper(AscentAutopilotControl control, Func<object> core) : base(core)
        {
            _control = control;
            _core = core;
        }

        protected override void BindObject()
        {
            // Fail explicitly on an unsupported runtime without preventing other wrappers from loading.
            RuntimeBinding.Getter<bool>(Autopilot, "Enabled");
            RuntimeBinding.Getter<bool>(Simulation, "PlanLocked");
        }

        public bool Enabled
        {
            get => _control.Mode == "PSG" && _control.Enabled;
            set
            {
                if (value) _control.SetMode("PSG");
                _control.SetEnabled(value);
            }
        }

        private void RequireEditable()
        {
            if (_control.Enabled || RuntimeBinding.Read<bool>(Simulation, "PlanLocked"))
                throw new KOSException("PSG settings are locked while ascent is engaged, simulation is running, or the vessel is off the ground.");
        }

        private void Changed() => RuntimeBinding.Call(Simulation, "FlushSolution");

        public bool SetTarget(double periapsis, double apoapsis, double inclination)
        {
            RequireEditable();
            RuntimeBinding.RequireFinite(periapsis, 0, 1e12, "PERIAPSIS");
            RuntimeBinding.RequireFinite(apoapsis, 0, 1e12, "APOAPSIS");
            RuntimeBinding.RequireFinite(inclination, -180, 180, "INCLINATION");
            if (apoapsis < periapsis)
                throw new KOSException("APOAPSIS must be at least PERIAPSIS. Use equal altitudes for a circular orbit.");
            RuntimeBinding.Write(RuntimeBinding.Editable(Simulation, "PeriapsisAltitude"), "Val", periapsis);
            RuntimeBinding.Write(RuntimeBinding.Editable(Simulation, "ApoapsisAltitude"), "Val", apoapsis);
            RuntimeBinding.Write(RuntimeBinding.Editable(Settings, "DesiredInclination"), "Val", inclination);
            Changed();
            return true;
        }

        public bool ResetPlan()
        {
            RequireEditable();
            RuntimeBinding.Call(RuntimeBinding.Read<object>(_core(), "StageStats"), "RequestUpdate");
            var result = (bool)RuntimeBinding.Call(Simulation, "ResetPlan");
            if (result) Changed();
            return result;
        }

        public bool UpdatePlan()
        {
            RequireEditable();
            RuntimeBinding.Call(RuntimeBinding.Read<object>(_core(), "StageStats"), "RequestUpdate");
            return (bool)RuntimeBinding.Call(Simulation, "UpdateLogicalPlan");
        }

        private void Number(string[] suffixes, Func<object> owner, string member, double minimum, double maximum, double scale = 1)
        {
            AddSuffix(suffixes, new SetSuffix<ScalarDoubleValue>(
                () => RuntimeBinding.Read<double>(RuntimeBinding.Editable(owner(), member), "Val") / scale,
                value =>
                {
                    RequireEditable();
                    RuntimeBinding.RequireFinite(value, minimum, maximum, suffixes[0]);
                    if (member == "PeriapsisAltitude" && value > RuntimeBinding.Read<double>(RuntimeBinding.Editable(Simulation, "ApoapsisAltitude"), "Val"))
                        throw new KOSException("PERIAPSIS cannot exceed APOAPSIS. Use SETTARGET to change both atomically.");
                    if (member == "ApoapsisAltitude" && value < RuntimeBinding.Read<double>(RuntimeBinding.Editable(Simulation, "PeriapsisAltitude"), "Val"))
                        throw new KOSException("APOAPSIS cannot be below PERIAPSIS.");
                    if (member == "MinCoast" && value > RuntimeBinding.Read<double>(RuntimeBinding.Editable(Simulation, "MaxCoast"), "Val"))
                        throw new KOSException("MINCOAST cannot exceed MAXCOAST.");
                    if (member == "MaxCoast" && value < RuntimeBinding.Read<double>(RuntimeBinding.Editable(Simulation, "MinCoast"), "Val"))
                        throw new KOSException("MAXCOAST cannot be less than MINCOAST.");
                    RuntimeBinding.Write(RuntimeBinding.Editable(owner(), member), "Val", (double)value * scale);
                    Changed();
                }));
        }

        private void Flag(string name, Func<object> owner, string member)
        {
            AddSuffix(name, new SetSuffix<BooleanValue>(() => RuntimeBinding.Read<bool>(owner(), member), value =>
            {
                RequireEditable();
                RuntimeBinding.Write(owner(), member, (bool)value);
                Changed();
            }));
        }

        private double GuidanceNumber(string name)
        {
            if (!RuntimeBinding.Read<bool>(Autopilot, "HasSolution"))
                throw new KOSException("PSG has no guidance solution. Check HASSOLUTION before reading " + name + ".");
            return RuntimeBinding.Read<double>(Autopilot, name);
        }

        protected override void InitializeSuffixes()
        {
            AddSuffix("ENABLED", new SetSuffix<BooleanValue>(() => Enabled, value => Enabled = value));
            AddSuffix("OWNED", new Suffix<BooleanValue>(() => _control.Mode == "PSG" && _control.Owned));
            AddSuffix("ASCENTTYPE", new Suffix<StringValue>(() => _control.Mode));
            AddSuffix("SETTARGET", new ThreeArgsSuffix<BooleanValue, ScalarValue, ScalarValue, ScalarValue>(
                (periapsis, apoapsis, inclination) => SetTarget(periapsis, apoapsis, inclination),
                "Set orbit altitudes in metres and inclination in degrees. Equal apsides mean circular."));
            Number(new[] { "PERIAPSIS", "DESIREDPERIAPSIS" }, () => Simulation, "PeriapsisAltitude", 0, 1e12);
            Number(new[] { "APOAPSIS", "DESIREDAPOAPSIS" }, () => Simulation, "ApoapsisAltitude", 0, 1e12);
            Number(new[] { "INCLINATION", "INC" }, () => Settings, "DesiredInclination", -180, 180);
            Number(new[] { "LAN" }, () => Simulation, "LAN", 0, 360);
            Number(new[] { "ARGUMENTOFPERIAPSIS", "ARGP" }, () => Simulation, "ArgP", -360, 360, Math.PI / 180);
            Number(new[] { "BURNOUTALTITUDE" }, () => Simulation, "BurnoutAltitude", 0, 1e12);
            Number(new[] { "FLIGHTPATHANGLE", "FPA" }, () => Simulation, "FPA", -90, 90, Math.PI / 180);
            AddSuffix("FIXLAN", new SetSuffix<BooleanValue>(() => RuntimeBinding.Read<bool>(Settings, "LaunchingToLan"), value =>
            {
                RequireEditable();
                RuntimeBinding.Write(Settings, "LaunchingToPlane", false);
                RuntimeBinding.Write(Settings, "LaunchingToMatchLan", false);
                RuntimeBinding.Write(Settings, "LaunchingToLan", (bool)value);
                Changed();
            }));
            Flag("FIXBURNOUTALTITUDE", () => Simulation, "BurnoutAltitudeFlag");
            Flag("FIXARGUMENTOFPERIAPSIS", () => Simulation, "ArgPFlag");
            Number(new[] { "PITCHSTARTHEIGHT" }, () => Settings, "PitchStartHeight", 0, 1e9);
            Number(new[] { "PITCHRATE" }, () => Settings, "PitchRate", 0, 180);
            Number(new[] { "MINCOAST" }, () => Simulation, "MinCoast", 0, 1e9);
            Number(new[] { "MAXCOAST" }, () => Simulation, "MaxCoast", 0, 1e9);
            Number(new[] { "MINDELTAV" }, () => Simulation, "MinDeltaV", 0, 1e9);
            Number(new[] { "OPTIMIZERPAUSETIME" }, () => Simulation, "OptimizerPauseTime", 0, 1e6);
            Number(new[] { "PRESTAGETIME" }, () => Simulation, "PreStageTime", 0, 1e6);
            Number(new[] { "ULLAGELEADTIME" }, () => Autopilot, "UllageLeadTime", 0, 1e6);
            Number(new[] { "LIMITQALPHA" }, () => Simulation, "LimitQa", 0, 10000);
            Number(new[] { "DRAGCOEFFICIENT", "CD" }, () => Simulation, "Cd", 0, 1e6);
            Number(new[] { "REFERENCEAREA", "AREF" }, () => Simulation, "Aref", 0, 1e12);
            Flag("AUTOAERO", () => Simulation, "AutoAero");
            Flag("AUTOSTAGE", () => Settings, "Autostage");
            Flag("AUTOWARP", () => Settings, "Autowarp");
            Flag("DRAWTRAJECTORY", () => Autopilot, "ShouldDrawTrajectory");
            AddSuffix("PLANLOCKED", new Suffix<BooleanValue>(() => RuntimeBinding.Read<bool>(Simulation, "PlanLocked")));
            AddSuffix("RESETPLAN", new NoArgsSuffix<BooleanValue>(() => ResetPlan()));
            AddSuffix("UPDATEPLAN", new NoArgsSuffix<BooleanValue>(() => UpdatePlan()));
            AddSuffix("STATE", new Suffix<StringValue>(() => RuntimeBinding.Read<object>(Autopilot, "State").ToString()));
            AddSuffix("STATUS", new Suffix<StringValue>(() => RuntimeBinding.Read<string>(Autopilot, "GuidanceStatus") ?? ""));
            AddSuffix("OPTIMIZERSTATE", new Suffix<StringValue>(() => RuntimeBinding.Read<object>(Simulation, "State").ToString()));
            AddSuffix("LASTERROR", new Suffix<StringValue>(() => RuntimeBinding.Read<string>(Simulation, "LastFailureMessage") ?? ""));
            AddSuffix("HASSOLUTION", new Suffix<BooleanValue>(() => RuntimeBinding.Read<bool>(Autopilot, "HasSolution")));
            foreach (var member in new[] { "IsCoasting", "IsTerminal", "IsFinished" })
            {
                var current = member;
                AddSuffix(current.ToUpperInvariant(), new Suffix<BooleanValue>(() => RuntimeBinding.Read<bool>(Autopilot, current)));
            }
            foreach (var member in new[] { "Tgo", "Vgo", "CurrentPhaseTgo", "Pitch", "Heading" })
            {
                var current = member;
                AddSuffix(current.ToUpperInvariant(), new Suffix<ScalarDoubleValue>(() => GuidanceNumber(current)));
            }
        }

        public override string context() => nameof(MechJebPsgWrapper);
    }
}
