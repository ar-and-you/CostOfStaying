using System.Globalization;

namespace CostOfStaying.Playtest;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Contains("--self-test", StringComparer.Ordinal))
            return SelfTest.Run();

        var preset = ReadOption(args, "--preset") ?? "default";
        var seedText = ReadOption(args, "--seed") ?? "42";
        if (!int.TryParse(seedText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seed))
        {
            Console.Error.WriteLine("--seed must be an integer.");
            return 2;
        }

        var config = BalancePreset.For(preset);
        var result = new MatchSimulation(config, seed).Run();
        Console.WriteLine(result.ToReport(preset, seed));
        return 0;
    }

    private static string? ReadOption(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}

internal sealed record BalancePreset(
    double StartingVitality,
    double BaseDecayPerSecond,
    double CollapseDecayIncreasePerSecond,
    double CollapseIntervalSeconds,
    double ThreeAliveCollapseIntervalSeconds,
    double DebuffDurationSeconds,
    double DebuffDecayBonusPerSecond,
    double TransferCooldownSeconds,
    int MaxActiveDebuffs,
    double TransferRangeMeters,
    double TimeLimitSeconds)
{
    public static BalancePreset For(string name) => name switch
    {
        "default" => new(100, .10, .02, 20, 15, 30, .03, 5, 3, 2, 1200),
        "fast-decay" => new(100, .18, .04, 15, 12, 20, .05, 5, 3, 2, 1200),
        "slow-decay" => new(100, .06, .01, 25, 15, 40, .02, 8, 3, 2, 1200),
        _ => throw new ArgumentException($"Unknown preset '{name}'. Use default, fast-decay, or slow-decay.")
    };
}

internal enum PlayerLifeState { Alive, Spirit }

internal sealed class Debuff(string id, double decayBonus, double remainingSeconds, bool transferable = true)
{
    public string Id { get; } = id;
    public double DecayBonus { get; } = decayBonus;
    public double RemainingSeconds { get; private set; } = remainingSeconds;
    public bool Transferable { get; } = transferable;

    public void Advance(double seconds) => RemainingSeconds = Math.Max(0, RemainingSeconds - seconds);
}

internal sealed class PlayerState(string id, double vitality)
{
    public string Id { get; } = id;
    public double Vitality { get; set; } = vitality;
    public PlayerLifeState LifeState { get; set; } = PlayerLifeState.Alive;
    public int Betrayal { get; set; }
    public double LastTransferAt { get; set; } = double.NegativeInfinity;
    public double NextCollapseAt { get; set; }
    public int WitnessScore { get; set; }
    public List<Debuff> Debuffs { get; } = [];
    public HashSet<string> CollectedEchoes { get; } = [];
}

internal sealed record SimulationResult(
    double DurationSeconds,
    string Outcome,
    string? WinnerId,
    IReadOnlyList<PlayerState> Players,
    int SuccessfulTransfers,
    int RejectedTransfers,
    int CollapseEvents)
{
    public string ToReport(string preset, int seed)
    {
        var lines = new List<string>
        {
            "CostOfStaying deterministic playtest prototype",
            $"preset={preset}; seed={seed}; duration={DurationSeconds:F1}s; outcome={Outcome}; winner={WinnerId ?? "none"}",
            $"transfers.success={SuccessfulTransfers}; transfers.rejected={RejectedTransfers}; collapses={CollapseEvents}",
            "player_id,state,vitality,betrayal,active_debuffs,witness_score"
        };
        lines.AddRange(Players.Select(p =>
            $"{p.Id},{p.LifeState},{p.Vitality:F2},{p.Betrayal},{p.Debuffs.Count(d => d.RemainingSeconds > 0)},{p.WitnessScore}"));
        lines.Add("NOTE: synthetic output only; not human playtest evidence or approved balance.");
        return string.Join(Environment.NewLine, lines);
    }
}

internal static class TransferRules
{
    public static bool TryTransfer(
        PlayerState source,
        PlayerState target,
        double now,
        double cooldownSeconds,
        int maxActiveDebuffs)
    {
        if (ReferenceEquals(source, target) ||
            source.LifeState != PlayerLifeState.Alive ||
            target.LifeState != PlayerLifeState.Alive ||
            now - source.LastTransferAt < cooldownSeconds ||
            target.Debuffs.Count(d => d.RemainingSeconds > 0) >= maxActiveDebuffs)
            return false;

        var burden = source.Debuffs.LastOrDefault(d => d.Transferable && d.RemainingSeconds > 0);
        if (burden is null) return false;

        // Move the same burden object: transfer must never duplicate it.
        source.Debuffs.Remove(burden);
        target.Debuffs.Add(burden);
        source.Betrayal++;
        source.LastTransferAt = now;
        return true;
    }
}

internal sealed class MatchSimulation(BalancePreset config, int seed)
{
    private readonly Random _random = new(seed);
    private readonly List<PlayerState> _players = Enumerable.Range(1, 4)
        .Select(i => new PlayerState($"P{i}", config.StartingVitality)).ToList();
    private double _now;
    private int _successfulTransfers;
    private int _rejectedTransfers;
    private int _collapseEvents;
    private string? _outcome;
    private string? _winner;

    public SimulationResult Run()
    {
        foreach (var player in _players)
            player.NextCollapseAt = config.CollapseIntervalSeconds;

        _players[0].Debuffs.Add(new Debuff("initial-burden", config.DebuffDecayBonusPerSecond, config.DebuffDurationSeconds));

        const double step = .1;
        while (_now < config.TimeLimitSeconds && _outcome is null)
        {
            Tick(step);
            _now += step;
            TryScheduledTransfer();
            ResolveOutcome();
        }

        if (_outcome is null) ResolveTimeLimit();
        return new SimulationResult(_now, _outcome ?? "Unknown", _winner, _players,
            _successfulTransfers, _rejectedTransfers, _collapseEvents);
    }

    private void Tick(double seconds)
    {
        foreach (var player in _players.Where(p => p.LifeState == PlayerLifeState.Alive))
        {
            var activeBonus = player.Debuffs.Where(d => d.RemainingSeconds > 0).Sum(d => d.DecayBonus);
            player.Vitality = Math.Max(0, player.Vitality -
                (config.BaseDecayPerSecond + activeBonus) * seconds);

            foreach (var debuff in player.Debuffs) debuff.Advance(seconds);
            player.Debuffs.RemoveAll(d => d.RemainingSeconds <= 0);

            if (_now + seconds >= player.NextCollapseAt)
            {
                player.Vitality = Math.Max(0, player.Vitality - config.CollapseDecayIncreasePerSecond * 5);
                player.NextCollapseAt = _now + seconds + CurrentCollapseInterval();
                _collapseEvents++;
            }

            if (player.Vitality <= 0) player.LifeState = PlayerLifeState.Spirit;
        }
    }

    private double CurrentCollapseInterval() =>
        _players.Count(p => p.LifeState == PlayerLifeState.Alive) == 3
            ? config.ThreeAliveCollapseIntervalSeconds
            : config.CollapseIntervalSeconds;

    private void TryScheduledTransfer()
    {
        // Synthetic policy: one attempt near each 30-second boundary, not player/AI behavior.
        if (_now < 10 || Math.Abs((_now % 30)) > .051) return;

        var source = _players.FirstOrDefault(p => p.LifeState == PlayerLifeState.Alive &&
            p.Debuffs.Any(d => d.Transferable && d.RemainingSeconds > 0));
        if (source is null) return;

        var target = _players.FirstOrDefault(p => !ReferenceEquals(p, source) &&
            p.LifeState == PlayerLifeState.Alive &&
            p.Debuffs.Count(d => d.RemainingSeconds > 0) < config.MaxActiveDebuffs);
        if (target is null) return;

        if (_random.NextDouble() > .9 ||
            !TransferRules.TryTransfer(source, target, _now,
                config.TransferCooldownSeconds, config.MaxActiveDebuffs))
            _rejectedTransfers++;
        else
            _successfulTransfers++;
    }

    private void ResolveOutcome()
    {
        var alive = _players.Where(p => p.LifeState == PlayerLifeState.Alive).ToList();
        if (alive.Count == 0) _outcome = "MutualCollapse";
        else if (alive.Count == 1)
        {
            _outcome = "LastSurvivor";
            _winner = alive[0].Id;
        }
    }

    private void ResolveTimeLimit()
    {
        var alive = _players.Where(p => p.LifeState == PlayerLifeState.Alive).ToList();
        if (alive.Count == 0) _outcome = "MutualCollapse";
        else
        {
            var highest = alive.Max(p => p.Vitality);
            var leaders = alive.Where(p => Math.Abs(p.Vitality - highest) < .0001).ToList();
            _outcome = leaders.Count == 1 ? "TimeLimit" : "Draw";
            _winner = leaders.Count == 1 ? leaders[0].Id : null;
        }
    }
}

internal static class SelfTest
{
    public static int Run()
    {
        var checks = new List<(string Name, Action Test)>
        {
            ("player state starts at configured vitality", () =>
            {
                var player = new PlayerState("P1", 100);
                if (player.Vitality != 100 || player.LifeState != PlayerLifeState.Alive)
                    throw new Exception("Initial state does not match configured values.");
            }),
            ("preset values are positive", () =>
            {
                foreach (var name in new[] { "default", "fast-decay", "slow-decay" })
                {
                    var p = BalancePreset.For(name);
                    if (p.StartingVitality <= 0 || p.TimeLimitSeconds <= 0 || p.MaxActiveDebuffs < 1 ||
                        p.TransferCooldownSeconds < 0 || p.DebuffDurationSeconds <= 0)
                        throw new Exception($"Invalid preset: {name}");
                }
            }),
            ("successful transfer moves exactly one burden and increments betrayal once", () =>
            {
                var source = new PlayerState("source", 80);
                var target = new PlayerState("target", 80);
                var burden = new Debuff("burden-1", .03, 20);
                source.Debuffs.Add(burden);
                if (!TransferRules.TryTransfer(source, target, 10, 5, 3))
                    throw new Exception("Expected transfer to succeed.");
                if (source.Debuffs.Contains(burden) || target.Debuffs.Count != 1 ||
                    !ReferenceEquals(target.Debuffs[0], burden))
                    throw new Exception("Burden was copied, lost, or not moved.");
                if (source.Betrayal != 1 || target.Betrayal != 0)
                    throw new Exception("Betrayal accounting is incorrect.");
            }),
            ("failed transfer does not change burden ownership or betrayal", () =>
            {
                var source = new PlayerState("source", 80);
                var target = new PlayerState("target", 80);
                var burden = new Debuff("burden-1", .03, 20);
                source.Debuffs.Add(burden);
                target.LifeState = PlayerLifeState.Spirit;
                if (TransferRules.TryTransfer(source, target, 10, 5, 3))
                    throw new Exception("Transfer to Spirit should fail.");
                if (!source.Debuffs.Contains(burden) || target.Debuffs.Count != 0 || source.Betrayal != 0)
                    throw new Exception("Rejected transfer mutated player state.");
            }),
            ("self-transfer is rejected", () =>
            {
                var player = new PlayerState("P1", 80);
                player.Debuffs.Add(new Debuff("burden", .03, 20));
                if (TransferRules.TryTransfer(player, player, 10, 5, 3) || player.Betrayal != 0)
                    throw new Exception("Self-transfer was accepted.");
            }),
            ("cooldown and target capacity are enforced", () =>
            {
                var source = new PlayerState("source", 80);
                var target = new PlayerState("target", 80);
                source.Debuffs.Add(new Debuff("source-burden", .03, 20));
                source.LastTransferAt = 8;
                if (TransferRules.TryTransfer(source, target, 10, 5, 3))
                    throw new Exception("Cooldown was not enforced.");
                source.LastTransferAt = double.NegativeInfinity;
                target.Debuffs.Add(new Debuff("a", .01, 20));
                target.Debuffs.Add(new Debuff("b", .01, 20));
                target.Debuffs.Add(new Debuff("c", .01, 20));
                if (TransferRules.TryTransfer(source, target, 10, 5, 3))
                    throw new Exception("Target capacity was not enforced.");
                if (source.Betrayal != 0 || source.Debuffs.Count != 1)
                    throw new Exception("Rejected transfer changed source state.");
            }),
            ("dead source cannot transfer", () =>
            {
                var source = new PlayerState("source", 0) { LifeState = PlayerLifeState.Spirit };
                var target = new PlayerState("target", 80);
                source.Debuffs.Add(new Debuff("burden", .03, 20));
                if (TransferRules.TryTransfer(source, target, 10, 5, 3))
                    throw new Exception("Spirit source was allowed to transfer.");
            }),
            ("simulation is deterministic for a fixed seed", () =>
            {
                var a = new MatchSimulation(BalancePreset.For("default"), 123).Run();
                var b = new MatchSimulation(BalancePreset.For("default"), 123).Run();
                if (a.Outcome != b.Outcome || Math.Abs(a.DurationSeconds - b.DurationSeconds) > .0001)
                    throw new Exception("Same seed produced different outcomes.");
                for (var i = 0; i < a.Players.Count; i++)
                    if (Math.Abs(a.Players[i].Vitality - b.Players[i].Vitality) > .0001 ||
                        a.Players[i].Betrayal != b.Players[i].Betrayal)
                        throw new Exception("Same seed produced different player state.");
            })
        };

        var failures = 0;
        foreach (var (name, test) in checks)
        {
            try { test(); Console.WriteLine($"PASS {name}"); }
            catch (Exception ex) { failures++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
        }

        Console.WriteLine($"{checks.Count - failures}/{checks.Count} checks passed.");
        return failures == 0 ? 0 : 1;
    }
}
