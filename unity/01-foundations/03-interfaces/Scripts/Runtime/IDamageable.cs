namespace Code101.Interfaces
{
    /// <summary>Role: something a hit can be applied to. Attackers depend on this and nothing else.</summary>
    public interface IDamageable
    {
        void TakeDamage(DamageInfo info);
    }
}
