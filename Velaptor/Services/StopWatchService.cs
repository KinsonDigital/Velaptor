// <copyright file="StopWatchService.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Services;

using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// <inheritdoc/>
/// </summary>
/// <remarks>
///     This is just a thin wrapper around the dotnet <see cref="Stopwatch"/> type.
///     <br/>
///     This is primarily used for unit testing purposes.
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "Thin wrapper around the Stopwatch class.")]
internal class StopWatchService : IStopWatchService
{
    private readonly Stopwatch stopWatch = new();

    /// <inheritdoc />
    public long Frequency => Stopwatch.Frequency;

    /// <inheritdoc />
    TimeSpan IStopWatchService.Elapsed => this.stopWatch.Elapsed;

    /// <inheritdoc/>
    public long GetTimestamp() => Stopwatch.GetTimestamp();

    /// <inheritdoc/>
    public void Restart() => this.stopWatch.Restart();
}
