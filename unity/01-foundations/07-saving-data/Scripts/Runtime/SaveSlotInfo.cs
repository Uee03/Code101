using System;

namespace Code101.Saving
{
    /// <summary>
    /// The small "this slot is complete" file written after the slot's data. Menus list slots from these files,
    /// so a slot whose data write was interrupted never shows up half-written.
    /// </summary>
    [Serializable]
    [SaveSchemaVersion(1)]
    public sealed class SaveSlotInfo
    {
        public int Slot;
        public string Label;
        public string SavedAtUtc;
        public int DataSchemaVersion;
    }
}
