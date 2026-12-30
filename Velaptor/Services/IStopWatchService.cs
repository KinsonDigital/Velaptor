// <copyright file="IStopWatchService.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Services;

using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

/// <inheritdoc cref="Stopwatch"/>
internal interface IStopWatchService
{
    /// <inheritdoc cref="Stopwatch.Frequency"/>
    [ExcludeFromCodeCoverage(Justification = "Cannot test stopwatch property.")]
    long Frequency => Stopwatch.Frequency;

    /// <inheritdoc cref="Stopwatch.Elapsed"/>
    TimeSpan Elapsed { get; }

    /// <inheritdoc cref="Stopwatch.GetTimestamp"/>
    long GetTimestamp();

    /// <inheritdoc cref="Stopwatch.Restart"/>
    void Restart();
}
