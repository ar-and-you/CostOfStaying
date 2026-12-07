namespace CostOfStaying.Core.Contracts
{
    using CostOfStaying;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Applies technical ingress policy after authenticated session and identity-only
    /// membership resolution. This is not the final gameplay authorization boundary.
    /// </summary>
    public interface IMatchCommandAuthorizationService<TCommand>
    {
        MatchId MatchId { get; }
        Result TryAdmit(CommandEnvelope<TCommand> envelope);
        Result<AuthenticatedCommand<TCommand>> TryTakeNext();
    }
}
