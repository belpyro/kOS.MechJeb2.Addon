using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using kOS.MechJeb2.Addon.Utils;
using kOS.Safe.Encapsulation;
using kOS.Safe.Encapsulation.Suffixes;
using kOS.Safe.Exceptions;
using kOS.Safe.Utilities;

namespace kOS.MechJeb2.Addon.Wrapeers
{
    [KOSNomenclature("ManeuverPlannerWrapper")]
    public partial class MechJebManeuverPlannerWrapper : BaseWrapper
    {
        private readonly Func<string, Type> _typeProvider;
        private object[] _operations;
        private MethodInfo _getComputerModule, _placeNode;
        private Func<object, object> _vessel, _orbit, _state, _core, _target;
        private Func<object, double> _time;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public MechJebManeuverPlannerWrapper(Func<object> coreProvider = null, Func<string, Type> typeProvider = null) : base(coreProvider)
        {
            _typeProvider = typeProvider ?? (name => name.GetTypeFromCache());
        }

        protected override void BindObject()
        {
            var plannerType = _typeProvider("MuMech.MechJebModuleManeuverPlanner");
            _operations = (object[])plannerType.GetField("_operation", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            _getComputerModule = MasterMechJeb.GetType().GetMethod("GetComputerModule", new[] { typeof(string) })
                ?? throw new KOSException("MechJeb GetComputerModule is unavailable.");
            var moduleType = _typeProvider("MuMech.ComputerModule");
            _vessel = Reflect.OnType(moduleType).Property("Vessel").AsGetter<object>();
            _orbit = Reflect.OnType(moduleType).Property("Orbit").AsGetter<object>();
            _state = Reflect.OnType(moduleType).Property("VesselState").AsGetter<object>();
            _core = Reflect.OnType(moduleType).Field("Core").AsGetter<object>();
            _target = RuntimeBinding.Getter<object>(MasterMechJeb, "Target");
            _time = Reflect.OnType(_typeProvider("MuMech.VesselState")).Field("Time").AsGetter<double>();
            _placeNode = _typeProvider("MuMech.VesselExtensions").GetMethod("PlaceManeuverNode", BindingFlags.Public | BindingFlags.Static)
                ?? throw new KOSException("MechJeb PlaceManeuverNode is unavailable.");
        }

        partial void InitializeBasicSuffixes();
        partial void InitializeOrbitalSuffixes();
        partial void InitializeRendezvousSuffixes();

        protected override void InitializeSuffixes()
        {
            AddSuffix("OPERATIONS", new NoArgsSuffix<ListValue>(() => OperationNames(false)));
            AddSuffix("OPERATIONIDS", new NoArgsSuffix<ListValue>(() => OperationNames(true), "Stable native operation class identifiers; OPERATIONS contains localized display names."));
            InitializeBasicSuffixes();
            InitializeOrbitalSuffixes();
            InitializeRendezvousSuffixes();
        }

        private ListValue OperationNames(bool identifiers)
        {
            var result = new ListValue();
            foreach (var operation in _operations)
                result.Add(new StringValue(identifiers ? operation.GetType().Name : (string)RuntimeBinding.Call(operation, "GetName")));
            return result;
        }

        private BooleanValue ExecuteOperation(string operationName, StringValue timeReference, Action<object> configure, double? seconds = null)
        {
            return Execute(operationName, timeReference, configure, seconds, null);
        }

        private BooleanValue ExecuteOperationWithTargetLongitude(string operationName, double longitude, StringValue timeReference, double? seconds = null)
        {
            RuntimeBinding.RequireFinite(longitude, -360, 360, "LONGITUDE");
            return Execute(operationName, timeReference, operation => { }, seconds, longitude);
        }

        private BooleanValue Execute(string operationName, StringValue timeReference, Action<object> configure, double? seconds, double? longitude)
        {
            if (!Initialized) throw new KOSException("Maneuver planner is not initialized.");
            var module = _getComputerModule.GetOrCreateMethodInvoker()(MasterMechJeb, new object[] { "MechJebModuleManeuverPlanner" })
                ?? throw new KOSException("MechJeb maneuver planner is not available.");
            var vessel = _vessel(module) ?? throw new KOSException("MechJeb vessel is unavailable.");
            var orbit = _orbit(module) ?? throw new KOSException("MechJeb orbit is unavailable.");
            var operation = _operations.FirstOrDefault(item => item.GetType().Name.Equals(operationName, StringComparison.Ordinal))
                ?? throw new KOSException("MechJeb operation is unavailable: " + operationName);
            if (timeReference != null) SetTimeReference(operation, timeReference.ToString(), seconds);
            configure(operation);
            var epoch = _time(_state(module));
            RuntimeBinding.RequireFinite(epoch, 0, double.MaxValue, "VESSEL TIME");
            var target = _target(_core(module));
            double? previousLongitude = null;
            if (longitude.HasValue)
            {
                previousLongitude = RuntimeBinding.Read<double?>(operation, "LongitudeOverride");
                RuntimeBinding.Write(operation, "LongitudeOverride", longitude);
            }
            try
            {
                var makeNodes = operation.GetType().GetMethod("MakeNodes", BindingFlags.Public | BindingFlags.Instance)
                    ?? throw new KOSException("MechJeb MakeNodes is unavailable: " + operationName);
                var nodes = makeNodes.GetOrCreateMethodInvoker()(operation, new[] { orbit, (object)epoch, target }) as IList;
                if (nodes == null)
                {
                    var error = RuntimeBinding.Call(operation, "GetErrorMessage") as string;
                    if (!string.IsNullOrEmpty(error)) throw new KOSException("Maneuver failed: " + error);
                    return false;
                }
                if (nodes.Count == 0) return false;
                // Validate the entire result before placing the first node.
                foreach (var node in nodes)
                {
                    var ut = RuntimeBinding.Read<double>(node, "UT");
                    RuntimeBinding.RequireFinite(ut, epoch, double.MaxValue, "NODE UT");
                    var deltaV = RuntimeBinding.Read<object>(node, "dV");
                    foreach (var component in new[] { "x", "y", "z" })
                        RuntimeBinding.RequireFinite(RuntimeBinding.Read<double>(deltaV, component), -double.MaxValue, double.MaxValue, "NODE DELTAV");
                }
                foreach (var node in nodes)
                    _placeNode.GetOrCreateMethodInvoker()(null, new[] { vessel, orbit, RuntimeBinding.Read<object>(node, "dV"), (object)RuntimeBinding.Read<double>(node, "UT") });
                return true;
            }
            finally
            {
                if (longitude.HasValue) RuntimeBinding.Write(operation, "LongitudeOverride", previousLongitude);
            }
        }

        private static void SetTimeReference(object operation, string requested, double? seconds)
        {
            var selectorField = operation.GetType().GetField("_timeSelector", Instance | BindingFlags.Static)
                ?? throw new KOSException("This MechJeb operation has no selectable time reference.");
            var selector = selectorField.GetValue(selectorField.IsStatic ? null : operation);
            var allowed = (Array)RuntimeBinding.Read<object>(selector, "_allowedTimeRef");
            var name = (requested ?? "").Trim();
            var index = -1;
            for (var candidate = 0; candidate < allowed.Length; candidate++)
                if (allowed.GetValue(candidate).ToString().Equals(name, StringComparison.OrdinalIgnoreCase)) index = candidate;
            if (index < 0) throw new KOSException("Unsupported time reference for this operation: " + requested);
            if (seconds.HasValue)
            {
                if (!name.Equals("X_FROM_NOW", StringComparison.OrdinalIgnoreCase))
                    throw new KOSException("Explicit seconds require X_FROM_NOW.");
                RuntimeBinding.RequireFinite(seconds.Value, 0, double.MaxValue, "X_FROM_NOW seconds");
            }
            RuntimeBinding.Write(selector, "_currentTimeRef", index);
            if (seconds.HasValue) RuntimeBinding.Write(RuntimeBinding.Editable(selector, "LeadTime"), "Val", seconds.Value);
        }

        private static void SetEditableOnOperation(object operation, string field, double value)
        {
            RuntimeBinding.RequireFinite(value, -double.MaxValue, double.MaxValue, field);
            RuntimeBinding.Write(RuntimeBinding.Editable(operation, field), "Val", value);
        }

        public override string context() => nameof(MechJebManeuverPlannerWrapper);
    }
}
