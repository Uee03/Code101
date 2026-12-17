using System;
using System.Collections;
using UnityEngine;

namespace Code101.Coroutines
{
    /// <summary>
    /// Owns at most one running coroutine on a host MonoBehaviour. Starting a new routine stops the previous one,
    /// so repeated triggers (hits, button presses) never pile up overlapping coroutines.
    /// </summary>
    public sealed class CoroutineSlot
    {
        private readonly MonoBehaviour _host;
        private Coroutine _running;
        private int _version;

        /// <summary>Creates a slot whose routines run on <paramref name="host"/>.</summary>
        public CoroutineSlot(MonoBehaviour host)
        {
            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            _host = host;
        }

        /// <summary>
        /// True while the routine started by <see cref="Restart"/> has not finished or been stopped. It stays true if
        /// Unity stopped the routine because the host GameObject was deactivated, so call <see cref="Stop"/> from the
        /// host's <c>OnDisable</c>.
        /// </summary>
        public bool IsRunning => _running != null;

        /// <summary>
        /// Stops the current routine (if any) and starts <paramref name="routine"/>.
        /// Returns false if the host is inactive.
        /// </summary>
        public bool Restart(IEnumerator routine)
        {
            if (routine == null)
            {
                throw new ArgumentNullException(nameof(routine));
            }

            Stop();
            if (_host == null || !_host.gameObject.activeInHierarchy)
            {
                Debug.LogWarning("CoroutineSlot: the host GameObject is inactive, the routine was not started.");
                return false;
            }

            // A routine that ends before its first yield makes StartCoroutine return null, which is correct here.
            _running = _host.StartCoroutine(Track(routine, _version));
            return true;
        }

        /// <summary>Stops the current routine. Safe to call when nothing is running.</summary>
        public void Stop()
        {
            _version++;
            if (_running == null)
            {
                return;
            }

            if (_host != null)
            {
                _host.StopCoroutine(_running);
            }

            _running = null;
        }

        // Wraps the routine so the slot learns when it ends, normally or by an exception.
        private IEnumerator Track(IEnumerator routine, int version)
        {
            while (true)
            {
                bool hasNext;
                try
                {
                    hasNext = routine.MoveNext();
                }
                catch (Exception)
                {
                    Finish(version);
                    throw;
                }

                if (!hasNext)
                {
                    break;
                }

                yield return routine.Current;
            }

            Finish(version);
        }

        private void Finish(int version)
        {
            if (version == _version)
            {
                _running = null;
            }
        }
    }
}
