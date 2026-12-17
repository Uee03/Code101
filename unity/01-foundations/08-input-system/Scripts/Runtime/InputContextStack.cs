using System;
using System.Collections.Generic;

namespace Code101.Inputs
{
    /// <summary>
    /// A stack of named input contexts such as Gameplay, Menu and Dialogue. The top of the stack is the only
    /// context that should receive input. The bottom (base) context can never be popped.
    /// </summary>
    public sealed class InputContextStack
    {
        /// <summary>Context for normal play.</summary>
        public const string GameplayContext = "Gameplay";

        /// <summary>Context for a pause or options menu.</summary>
        public const string MenuContext = "Menu";

        /// <summary>Context for a conversation or tutorial prompt.</summary>
        public const string DialogueContext = "Dialogue";

        private readonly List<string> _contexts = new();

        /// <summary>Creates the stack with its base context, which stays at the bottom for good.</summary>
        public InputContextStack(string baseContext = GameplayContext)
        {
            if (string.IsNullOrEmpty(baseContext))
            {
                throw new ArgumentException("A base context is required.", nameof(baseContext));
            }

            _contexts.Add(baseContext);
        }

        /// <summary>Raised after the top context changed, with the previous and the new top.</summary>
        public event Action<string, string> Changed;

        /// <summary>The context that receives input now.</summary>
        public string Current => _contexts[_contexts.Count - 1];

        /// <summary>The bottom context.</summary>
        public string BaseContext => _contexts[0];

        /// <summary>The stack from bottom to top.</summary>
        public IReadOnlyList<string> Contexts => _contexts;

        /// <summary>Makes <paramref name="context"/> the top. Returns false and does nothing if it already is.</summary>
        public bool Push(string context)
        {
            if (string.IsNullOrEmpty(context))
            {
                throw new ArgumentException("A context name is required.", nameof(context));
            }

            string previous = Current;
            if (string.Equals(previous, context, StringComparison.Ordinal))
            {
                return false;
            }

            _contexts.Add(context);
            Changed?.Invoke(previous, context);
            return true;
        }

        /// <summary>Removes the top context. Returns false and keeps the base when only the base is left.</summary>
        public bool Pop()
        {
            if (_contexts.Count <= 1)
            {
                return false;
            }

            string previous = Current;
            _contexts.RemoveAt(_contexts.Count - 1);
            if (!string.Equals(previous, Current, StringComparison.Ordinal))
            {
                Changed?.Invoke(previous, Current);
            }

            return true;
        }

        /// <summary>Drops everything above the base, for example when a level unloads.</summary>
        public void Reset()
        {
            string previous = Current;
            _contexts.RemoveRange(1, _contexts.Count - 1);
            if (!string.Equals(previous, Current, StringComparison.Ordinal))
            {
                Changed?.Invoke(previous, Current);
            }
        }
    }
}
