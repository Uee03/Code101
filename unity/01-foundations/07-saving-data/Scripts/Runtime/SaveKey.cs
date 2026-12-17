using System;
using System.Globalization;

namespace Code101.Saving
{
    /// <summary>Names one save: a file-safe name plus an optional slot number.</summary>
    public sealed class SaveKey : IEquatable<SaveKey>
    {
        /// <summary>Slot value meaning "this save does not belong to a slot".</summary>
        public const int NoSlot = -1;

        public const int MaxNameLength = 64;
        public const int MaxSlot = 99;

        /// <param name="name">Lower-case letters, digits, '-' and '_', 1 to 64 characters.</param>
        /// <param name="slot">0 to 99, or <see cref="NoSlot"/>.</param>
        public SaveKey(string name, int slot = NoSlot)
        {
            if (!IsValidName(name))
            {
                throw new ArgumentException(
                    "A save name uses only a-z, 0-9, '-' and '_' and is 1 to " + MaxNameLength + " characters long.",
                    nameof(name));
            }

            if (slot != NoSlot && (slot < 0 || slot > MaxSlot))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(slot), "A slot is " + NoSlot + " (none) or 0 to " + MaxSlot + ".");
            }

            Name = name;
            Slot = slot;
            Id = slot == NoSlot
                ? name
                : "slots/slot-" + slot.ToString(CultureInfo.InvariantCulture) + "/" + name;
        }

        public string Name { get; }

        public int Slot { get; }

        public bool HasSlot => Slot != NoSlot;

        /// <summary>Stable text identity with '/' separators, for example <c>slots/slot-2/progress</c>.</summary>
        public string Id { get; }

        /// <summary>
        /// Lower case only, so the same key names the same file on case-insensitive (Windows, macOS)
        /// and case-sensitive (Linux, Android) file systems. Windows device names (con, nul, com1 ...) are refused
        /// because they cannot be used as file names there, even with an extension.
        /// </summary>
        public static bool IsValidName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength)
            {
                return false;
            }

            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool allowed = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '_';
                if (!allowed)
                {
                    return false;
                }
            }

            return !IsWindowsDeviceName(name);
        }

        private static bool IsWindowsDeviceName(string name)
        {
            if (string.Equals(name, "con", StringComparison.Ordinal)
                || string.Equals(name, "prn", StringComparison.Ordinal)
                || string.Equals(name, "aux", StringComparison.Ordinal)
                || string.Equals(name, "nul", StringComparison.Ordinal))
            {
                return true;
            }

            bool isPortName = name.StartsWith("com", StringComparison.Ordinal)
                || name.StartsWith("lpt", StringComparison.Ordinal);
            return isPortName && name.Length == 4 && name[3] >= '1' && name[3] <= '9';
        }

        public bool Equals(SaveKey other)
        {
            return other != null && string.Equals(Id, other.Id, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as SaveKey);
        }

        public override int GetHashCode()
        {
            return StringComparer.Ordinal.GetHashCode(Id);
        }

        public override string ToString()
        {
            return Id;
        }
    }
}
