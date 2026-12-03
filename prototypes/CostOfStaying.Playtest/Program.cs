using System.Globalization;
using CostOfStaying.Domain;

namespace CostOfStaying.Playtest;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Contains("--self-test", StringComparer.Ordinal))
            return SelfTest.Run();

        if (!TryReadOptions(args, out var presetName, out var seedText, out var optionError))
        {
            Console.Error.WriteLine(optionError);
            return 2;
        }
        if (!int.TryParse(seedText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seed))
        {
            Console.Error.WriteLine("--seed must be an integer.");
            return 2;
        }

        try
        {
            var preset = BalancePreset.For(presetName);
            var result = new MatchSimulation(preset, seed).Run();
            Console.WriteLine(result.ToReport(presetName, seed));
            return 0;
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
    }

    internal static bool TryReadOptions(
        string[] args, out string preset, out string seed, out string error)
    {
        preset = "default";
        seed = "42";
        error = string.Empty;
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < args.Length; i++)
        {
            var option = args[i];
            if (option is not "--preset" and not "--seed")
            {
                error = $"Unknown argument '{option}'. Supported options: --preset <name>, --seed <integer>.";
                return false;
            }
            if (!seen.Add(option))
            {
                error = $"Option '{option}' may only be supplied once.";
                return false;
            }
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                error = $"Option '{option}' requires a value.";
                return false;
            }

            var value = args[++i];
            if (option == "--preset") preset = value;
            else seed = value;
        }

        return true;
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

    public MatchConfig ToDomainConfig() => new()
    {
        StartingVitality = StartingVitality,
        BaseDecayPerSecond = BaseDecayPerSecond,
        CollapseDecayIncreasePerSecond = CollapseDecayIncreasePerSecond,
        CollapseIntervalSeconds = CollapseIntervalSeconds,
        CollapseIntervalThreeAliveSeconds = ThreeAliveCollapseIntervalSeconds,
        DebuffDurationSeconds = DebuffDurationSeconds,
        DebuffDecayBonusPerSecond = DebuffDecayBonusPerSecond,
        TransferCooldownSeconds = TransferCooldownSeconds,
        MaxActiveDebuffs = MaxActiveDebuffs,
        TransferRangeMeters = TransferRangeMeters,
        MatchTimeLimitSeconds = TimeLimitSeconds,
        PlayerCount = 4
    };
}

internal sealed record SimulationResult(
    double DurationSeconds,
    MatchOutcome Outcome,
    Guid? WinnerId,
    IReadOnlyList<Player> Players,
    IReadOnlyDictionary<Guid, string> Labels,
    int SuccessfulTransfers,
    int RejectedTransfers,
    int CollapseEvents)
{
    public string ToReport(string preset, int seed)
    {
        var lines = new List<string>
        {
            "CostOfStaying Domain-backed playtest prototype",
            $"preset={preset}; seed={seed}; duration={DurationSeconds.ToString("F1", CultureInfo.InvariantCulture)}s; outcome={Outcome}; winner={(WinnerId.HasValue ? Labels[WinnerId.Value] : "none")}",
            $"transfers.success={SuccessfulTransfers}; transfers.rejected={RejectedTransfers}; collapses={CollapseEvents}",
            "player_id,state,vitality,betrayal,active_debuffs,echo_fragments,witness_score"
        };
        lines.AddRange(Players.Select(p =>
            $"{Labels[p.Id]},{p.State},{p.Vitality.ToString("F2", CultureInfo.InvariantCulture)},{p.BetrayalPoints},{p.Debuffs.Count},{p.EchoFragments},{p.WitnessScore}"));
        lines.Add("RULES: state transitions, vitality, collapse, transfer, Spirit, vote and endgame are executed by CostOfStaying.Domain.");
        lines.Add("NOTE: transfer timing/target selection is synthetic; output is not human playtest evidence or approved balance.");
        lines.Add("NOTE: the batch simulation does not schedule votes, Echo collection or Spirit hints; direct Domain self-tests cover those actions.");
        return string.Join(Environment.NewLine, lines);
    }
}

internal sealed class MatchSimulation
{
    private readonly BalancePreset _preset;
    private readonly Random _random;
    private readonly ManualClock _clock = new();
    private readonly Match _match;
    private int _tick;
    private readonly Dictionary<Guid, string> _labels = new();
    private int _successfulTransfers;
    private int _rejectedTransfers;

    public MatchSimulation(BalancePreset preset, int seed)
    {
        _preset = preset;
        _random = new Random(seed);
        _match = new Match(Guid.NewGuid(), preset.ToDomainConfig(), _clock);

        for (var i = 1; i <= 4; i++)
        {
            var id = new Guid(i, 0, 0, new byte[8]);
            _labels[id] = $"P{i}";
            _match.AddPlayer(id);
        }

        _match.Start();
        _match.Players[PlayerId(1)].Debuffs.Add(
            new Debuff("prototype-initial-burden", preset.DebuffDecayBonusPerSecond,
                preset.DebuffDurationSeconds, transferable: true));
    }

    public SimulationResult Run()
    {
        const double step = .1;
        while (_match.State != MatchState.Completed && _clock.NowSeconds < _preset.TimeLimitSeconds)
        {
            _clock.Advance(step);
            _tick++;
            _match.Tick(step);
            TrySyntheticTransfer();
        }

        return new SimulationResult(
            _clock.NowSeconds,
            _match.Outcome,
            _match.WinnerId,
            _match.Players.Values.OrderBy(p => _labels[p.Id], StringComparer.Ordinal).ToArray(),
            _labels,
            _successfulTransfers,
            _rejectedTransfers,
            _match.Events.Count(e => e.Kind == DomainEventKind.CollapseApplied));
    }

    // Integer ticks avoid floating-point modulo drift at synthetic 30-second transfer boundaries.
    private void TrySyntheticTransfer()
    {
        // Experiment policy only: one random attempt at each 30-second boundary.
        if (_match.State != MatchState.Running && _match.State != MatchState.VoteOpen)
            return;
        if (_tick < 100 || _tick % 300 != 0 || _random.NextDouble() > .1)
            return;

        var source = _match.Players.Values
            .Where(p => p.State == PlayerState.Alive && p.Debuffs.Any(d => d.Transferable))
            .OrderBy(p => _labels[p.Id], StringComparer.Ordinal)
            .FirstOrDefault();
        if (source is null) return;

        var target = _match.Players.Values
            .Where(p => p.Id != source.Id && p.State == PlayerState.Alive && p.Debuffs.Count < _preset.MaxActiveDebuffs)
            .OrderBy(p => _labels[p.Id], StringComparer.Ordinal)
            .FirstOrDefault();
        if (target is null) return;

        var result = _match.TryTransfer(source.Id, target.Id, _preset.TransferRangeMeters,
            $"prototype-{_tick}");
        if (result == Match.TransferResult.Success) _successfulTransfers++;
        else _rejectedTransfers++;
    }

    private static Guid PlayerId(int index) => new(index, 0, 0, new byte[8]);
}

internal static class SelfTest
{
    public static int Run()
    {
        var checks = new List<(string Name, Action Test)>
        {
            ("CLI rejects unknown, duplicate and valueless options", () =>
            {
                if (Program.TryReadOptions(new[] { "--unknown" }, out _, out _, out _) ||
                    Program.TryReadOptions(new[] { "--seed" }, out _, out _, out _) ||
                    Program.TryReadOptions(new[] { "--seed", "1", "--seed", "2" }, out _, out _, out _) ||
                    Program.TryReadOptions(new[] { "--preset", "default", "extra" }, out _, out _, out _))
                    throw new Exception("Malformed CLI arguments were accepted.");
                if (!Program.TryReadOptions(new[] { "--seed", "123", "--preset", "fast-decay" },
                    out var preset, out var seed, out _) || preset != "fast-decay" || seed != "123")
                    throw new Exception("Valid CLI arguments were not parsed.");
            }),
            ("presets map to valid Domain configuration", () =>
            {
                foreach (var name in new[] { "default", "fast-decay", "slow-decay" })
                {
                    var config = BalancePreset.For(name).ToDomainConfig();
                    _ = new Match(Guid.NewGuid(), config, new ManualClock());
                    if (config.PlayerCount != 4 || config.StartingVitality != 100)
                        throw new Exception($"Unexpected Domain configuration for {name}.");
                }
            }),
            ("Domain initializes four living players at configured vitality", () =>
            {
                var match = TestMatch.Create();
                if (match.Players.Count != 4 || match.Players.Values.Any(p =>
                    p.State != PlayerState.Alive || p.Vitality != 100))
                    throw new Exception("Domain player initialization mismatch.");
            }),
            ("Domain transfer moves burden and increments Betrayal once", () =>
            {
                var (match, _, source, target) = TestMatch.CreateWithTransferBurden();
                var result = match.TryTransfer(source, target, 1, "move-1");
                if (result != Match.TransferResult.Success ||
                    match.Players[source].Debuffs.Count != 0 ||
                    match.Players[target].Debuffs.Single().Id != "test-burden" ||
                    match.Players[source].BetrayalPoints != 1)
                    throw new Exception("Domain transfer behavior mismatch.");
            }),
            ("Domain rejects invalid range without gameplay mutation", () =>
            {
                var (match, _, source, target) = TestMatch.CreateWithTransferBurden();
                var result = match.TryTransfer(source, target, 2.01, "range-1");
                if (result != Match.TransferResult.RejectedOutOfRange ||
                    match.Players[source].Debuffs.Count != 1 ||
                    match.Players[target].Debuffs.Count != 0 ||
                    match.Players[source].BetrayalPoints != 0)
                    throw new Exception("Out-of-range rejection mutated gameplay state.");
            }),
            ("Domain rejects cooldown and duplicate request", () =>
            {
                var (match, clock, source, target) = TestMatch.CreateWithTransferBurden();
                if (match.TryTransfer(source, target, 1, "once") != Match.TransferResult.Success)
                    throw new Exception("Initial transfer failed.");
                match.Players[source].Debuffs.Add(new Debuff("second", .01, 20, true));
                if (match.TryTransfer(source, target, 1, "twice") != Match.TransferResult.RejectedCooldown ||
                    match.TryTransfer(source, target, 1, "once") != Match.TransferResult.RejectedDuplicateRequest ||
                    match.Players[source].BetrayalPoints != 1)
                    throw new Exception("Domain cooldown/idempotency behavior mismatch.");
            }),
            ("Domain rejects target capacity without moving burden", () =>
            {
                var (match, _, source, target) = TestMatch.CreateWithTransferBurden();
                for (var i = 0; i < 3; i++)
                    match.Players[target].Debuffs.Add(new Debuff($"full-{i}", .01, 20, true));
                if (match.TryTransfer(source, target, 1, "full-1") != Match.TransferResult.RejectedTargetFull ||
                    match.Players[source].Debuffs.Count != 1 || match.Players[source].BetrayalPoints != 0)
                    throw new Exception("Domain target-capacity rule mismatch.");
            }),
            ("Spirit transition is performed once by Domain Tick", () =>
            {
                var (match, clock, playerId, _) = TestMatch.CreateWithSpirit();
                if (match.Players[playerId].State != PlayerState.Spirit)
                    throw new Exception("Expected Domain to transition player to Spirit.");
                var deathEvents = match.Events.Count(e => e.Kind == DomainEventKind.PlayerDied && e.PlayerId == playerId);
                clock.Advance(1);
                match.Tick(1);
                if (match.Players[playerId].State != PlayerState.Spirit ||
                    match.Events.Count(e => e.Kind == DomainEventKind.PlayerDied && e.PlayerId == playerId) != deathEvents)
                    throw new Exception("Spirit transition was repeated.");
            }),
            ("Spirit cannot transfer and can collect each Echo only once", () =>
            {
                var (match, _, spiritId, aliveId) = TestMatch.CreateWithSpirit();
                match.Players[spiritId].Debuffs.Add(new Debuff("spirit-burden", .01, 10, true));
                if (match.TryTransfer(spiritId, aliveId, 1, "spirit-transfer") != Match.TransferResult.RejectedNotAlive)
                    throw new Exception("Spirit was allowed to transfer.");
                if (!match.CollectEcho(spiritId, "echo-1") || match.CollectEcho(spiritId, "echo-1") ||
                    match.Players[spiritId].WitnessScore != 1)
                    throw new Exception("Domain Echo collection rule mismatch.");
                if (match.CollectEcho(aliveId, "echo-alive"))
                    throw new Exception("Alive player collected a Spirit Echo.");
            }),
            ("Spirit hint cooldown is enforced by Domain", () =>
            {
                var (match, clock, spiritId, _) = TestMatch.CreateWithSpirit();
                if (!match.TrySendHint(spiritId, "first") || match.TrySendHint(spiritId, "too-soon"))
                    throw new Exception("Domain hint cooldown was not enforced.");
                clock.Advance(15);
                match.Tick(15);
                if (!match.TrySendHint(spiritId, "after-cooldown"))
                    throw new Exception("Domain hint did not recover after cooldown.");
            }),
            ("report rows remain parseable under comma-decimal cultures", () =>
            {
                var previousCulture = CultureInfo.CurrentCulture;
                try
                {
                    CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                    var report = new MatchSimulation(BalancePreset.For("default"), 123)
                        .Run()
                        .ToReport("default", 123);
                    var playerRows = report.Split(Environment.NewLine)
                        .Where(line => line.StartsWith('P'))
                        .ToArray();
                    if (playerRows.Length != 4 || playerRows.Any(row => row.Split(',').Length != 7))
                        throw new Exception("Player report rows must retain seven invariant CSV columns.");
                    if (!report.Contains("duration=", StringComparison.Ordinal))
                        throw new Exception("Duration metadata is missing.");
                }
                finally
                {
                    CultureInfo.CurrentCulture = previousCulture;
                }
            }),
            ("Domain applies vitality decay from supplied simulation time", new Action(() =>
            {
                var (match, clock, ids) = TestMatch.CreateFourPlayerMatch(configure: config =>
                {
                    config.BaseDecayPerSecond = 2;
                    config.CollapseIntervalSeconds = 100;
                    config.CollapseIntervalThreeAliveSeconds = 100;
                    config.CollapseDecayIncreasePerSecond = 0;
                    config.DebuffDecayBonusPerSecond = 0;
                });
                clock.Advance(5);
                match.Tick(5);
                if (ids.Any(id => Math.Abs(match.Players[id].Vitality - 90) > 1e-9))
                    throw new Exception("Domain vitality decay did not use the supplied five-second tick.");
            })),
            ("Domain applies Collapse and increases decay for each alive player", new Action(() =>
            {
                var (match, clock, ids) = TestMatch.CreateFourPlayerMatch(configure: config =>
                {
                    config.BaseDecayPerSecond = 0;
                    config.CollapseIntervalSeconds = 1;
                    config.CollapseIntervalThreeAliveSeconds = 1;
                    config.CollapseDecayIncreasePerSecond = 0.5;
                    config.DebuffDecayBonusPerSecond = 0.3;
                    config.DebuffDurationSeconds = 10;
                });
                clock.Advance(1);
                match.Tick(1);
                if (ids.Any(id => match.Players[id].Debuffs.Count != 1 ||
                    Math.Abs(match.Players[id].BaseDecayPerSecond - 0.5) > 1e-9))
                    throw new Exception("Domain Collapse did not apply one debuff and decay increase per player.");
                if (match.Events.Count(e => e.Kind == DomainEventKind.CollapseApplied) != 4)
                    throw new Exception("Domain did not emit one Collapse event per alive player.");
            })),
            ("Domain opens vote when alive count becomes three", new Action(() =>
            {
                var (match, clock, ids) = TestMatch.CreateFourPlayerMatch(configure: config =>
                {
                    config.BaseDecayPerSecond = 0.1;
                    config.CollapseIntervalSeconds = 100;
                    config.CollapseIntervalThreeAliveSeconds = 100;
                });
                match.Players[ids[3]].Debuffs.Add(new Debuff("vote-trigger", 200, 60, true));
                clock.Advance(1);
                match.Tick(1);
                if (match.State != MatchState.VoteOpen || match.Votes.Count != 3)
                    throw new Exception("Domain did not open a three-player vote.");
            })),
            ("Domain unanimous vote ends as CollectiveSurrender", new Action(() =>
            {
                var (match, clock, ids) = TestMatch.CreateFourPlayerMatch(configure: config =>
                {
                    config.BaseDecayPerSecond = 0.1;
                    config.CollapseIntervalSeconds = 100;
                    config.CollapseIntervalThreeAliveSeconds = 100;
                });
                match.Players[ids[3]].Debuffs.Add(new Debuff("vote-trigger", 200, 60, true));
                clock.Advance(1);
                match.Tick(1);
                foreach (var id in ids.Take(3))
                    if (!match.CastVote(id, VoteChoice.Yes))
                        throw new Exception("Domain rejected an eligible unanimous Yes vote.");
                if (match.State != MatchState.Completed || match.Outcome != MatchOutcome.CollectiveSurrender)
                    throw new Exception("Domain unanimous vote did not end the match.");
            })),
            ("Domain non-unanimous vote timeout returns to Running", new Action(() =>
            {
                var (match, clock, ids) = TestMatch.CreateFourPlayerMatch(configure: config =>
                {
                    config.BaseDecayPerSecond = 0.1;
                    config.CollapseIntervalSeconds = 100;
                    config.CollapseIntervalThreeAliveSeconds = 100;
                });
                match.Players[ids[3]].Debuffs.Add(new Debuff("vote-trigger", 200, 60, true));
                clock.Advance(1);
                match.Tick(1);
                match.CastVote(ids[0], VoteChoice.Yes);
                match.CastVote(ids[1], VoteChoice.Yes);
                clock.Advance(20);
                match.Tick(20);
                if (match.State != MatchState.Running || match.Outcome != MatchOutcome.None)
                    throw new Exception("Domain did not resume after a non-unanimous vote.");
            })),
            ("Domain LastSurvivor takes precedence at the time limit", new Action(() =>
            {
                var (match, clock, ids) = TestMatch.CreateFourPlayerMatch(timeLimit: 1, configure: config =>
                {
                    config.BaseDecayPerSecond = 0.1;
                    config.CollapseIntervalSeconds = 100;
                    config.CollapseIntervalThreeAliveSeconds = 100;
                });
                for (var i = 1; i < ids.Length; i++)
                    match.Players[ids[i]].Debuffs.Add(new Debuff($"time-limit-{i}", 200, 60, true));
                clock.Advance(1);
                match.Tick(1);
                if (match.Outcome != MatchOutcome.LastSurvivor || match.WinnerId != ids[0])
                    throw new Exception("Domain time-limit precedence did not select the last survivor.");
            })),
            ("Domain time limit resolves equal top vitality as Draw", new Action(() =>
            {
                var (match, clock, ids) = TestMatch.CreateFourPlayerMatch(timeLimit: 1, configure: config =>
                {
                    config.BaseDecayPerSecond = 0.1;
                    config.CollapseIntervalSeconds = 100;
                    config.CollapseIntervalThreeAliveSeconds = 100;
                });
                clock.Advance(1);
                match.Tick(1);
                if (match.Outcome != MatchOutcome.Draw || match.WinnerId.HasValue)
                    throw new Exception("Domain did not resolve a top-vitality tie as Draw.");
            })),
            ("Domain-backed simulation is deterministic for a fixed seed", () =>
            {
                var a = new MatchSimulation(BalancePreset.For("default"), 123).Run();
                var b = new MatchSimulation(BalancePreset.For("default"), 123).Run();
                if (a.Outcome != b.Outcome || Math.Abs(a.DurationSeconds - b.DurationSeconds) > 1e-9 ||
                    a.SuccessfulTransfers != b.SuccessfulTransfers || a.RejectedTransfers != b.RejectedTransfers)
                    throw new Exception("Same seed produced different match results.");
                for (var i = 0; i < a.Players.Count; i++)
                    if (Math.Abs(a.Players[i].Vitality - b.Players[i].Vitality) > 1e-9 ||
                        a.Players[i].BetrayalPoints != b.Players[i].BetrayalPoints ||
                        a.Players[i].State != b.Players[i].State)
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

internal static class TestMatch
{
    public static Match Create()
    {
        var match = new Match(Guid.NewGuid(), Config(), new ManualClock());
        for (var i = 1; i <= 4; i++) match.AddPlayer(PlayerId(i));
        match.Start();
        return match;
    }

    public static (Match Match, ManualClock Clock, Guid[] Players) CreateFourPlayerMatch(
        double timeLimit = 1200,
        Action<MatchConfig>? configure = null)
    {
        var config = Config();
        config.VoteDurationSeconds = 20;
        config.MatchTimeLimitSeconds = timeLimit;
        configure?.Invoke(config);
        var clock = new ManualClock();
        var match = new Match(Guid.NewGuid(), config, clock);
        var ids = new Guid[4];
        for (var i = 0; i < ids.Length; i++)
        {
            ids[i] = PlayerId(i + 1);
            match.AddPlayer(ids[i]);
        }
        match.Start();
        return (match, clock, ids);
    }

    public static (Match Match, ManualClock Clock, Guid Source, Guid Target) CreateWithTransferBurden()
    {
        var clock = new ManualClock();
        var match = new Match(Guid.NewGuid(), Config(), clock);
        for (var i = 1; i <= 4; i++) match.AddPlayer(PlayerId(i));
        match.Start();
        match.Players[PlayerId(1)].Debuffs.Add(new Debuff("test-burden", .05, 30, true));
        return (match, clock, PlayerId(1), PlayerId(2));
    }

    public static (Match Match, ManualClock Clock, Guid Spirit, Guid Alive) CreateWithSpirit()
    {
        var config = Config();
        config.BaseDecayPerSecond = .1;
        var clock = new ManualClock();
        var match = new Match(Guid.NewGuid(), config, clock);
        for (var i = 1; i <= 4; i++) match.AddPlayer(PlayerId(i));
        match.Start();
        match.Players[PlayerId(1)].Debuffs.Add(new Debuff("lethal-test-burden", 200, 30, true));
        clock.Advance(1);
        match.Tick(1);
        return (match, clock, PlayerId(1), PlayerId(2));
    }

    private static MatchConfig Config() => new()
    {
        StartingVitality = 100,
        BaseDecayPerSecond = 0,
        CollapseDecayIncreasePerSecond = 0,
        CollapseIntervalSeconds = 1000,
        CollapseIntervalThreeAliveSeconds = 1000,
        DebuffDurationSeconds = 30,
        DebuffDecayBonusPerSecond = .05,
        TransferCooldownSeconds = 5,
        MaxActiveDebuffs = 3,
        TransferRangeMeters = 2,
        HintCooldownSeconds = 15,
        MatchTimeLimitSeconds = 1200,
        PlayerCount = 4
    };

    private static Guid PlayerId(int index) => new(index, 0, 0, new byte[8]);
}
