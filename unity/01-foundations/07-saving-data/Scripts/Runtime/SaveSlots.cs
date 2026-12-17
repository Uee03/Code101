using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Code101.Saving
{
    /// <summary>
    /// Numbered save slots for one model. A slot is two saves: the data, then a <see cref="SaveSlotInfo"/> that
    /// marks it complete. The info is written last, so listing slots by their info skips half-written ones.
    /// </summary>
    public sealed class SaveSlots<T> where T : class
    {
        private const string InfoSuffix = "-info";

        private readonly ISaveStore _store;
        private readonly string _name;

        public SaveSlots(ISaveStore store, string name, int maxSlots = 3)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            if (maxSlots < 1 || maxSlots > SaveKey.MaxSlot + 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSlots));
            }

            // Both keys throw for a bad name; the second also catches one too long to carry the "-info" suffix.
            _ = new SaveKey(name);
            _ = new SaveKey(name + InfoSuffix);
            _store = store;
            _name = name;
            MaxSlots = maxSlots;
        }

        public int MaxSlots { get; }

        /// <summary>Writes the data, then the completion marker. The marker write ignores cancellation.</summary>
        public async Awaitable SaveAsync(int slot, T data, string label, CancellationToken cancellationToken = default)
        {
            SaveKey dataKey = DataKey(slot);
            SaveKey infoKey = InfoKey(slot);
            await _store.SaveAsync(dataKey, data, cancellationToken);
            await _store.SaveAsync(infoKey, CreateInfo(slot, label), CancellationToken.None);
        }

        /// <summary>Blocking version for pause and quit.</summary>
        public void Save(int slot, T data, string label)
        {
            _store.Save(DataKey(slot), data);
            _store.Save(InfoKey(slot), CreateInfo(slot, label));
        }

        public Awaitable<LoadResult<T>> LoadAsync(int slot, CancellationToken cancellationToken = default)
        {
            return _store.LoadAsync<T>(DataKey(slot), cancellationToken);
        }

        /// <summary>Complete slots only, newest first. Unreadable info files are skipped.</summary>
        public async Awaitable<IReadOnlyList<SaveSlotInfo>> ListInfosAsync(
            CancellationToken cancellationToken = default)
        {
            List<SaveSlotInfo> infos = new();
            for (int slot = 0; slot < MaxSlots; slot++)
            {
                SaveKey infoKey = InfoKey(slot);
                LoadResult<SaveSlotInfo> result = await _store.LoadAsync<SaveSlotInfo>(infoKey, cancellationToken);
                if (result.IsOk)
                {
                    infos.Add(result.Value);
                }
            }

            infos.Sort((left, right) => string.CompareOrdinal(right.SavedAtUtc, left.SavedAtUtc));
            return infos;
        }

        /// <summary>First slot without a completion marker, or -1 when every slot is taken.</summary>
        public async Awaitable<int> FindFreeSlotAsync(CancellationToken cancellationToken = default)
        {
            for (int slot = 0; slot < MaxSlots; slot++)
            {
                bool taken = await _store.ExistsAsync(InfoKey(slot), cancellationToken);
                if (!taken)
                {
                    return slot;
                }
            }

            return -1;
        }

        /// <summary>Removes the marker first so the slot leaves the menu before its data disappears.</summary>
        public async Awaitable DeleteAsync(int slot, CancellationToken cancellationToken = default)
        {
            SaveKey dataKey = DataKey(slot);
            SaveKey infoKey = InfoKey(slot);
            await _store.DeleteAsync(infoKey, cancellationToken);
            await _store.DeleteAsync(dataKey, CancellationToken.None);
        }

        private static SaveSlotInfo CreateInfo(int slot, string label)
        {
            return new SaveSlotInfo
            {
                Slot = slot,
                Label = label,
                SavedAtUtc = SaveCodec.NowUtcText(),
                DataSchemaVersion = SaveSchemaVersionAttribute.GetVersion(typeof(T)),
            };
        }

        private SaveKey DataKey(int slot)
        {
            ValidateSlot(slot);
            return new SaveKey(_name, slot);
        }

        private SaveKey InfoKey(int slot)
        {
            ValidateSlot(slot);
            return new SaveKey(_name + InfoSuffix, slot);
        }

        private void ValidateSlot(int slot)
        {
            if (slot < 0 || slot >= MaxSlots)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), "Slot must be 0 to " + (MaxSlots - 1) + ".");
            }
        }
    }
}
