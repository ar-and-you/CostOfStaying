namespace CostOfStaying.Core.Domain
{
    using System;

    /// <summary>Immutable per-player gameplay values supplied by the Domain gameplay projection.</summary>
    public readonly struct PlayerGameplayState : IEquatable<PlayerGameplayState>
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

        public bool Equals(PlayerGameplayState other)
        {
            return State == other.State
                && CurrentVitality == other.CurrentVitality
                && MaximumVitality == other.MaximumVitality;
        }

        public override bool Equals(object? obj)
        {
            return obj is PlayerGameplayState other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(State, CurrentVitality, MaximumVitality);
        }

        public static bool operator ==(PlayerGameplayState left, PlayerGameplayState right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(PlayerGameplayState left, PlayerGameplayState right)
        {
            return !left.Equals(right);
        }
    }
}
