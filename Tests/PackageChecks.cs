using System;
using System.Linq;
using System.Web.Script.Serialization;
using CKAN;
using CKAN.IO;
using CKAN.Games.KerbalSpaceProgram;
using CKAN.Versioning;
using Mono.Cecil;

public static class PackageChecks
{
    private static int _checks;
    private static void Check(bool condition, string message)
    {
        _checks++;
        if (!condition) throw new InvalidOperationException(message);
    }
    public static void Main(string[] arguments)
    {
        var module = CkanModule.FromFile(arguments[0]);
        Check(module.identifier == "kOS-MechJeb2", "Existing CKAN identifier must be preserved.");
        var files = ModuleInstaller.FindInstallableFiles(module, arguments[1], new KerbalSpaceProgram())
            .Where(file => !file.source.IsDirectory).ToArray();
        const string prefix = "GameData/kOS.MechJeb2.Addon/";
        Check(files.Length > 10 && files.All(file => file.destination.StartsWith(prefix, StringComparison.Ordinal)), "Unexpected CKAN install destinations.");
        Check(files.Count(file => file.destination.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) == 1, "Only the addon's assembly belongs in a release.");
        Check(files.Any(file => file.destination == prefix + "Plugins/kOS.MechJeb2.Addon.dll"), "Plugin install path mismatch.");
        Check(!files.Any(file => file.destination.EndsWith(".ckan", StringComparison.OrdinalIgnoreCase)), "Embedded metadata must stay outside the installed mod directory.");
        var dependencies = module.depends.Cast<ModuleRelationshipDescriptor>().ToDictionary(item => item.name);
        Check(dependencies.Count == 2, "Dependency set mismatch.");
        Check(dependencies["kOS"].WithinBounds(new ModuleVersion("1:1.6.0.1")), "Indexed kOS epoch/version must satisfy the dependency.");
        Check(!dependencies["kOS"].WithinBounds(new ModuleVersion("1:1.6.0.0")), "Older kOS must be rejected.");
        Check(!dependencies["kOS"].WithinBounds(new ModuleVersion("1.6.0.1")), "Missing kOS epoch must not silently match.");
        Check(dependencies["MechJeb2-dev"].WithinBounds(new ModuleVersion("2.16.0.0-2128")), "Validated MechJeb build must match.");
        Check(!dependencies["MechJeb2-dev"].WithinBounds(new ModuleVersion("2.16.0.0-2129")), "Untested MechJeb builds must be rejected.");
        using (var assembly = AssemblyDefinition.ReadAssembly(arguments[2]))
        {
            Check(assembly.Name.Name == "kOS.MechJeb2.Addon" && assembly.Name.Version.ToString() == module.version + ".0", "Assembly identity/version mismatch.");
            Check(string.IsNullOrEmpty(assembly.Name.Culture), "The plugin assembly must have neutral culture.");
            var version = assembly.CustomAttributes.Single(attribute => attribute.AttributeType.Name == "AssemblyFileVersionAttribute");
            Check((string)version.ConstructorArguments[0].Value == module.version + ".0", "File version mismatch.");
            var ksp = assembly.CustomAttributes.Single(attribute => attribute.AttributeType.Name == "KSPAssembly");
            Check((string)ksp.ConstructorArguments[0].Value == "kOS.MechJeb2.Addon", "KSP assembly identity mismatch.");
            var addon = assembly.MainModule.Types.Single(type => type.FullName == "kOS.MechJeb2.Addon.Addon");
            Check(addon.CustomAttributes.Any(attribute => attribute.AttributeType.Name == "kOSAddonAttribute" &&
                (string)attribute.ConstructorArguments[0].Value == "MJ"), "Stable MJ addon registration must be preserved.");
        }
        Console.WriteLine(new JavaScriptSerializer().Serialize(new { passed = true, checks = _checks,
            native_ckan_parser = true, native_ckan_install_mapping = true, dependency_epoch_and_exact_versions = true,
            installed_file_count = files.Length, destinations = files.Select(file => file.destination).OrderBy(name => name).ToArray() }));
    }
}
