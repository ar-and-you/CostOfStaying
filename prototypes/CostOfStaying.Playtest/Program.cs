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

        // A fixed initial condition makes preset comparisons reproducible.
        _players[0].Debuffs.Add(new Debuff("initial-burden", config.DebuffDecayBonusPerSecond, config.DebuffDurationSeconds));

        const double step = .1;
        while (_now < config.TimeLimitSeconds && _outcome is null)
        {
            Tick(step);
            _now += step;
            TryScheduledTransfer();
            ResolveOutcome();
        }

        if (_outcome is null)
            ResolveTimeLimit();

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

            foreach (var debuff in player.Debuffs)
                debuff.Advance(seconds);
            player.Debuffs.RemoveAll(d => d.RemainingSeconds <= 0);

            if (_now + seconds >= player.NextCollapseAt)
            {
                player.Vitality = Math.Max(0, player.Vitality -
                    config.CollapseDecayIncreasePerSecond * 5);
                player.NextCollapseAt = _now + seconds + CurrentCollapseInterval();
                _collapseEvents++;
            }

            if (player.Vitality <= 0)
                player.LifeState = PlayerLifeState.Spirit;
        }
    }

    private double CurrentCollapseInterval() =>
        _players.Count(p => p.LifeState == PlayerLifeState.Alive) == 3
            ? config.ThreeAliveCollapseIntervalSeconds
            : config.CollapseIntervalSeconds;

    private void TryScheduledTransfer()
    {
        // Deterministic, low-frequency policy used only to compare system pressure.
        if (_now < 10 || Math.Abs((_now % 30) - .0) > .051)
            return;

        var source = _players.FirstOrDefault(p => p.LifeState == PlayerLifeState.Alive &&
            p.Debuffs.Any(d => d.Transferable));
        if (source is null) return;

        var target = _players.FirstOrDefault(p => p != source &&
            p.LifeState == PlayerLifeState.Alive &&
            p.Debuffs.Count < config.MaxActiveDebuffs);
        if (target is null) return;

        if (!TryTransfer(source, target))
            _rejectedTransfers++;
    }

    private bool TryTransfer(PlayerState source, PlayerState target)
    {
        if (source == target || source.LifeState != PlayerLifeState.Alive ||
            target.LifeState != PlayerLifeState.Alive ||
            _now - source.LastTransferAt < config.TransferCooldownSeconds ||
            target.Debuffs.Count >= config.MaxActiveDebuffs ||
            _random.NextDouble() > .9)
            return false;

        var burden = source.Debuffs.LastOrDefault(d => d.Transferable);
        if (burden is null) return false;

        source.Debuffs.Remove(burden);
        target.Debuffs.Add(new Debuff(burden.Id, burden.DecayBonus, burden.RemainingSeconds, burden.Transferable));
        source.Betrayal++;
        source.LastTransferAt = _now;
        _successfulTransfers++;
        return true;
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
            ("four players initialize at 100 vitality", () =>
            {
                var result = new MatchSimulation(BalancePreset.For("default"), 7).Run();
                if (result.Players.Count != 4) throw new Exception("Expected four players.");
                if (result.Players.Any(p => p.Vitality > 100)) throw new Exception("Vitality exceeded maximum.");
            }),
            ("preset values are positive", () =>
            {
                foreach (var name in new[] { "default", "fast-decay", "slow-decay" })
                {
                    var p = BalancePreset.For(name);
                    if (p.StartingVitality <= 0 || p.TimeLimitSeconds <= 0 || p.MaxActiveDebuffs < 1)
                        throw new Exception($"Invalid preset: {name}");
                }
            }),
            ("simulation is deterministic for a fixed seed", () =>
            {
                var a = new MatchSimulation(BalancePreset.For("default"), 123).Run();
                var b = new MatchSimulation(BalancePreset.For("default"), 123).Run();
                if (a.Outcome != b.Outcome || Math.Abs(a.DurationSeconds - b.DurationSeconds) > .0001)
                    throw new Exception("Same seed produced different outcomes.");
                for (var i = 0; i < a.Players.Count; i++)
                    if (Math.Abs(a.Players[i].Vitality - b.Players[i].Vitality) > .0001)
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
