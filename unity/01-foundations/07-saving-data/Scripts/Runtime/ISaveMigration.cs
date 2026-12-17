namespace Code101.Saving
{
    /// <summary>One step that turns the payload JSON of schema <see cref="From"/> into schema <see cref="To"/>.</summary>
    public interface ISaveMigration
    {
        int From { get; }

        /// <summary>Always <see cref="From"/> plus one; steps are chained.</summary>
        int To { get; }

        /// <summary>Takes the old payload JSON and returns the new payload JSON. May throw; the load reports it.</summary>
        string Migrate(string payloadJson);
    }
}
