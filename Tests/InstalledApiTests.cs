using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;
using kOS.MechJeb2.Addon.Utils;

public static class InstalledApiTests
{
    private static readonly BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;
    private static object Context(Type owner, string name, out Type memberType)
    {
        var field = owner.GetField(name, Flags);
        if (field != null) { memberType = field.FieldType; return Reflect.OnType(owner).Field(name); }
        var property = owner.GetProperty(name, Flags);
        if (property == null) throw new Exception("Missing API member: " + owner.FullName + "." + name);
        memberType = property.PropertyType;
        return Reflect.OnType(owner).Property(name);
    }

    public static void Main(string[] arguments)
    {
        var assembly = Assembly.LoadFrom(arguments[0]);
        var serializer = new JavaScriptSerializer();
        var contracts = serializer.Deserialize<List<Dictionary<string, string>>>(File.ReadAllText(arguments[1]));
        var failures = new List<string>();
        foreach (var contract in contracts)
        {
            try
            {
                var ownerAssembly = contract.TryGetValue("assembly", out var assemblyName)
                    ? Assembly.LoadFrom(Path.Combine(Path.GetDirectoryName(arguments[0]), assemblyName)) : assembly;
                var owner = ownerAssembly.GetType(contract["owner"], true);
                var access = contract["access"];
                if (access == "static-field")
                {
                    var field = owner.GetField(contract["name"], BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (field == null || !field.FieldType.IsArray) throw new Exception("Missing native operation array.");
                    continue;
                }
                if (access == "method")
                {
                    var parameterNames = contract.TryGetValue("parameters", out var names) ? names.Split('|') : new string[0];
                    var method = owner.GetMethods(Flags | BindingFlags.Static).SingleOrDefault(candidate =>
                        candidate.Name == contract["name"] && candidate.GetParameters().Select(parameter => parameter.ParameterType.FullName).SequenceEqual(parameterNames));
                    if (method == null) throw new Exception("Missing method: " + contract["name"]);
                    method.GetOrCreateMethodInvoker();
                    continue;
                }
                var valueType = contract["valueType"] == "bool" ? typeof(bool) : contract["valueType"] == "double" ? typeof(double)
                    : contract["valueType"] == "int" ? typeof(int) : contract["valueType"] == "string" ? typeof(string) : typeof(object);
                Type memberType;
                var context = Context(owner, contract["name"], out memberType);
                if (access == "editable") context = Context(memberType, "Val", out memberType);
                foreach (var action in access == "editable" ? new[] {"AsGetter", "AsSetter"} : new[] {access == "setter" ? "AsSetter" : "AsGetter"})
                    context.GetType().GetMethod(action).MakeGenericMethod(valueType).Invoke(context, null);
            }
            catch (Exception exception)
            {
                while (exception is TargetInvocationException && exception.InnerException != null) exception = exception.InnerException;
                failures.Add(contract["owner"] + "." + contract["name"] + ": " + exception.Message);
            }
        }
        var targetEnum = assembly.GetType("MuMech.MechJebModuleSmartASS+Target", true);
        var nativeTargets = Enum.GetNames(targetEnum).Where(name => name != "AUTO").OrderBy(name => name).ToArray();
        var addonTargets = new SmartAssControl(() => null).Targets.OrderBy(name => name).ToArray();
        if (!nativeTargets.SequenceEqual(addonTargets)) failures.Add("SmartASS supported targets differ from the installed native enum.");
        // EditableDoubleMult stores SI/radians in Val and converts only its displayed text.
        var editableType = assembly.GetType("MuMech.EditableDoubleMult", true);
        var distance = Activator.CreateInstance(editableType, new object[] { 145000.0, 1000.0 });
        RuntimeBinding.Write(distance, "Val", 200000.0);
        if (RuntimeBinding.Read<double>(distance, "Val") != 200000 ||
            double.Parse(RuntimeBinding.Read<string>(distance, "Text")) != 200)
            failures.Add("Installed altitude units did not round-trip metres/kilometres.");
        var angle = Activator.CreateInstance(editableType, new object[] { Math.PI / 2, Math.PI / 180 });
        if (Math.Abs(RuntimeBinding.Read<double>(angle, "Val") - Math.PI / 2) > 1e-12 ||
            Math.Abs(double.Parse(RuntimeBinding.Read<string>(angle, "Text")) - 90) > 1e-12)
            failures.Add("Installed angle units did not round-trip radians/degrees.");
        foreach (var failure in failures) Console.WriteLine(failure);
        Console.WriteLine("Installed API: " + contracts.Count + " contracts, " + failures.Count + " failures; 2 installed editable-unit checks; no game objects or controls invoked.");
        if (failures.Any()) Environment.Exit(1);
    }
}
