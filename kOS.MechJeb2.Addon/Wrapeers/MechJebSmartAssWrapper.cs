using System;
using kOS.MechJeb2.Addon.Utils;
using kOS.Safe.Encapsulation;
using kOS.Safe.Encapsulation.Suffixes;
using kOS.Safe.Utilities;

namespace kOS.MechJeb2.Addon.Wrapeers
{
    [KOSNomenclature("SmartAssWrapper")]
    public class MechJebSmartAssWrapper : BaseWrapper
    {
        public SmartAssControl Control { get; }
        public MechJebSmartAssWrapper(Func<object> coreProvider) : base(coreProvider)
        {
            Control = new SmartAssControl(coreProvider);
        }
        protected override void BindObject() => Control.ValidateBindings();
        private static ListValue Names(System.Collections.Generic.IEnumerable<string> names)
        {
            var result = new ListValue();
            foreach (var name in names) result.Add(new StringValue(name));
            return result;
        }
        private void Number(string[] suffixes, string member)
        {
            AddSuffix(suffixes, new SetSuffix<ScalarDoubleValue>(() => Control.ReadNumber(member), value => Control.SetNumber(member, value)));
        }
        private void Flag(string suffix, string member)
        {
            AddSuffix(suffix, new SetSuffix<BooleanValue>(() => Control.ReadFlag(member), value => Control.SetFlag(member, value)));
        }
        protected override void InitializeSuffixes()
        {
            AddSuffix("TARGET", new SetSuffix<StringValue>(() => Control.Target, value => Control.SelectTarget(value.ToString()),
                "Select and engage a native SmartASS target. OFF stops SmartASS only; AUTO is read-only."));
            AddSuffix("MODE", new Suffix<StringValue>(() => Control.Mode));
            AddSuffix(new[] { "STATE", "STATUS" }, new Suffix<StringValue>(() => Control.State));
            AddSuffix("ENABLED", new SetSuffix<BooleanValue>(() => Control.Enabled, value =>
            {
                if (value) Control.Engage();
                else Control.Stop();
            }));
            AddSuffix("ACTIVE", new Suffix<BooleanValue>(() => Control.Active));
            AddSuffix("OTHERUSERS", new Suffix<BooleanValue>(() => Control.OtherControllers));
            AddSuffix("CONTROLSUSPENDED", new Suffix<BooleanValue>(() => Control.ControlSuspended));
            AddSuffix("TECHLOCKED", new Suffix<BooleanValue>(() => Control.TechLocked));
            AddSuffix("TARGETS", new Suffix<ListValue>(() => Names(Control.Targets)));
            AddSuffix("MODES", new Suffix<ListValue>(() => Names(Control.EnumNames("mode"))));
            AddSuffix("REFERENCES", new Suffix<ListValue>(() => Names(Control.EnumNames("advReference"))));
            AddSuffix("DIRECTIONS", new Suffix<ListValue>(() => Names(Control.EnumNames("advDirection"))));
            AddSuffix("ENGAGE", new NoArgsSuffix<BooleanValue>(() => Control.Engage()));
            AddSuffix(new[] { "DISENGAGE", "OFF" }, new NoArgsSuffix<BooleanValue>(() => Control.Stop()));
            AddSuffix(new[] { "SETSURFACE", "SETANGLES" }, new ThreeArgsSuffix<BooleanValue, ScalarValue, ScalarValue, ScalarValue>(
                (heading, pitch, roll) => Control.SetSurface(heading, pitch, roll), "Point to surface heading/pitch/roll in degrees, controlling all three axes."));
            AddSuffix("SETSURFACEVELOCITY", new ThreeArgsSuffix<BooleanValue, ScalarValue, ScalarValue, ScalarValue>(
                (yaw, pitch, roll) => Control.SetSurfaceVelocity(yaw, pitch, roll), "Set surface prograde yaw/pitch/roll offsets in degrees."));
            AddSuffix("SETADVANCED", new TwoArgsSuffix<BooleanValue, StringValue, StringValue>(
                (reference, direction) => Control.SetAdvanced(reference.ToString(), direction.ToString())));
            Number(new[] { "HEADING", "SURFACEHEADING" }, "srfHdg");
            Number(new[] { "PITCH", "SURFACEPITCH" }, "srfPit");
            Number(new[] { "SURFACEROLL" }, "srfRol");
            Number(new[] { "VELOCITYYAW" }, "srfVelYaw");
            Number(new[] { "VELOCITYPITCH" }, "srfVelPit");
            Number(new[] { "VELOCITYROLL" }, "srfVelRol");
            Number(new[] { "ROLL", "FIXEDROLL" }, "rol");
            Number(new[] { "DEGREESPERSECOND", "SLEWRATE" }, "degreesPerSecond");
            Flag("FORCEROLL", "forceRol");
            Flag("FORCEPITCH", "forcePitch");
            Flag("FORCEYAW", "forceYaw");
            Flag("AUTODISABLE", "autoDisableSmartASS");
            Flag("SMOOTHCONTROL", "smoothControl");
            AddSuffix(new[] { "ADVANCEDREFERENCE", "REFERENCE" }, new SetSuffix<StringValue>(() => Control.ReadEnum("advReference"),
                value => Control.SetEnum("advReference", value.ToString())));
            AddSuffix(new[] { "ADVANCEDDIRECTION", "DIRECTION" }, new SetSuffix<StringValue>(() => Control.ReadEnum("advDirection"),
                value => Control.SetEnum("advDirection", value.ToString())));
        }
        public override string context() => nameof(MechJebSmartAssWrapper);
    }
}
