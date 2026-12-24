using BenchmarkDotNet.Running;
using RxStateMachine.Benchmarks;

BenchmarkSwitcher.FromAssembly(typeof(TransitionBenchmarks).Assembly).Run(args);
