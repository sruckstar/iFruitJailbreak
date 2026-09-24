using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Mono.Cecil;

// Two checks for the iFruitAddon2 compatibility layer:
//
//   contract <shim.dll> <original.dll>...
//     Every type and every public/protected member of each original must
//     exist in the shim with the same signature (metadata comparison, nothing
//     is loaded). Types without a single visible member are reported as
//     notes: no compiled mod can reference anything on them.
//
//   bind <consumer.dll> <probe dir>...
//     Loads a mod compiled against the ORIGINAL, resolves its references from
//     the probe dirs (put the shim there, not the original), and JIT-compiles
//     every method. A member the shim lacks throws MissingMethodException /
//     MissingFieldException / TypeLoadException here, exactly as it would in
//     the game when the mod's script starts.
//
// Exit code = number of problems.
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length >= 3 && args[0] == "contract")
            return Contract(args[1], args.Skip(2).ToArray());

        if (args.Length >= 3 && args[0] == "bind")
            return Bind(args[1], args.Skip(2).ToArray());

        Console.Error.WriteLine("usage: contract <shim.dll> <original.dll>... | bind <consumer.dll> <probe dir>...");
        return -1;
    }

    // ----------------------------------------------------------------------
    // contract
    // ----------------------------------------------------------------------

    // Differences that cannot be closed in C#, reported as KNOWN instead of
    // FAIL. Keep the reason next to each entry.
    private static readonly Dictionary<string, string> KnownGaps = new Dictionary<string, string>
    {
        // 2.0.0 only: Handle was a STATIC property; 2.0.1 made it an instance
        // one. C# cannot declare both on one type, and the instance one is
        // what every later release (and every mod built on them) uses.
        ["static System.Int32 iFruitAddon2.CustomiFruit::get_Handle(): static-ness differs"] =
            "2.0.0 had a static CustomiFruit.Handle",
    };

    private static int Contract(string shimPath, string[] originals)
    {
        ModuleDefinition shim = ModuleDefinition.ReadModule(shimPath);
        Dictionary<string, TypeDefinition> shimTypes = shim.GetTypes().ToDictionary(t => t.FullName);

        int problems = 0;

        foreach (string originalPath in originals)
        {
            ModuleDefinition original = ModuleDefinition.ReadModule(originalPath);
            Console.WriteLine("== " + originalPath + "  (" + original.Assembly.Name.Version + ")");

            int members = 0;
            var found = new List<string>();

            foreach (TypeDefinition type in original.GetTypes().Where(IsVisible))
            {
                List<IMemberDefinition> visible = VisibleMembers(type).ToList();
                members += visible.Count;

                TypeDefinition twin;
                if (!shimTypes.TryGetValue(type.FullName, out twin) || !IsVisible(twin))
                {
                    if (visible.Count == 0)
                        Console.WriteLine("   note: type " + type.FullName + " is absent, but has no visible members");
                    else
                        found.Add("missing type " + type.FullName);
                    continue;
                }

                found.AddRange(CompareType(type, twin));

                foreach (IMemberDefinition member in visible)
                {
                    string problem = CompareMember(member, twin);
                    if (problem != null)
                        found.Add(problem);
                }
            }

            foreach (string line in found.Where(l => KnownGaps.ContainsKey(l)))
                Console.WriteLine("   KNOWN " + line + "  (" + KnownGaps[line] + ")");
            found.RemoveAll(l => KnownGaps.ContainsKey(l));

            foreach (string line in found)
                Console.WriteLine("   FAIL " + line);

            Console.WriteLine("   " + members + " visible members checked, " + found.Count + " problem(s)");
            problems += found.Count;
        }

        return problems;
    }

    private static bool IsVisible(TypeDefinition type)
    {
        if (type.IsNested)
            return (type.IsNestedPublic || type.IsNestedFamily || type.IsNestedFamilyOrAssembly) && IsVisible(type.DeclaringType);
        return type.IsPublic;
    }

    private static bool IsVisible(MethodDefinition m)
    {
        return m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
    }

    private static bool IsVisible(FieldDefinition f)
    {
        return f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly;
    }

    private static IEnumerable<IMemberDefinition> VisibleMembers(TypeDefinition type)
    {
        foreach (MethodDefinition m in type.Methods.Where(IsVisible))
            yield return m;
        foreach (FieldDefinition f in type.Fields.Where(IsVisible))
            yield return f;
    }

    private static IEnumerable<string> CompareType(TypeDefinition a, TypeDefinition b)
    {
        string name = a.FullName;

        if (Kind(a) != Kind(b))
            yield return name + ": is a " + Kind(a) + ", shim has a " + Kind(b);

        if ((a.BaseType?.FullName) != (b.BaseType?.FullName))
            yield return name + ": base type " + a.BaseType?.FullName + ", shim has " + b.BaseType?.FullName;

        // A mod may derive from anything the original left open.
        if (!a.IsSealed && b.IsSealed)
            yield return name + ": sealed in the shim, open in the original";

        if (!a.IsAbstract && b.IsAbstract)
            yield return name + ": abstract in the shim, concrete in the original";
    }

    private static string Kind(TypeDefinition t)
    {
        if (t.IsEnum) return "enum";
        if (t.IsInterface) return "interface";
        if (t.IsValueType) return "struct";
        if (t.BaseType != null && t.BaseType.FullName == "System.MulticastDelegate") return "delegate";
        return "class";
    }

    private static string CompareMember(IMemberDefinition member, TypeDefinition shimType)
    {
        var method = member as MethodDefinition;
        if (method != null)
        {
            MethodDefinition twin = shimType.Methods.FirstOrDefault(m => m.FullName == method.FullName);
            if (twin == null || !IsVisible(twin))
                return "missing method " + Describe(method);

            if (twin.IsStatic != method.IsStatic)
                return Describe(method) + ": static-ness differs";

            if (method.IsPublic && !twin.IsPublic)
                return Describe(method) + ": public in the original, not in the shim";

            // A mod may override what the original left virtual.
            if (method.IsVirtual && !method.IsFinal && (!twin.IsVirtual || twin.IsFinal))
                return Describe(method) + ": overridable in the original, not in the shim";

            return null;
        }

        var field = (FieldDefinition)member;
        FieldDefinition fieldTwin = shimType.Fields.FirstOrDefault(f => f.Name == field.Name);

        if (fieldTwin == null || !IsVisible(fieldTwin))
            return "missing field " + field.FullName;

        if (fieldTwin.FieldType.FullName != field.FieldType.FullName || fieldTwin.IsStatic != field.IsStatic)
            return field.FullName + ": shim has " + fieldTwin.FullName + (fieldTwin.IsStatic ? " (static)" : "");

        // Enum values and other constants are baked into the mod at compile
        // time, so a different value is a silent behaviour change.
        if (field.HasConstant && !Equals(field.Constant, fieldTwin.Constant))
            return field.FullName + " = " + field.Constant + ", shim has " + fieldTwin.Constant;

        if (field.IsInitOnly != fieldTwin.IsInitOnly)
            return field.FullName + ": readonly-ness differs";

        return null;
    }

    private static string Describe(MethodDefinition m)
    {
        return (m.IsStatic ? "static " : "") + m.FullName;
    }

    // ----------------------------------------------------------------------
    // bind
    // ----------------------------------------------------------------------

    private static int Bind(string consumerPath, string[] probeDirs)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, e) =>
        {
            string name = new AssemblyName(e.Name).Name;
            foreach (string dir in probeDirs)
            {
                string candidate = Path.Combine(dir, name + ".dll");
                if (File.Exists(candidate))
                    return Assembly.LoadFrom(candidate);
            }
            return null;
        };

        Assembly consumer = Assembly.LoadFrom(consumerPath);
        Console.WriteLine("== bind " + consumer.GetName().Name);

        foreach (AssemblyName reference in consumer.GetReferencedAssemblies())
        {
            try
            {
                Assembly resolved = Assembly.Load(reference);
                Console.WriteLine("   " + reference.Name + " " + reference.Version + " -> " + resolved.GetName().Version + "  " + resolved.Location);
            }
            catch (Exception ex)
            {
                Console.WriteLine("   " + reference.Name + " " + reference.Version + " -> UNRESOLVED (" + ex.GetType().Name + ")");
            }
        }

        int problems = 0;
        int compiled = 0;

        Type[] types;
        try
        {
            types = consumer.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            foreach (Exception inner in ex.LoaderExceptions)
                Console.WriteLine("   FAIL type load: " + inner.Message);
            return ex.LoaderExceptions.Length;
        }

        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic |
                                 BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        foreach (Type type in types)
        {
            IEnumerable<MethodBase> methods = type.GetMethods(all).Cast<MethodBase>()
                .Concat(type.GetConstructors(all));

            foreach (MethodBase method in methods)
            {
                if (method.IsAbstract || method.ContainsGenericParameters || method.GetMethodBody() == null)
                    continue;

                try
                {
                    RuntimeHelpers.PrepareMethod(method.MethodHandle);
                    compiled++;
                }
                catch (Exception ex)
                {
                    problems++;
                    Console.WriteLine("   FAIL " + type.FullName + "." + method.Name + ": " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        Console.WriteLine("   " + compiled + " methods JIT-compiled, " + problems + " problem(s)");
        return problems;
    }
}
