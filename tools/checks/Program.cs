using System;
using System.Collections.Generic;
using System.Reflection;

namespace UiKitChecks
{
    /// <summary>Console runner for the shared UI kit checks. Discovers every static class named *Checks with a public static Run().</summary>
    internal static class Program
    {
        private const string RunMethod = "Run";

        [STAThread]
        private static int Main(string[] args)
        {
            var checks = FindChecks();
            int failures = 0;

            foreach (var type in checks)
            {
                var run = type.GetMethod(RunMethod, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                try
                {
                    run.Invoke(null, null);
                    Console.WriteLine(type.Name + ": ok");
                }
                catch (TargetInvocationException ex)
                {
                    Exception inner = ex.InnerException ?? ex;
                    Console.WriteLine(type.Name + ": FAILED - " + inner.Message);
                    failures++;
                }
            }

            if (failures > 0)
            {
                Console.WriteLine("UI kit checks failed: " + failures + " check class(es).");
                return 1;
            }

            Console.WriteLine("UI kit checks passed");
            return 0;
        }

        private static List<Type> FindChecks()
        {
            var found = new List<Type>();
            foreach (var type in typeof(Program).Assembly.GetTypes())
            {
                bool isStatic = type.IsClass && type.IsAbstract && type.IsSealed;
                if (!isStatic || !type.Name.EndsWith("Checks", StringComparison.Ordinal))
                {
                    continue;
                }

                if (type.GetMethod(RunMethod, BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null) != null)
                {
                    found.Add(type);
                }
            }

            found.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            return found;
        }
    }
}
