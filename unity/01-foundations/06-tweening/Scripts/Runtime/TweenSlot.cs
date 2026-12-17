using System;
using System.Threading;
using UnityEngine;

namespace Code101.Tweening
{
    /// <summary>
    /// Holds at most one running tween. Starting a new one cancels the previous one, so two tweens never fight over
    /// the same property. Each run owns a CancellationTokenSource that is linked to an owner token (usually a
    /// MonoBehaviour's destroyCancellationToken) and is disposed when the run ends or is replaced.
    /// </summary>
    public sealed class TweenSlot
    {
        private readonly CancellationToken _ownerToken;
        private CancellationTokenSource _source;

        /// <summary>Creates a slot. Pass destroyCancellationToken, read once, e.g. in Awake.</summary>
        public TweenSlot(CancellationToken ownerToken)
        {
            _ownerToken = ownerToken;
        }

        /// <summary>True while a tween started by <see cref="RunAsync"/> has not finished or been cancelled.</summary>
        public bool IsRunning
        {
            get { return _source != null; }
        }

        /// <summary>
        /// Cancels the running tween (if any), then runs <paramref name="tween"/> with a fresh linked token.
        /// Returns true when the tween method returned normally (it also does that when its target was destroyed) and
        /// false when it was cancelled, replaced or the owner was destroyed. Other exceptions are rethrown.
        /// </summary>
        public async Awaitable<bool> RunAsync(Func<CancellationToken, Awaitable> tween)
        {
            if (tween == null)
            {
                throw new ArgumentNullException(nameof(tween));
            }

            Cancel();
            CancellationTokenSource source = CancellationTokenSource.CreateLinkedTokenSource(_ownerToken);
            _source = source;
            try
            {
                await tween(source.Token);
                return true;
            }
            catch (OperationCanceledException) when (source.IsCancellationRequested)
            {
                return false;
            }
            finally
            {
                // A newer run may already own the slot; only clear it if this run still does.
                if (ReferenceEquals(_source, source))
                {
                    _source = null;
                }

                source.Dispose();
            }
        }

        /// <summary>Cancels the running tween, if any. The value it was writing stays where it stopped.</summary>
        public void Cancel()
        {
            CancellationTokenSource source = _source;
            if (source == null)
            {
                return;
            }

            _source = null;
            source.Cancel();
            source.Dispose();
        }
    }
}
