using System;
using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>
    /// Inspector-assignable reference to "anything that implements T". Use it as
    /// <c>[SerializeField] private InterfaceReference&lt;IDamageable&gt; _target;</c>.
    /// The Editor drawer rejects objects that do not implement T; <see cref="Value"/> re-checks at runtime.
    /// </summary>
    [Serializable]
    public sealed class InterfaceReference<T> : InterfaceReferenceBase where T : class
    {
        public override Type InterfaceType => typeof(T);

        /// <summary>True when something is assigned and still alive.</summary>
        public bool HasValue => Value != null;

        /// <summary>
        /// The assigned object as T, or null when empty, destroyed or not a T. If a GameObject was assigned
        /// the component is searched on every call, so prefer assigning the component itself.
        /// </summary>
        public T Value
        {
            get
            {
                UnityEngine.Object target = Target;
                if (target == null)
                {
                    return null;
                }

                if (target is T typed)
                {
                    return typed;
                }

                if (target is GameObject gameObject && gameObject.TryGetComponent<T>(out T component))
                {
                    return component;
                }

                return null;
            }
        }

        public bool TryGetValue(out T value)
        {
            value = Value;
            return value != null;
        }
    }
}
