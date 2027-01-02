// <copyright file="EnumCache.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

using System;
using Velaptor;

/// <summary>
/// Holds a cache of enums from type <typeparamref name="T"/> to be used
/// in a performant manner later.
/// </summary>
/// <typeparam name="T">The enum type of the enum values to cache.</typeparam>
internal static class EnumCache<T>
    where T : struct, Enum
{
    static EnumCache()
    {
        ulong mask = 0;

        foreach (T val in Enum.GetValues<T>())
        {
            mask |= val.ToUInt64();
        }

        AllEnumsMask = mask;
    }

    /// <summary>
    /// Gets the mask of cached enum values.
    /// </summary>
    public static ulong AllEnumsMask { get; }
}
