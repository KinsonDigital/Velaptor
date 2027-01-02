// <copyright file="DebugService.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Services;

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

/// <inheritdoc/>
internal class DebugService : IDebugService
{
    /// <inheritdoc/>
    [ExcludeFromCodeCoverage(Justification = $"Cannot test due to direct interaction with the dotnet {nameof(System)}.{nameof(System.Diagnostics)}.{nameof(Debug)} API.")]
    public void WriteLine(string value) => Debug.WriteLine(value);
}
