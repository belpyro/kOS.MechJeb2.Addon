using System;
using System.Collections;
using System.Runtime.CompilerServices;
using kOS.Safe.Exceptions;

namespace kOS.MechJeb2.Addon.Utils
{
    internal sealed class StageStatsContext
    {
        public readonly object Vessel;
        public readonly int Stage;
        public readonly double Time;
        public readonly bool StageSynchronized;

        public StageStatsContext(object vessel, int stage, double time, bool stageSynchronized = true)
        {
            Vessel = vessel;
            Stage = stage;
            Time = time;
            StageSynchronized = stageSynchronized;
        }
    }

    // Shared by INFO and STAGESTATS. Weak keys do not retain discarded MechJeb modules.
    internal sealed class StageStatsMonitor
    {
        internal static readonly StageStatsMonitor Shared = new StageStatsMonitor(ReadFlightContext);
        private readonly ConditionalWeakTable<object, Observation> _observations = new ConditionalWeakTable<object, Observation>();
        private readonly Func<object, StageStatsContext> _context;

        internal StageStatsMonitor(Func<object, StageStatsContext> context) { _context = context; }

        private static StageStatsContext ReadFlightContext(object module)
        {
            var vessel = RuntimeBinding.Read<object>(module, "Vessel");
            if (vessel == null || !ReferenceEquals(vessel, FlightGlobals.ActiveVessel))
                throw new KOSException("Stage statistics require the active vessel's MechJeb module.");
            // StageManager changes synchronously in STAGE; Vessel.currentStage can still lag behind it.
            var stage = KSP.UI.Screens.StageManager.CurrentStage;
            return new StageStatsContext(vessel, stage, Planetarium.GetUniversalTime(), RuntimeBinding.Read<int>(vessel, "currentStage") == stage);
        }

        internal bool Ready(object core) => Capture(core, false).Ready;
        internal void Refresh(object core) { Capture(core, true); }

        internal double DeltaV(object core, bool vacuum)
        {
            var snapshot = Capture(core, false);
            if (!snapshot.Ready)
                throw new KOSException("Stage delta-v is not ready for the current vessel/stage. Wait for INFO:STAGEDVREADY or STAGESTATS:READY. Use INFO:REFRESHSTAGEDV() after STAGE.");
            var values = vacuum ? snapshot.Vacuum : snapshot.Atmosphere;
            // Preserve the native Info Item's current-segment selection. No second RequestUpdate can invalidate this read.
            var value = values.Count == 0 ? 0 : RuntimeBinding.Read<double>(values[values.Count - 1], "DeltaV");
            RuntimeBinding.RequireFinite(value, 0, double.MaxValue, "STAGE DELTAV");
            return value;
        }

        internal string DeltaVPair(object core)
        {
            var snapshot = Capture(core, false);
            if (!snapshot.Ready)
                throw new KOSException("Stage delta-v is not ready. Wait for INFO:STAGEDVREADY or STAGESTATS:READY.");
            var vac = snapshot.Vacuum.Count == 0 ? 0 : RuntimeBinding.Read<double>(snapshot.Vacuum[snapshot.Vacuum.Count - 1], "DeltaV");
            var atmo = snapshot.Atmosphere.Count == 0 ? 0 : RuntimeBinding.Read<double>(snapshot.Atmosphere[snapshot.Atmosphere.Count - 1], "DeltaV");
            RuntimeBinding.RequireFinite(vac, 0, double.MaxValue, "VACUUM STAGE DELTAV");
            RuntimeBinding.RequireFinite(atmo, 0, double.MaxValue, "ATMOSPHERIC STAGE DELTAV");
            return $"{atmo:F0}, {vac:F0}";
        }

        private Snapshot Capture(object core, bool refresh)
        {
            var module = RuntimeBinding.Read<object>(core, "StageStats")
                ?? throw new KOSException("MechJeb stage statistics are unavailable.");
            var state = _observations.GetValue(module, _ => new Observation());
            state.Observe(_context(module), module, refresh);
            RuntimeBinding.Call(module, "RequestUpdate");
            // The request can publish a result, clear failed results, or start a rebuild. Inspect it again afterwards.
            var context = _context(module);
            state.Observe(context, module, false);
            var vac = RuntimeBinding.Read<object>(module, "VacStats") as IList;
            var atmo = RuntimeBinding.Read<object>(module, "AtmoStats") as IList;
            var vacTime = RuntimeBinding.Read<double>(module, "VacT");
            var atmoTime = RuntimeBinding.Read<double>(module, "AtmoT");
            return new Snapshot
            {
                Vacuum = vac,
                Atmosphere = atmo,
                // Native successful publication clears _lastFailure even for an empty (zero-delta-v) result.
                // Failed publication clears the lists without advancing timestamps and records a failure instead.
                Ready = context.StageSynchronized && !state.Dirty && RuntimeBinding.Read<string>(module, "_lastFailure") == null && vac != null && atmo != null &&
                        Newer(vacTime, state.Barrier, context.Time) && Newer(atmoTime, state.Barrier, context.Time) && vacTime == atmoTime
            };
        }

        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        private static bool Newer(double value, double barrier, double now) => Finite(value) && value > barrier && value <= now;

        private sealed class Observation
        {
            private bool _initialized;
            private object _vessel;
            private int _stage;
            private double _lastTime;
            private bool _stageSynchronized;
            internal double Barrier;
            internal bool Dirty;

            internal void Observe(StageStatsContext context, object module, bool refresh)
            {
                if (context == null || context.Vessel == null || !Finite(context.Time) || context.Time < 0)
                    throw new KOSException("A valid vessel, stage and universal time are required for stage-statistics freshness.");
                var dirty = RuntimeBinding.Read<bool>(module, "_vesselModified");
                if (refresh || !_initialized || !ReferenceEquals(context.Vessel, _vessel) || context.Stage != _stage ||
                    context.Time < _lastTime || context.StageSynchronized != _stageSynchronized || (dirty && !Dirty))
                {
                    // Strictly newer timestamps reject a pre-stage job completed later, including a same-tick snapshot.
                    Barrier = context.Time;
                }
                _initialized = true;
                _vessel = context.Vessel;
                _stage = context.Stage;
                _lastTime = context.Time;
                _stageSynchronized = context.StageSynchronized;
                Dirty = dirty;
            }
        }

        private sealed class Snapshot
        {
            internal bool Ready;
            internal IList Vacuum, Atmosphere;
        }
    }
}
