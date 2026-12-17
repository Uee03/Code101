namespace Code101.Interfaces
{
    /// <summary>
    /// A plain C# rule that changes a hit before it reaches the health. Stored in the Inspector through
    /// [SerializeReference], so implementations must be [Serializable] classes that do not derive from UnityEngine.Object.
    /// </summary>
    public interface IDamageModifier
    {
        /// <summary>Returns the amount to apply. <paramref name="amount"/> is the result of earlier modifiers.</summary>
        float Modify(DamageInfo info, float amount);
    }
}
