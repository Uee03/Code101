namespace Code101.Serialization
{
    /// <summary>
    /// Something a character can do to a target. Implement it on a plain <c>[Serializable]</c> class to make it
    /// available to <see cref="AbilityLoadout"/>.
    /// </summary>
    public interface IAbility
    {
        string DisplayName { get; }

        /// <summary>Applies the ability and returns the effect size. The roll is a random 0 to 1 value.</summary>
        float Activate(CharacterStats target, float roll);
    }
}
