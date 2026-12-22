namespace CostOfStaying.Core.Contracts
{
    /// <summary>
    /// Allows a Host runtime to acquire exclusive mutation capability over an empty
    /// match-membership registry. The registry's ordinary mutators must reject writes
    /// while the capability is held.
    /// </summary>
    public interface IMatchMembershipOwnerProvider
    {
        /// <summary>
        /// Attempts to reserve exclusive mutation capability over an empty registry.
        /// Returns false when the registry is non-empty or already owned.
        /// </summary>
        bool TryAcquireOwner(out IMatchMembershipOwner? owner);
    }
}
