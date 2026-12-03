using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Linq;
using kOS.Safe.Exceptions;

namespace kOS.MechJeb2.Addon.Utils
{
    internal sealed class MissingMechJebMemberException : KOSException
    {
        public MissingMechJebMemberException(string message) : base(message) { }
    }

    // Resolve metadata once per runtime type. Accessors never capture vessel/module instances.
    public static class RuntimeBinding
    {
        private static readonly ConcurrentDictionary<Tuple<Type, string>, MemberInfo> Members =
            new ConcurrentDictionary<Tuple<Type, string>, MemberInfo>();
        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public |
                                                     BindingFlags.NonPublic | BindingFlags.IgnoreCase;

        private static MemberInfo Resolve(object target, string name)
        {
            if (target == null) throw new KOSException("MechJeb module is unavailable: " + name);
            return Members.GetOrAdd(Tuple.Create(target.GetType(), name.ToUpperInvariant()), key =>
            {
                var member = (MemberInfo)key.Item1.GetField(name, Flags) ?? key.Item1.GetProperty(name, Flags);
                return member ?? throw new MissingMechJebMemberException("Unsupported MechJeb API: " + key.Item1.FullName + "." + name);
            });
        }

        public static Func<object, T> Getter<T>(object target, string name)
        {
            var member = Resolve(target, name);
            return member is FieldInfo ? Reflect.OnType(member.DeclaringType).Field(member.Name).AsGetter<T>()
                : Reflect.OnType(member.DeclaringType).Property(member.Name).AsGetter<T>();
        }

        public static Action<object, T> Setter<T>(object target, string name)
        {
            var member = Resolve(target, name);
            return member is FieldInfo ? Reflect.OnType(member.DeclaringType).Field(member.Name).AsSetter<T>()
                : Reflect.OnType(member.DeclaringType).Property(member.Name).AsSetter<T>();
        }

        public static T Read<T>(object target, string name) => Getter<T>(target, name)(target);
        public static void Write<T>(object target, string name, T value) => Setter<T>(target, name)(target, value);
        public static object Editable(object target, string name) => Read<object>(target, name);

        private static readonly ConcurrentDictionary<Tuple<Type, string>, MethodInfo> Methods =
            new ConcurrentDictionary<Tuple<Type, string>, MethodInfo>();

        public static object Call(object target, string name, params object[] arguments)
        {
            if (target == null) throw new KOSException("MechJeb module is unavailable: " + name);
            var parameterTypes = arguments.Select(argument => argument?.GetType()
                ?? throw new KOSException("A typed, non-null argument is required for " + name)).ToArray();
            var signature = name + "(" + string.Join(",", parameterTypes.Select(parameter => parameter.AssemblyQualifiedName)) + ")";
            var method = Methods.GetOrAdd(Tuple.Create(target.GetType(), signature), key =>
                key.Item1.GetMethod(name, Flags, null, parameterTypes, null)
                ?? throw new KOSException("Unsupported MechJeb method: " + name));
            return method.GetOrCreateMethodInvoker()(target, arguments);
        }

        public static void RequireFinite(double value, double minimum, double maximum, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < minimum || value > maximum)
                throw new KOSException(name + " must be finite and between " + minimum + " and " + maximum + ".");
        }
    }
}
