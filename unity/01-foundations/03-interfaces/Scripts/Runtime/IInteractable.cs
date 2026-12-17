using UnityEngine;

namespace Code101.Interfaces
{
    /// <summary>Role: something the player can use, such as a door, lever or chest.</summary>
    public interface IInteractable
    {
        /// <summary>Text for a prompt, for example "Open".</summary>
        string Prompt { get; }

        void Interact(GameObject interactor);
    }
}
