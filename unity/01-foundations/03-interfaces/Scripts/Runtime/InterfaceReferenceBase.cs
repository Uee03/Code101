using System;
using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>
    /// Non-generic base that holds the serialized field, so one editor drawer can handle every
    /// <see cref="InterfaceReference{T}"/>. Unity does not serialize fields typed as an interface, so the Inspector
    /// stores a UnityEngine.Object and the interface is checked when the value is assigned and read.
    /// </summary>
    [Serializable]
    public abstract class InterfaceReferenceBase
    {
        /// <summary>Name of the serialized field. Editor code finds the property by this name.</summary>
        public const string TargetFieldName = "_target";

        [SerializeField] private UnityEngine.Object _target;

        /// <summary>The raw stored object: a Component that implements the interface, or a GameObject that has one.</summary>
        public UnityEngine.Object Target => _target;

        /// <summary>The interface the stored object must provide.</summary>
        public abstract Type InterfaceType { get; }

        /// <summary>
        /// Returns <paramref name="candidate"/> when it implements <paramref name="interfaceType"/>; for a GameObject
        /// returns the first component that does; otherwise null.
        /// </summary>
        public static UnityEngine.Object Resolve(UnityEngine.Object candidate, Type interfaceType)
        {
            if (candidate == null)
            {
                return null;
            }

            if (interfaceType == null || interfaceType.IsInstanceOfType(candidate))
            {
                return candidate;
            }

            if (candidate is GameObject gameObject && gameObject.TryGetComponent(interfaceType, out Component component))
            {
                return component;
            }

            return null;
        }
    }
}
