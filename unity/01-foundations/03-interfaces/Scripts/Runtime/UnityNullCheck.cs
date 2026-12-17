using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>
    /// Null checks that stay correct when the reference is typed as an interface but the object behind it
    /// may be a destroyed UnityEngine.Object.
    /// </summary>
    public static class UnityNullCheck
    {
        /// <summary>
        /// True for a null reference and for a destroyed UnityEngine.Object. A plain <c>== null</c> on an interface
        /// type compares references only and misses the destroyed case; <c>?.</c>, <c>??</c> and <c>is null</c> do too.
        /// </summary>
        public static bool IsNull<T>(T value) where T : class
        {
            if (value is Object unityObject)
            {
                return unityObject == null;
            }

            return value == null;
        }

        public static bool IsAlive<T>(T value) where T : class
        {
            return !IsNull(value);
        }
    }
}
