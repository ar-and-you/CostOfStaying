namespace CostOfStaying.Domain
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Linq;

    /// <summary>
    /// Internal collective-surrender voting procedure (RULE-03) extracted from
    /// Match (ADR-108): vote lifecycle, electorate snapshot, and unanimity
    /// resolution. Match owns the procedure and routes all vote mutations
    /// through it.
    /// </summary>
    internal sealed class VotingProcedure
    {
        private readonly Match _match;
        private readonly Dictionary<Guid, VoteChoice> _votes = new Dictionary<Guid, VoteChoice>();
        private readonly ReadOnlyDictionary<Guid, VoteChoice> _votesView;

        internal VotingProcedure(Match match)
        {
            _match = match;
            _votesView = new ReadOnlyDictionary<Guid, VoteChoice>(_votes);
        }

        internal IReadOnlyDictionary<Guid, VoteChoice> Votes => _votesView;

        internal void Open(double now)
        {
            _match.MarkChanged();
            _match.VoteHasBeenOpened = true;
            _match.State = MatchState.VoteOpen;
            _match.VoteOpenedAtSeconds = now;
            _match.VoteDeadlineSeconds = now + _match.ConfigSnapshot.VoteDurationSeconds;
            _votes.Clear();
            // Voters are the currently alive players; store Abstain as default
            foreach (Player player in _match.Players.Values.Where(p => p.State == PlayerState.Alive))
            {
                _votes[player.Id] = VoteChoice.Abstain;
            }
            _match.Emit(DomainEventKind.VoteOpened, null, null, $"deadline={_match.VoteDeadlineSeconds.Value:F1}s voters={Votes.Count}");
        }

        internal bool Cast(Guid playerId, VoteChoice choice)
        {
            if (_match.State != MatchState.VoteOpen || _match.IsSimulationCatchUpPending)
                return false;
            if (!Enum.IsDefined(typeof(VoteChoice), choice))
                return false;
            if (!Votes.ContainsKey(playerId))
                return false;
            // The electorate snapshot does not replace current roster/state validation.
            // Reject a voter who is no longer Alive. The public roster cannot be edited;
            // this remains as a fail-closed guard if friend code detaches a player.
            if (!_match.Players.TryGetValue(playerId, out Player? player) || player.State != PlayerState.Alive)
                return false;

            double now = _match.Clock.NowSeconds;
            if (_match.VoteDeadlineSeconds.HasValue && now >= _match.VoteDeadlineSeconds.Value)
            {
                Close(now);
                return false;
            }

            _match.MarkChanged();
            _votes[playerId] = choice;
            _match.Emit(DomainEventKind.VoteCast, playerId, null, choice.ToString());
            if (Votes.Count > 0 && Votes.Values.All(v => v == VoteChoice.Yes))
                Close(now);
            return true;
        }

        internal void Close(double now)
        {
            _match.MarkChanged();
            // The electorate is the snapshot captured by OpenVote.
            // Abstain and timeout prevent unanimity; Domain has no disconnect event integration.
            bool unanimous = Votes.Count > 0 && Votes.Values.All(v => v == VoteChoice.Yes);

            _match.Emit(DomainEventKind.VoteClosed, null, null, unanimous ? "unanimous Yes" : "not unanimous");

            // Only unanimous Yes across the original voter snapshot succeeds.
            // No transport disconnect/reconnect policy is implemented here.
            if (unanimous)
            {
                // Collective Surrender ends match immediately
                _match.Outcome = MatchOutcome.CollectiveSurrender;
                _match.WinnerId = null;
                _match.State = MatchState.Ending;
                _match.Emit(DomainEventKind.MatchEnded, null, null, "CollectiveSurrender");
                _match.State = MatchState.Completed;
                return;
            }

            // Not unanimous: return to Running, keep collapse interval for 3 alive
            _match.State = MatchState.Running;
            _match.VoteOpenedAtSeconds = null;
            _match.VoteDeadlineSeconds = null;
            _votes.Clear();

            // Reschedule collapses to the 3-alive interval (15s initial value)
            _match.RescheduleCollapses(now);
        }
    }
}
