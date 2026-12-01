namespace CostOfStaying.Core.Contracts
{
    /// <summary>
    /// Marker for commands that can mutate gameplay state or consume gameplay authority.
    /// Such commands must enter Core through MatchCommandAuthorizationService with an
    /// explicitly supplied policy; session-only and membership-only admission reject them.
    /// </summary>
    public interface IGameplaySensitiveCommand
    {
    }
}
