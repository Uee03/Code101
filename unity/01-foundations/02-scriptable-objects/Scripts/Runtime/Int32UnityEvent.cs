using System;
using UnityEngine.Events;

namespace Code101.ScriptableObjects
{
    /// <summary>A UnityEvent with one int argument that Unity can show and serialize in the Inspector.</summary>
    [Serializable]
    public sealed class Int32UnityEvent : UnityEvent<int>
    {
    }
}
