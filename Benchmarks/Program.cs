using BenchmarkDotNet.Running;
using System.Linq;

namespace Benchmarks
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            var switcher = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly);
            var summaries = switcher.Run(args.Length == 0 ? ["--filter", "*"] : args);
            return summaries.Any(summary => summary.HasCriticalValidationErrors || summary.Reports.Any(report => !report.Success)) ? 1 : 0;
        }
    }
}
