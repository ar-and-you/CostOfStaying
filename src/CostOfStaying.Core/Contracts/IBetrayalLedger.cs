namespace CostOfStaying.Core.Contracts
{
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Read-only public view of the server-owned betrayal ledger.
    /// Recording is intentionally unavailable through the public contract; a trusted
    /// gameplay handler must own the write path after its identity and membership checks.
    /// </summary>
    public interface IBetrayalLedger
    {
        MatchId MatchId { get; }
        ulong ScoreFor(ActorId actorId);
    }
}
