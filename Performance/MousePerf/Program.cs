// <copyright file="Program.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

// ReSharper disable UnusedVariable
// ReSharper disable RedundantUsingDirective
#pragma warning disable IDE0079 // Remove unnecessary suppression
#pragma warning disable S1481 // Remove the unused local variable
#pragma warning disable SA1200
#pragma warning disable IDE0005
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;
using MousePerf;

var config = DefaultConfig.Instance.WithOptions(ConfigOptions.DisableOptimizationsValidator);

#if DEBUG

var benchmarks = new MouseBenchmarks();

#elif RELEASE

var results = BenchmarkRunner.Run<MouseBenchmarks>(config);
Console.WriteLine(results);

#endif

Console.ReadLine();
