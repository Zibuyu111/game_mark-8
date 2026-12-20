using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Mark8Comic.Core.Tests
{
    /// <summary>Mark a static, parameterless method as one test of the Unity-independent core.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class CoreTestAttribute : Attribute
    {
    }

    /// <summary>Minimal reflection-based runner: no NuGet packages, runs under plain `dotnet run`.</summary>
    public static class TestRunner
    {
        public static int Run(Assembly assembly)
        {
            int passed = 0;
            var failures = new List<string>();
            var methods = assembly.GetTypes()
                .OrderBy(t => t.FullName, StringComparer.Ordinal)
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                    .Where(m => m.IsDefined(typeof(CoreTestAttribute), false)))
                .OrderBy(m => m.DeclaringType.FullName + "." + m.Name, StringComparer.Ordinal)
                .ToList();
            foreach (var method in methods)
            {
                string name = method.DeclaringType.Name + "." + method.Name;
                try
                {
                    method.Invoke(null, null);
                    passed++;
                    Console.WriteLine("PASS " + name);
                }
                catch (Exception ex)
                {
                    failures.Add(name);
                    Console.WriteLine("FAIL " + name + " :: " + (ex.InnerException ?? ex).Message);
                }
            }
            Console.WriteLine($"{passed} passed, {failures.Count} failed, {methods.Count} total");
            return failures.Count == 0 ? 0 : 1;
        }
    }
}
