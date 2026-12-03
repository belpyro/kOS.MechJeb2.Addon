using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Mono.Cecil;
using Mono.Cecil.Cil;
using kOS.Safe.Binding;
using kOS.Safe.Compilation;
using kOS.Safe.Compilation.KS;
using kOS.Safe.Function;
using kOS.Safe.Persistence;
using TokenType = kOS.Safe.Compilation.KS.TokenType;

// Metadata inspection and compilation only: never invoke binding delegates or flight controls.
public static class ScriptCompilerTests
{
    public sealed class Registry
    {
        public List<string> Functions = new List<string>();
        public List<string> Getters = new List<string>();
        public List<string> Setters = new List<string>();
        public List<string> BindingTypes = new List<string>();
        public List<string> DynamicBindings = new List<string>();
        public Dictionary<string, string> Assemblies = new Dictionary<string, string>();
    }
    private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    private static readonly Regex[] KeywordPatterns = new Scanner().Patterns
        .Where(item => item.Key != TokenType.IDENTIFIER && item.Value.ToString().Contains(@"\b"))
        .Select(item => item.Value).ToArray();
    private static IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> types)
    {
        foreach (var type in types) { yield return type; foreach (var nested in Types(type.NestedTypes)) yield return nested; }
    }
    private static IEnumerable<string> AttributeNames(CustomAttributeArgument argument)
    {
        if (argument.Value is string name) yield return name;
        if (argument.Value is CustomAttributeArgument[] items)
            foreach (var item in items) foreach (var text in AttributeNames(item)) yield return text;
    }
    private static bool Identifier(string text) => Regex.IsMatch(text, @"^[A-Za-z_][A-Za-z0-9_]*$");
    private static string Digest(string path)
    {
        using (var stream = File.OpenRead(path)) using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
    }
    private static void ReadBindings(TypeDefinition type, Registry registry)
    {
        registry.BindingTypes.Add(type.FullName);
        foreach (var method in type.Methods.Where(candidate => candidate.Name == "AddTo" && candidate.HasBody))
        {
            var names = new List<string>();
            foreach (var instruction in method.Body.Instructions)
            {
                if (instruction.OpCode == OpCodes.Ldstr) names.Add((string)instruction.Operand);
                if (!(instruction.Operand is MethodReference called)) continue;
                if (called.Name == "get_BindingMgr") { names.Clear(); continue; }
                if (called.DeclaringType.FullName != "kOS.Safe.Binding.IBindingManager" ||
                    !new[] { "AddGetter", "AddSetter", "AddBoundVariable" }.Contains(called.Name)) continue;
                var keys = names.ToArray();
                if (type.FullName == "kOS.AddOns.ActionGroupsExtended.ActionGroupsExtendedBinding")
                {
                    // Reserve the entire optional AGX range as well, even when AGX is disabled.
                    if (!keys.SequenceEqual(new[] { "AG" })) throw new Exception("Changed AGX registration IL.");
                    keys = Enumerable.Range(11, 240).Select(index => "AG" + index).ToArray();
                }
                if (keys.Length == 0)
                {
                    if (type.FullName == "kOS.Binding.MissionSettings" || type.FullName == "kOS.Binding.BindingTimeWarp")
                        registry.DynamicBindings.Add(type.FullName + ":" + called.Name);
                    else throw new Exception("Unresolved binding registration: " + method.FullName);
                }
                if (called.Name != "AddSetter") registry.Getters.AddRange(keys);
                if (called.Name != "AddGetter") registry.Setters.AddRange(keys);
                names.Clear();
            }
        }
    }
    private static Registry Scan(string gameData, string bodyAliases = null)
    {
        var registry = new Registry();
        foreach (var path in Directory.GetFiles(gameData, "*.dll", SearchOption.AllDirectories).OrderBy(value => value, StringComparer.Ordinal))
        {
            AssemblyDefinition assembly;
            try { assembly = AssemblyDefinition.ReadAssembly(path); }
            catch (BadImageFormatException) { continue; }
            using (assembly)
            {
                var relevant = false;
                foreach (var type in Types(assembly.MainModule.Types))
                {
                    foreach (var attribute in type.CustomAttributes.Where(item => item.AttributeType.FullName == "kOS.Safe.Function.FunctionAttribute"))
                    {
                        relevant = true;
                        foreach (var argument in attribute.ConstructorArguments) registry.Functions.AddRange(AttributeNames(argument).Where(name => name.Length > 0));
                    }
                    if (type.CustomAttributes.Any(item => item.AttributeType.FullName == "kOS.Safe.Binding.BindingAttribute"))
                    { relevant = true; ReadBindings(type, registry); }
                    if (type.FullName == "kOS.Suffixed.VesselTarget")
                    {
                        relevant = true;
                        var constructor = type.Methods.Single(method => method.Name == ".cctor");
                        registry.Getters.AddRange(constructor.Body.Instructions.Where(item => item.OpCode == OpCodes.Ldstr).Select(item => (string)item.Operand));
                    }
                }
                if (relevant) registry.Assemblies.Add(Path.GetFullPath(path), Digest(path));
            }
        }
        // Planet packs create additional global body aliases. Read effective config names, not stock assumptions.
        var cache = Path.Combine(gameData, "ModuleManager.ConfigCache");
        if (!File.Exists(cache) && bodyAliases == null)
            throw new Exception("ModuleManager.ConfigCache is required for installed body aliases; public-reference CI must supply an explicit body alias fixture.");
        var stack = new Stack<string>();
        var pending = "";
        foreach (var line in File.Exists(cache) ? File.ReadLines(cache) : Enumerable.Empty<string>())
        {
            var text = line.Trim();
            if (text.Length == 0 || text.StartsWith("//")) continue;
            if (text == "{") { stack.Push(pending); pending = ""; }
            else if (text == "}") stack.Pop();
            else if (!text.Contains("=")) pending = text;
            else if (stack.Count > 0 && stack.Peek() == "Body" && Regex.IsMatch(text, @"^name\s*="))
            {
                var name = text.Substring(text.IndexOf('=') + 1).Trim();
                if (Identifier(name)) registry.Getters.Add(name);
            }
        }
        if (bodyAliases != null)
        {
            var names = Json.Deserialize<string[]>(File.ReadAllText(bodyAliases));
            if (names.Length == 0 || names.Any(name => !Identifier(name))) throw new Exception("Invalid body alias fixture.");
            registry.Getters.AddRange(names);
        }
        registry.Getters = registry.Getters.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToList();
        registry.Setters = registry.Setters.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToList();
        registry.Functions = registry.Functions.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToList();
        registry.DynamicBindings = registry.DynamicBindings.Distinct().ToList();
        if (registry.Functions.Count < 100 || !registry.Getters.Contains("SHIP") || !registry.Getters.Contains("ADDONS"))
            throw new Exception("Installed registry inventory is incomplete.");
        return registry;
    }
    private sealed class Functions : IFunctionManager
    {
        private readonly HashSet<string> _names;
        public Functions(Registry registry) { _names = new HashSet<string>(registry.Functions, StringComparer.OrdinalIgnoreCase); }
        public bool Exists(string name) => _names.Contains(name);
        public void Load() { }
        public void CallFunction(string name) => throw new NotSupportedException("Compilation never executes functions.");
    }
    private sealed class Bindings : IBindingManager
    {
        private readonly HashSet<string> _getters, _setters;
        public Bindings(Registry registry)
        {
            _getters = new HashSet<string>(registry.Getters, StringComparer.OrdinalIgnoreCase);
            _setters = new HashSet<string>(registry.Setters, StringComparer.OrdinalIgnoreCase);
        }
        public bool HasGetter(string name) => _getters.Contains(name);
        public bool HasSetter(string name) => _setters.Contains(name);
        public void Load() { }
        public void AddBoundVariable(string name, BindingGetDlg getter, BindingSetDlg setter) => throw new NotSupportedException();
        public void AddGetter(string name, BindingGetDlg getter) => throw new NotSupportedException();
        public void AddGetter(IEnumerable<string> names, BindingGetDlg getter) => throw new NotSupportedException();
        public void AddSetter(string name, BindingSetDlg setter) => throw new NotSupportedException();
        public void AddSetter(IEnumerable<string> names, BindingSetDlg setter) => throw new NotSupportedException();
        public void MarkVolatile(string name) => throw new NotSupportedException();
        public void PreUpdate() => throw new NotSupportedException();
        public void PostUpdate() => throw new NotSupportedException();
        public void ToggleFlyByWire(string name, bool enabled) => throw new NotSupportedException();
        public void SelectAutopilotMode(string name) => throw new NotSupportedException();
    }
    private static IEnumerable<ParseNode> Nodes(ParseNode node)
    {
        yield return node;
        foreach (var child in node.Nodes) foreach (var nested in Nodes(child)) yield return nested;
    }
    private static void AuditDeclarations(string source, CompilerOptions options)
    {
        var tree = new Parser(new Scanner()).Parse(source);
        Func<string, bool> reserved = name => KeywordPatterns
            .Any(pattern => { var match = pattern.Match(name.ToLowerInvariant()); return match.Success && match.Length == name.Length; });
        if (Nodes(tree).Any(node => node.Token.Type == TokenType.CLOBBERBUILTINS))
            throw new Exception("Script-level CLOBBERBUILTINS directives are not permitted in validated examples.");
        foreach (var node in Nodes(tree).Where(item => item.Token.Type.ToString().StartsWith("declare_") || item.Token.Type == TokenType.for_stmt))
            foreach (var name in node.Nodes.Where(item => item.Token.Type == TokenType.IDENTIFIER).Select(item => item.Token.Text))
            {
                if (node.Token.Type == TokenType.declare_lock_clause &&
                    new[] { "throttle", "steering", "wheelthrottle", "wheelsteering" }.Contains(name.ToLowerInvariant())) continue;
                if (reserved(name) || options.BuiltInFunctionExists(name) || options.BoundGetVariableExists(name) || options.BoundSetVariableExists(name))
                    throw new Exception("Declaration hides an installed function, binding or reserved name: " + name);
            }
        foreach (var statement in Nodes(tree).Where(node => node.Token.Type == TokenType.set_stmt))
            foreach (var destination in statement.Nodes.Where(node => node.Token.Type == TokenType.varidentifier))
            {
                var leaves = Nodes(destination).Where(node => node.Nodes.Count == 0).ToArray();
                if (leaves.Length == 1 && leaves[0].Token.Type == TokenType.IDENTIFIER && reserved(leaves[0].Token.Text))
                    throw new Exception("Assignment uses a reserved name: " + leaves[0].Token.Text);
                // Native compiler checks functions/read-only bindings. Writes to settable system controls are intentional controls.
            }
    }
    private static int Compile(string source, string name, CompilerOptions options)
    {
        AuditDeclarations(source, options);
        return new KSScript().Compile(GlobalPath.FromString("0:/" + name + ".ks"), 1, source, "", options)
            .SelectMany(part => part.MergeSections()).Count();
    }
    public static int Main(string[] arguments)
    {
        try
        {
            if (arguments[0] == "--inventory")
            {
                var registry = Scan(arguments[1], arguments.Length > 3 ? arguments[3] : null);
                File.WriteAllText(arguments[2], Json.Serialize(registry));
                Console.WriteLine("Installed registry: " + registry.Functions.Count + " functions, " + registry.Getters.Count + " getters, " + registry.Setters.Count + " setters; " + registry.BindingTypes.Count + " binding types.");
                return 0;
            }
            var data = Json.Deserialize<Registry>(File.ReadAllText(arguments[0]));
            var options = new CompilerOptions { FuncManager = new Functions(data), BindManager = new Bindings(data), AllowClobberBuiltins = false };
            foreach (var source in new[] { "set R to 1.", "local ShIp is 1.", "parameter CoRe.", "function HeAdInG { return 1. }", "lock Time to 1.", "local SaS is true.", "for ShIp in list() { print 1. }", "local until is 1.", "set UNTIL to 1.", "@clobberbuiltins on. set R to 1." })
            {
                var rejected = false;
                try { Compile(source, "negative", options); } catch { rejected = true; }
                if (!rejected) throw new Exception("Collision negative control unexpectedly compiled: " + source);
            }
            // Supported system controls are assignments, never user variable declarations.
            Compile("set SAS to false. set TARGET to \"\". lock THROTTLE to 0. unlock THROTTLE.", "system-controls", options);
            var results = new List<object>();
            var failed = false;
            var sources = new Dictionary<string, string>();
            foreach (var path in Directory.GetFiles(arguments[1], "*.ks", SearchOption.AllDirectories)) sources.Add(path, File.ReadAllText(path));
            foreach (var path in Directory.GetFiles(arguments[1], "*.md", SearchOption.AllDirectories))
            {
                var index = 0;
                foreach (Match match in Regex.Matches(File.ReadAllText(path), @"(?m)^```(?:ks|kerboscript)\s*\r?\n([\s\S]*?)^```"))
                    sources.Add(path + "#example-" + (++index), match.Groups[1].Value);
            }
            foreach (var source in sources.OrderBy(item => item.Key, StringComparer.Ordinal))
            {
                var path = source.Key;
                try
                {
                    var count = Compile(source.Value, "script-check", options);
                    results.Add(new { path, passed = true, opcodes = count });
                    Console.WriteLine("PASS " + path + " (" + count + " opcodes)");
                }
                catch (Exception exception)
                {
                    failed = true;
                    results.Add(new { path, passed = false, error = exception.Message });
                    Console.WriteLine("FAIL " + path + ": " + exception.Message);
                }
            }
            File.WriteAllText(arguments[2], Json.Serialize(new { allowClobberBuiltins = false, functions = data.Functions.Count,
                getters = data.Getters.Count, setters = data.Setters.Count, negativeControls = 10, supportedControlAssignments = true, scripts = results }));
            return failed ? 1 : 0;
        }
        catch (Exception exception) { Console.WriteLine(exception); return 1; }
    }
}
