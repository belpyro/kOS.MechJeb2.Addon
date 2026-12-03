using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using kOS.Safe.Exceptions;

namespace kOS.MechJeb2.Addon.Utils
{
    // SmartASS is a shared MechJeb module, not a separately owned addon user.
    public sealed class SmartAssControl
    {
        private readonly Func<object> _core;
        private object Core => _core() ?? throw new KOSException("A running MechJeb core is required.");
        private object Module => RuntimeBinding.Read<object>(Core, "SmartASS");
        private object Attitude => RuntimeBinding.Read<object>(Core, "Attitude");
        private IList Users => RuntimeBinding.Read<object>(Attitude, "Users") as IList
            ?? throw new KOSException("Unsupported MechJeb attitude user pool.");
        public SmartAssControl(Func<object> core) { _core = core; }

        private static readonly Dictionary<string, string> Families = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "OFF", "ORBITAL" }, { "KILLROT", "ORBITAL" }, { "NODE", "ORBITAL" },
            { "PROGRADE", "ORBITAL" }, { "RETROGRADE", "ORBITAL" }, { "NORMAL_PLUS", "ORBITAL" },
            { "NORMAL_MINUS", "ORBITAL" }, { "RADIAL_PLUS", "ORBITAL" }, { "RADIAL_MINUS", "ORBITAL" },
            { "RELATIVE_PLUS", "TARGET" }, { "RELATIVE_MINUS", "TARGET" }, { "TARGET_PLUS", "TARGET" },
            { "TARGET_MINUS", "TARGET" }, { "PARALLEL_PLUS", "TARGET" }, { "PARALLEL_MINUS", "TARGET" },
            { "SURFACE", "SURFACE" }, { "SURFACE_PROGRADE", "SURFACE" }, { "SURFACE_RETROGRADE", "SURFACE" },
            { "HORIZONTAL_PLUS", "SURFACE" }, { "HORIZONTAL_MINUS", "SURFACE" }, { "VERTICAL_PLUS", "SURFACE" },
            { "ADVANCED", "ADVANCED" }
        };
        private static readonly Dictionary<string, string> References = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "KILLROT", "INERTIAL" }, { "NODE", "MANEUVER_NODE" }, { "SURFACE", "SURFACE_NORTH" },
            { "PROGRADE", "ORBIT" }, { "RETROGRADE", "ORBIT" }, { "NORMAL_PLUS", "ORBIT" },
            { "NORMAL_MINUS", "ORBIT" }, { "RADIAL_PLUS", "ORBIT" }, { "RADIAL_MINUS", "ORBIT" },
            { "RELATIVE_PLUS", "RELATIVE_VELOCITY" }, { "RELATIVE_MINUS", "RELATIVE_VELOCITY" },
            { "TARGET_PLUS", "TARGET" }, { "TARGET_MINUS", "TARGET" },
            { "PARALLEL_PLUS", "TARGET_ORIENTATION" }, { "PARALLEL_MINUS", "TARGET_ORIENTATION" },
            { "SURFACE_PROGRADE", "SURFACE_VELOCITY" }, { "SURFACE_RETROGRADE", "SURFACE_VELOCITY" },
            { "HORIZONTAL_PLUS", "SURFACE_HORIZONTAL" }, { "HORIZONTAL_MINUS", "SURFACE_HORIZONTAL" },
            { "VERTICAL_PLUS", "SURFACE_NORTH" }
        };
        private static readonly Dictionary<string, (double minimum, double maximum)> Numbers =
            new Dictionary<string, (double, double)>(StringComparer.OrdinalIgnoreCase)
            {
                { "srfHdg", (0, 360) }, { "srfPit", (-90, 90) }, { "srfRol", (-180, 180) },
                { "srfVelYaw", (-180, 180) }, { "srfVelPit", (-90, 90) }, { "srfVelRol", (-180, 180) },
                { "rol", (-180, 180) }, { "degreesPerSecond", (0.001, 1000000) }
            };
        private static readonly string[] Flags = { "forceRol", "forcePitch", "forceYaw", "autoDisableSmartASS", "smoothControl" };

        public IEnumerable<string> Targets => Families.Keys.OrderBy(name => name, StringComparer.Ordinal);
        public string Target => RuntimeBinding.Read<object>(Module, "target").ToString().ToUpperInvariant();
        public string Mode => RuntimeBinding.Read<object>(Module, "mode").ToString().ToUpperInvariant();
        public bool TechLocked => RuntimeBinding.Read<bool>(Module, "TechLocked");
        public bool ControlSuspended => RuntimeBinding.Read<bool>(Core, "DeactivateControl");
        public bool Enabled => Target != "OFF" && Families.ContainsKey(Target) && Users.Contains(Module);
        public bool OtherControllers => RuntimeBinding.Read<bool>(RuntimeBinding.Read<object>(Core, "Ascent"), "Enabled") ||
            RuntimeBinding.Read<bool>(RuntimeBinding.Read<object>(Core, "Node"), "Enabled") || Users.Cast<object>().Any(user => !ReferenceEquals(user, Module));
        public bool Active => Enabled && !OtherControllers && !ControlSuspended;
        public string State => OtherControllers ? "AUTO" : ControlSuspended && Enabled ? "BLOCKED" : Enabled ? Target : "OFF";

        public void ValidateBindings()
        {
            RuntimeBinding.Getter<object>(Module, "target");
            RuntimeBinding.Getter<bool>(Module, "TechLocked");
            var users = Users;
        }

        private object ParseEnum(string member, string requested)
        {
            var current = RuntimeBinding.Read<object>(Module, member);
            var canonical = Enum.GetNames(current.GetType()).FirstOrDefault(name =>
                string.Equals(name, (requested ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
            if (canonical == null) throw new KOSException("Unsupported SmartASS " + member + ": " + requested);
            return Enum.Parse(current.GetType(), canonical);
        }

        private void RequireUnlocked()
        {
            if (TechLocked) throw new KOSException("SmartASS is locked by MechJeb technology requirements.");
        }

        private void RequireControl()
        {
            RequireUnlocked();
            if (OtherControllers) throw new KOSException("Another MechJeb controller owns attitude. Stop it before engaging SmartASS.");
            if (ControlSuspended) throw new KOSException("MechJeb attitude control is suspended.");
        }

        private void ValidateReference(object reference)
        {
            if (!Enum.IsDefined(reference.GetType(), reference)) throw new KOSException("Invalid saved SmartASS reference.");
            if (!(bool)RuntimeBinding.Call(Attitude, "ReferenceAvailable", reference))
                throw new KOSException("SmartASS reference " + reference + " needs a valid target or maneuver node.");
        }

        private void ValidateTarget(string target, object referenceOverride = null, object directionOverride = null)
        {
            RequireControl();
            if (target == "OFF" || !Families.ContainsKey(target))
                throw new KOSException("Select a supported SmartASS TARGET before engaging. AUTO is a read-only state.");
            var reference = target == "ADVANCED" ? referenceOverride ?? RuntimeBinding.Read<object>(Module, "advReference")
                : ParseEnum("advReference", References[target]);
            ValidateReference(reference);
            if (target == "ADVANCED")
            {
                var direction = directionOverride ?? RuntimeBinding.Read<object>(Module, "advDirection");
                if (!Enum.IsDefined(direction.GetType(), direction)) throw new KOSException("Invalid saved SmartASS direction.");
            }
        }

        private void ValidateSavedNumbers(string target)
        {
            var members = target == "SURFACE" ? new[] { "srfHdg", "srfPit", "srfRol" }
                : target == "SURFACE_PROGRADE" || target == "SURFACE_RETROGRADE"
                    ? new[] { "srfVelYaw", "srfVelPit", "srfVelRol" }
                    : target != "KILLROT" && ReadFlag("forceRol") ? new[] { "rol" } : new string[0];
            foreach (var member in members)
            {
                var range = Numbers[member];
                RuntimeBinding.RequireFinite(ReadNumber(member), range.minimum, range.maximum, member);
            }
            ValidateSlewRate(target);
        }

        private void ValidateSlewRate(string target)
        {
            if ((target == "SURFACE" || target == "SURFACE_PROGRADE" || target == "SURFACE_RETROGRADE") && ReadFlag("smoothControl"))
                RuntimeBinding.RequireFinite(ReadNumber("degreesPerSecond"), 0.001, 1000000, "DEGREESPERSECOND");
        }

        private void MarkDirty() => RuntimeBinding.Write(Module, "Dirty", true);

        private void CommitTarget(string target, bool resetPid)
        {
            RuntimeBinding.Write<object>(Module, "target", ParseEnum("target", target));
            RuntimeBinding.Write<object>(Module, "mode", ParseEnum("mode", Families[target]));
            MarkDirty();
            RuntimeBinding.Call(Module, "Engage", resetPid);
        }

        public bool SelectTarget(string requested)
        {
            var target = (requested ?? "").Trim().ToUpperInvariant();
            if (target == "OFF") return Stop();
            ValidateTarget(target);
            ValidateSavedNumbers(target);
            CommitTarget(target, true);
            return true;
        }

        public bool Engage()
        {
            ValidateTarget(Target);
            ValidateSavedNumbers(Target);
            CommitTarget(Target, true);
            return true;
        }

        public bool Stop()
        {
            var module = Module;
            RuntimeBinding.Write<object>(module, "target", ParseEnum("target", "OFF"));
            MarkDirty();
            // Native Engage(OFF) clears ALL attitude users. Remove SmartASS alone when others are present.
            var pool = RuntimeBinding.Read<object>(Attitude, "Users");
            Reflect.On(pool).Method("Remove").WithArgs(typeof(object)).AsAction()(pool, module);
            if (Users.Count == 0 && !OtherControllers)
                RuntimeBinding.Call(module, "Engage", false);
            return true;
        }

        private void PrepareSettingChange()
        {
            RequireUnlocked();
            if (Enabled) ValidateTarget(Target);
        }

        private void Reapply()
        {
            MarkDirty();
            if (Enabled)
            {
                ValidateSavedNumbers(Target);
                RuntimeBinding.Call(Module, "Engage", false);
            }
        }

        public double ReadNumber(string member) => RuntimeBinding.Read<double>(RuntimeBinding.Editable(Module, member), "Val");
        public void SetNumber(string member, double value)
        {
            if (!Numbers.TryGetValue(member, out var range)) throw new KOSException("Unsupported SmartASS numeric setting: " + member);
            RuntimeBinding.RequireFinite(value, range.minimum, range.maximum, member);
            PrepareSettingChange();
            RuntimeBinding.Write(RuntimeBinding.Editable(Module, member), "Val", value);
            Reapply();
        }
        public bool ReadFlag(string member) => RuntimeBinding.Read<bool>(Module, member);
        public void SetFlag(string member, bool value)
        {
            if (!Flags.Contains(member, StringComparer.OrdinalIgnoreCase)) throw new KOSException("Unsupported SmartASS flag: " + member);
            PrepareSettingChange();
            RuntimeBinding.Write(Module, member, value);
            Reapply();
        }
        public string ReadEnum(string member) => RuntimeBinding.Read<object>(Module, member).ToString().ToUpperInvariant();
        public IEnumerable<string> EnumNames(string member) => Enum.GetNames(RuntimeBinding.Read<object>(Module, member).GetType());
        public void SetEnum(string member, string value)
        {
            if (member != "advReference" && member != "advDirection") throw new KOSException("Unsupported SmartASS enum setting: " + member);
            var parsed = ParseEnum(member, value);
            PrepareSettingChange();
            if (Enabled && Target == "ADVANCED")
                ValidateTarget(Target, member == "advReference" ? parsed : null, member == "advDirection" ? parsed : null);
            RuntimeBinding.Write<object>(Module, member, parsed);
            Reapply();
        }

        public bool SetSurface(double heading, double pitch, double roll)
        {
            RuntimeBinding.RequireFinite(heading, 0, 360, "HEADING");
            RuntimeBinding.RequireFinite(pitch, -90, 90, "PITCH");
            RuntimeBinding.RequireFinite(roll, -180, 180, "SURFACEROLL");
            ValidateTarget("SURFACE");
            ValidateSlewRate("SURFACE");
            WriteAngles("srfHdg", heading, "srfPit", pitch, "srfRol", roll);
            CommitTarget("SURFACE", true);
            return true;
        }
        public bool SetSurfaceVelocity(double yaw, double pitch, double roll)
        {
            RuntimeBinding.RequireFinite(yaw, -180, 180, "VELOCITYYAW");
            RuntimeBinding.RequireFinite(pitch, -90, 90, "VELOCITYPITCH");
            RuntimeBinding.RequireFinite(roll, -180, 180, "VELOCITYROLL");
            ValidateTarget("SURFACE_PROGRADE");
            ValidateSlewRate("SURFACE_PROGRADE");
            WriteAngles("srfVelYaw", yaw, "srfVelPit", pitch, "srfVelRol", roll);
            CommitTarget("SURFACE_PROGRADE", true);
            return true;
        }
        private void WriteAngles(string first, double firstValue, string second, double secondValue, string third, double thirdValue)
        {
            RuntimeBinding.Write(RuntimeBinding.Editable(Module, first), "Val", firstValue);
            RuntimeBinding.Write(RuntimeBinding.Editable(Module, second), "Val", secondValue);
            RuntimeBinding.Write(RuntimeBinding.Editable(Module, third), "Val", thirdValue);
            foreach (var flag in new[] { "forcePitch", "forceYaw", "forceRol" }) RuntimeBinding.Write(Module, flag, true);
        }
        public bool SetAdvanced(string reference, string direction)
        {
            var parsedReference = ParseEnum("advReference", reference);
            var parsedDirection = ParseEnum("advDirection", direction);
            ValidateTarget("ADVANCED", parsedReference, parsedDirection);
            ValidateSavedNumbers("ADVANCED");
            RuntimeBinding.Write<object>(Module, "advReference", parsedReference);
            RuntimeBinding.Write<object>(Module, "advDirection", parsedDirection);
            CommitTarget("ADVANCED", true);
            return true;
        }
    }
}
