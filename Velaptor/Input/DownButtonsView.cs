// <copyright file="DownButtonsView.cs" company="KinsonDigital">
// Copyright (c) KinsonDigital. All rights reserved.
// </copyright>

namespace Velaptor.Input;

using System.Numerics;

/// <summary>
/// The buttons that are in the down position, read out of a button mask while it is being looped
/// over.
/// </summary>
public readonly ref struct DownButtonsView
{
    private readonly uint mask;

    /// <summary>
    /// Initializes a new instance of the <see cref="DownButtonsView"/> struct.
    /// </summary>
    /// <param name="mask">The button mask to read the down buttons from.</param>
    internal DownButtonsView(uint mask) => this.mask = mask;

    /// <summary>
    /// Gets the number of buttons that are down.
    /// </summary>
    public readonly int Length => BitOperations.PopCount(this.mask);

    /// <summary>
    /// Gets the object that walks the down buttons one at a time.
    /// </summary>
    /// <returns>The enumerator for the buttons that are down.</returns>
    public readonly Enumerator GetEnumerator() => new(this.mask);

    /// <summary>
    /// Walks the set bits of a button mask, producing one <see cref="ControllerButton"/> per call to
    /// <see cref="MoveNext"/>.
    /// </summary>
    public ref struct Enumerator
    {
        private uint remaining;
        private ControllerButton current;

        /// <summary>
        /// Initializes a new instance of the <see cref="Enumerator"/> struct.
        /// </summary>
        /// <param name="mask">The button mask to walk.</param>
        internal Enumerator(uint mask)
        {
            this.remaining = mask;
            this.current = default;
        }

        /// <summary>
        /// Gets the button produced by the last successful call to <see cref="MoveNext"/>.
        /// </summary>
        public readonly ControllerButton Current => this.current;

        /// <summary>
        /// Moves to the next button that is down.
        /// </summary>
        /// <returns>
        /// <c>true</c> if another button is down; <c>false</c> once every down button has been
        /// visited.
        /// </returns>
        public bool MoveNext()
        {
            if (this.remaining == 0u)
            {
                return false;
            }

            this.current = (ControllerButton)BitOperations.TrailingZeroCount(this.remaining);

            // Clear the lowest set bit so the next call finds the button after this one.
            this.remaining &= this.remaining - 1u;

            return true;
        }
    }
}
