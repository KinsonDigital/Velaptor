// <copyright file="IDebugService.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Services;

using System.Diagnostics;

/// <summary>
/// Provides various debug related methods and utilities.
/// </summary>
internal interface IDebugService
{
    /// <inheritdoc cref="Debug.WriteLine(string?)"/>
    void WriteLine(string value);
}
