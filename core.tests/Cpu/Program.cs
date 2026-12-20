using System;
using System.Reflection;

namespace Mark8Comic.Core.Tests
{
    internal static class Program
    {
        private static int Main()
        {
            return TestRunner.Run(Assembly.GetExecutingAssembly());
        }
    }
}
