namespace CostOfStaying.Core.Contracts
{
    using CostOfStaying;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Application-supplied technical ingress policy. It may enforce command-shape or
    /// transport-level restrictions using only the supplied authenticated identity and
    /// payload. It must not decide gameplay eligibility, match phase, player lifecycle,
    /// role, vitality, or other Domain rules. Final gameplay authorization belongs to
    /// Domain.Match and must run inside the Host's serialized match execution boundary.
    /// Implementations must be pure, bounded, side-effect-free, and perform no I/O.
    /// </summary>
    public interface IMatchCommandAuthorizationPolicy<TCommand>
    {
        Result Authorize(MatchCommandAuthorizationContext<TCommand> context);
    }
}
