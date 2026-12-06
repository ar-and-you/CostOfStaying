namespace CostOfStaying.Core.Domain
{
    /// <summary>Immutable per-player gameplay values supplied by the Domain gameplay projection.</summary>
    public readonly struct PlayerGameplayState
    {
        public PlayerGameplayState(PlayerLifecycleState state, uint currentVitality, uint maximumVitality)
        {
            State = state;
            CurrentVitality = currentVitality;
            MaximumVitality = maximumVitality;
        }

        public PlayerLifecycleState State { get; }
        public uint CurrentVitality { get; }
        public uint MaximumVitality { get; }
    }
}
