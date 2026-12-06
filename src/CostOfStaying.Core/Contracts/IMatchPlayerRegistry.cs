namespace CostOfStaying.Core.Contracts
{
    using CostOfStaying;
    using CostOfStaying.Core.Domain;

    /// <summary>
    /// Transitional gameplay/account projection. Technical admission must depend only
    /// on IMatchMembershipRegistry, never on this account-bearing contract.
    /// </summary>
    public interface IMatchPlayerRegistry : IMatchMembershipRegistry
    {
        /// <summary>Legacy account registration retained while gameplay consumers migrate.</summary>
        Result Register(IVitalityAccount account);

        /// <summary>Legacy gameplay projection; must not be used for technical admission.</summary>
        Result<IVitalityAccount> Get(ActorId actorId);
    }
}
