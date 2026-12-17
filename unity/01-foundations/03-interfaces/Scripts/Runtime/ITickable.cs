namespace Code101.Interfaces
{
    /// <summary>Role: plain C# logic that advances by a time step. The owner decides who calls it and when.</summary>
    public interface ITickable
    {
        void Tick(float deltaTime);
    }
}
