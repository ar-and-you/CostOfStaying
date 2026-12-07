using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CostOfStaying.Domain
{
    /// <summary>
    /// Player state within the Domain aggregate. Scalar setters and collection
    /// mutations are internal. Public collection surfaces are read-only wrappers
    /// so a caller cannot replace or mutate the backing stores (D-03).
    /// </summary>
    public sealed class Player
    {
        private readonly List<Debuff> _debuffs = new List<Debuff>();
        private readonly HashSet<string> _collectedEchoIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly ReadOnlyCollection<Debuff> _debuffsView;

        public Guid Id { get; }

        public PlayerState State { get; internal set; } = PlayerState.Connecting;

        /// <summary>Current vitality. Death occurs only when this reaches zero (RULE-01).</summary>
        public double Vitality { get; internal set; }

        /// <summary>
        /// Current base decay rate. Increases with each collapse event (RULE-01).
        /// Debuff contributions are added on top at tick time.
        /// </summary>
        public double BaseDecayPerSecond { get; internal set; }

        /// <summary>Active debuffs, in application order. The last transferable one is the transfer candidate.</summary>
        public IReadOnlyList<Debuff> Debuffs => _debuffsView;

        /// <summary>Betrayal points. Cost only; never win points (RULE-05).</summary>
        public int BetrayalPoints { get; internal set; }

        /// <summary>Domain clock time of the last successful transfer (source cooldown).</summary>
        public double LastTransferAtSeconds { get; internal set; } = double.NegativeInfinity;

        /// <summary>Domain clock time at which the next collapse fires for this player.</summary>
        public double NextCollapseAtSeconds { get; internal set; }

        /// <summary>Interval used for the current collapse schedule (for ratio-preserving reschedule).</summary>
        public double LastCollapseIntervalSeconds { get; internal set; }

        // ---- Spirit (RULE-04) ----

        public int EchoFragments { get; internal set; }
        public int WitnessScore { get; internal set; }
        public double LastHintAtSeconds { get; internal set; } = double.NegativeInfinity;

        /// <summary>Number of distinct echo ids this spirit has collected.</summary>
        public int CollectedEchoCount => _collectedEchoIds.Count;

        public Player(Guid id, MatchConfig config)
        {
            Id = id;
            Vitality = config.StartingVitality;
            BaseDecayPerSecond = config.BaseDecayPerSecond;
            _debuffsView = new ReadOnlyCollection<Debuff>(_debuffs);
        }

        /// <summary>Returns whether this spirit has already collected <paramref name="echoId"/>.</summary>
        public bool HasCollectedEcho(string echoId)
        {
            return !string.IsNullOrEmpty(echoId) && _collectedEchoIds.Contains(echoId);
        }

        /// <summary>Total decay per second: base rate plus active debuff bonuses.</summary>
        public double TotalDecayPerSecond
        {
            get
            {
                double total = BaseDecayPerSecond;
                foreach (Debuff debuff in _debuffs)
                {
                    total += debuff.DecayBonusPerSecond;
                }
                return total;
            }
        }

        /// <summary>Last active transferable debuff, or null. This is the transfer candidate (RULE-02).</summary>
        public Debuff? FindLastTransferableDebuff()
        {
            for (int i = _debuffs.Count - 1; i >= 0; i--)
            {
                if (_debuffs[i].Transferable)
                {
                    return _debuffs[i];
                }
            }
            return null;
        }

        public bool HasDebuffCapacity(MatchConfig config)
        {
            return _debuffs.Count < config.MaxActiveDebuffs;
        }

        internal void AddDebuff(Debuff debuff)
        {
            if (debuff == null)
                throw new ArgumentNullException(nameof(debuff));
            _debuffs.Add(debuff);
        }

        internal void ClearDebuffs()
        {
            _debuffs.Clear();
        }

        internal bool RemoveDebuff(Debuff debuff)
        {
            return _debuffs.Remove(debuff);
        }

        internal void RemoveDebuffAt(int index)
        {
            _debuffs.RemoveAt(index);
        }

        internal void RememberCollectedEcho(string echoId)
        {
            _collectedEchoIds.Add(echoId);
        }
    }
}
