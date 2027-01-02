// <copyright file="KeyboardState.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

#pragma warning disable SA1642 // This warning shows it should be described as a class but it is a struct
namespace Velaptor.Input;

using System;
using System.Linq;
using System.Numerics;
using ExtensionMethods;

/// <summary>
/// Represents the state of a keyboard device.
/// </summary>
public record struct KeyboardState
{
    private const int BitsPerMask = 64;

    // Key list, indexed 0..109. Built from every non-negative KeyCode value.
    private static readonly KeyCode[] IndexedKeys;

    // Maps a raw KeyCode value (0..348) to its bit index (0..109), or -1 for gaps/unknown values.
    private static readonly short[] KeyIndex;

    // Holds the states of the first 64 keys in IndexedKeys (indices 0-63).
    // Bit 0 is index 0, bit 1 is index 1, and so on. A set bit means the key is down;
    // a clear bit means the key is up.
    private ulong mask0;

    // Holds the states of the remaining keys in IndexedKeys (indices 64-127, currently 64-109).
    // Bit 0 is index 64, bit 1 is index 65, and so on. A set bit means the key is down;
    // a clear bit means the key is up.
    private ulong mask1;

    /// <summary>
    /// Initializes the shared lookup tables that map each <see cref="KeyCode"/> to its bit position.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Runs once, the first time <see cref="KeyboardState"/> is used. Every <see cref="KeyboardState"/>
    /// value shares the same two tables; the key states themselves live in each value's two 64-bit masks.
    /// </para>
    /// <para>
    /// Two tables are built:
    /// </para>
    /// <list type="bullet">
    ///     <item>
    ///         <description>
    ///         <c>IndexedKeys</c> holds every non-negative <see cref="KeyCode"/> value in order, so each key
    ///         gets a dense index from 0 to 109. This turns a bit position back into a key in
    ///         <see cref="GetDownKeys"/>.
    ///         </description>
    ///     </item>
    ///     <item>
    ///         <description>
    ///         <c>KeyIndex</c> maps a raw <see cref="KeyCode"/> value (0 to 348) to its dense index, or -1
    ///         for gaps and values that are not defined keys. This lets <see cref="IsKeyDown"/> and
    ///         <see cref="SetKeyState"/> find the right bit without a dictionary lookup.
    ///         </description>
    ///     </item>
    /// </list>
    /// <para>
    /// Dense indices are needed because the raw <see cref="KeyCode"/> values have gaps and go up to 348,
    /// which does not fit in the two 64-bit masks. <see cref="KeyCode.Unknown"/> (-1) is left out, so it
    /// can never be set as down. A new <see cref="KeyboardState"/> starts with both masks at zero, meaning
    /// every key is up.
    /// </para>
    /// </remarks>
    static KeyboardState()
    {
        IndexedKeys = [.. Enum.GetValues<KeyCode>().Where(key => (int)key >= 0)];

        var maxKeyValue = IndexedKeys.Max(key => (int)key);
        KeyIndex = new short[maxKeyValue + 1];
        Array.Fill(KeyIndex, (short)-1);

        for (var i = 0; i < IndexedKeys.Length; i++)
        {
            KeyIndex[(int)IndexedKeys[i]] = (short)i;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the right shift key is in the down position.
    /// </summary>
    /// <returns><c>true</c> if the right shift key is down.</returns>
    public readonly bool IsRightShiftKeyDown() => IsKeyDown(KeyCode.RightShift);

    /// <summary>
    /// Gets a value indicating whether the left shift key is in the down position.
    /// </summary>
    /// <returns><c>true</c> if the left shift key is down.</returns>
    public readonly bool IsLeftShiftKeyDown() => IsKeyDown(KeyCode.LeftShift);

    /// <summary>
    /// Gets a value indicating whether the left control key is in the down position.
    /// </summary>
    /// <returns><c>true</c> if the left control key is down.</returns>
    public readonly bool IsLeftCtrlKeyDown() => IsKeyDown(KeyCode.LeftControl);

    /// <summary>
    /// Gets a value indicating whether the right control key is in the down position.
    /// </summary>
    /// <returns><c>true</c> if the right control key is down.</returns>
    public readonly bool IsRightCtrlKeyDown() => IsKeyDown(KeyCode.RightControl);

    /// <summary>
    /// Gets a value indicating whether the left alt key is in the down position.
    /// </summary>
    /// <returns><c>true</c> if the left alt key is down.</returns>
    public readonly bool IsLeftAltKeyDown() => IsKeyDown(KeyCode.LeftAlt);

    /// <summary>
    /// Gets a value indicating whether the right alt key is in the down position.
    /// </summary>
    /// <returns><c>true</c> if the right alt key is down.</returns>
    public readonly bool IsRightAltKeyDown() => IsKeyDown(KeyCode.RightAlt);

    /// <summary>
    /// Returns all the keys that are in the down position.
    /// </summary>
    /// <returns>A list of the keys that are currently in the down position.</returns>
    public readonly Span<KeyCode> GetDownKeys()
    {
        var downCount = BitOperations.PopCount(this.mask0) + BitOperations.PopCount(this.mask1);

        if (downCount == 0)
        {
            return [];
        }

        var result = new KeyCode[downCount];
        var writeIndex = 0;

        CopyDownKeys(this.mask0, 0, result, ref writeIndex);
        CopyDownKeys(this.mask1, BitsPerMask, result, ref writeIndex);

        return result;
    }

    /// <summary>
    /// Returns a value indicating whether the given <paramref name="key"/> is in the down position.
    /// </summary>
    /// <param name="key">The key to check.</param>
    /// <returns><c>true</c> if the given <paramref name="key"/> is in the down position.</returns>
    public readonly bool IsKeyDown(KeyCode key) =>
        TryGetKeyIndex(key, out var index) && IsBitSet(index);

    /// <summary>
    /// Returns a value indicating whether the given <paramref name="key"/> is in the up position.
    /// </summary>
    /// <param name="key">The key to check.</param>
    /// <returns><c>true</c> if the given <paramref name="key"/> is in the up position.</returns>
    public readonly bool IsKeyUp(KeyCode key) => !IsKeyDown(key);

    /// <summary>
    /// Returns a value indicating whether any of the standard number keys,
    /// above the letter keys, are in the down position.
    /// </summary>
    /// <returns><c>true</c> if any of the standard number keys are in the down position.</returns>
    public readonly bool AnyStandardNumberKeysDown()
    {
        // Check all of the standard number keys
        foreach (var key in KeyboardKeyGroups.GetStandardNumberKeys())
        {
            if (IsKeyDown(key))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns a value indicating whether any of the num pad number keys
    /// are in the down position.
    /// </summary>
    /// <returns><c>true</c> if any of the num pad number keys are in the down position.</returns>
    public readonly bool AnyNumPadNumberKeysDown()
    {
        // Check all of the num pad number keys
        foreach (var key in KeyboardKeyGroups.GetNumPadNumberKeys())
        {
            if (IsKeyDown(key))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Returns a value indicating whether any of the shift keys are in the down position.
    /// </summary>
    /// <returns><c>true</c> if any of the shift keys are down.</returns>
    public readonly bool AnyShiftKeysDown() => IsKeyDown(KeyCode.LeftShift) || IsKeyDown(KeyCode.RightShift);

    /// <summary>
    /// Returns a value indicating whether any of the control keys are in the down position.
    /// </summary>
    /// <returns><c>true</c> if any of the control keys are down.</returns>
    public readonly bool AnyCtrlKeysDown() => IsKeyDown(KeyCode.LeftControl) || IsKeyDown(KeyCode.RightControl);

    /// <summary>
    /// Returns a value indicating whether any of the alt keys are in the down position.
    /// </summary>
    /// <returns><c>true</c> if any of the alt keys are down.</returns>
    public readonly bool AnyAltKeysDown() => IsKeyDown(KeyCode.LeftAlt) || IsKeyDown(KeyCode.RightAlt);

    /// <summary>
    /// Returns the character equivalent of the given key if it is
    /// a letter, number or symbol key.  The value of 0 will be returned
    /// if the key is not a letter, number or symbol.
    /// </summary>
    /// <param name="key">The key to check.</param>
    /// <returns>The character that matches the given key.</returns>
    public readonly char KeyToChar(KeyCode key) => key.ToChar(AnyShiftKeysDown());

    /// <summary>
    /// Sets the state of the given <paramref name="key"/> to the given <paramref name="state"/> value.
    /// </summary>
    /// <param name="key">The key to set the state to.</param>
    /// <param name="state">The state of the key.</param>
    public void SetKeyState(KeyCode key, bool state)
    {
        if (TryGetKeyIndex(key, out var index))
        {
            SetBit(index, state);
        }
    }

    /// <summary>
    /// Looks up the bit index for the given <paramref name="key"/>.
    /// </summary>
    /// <param name="key">The key to look up.</param>
    /// <param name="index">The index if found; otherwise -1.</param>
    /// <returns><c>true</c> if the key has a valid index.</returns>
    internal static bool TryGetKeyIndex(KeyCode key, out int index)
    {
        var rawValue = (int)key;

        if (rawValue < 0 || rawValue >= KeyIndex.Length)
        {
            index = -1;

            return false;
        }

        index = KeyIndex[rawValue];

        return index >= 0;
    }

    /// <summary>
    /// Copies the keys that are set in the given <paramref name="mask"/> into the result buffer.
    /// </summary>
    /// <param name="mask">The 64-bit mask to read.</param>
    /// <param name="baseIndex">The index of bit 0 in this mask.</param>
    /// <param name="result">The buffer receiving the down keys.</param>
    /// <param name="writeIndex">The next free position in the buffer.</param>
    private static void CopyDownKeys(ulong mask, int baseIndex, KeyCode[] result, ref int writeIndex)
    {
        while (mask != 0)
        {
            var bit = BitOperations.TrailingZeroCount(mask);
            result[writeIndex++] = IndexedKeys[baseIndex + bit];
            mask &= mask - 1; // Clears the lowest set bit
        }
    }

    /// <summary>
    /// Returns a value indicating whether the bit at the given <paramref name="index"/> is set.
    /// </summary>
    /// <param name="index">The key index.</param>
    /// <returns><c>true</c> if the key is down.</returns>
    private readonly bool IsBitSet(int index)
    {
        if (index < BitsPerMask)
        {
            return (this.mask0 & (1UL << index)) != 0;
        }

        return (this.mask1 & (1UL << (index - BitsPerMask))) != 0;
    }

    /// <summary>
    /// Sets or clears the bit at the given <paramref name="index"/>.
    /// </summary>
    /// <param name="index">The key index.</param>
    /// <param name="state">True to set the bit; false to clear it.</param>
    private void SetBit(int index, bool state)
    {
        if (index < BitsPerMask)
        {
            var bit = 1UL << index;
            this.mask0 = state ? this.mask0 | bit : this.mask0 & ~bit;

            return;
        }

        var upperBit = 1UL << (index - BitsPerMask);
        this.mask1 = state ? this.mask1 | upperBit : this.mask1 & ~upperBit;
    }
}
