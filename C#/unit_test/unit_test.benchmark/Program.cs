using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;

namespace CGDK.Benchmark
{
	// ----------------------------------------------------------------------------
	// dotnet run -c Release -f net8.0 -- --filter *              : all benchmarks, ShortRun on .NET 8 and .NET 10
	// dotnet run -c Release -f net8.0 -- --filter *Collection*   : one class
	// dotnet run -c Release -f net8.0 -- --list flat             : list benchmarks
	// options : any BenchmarkDotNet command line option. '--job' or '--runtimes' replace the default jobs below.
	//
	// Each benchmark runs in its own process (BenchmarkDotNet default toolchain), so the order of the cases
	// does not change the JIT state of another case.
	// ----------------------------------------------------------------------------
	public static class Program
	{
		public static void Main(string[] _args)
		{
			IConfig config = DefaultConfig.Instance;

			var has_job = _args.Any(x => x is "--job" or "-j" or "--runtimes" or "-r" or "--inProcess" or "-i");
			if (!has_job)
			{
				config = config
					.AddJob(Job.ShortRun.WithRuntime(CoreRuntime.Core80).WithId(".NET 8"))
					.AddJob(Job.ShortRun.WithRuntime(CoreRuntime.Core10_0).WithId(".NET 10"));
			}

			BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(_args, config);
		}
	}
}
