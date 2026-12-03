using System;
using System.Reflection;
using kOS.Safe.Exceptions;

namespace kOS.MechJeb2.Addon.Utils
{
    // Shared by ASCENT and PSG: stopping removes only this addon's ownership token.
    public sealed class AscentAutopilotControl
    {
        private readonly Func<object> _core;
        private readonly object _identity = new object();
        private object _ownedPool;
        private object _ownedCore;

        public AscentAutopilotControl(Func<object> core) { _core = core; }
        private object Core => _core() ?? throw new KOSException("A running MechJeb core is required.");
        public object Settings => RuntimeBinding.Read<object>(Core, "AscentSettings");
        private object Autopilot => RuntimeBinding.Read<object>(Core, "Ascent");
        public string Mode => RuntimeBinding.Read<object>(Settings, "AscentType").ToString().ToUpperInvariant();
        public bool Enabled => RuntimeBinding.Read<bool>(Autopilot, "Enabled");
        public bool Owned => ReferenceEquals(_ownedCore, Core) && _ownedPool != null &&
                             ReferenceEquals(_ownedPool, RuntimeBinding.Read<object>(Autopilot, "Users")) &&
                             _ownedPool is System.Collections.IList users && users.Contains(_identity) && Enabled;

        public void SetMode(string requested)
        {
            var mode = (requested ?? "").Trim().ToUpperInvariant();
            if (mode == "PVG") mode = "PSG";
            if (mode != "CLASSIC" && mode != "PSG")
                throw new KOSException("ASCENTTYPE must be CLASSIC or PSG (PVG is an alias for PSG).");
            if (Mode == mode) { SyncAscentMenu(mode); return; }
            if (Enabled) throw new KOSException("Stop the current ascent autopilot before changing ASCENTTYPE.");
            var current = RuntimeBinding.Read<object>(Settings, "AscentType");
            if (!Enum.IsDefined(current.GetType(), mode)) throw new KOSException("MechJeb does not support ascent mode " + mode);
            ReleaseOwnedPool();
            // Use the property, not AscentTypeInteger: its setter performs MechJeb's cleanup.
            RuntimeBinding.Write<object>(Settings, "AscentType", Enum.Parse(current.GetType(), mode));
            SyncAscentMenu(mode);
        }

        private void SyncAscentMenu(string mode)
        {
            var core = Core;
            var getter = core.GetType().GetMethod("GetComputerModule", new[] { typeof(string) });
            if (getter == null) return;
            var menu = getter.GetOrCreateMethodInvoker()(core, new object[] { "MechJebModuleAscentMenu" });
            var selection = menu?.GetType().GetField("_lastPSGSettingsEnabled", BindingFlags.Instance | BindingFlags.Public);
            if (selection?.FieldType == typeof(bool)) selection.SetValue(menu, mode == "PSG");
        }

        public void SetEnabled(bool enabled)
        {
            if (!enabled) { ReleaseOwnedPool(); return; }
            var core = Core;
            var pool = RuntimeBinding.Read<object>(Autopilot, "Users");
            if (!ReferenceEquals(_ownedPool, pool) || !ReferenceEquals(_ownedCore, core)) ReleaseOwnedPool();
            Reflect.On(pool).Method("Add").WithArgs(typeof(object)).AsAction()(pool, _identity);
            _ownedPool = pool;
            _ownedCore = core;
        }

        private void ReleaseOwnedPool()
        {
            if (_ownedPool == null) return;
            var pool = _ownedPool;
            Reflect.On(pool).Method("Remove").WithArgs(typeof(object)).AsAction()(pool, _identity);
            _ownedPool = null;
            _ownedCore = null;
        }
    }
}
