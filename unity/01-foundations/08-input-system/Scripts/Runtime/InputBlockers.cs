using System;
using System.Collections.Generic;

namespace Code101.Inputs
{
    /// <summary>
    /// Named reasons that block gameplay input, such as a scene load or a cutscene. Input is blocked while at least
    /// one reason is active. A reason counts once: blocking it twice and unblocking it once leaves it unblocked.
    /// </summary>
    public sealed class InputBlockers
    {
        private readonly List<string> _reasons = new();

        /// <summary>Raised when <see cref="IsBlocked"/> flips. The argument is the new value.</summary>
        public event Action<bool> Changed;

        /// <summary>True while any reason is active.</summary>
        public bool IsBlocked => _reasons.Count > 0;

        /// <summary>The active reasons, in the order they were added.</summary>
        public IReadOnlyList<string> Reasons => _reasons;

        /// <summary>Adds a reason. Returns false if that reason was already active.</summary>
        public bool Block(string reason)
        {
            if (string.IsNullOrEmpty(reason))
            {
                throw new ArgumentException("A reason is required.", nameof(reason));
            }

            if (IndexOf(reason) >= 0)
            {
                return false;
            }

            bool wasBlocked = IsBlocked;
            _reasons.Add(reason);
            if (!wasBlocked)
            {
                Changed?.Invoke(true);
            }

            return true;
        }

        /// <summary>Removes a reason. Returns false if that reason was not active.</summary>
        public bool Unblock(string reason)
        {
            int index = string.IsNullOrEmpty(reason) ? -1 : IndexOf(reason);
            if (index < 0)
            {
                return false;
            }

            _reasons.RemoveAt(index);
            if (!IsBlocked)
            {
                Changed?.Invoke(false);
            }

            return true;
        }

        /// <summary>True when this exact reason is active.</summary>
        public bool IsBlockedBy(string reason)
        {
            return !string.IsNullOrEmpty(reason) && IndexOf(reason) >= 0;
        }

        /// <summary>Removes every reason.</summary>
        public void Clear()
        {
            if (!IsBlocked)
            {
                return;
            }

            _reasons.Clear();
            Changed?.Invoke(false);
        }

        private int IndexOf(string reason)
        {
            for (int i = 0; i < _reasons.Count; i++)
            {
                if (string.Equals(_reasons[i], reason, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
