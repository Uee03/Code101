using System;
using UnityEngine;

namespace Code101.Serialization
{
    /// <summary>A minimum and a maximum that are edited together in the Inspector.</summary>
    // Value type: two floats with no identity, never null, copied on assignment like Vector2.
    [Serializable]
    public struct FloatRange
    {
        [SerializeField] private float _min;
        [SerializeField] private float _max;

        public FloatRange(float min, float max)
        {
            _min = Math.Min(min, max);
            _max = Math.Max(min, max);
        }

        public float Min => _min;

        public float Max => _max;

        /// <summary>Returns a value between Min and Max. The fraction is clamped to 0 to 1.</summary>
        public float Lerp(float fraction)
        {
            float clamped = Math.Min(Math.Max(fraction, 0f), 1f);
            return _min + (_max - _min) * clamped;
        }
    }
}
