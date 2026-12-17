using System;
using System.Collections;
using UnityEngine;

namespace Code101.Coroutines
{
    /// <summary>
    /// A hidden, persistent MonoBehaviour that runs coroutines for classes that are not MonoBehaviours.
    /// A routine started here belongs to the runner, not to the caller: it keeps running after the caller is
    /// gone unless you use <see cref="Run(UnityEngine.Object, IEnumerator)"/>, which ends it once the owner
    /// is destroyed.
    /// </summary>
    public sealed class CoroutineRunner : MonoBehaviour
    {
        private const string RunnerName = "Code101.CoroutineRunner";

        private static CoroutineRunner _instance;
        private static bool _isQuitting;

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void OnApplicationQuit()
        {
            _isQuitting = true;
        }

        /// <summary>
        /// Runs <paramref name="routine"/> on the shared runner. It stops only when it ends, when you call
        /// <see cref="Stop"/> or when the application quits. Returns null outside Play mode or while quitting.
        /// </summary>
        public static Coroutine Run(IEnumerator routine)
        {
            if (routine == null)
            {
                throw new ArgumentNullException(nameof(routine));
            }

            CoroutineRunner runner = GetOrCreate();
            return runner == null ? null : runner.StartCoroutine(routine);
        }

        /// <summary>
        /// Runs <paramref name="routine"/> and abandons it when <paramref name="owner"/> is destroyed. The check
        /// happens each time the routine resumes, so a long wait finishes before the owner check is noticed.
        /// </summary>
        public static Coroutine Run(UnityEngine.Object owner, IEnumerator routine)
        {
            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            if (routine == null)
            {
                throw new ArgumentNullException(nameof(routine));
            }

            return Run(RunOwned(owner, routine));
        }

        /// <summary>Stops a routine started with <c>Run</c>. A null handle or a missing runner is ignored.</summary>
        public static void Stop(Coroutine coroutine)
        {
            if (coroutine == null || _instance == null)
            {
                return;
            }

            _instance.StopCoroutine(coroutine);
        }

        private static CoroutineRunner GetOrCreate()
        {
            if (_instance != null)
            {
                return _instance;
            }

            if (_isQuitting || !Application.isPlaying)
            {
                return null;
            }

            GameObject host = new GameObject(RunnerName);
            host.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<CoroutineRunner>();
            return _instance;
        }

        private static IEnumerator RunOwned(UnityEngine.Object owner, IEnumerator routine)
        {
            while (owner != null && routine.MoveNext())
            {
                yield return routine.Current;
            }

            // Lets any finally block in the abandoned routine run.
            if (routine is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _isQuitting = false;
        }
    }
}
