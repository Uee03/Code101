using System;

namespace Code101.Saving
{
    /// <summary>
    /// Thrown by <see cref="ISaveService.LoadOrCreateAsync{T}"/> when a save exists but cannot be used.
    /// The file is left untouched. Catch it, tell the player, and offer retry, restore or start over (which
    /// deletes the save deliberately). Never catch it and quietly create a new save over the old file.
    /// </summary>
    public sealed class SaveCorruptException : Exception
    {
        public SaveCorruptException(SaveKey key, SaveErrorKind errorKind, string detail)
            : base(BuildMessage(key, errorKind, detail))
        {
            Key = key;
            ErrorKind = errorKind;
        }

        public SaveKey Key { get; }

        public SaveErrorKind ErrorKind { get; }

        private static string BuildMessage(SaveKey key, SaveErrorKind errorKind, string detail)
        {
            return "The save '" + key + "' exists but cannot be used (" + errorKind + "): " + detail
                + " The file was not changed.";
        }
    }
}
