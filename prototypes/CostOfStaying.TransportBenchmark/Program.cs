namespace CostOfStaying.TransportBenchmark;

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CostOfStaying;
using CostOfStaying.Core;
using CostOfStaying.Core.Contracts;
using CostOfStaying.Core.Domain;
using CostOfStaying.Domain;
using CostOfStaying.Host;
using CostOfStaying.Server.Runtime;
using DomainMatch = CostOfStaying.Domain.Match;
using DomainPlayer = CostOfStaying.Domain.Player;

internal static class Program
{
    private const int ExitSuccess = 0;
    private const int ExitInvalidArguments = 1;
    private const int ExitDeterminismFailure = 2;
    private const int ExitWallClockBudgetExceeded = 3;
    private const int ExitMetricBudgetExceeded = 4;
    private const int ExitEvidenceSetupFailure = 5;

    public static async Task<int> Main(string[] args)
    {
        string? scenarioPath = null;
        string? outDir = null;
        string? sourceCommit = null;
        double wallBudgetSeconds = 300;

        for (int i = 0; i < args.Length - 1; i += 2)
        {
            switch (args[i])
            {
                case "--scenario":
                    scenarioPath = args[i + 1];
                    break;
                case "--out":
                    outDir = args[i + 1];
                    break;
                case "--source-commit":
                    sourceCommit = args[i + 1];
                    break;
                case "--wall-budget-seconds":
                    if (!double.TryParse(args[i + 1], CultureInfo.InvariantCulture, out wallBudgetSeconds))
                        return Fail(ExitInvalidArguments, $"--wall-budget-seconds is not a number: {args[i + 1]}");
                    break;
                default:
                    return Fail(ExitInvalidArguments, $"Unknown argument: {args[i]}");
            }
        }

        if (string.IsNullOrWhiteSpace(sourceCommit))
            return Fail(ExitEvidenceSetupFailure, "Evidence requires a verifiable source commit. Pass --source-commit (e.g. the CI head SHA).");

        scenarioPath ??= "tools/playtest/transport_scenario_v1.json";
        if (!File.Exists(scenarioPath))
            return Fail(ExitEvidenceSetupFailure, $"Scenario contract not found: {scenarioPath}");

        ScenarioSpec scenario;
        try
        {
            scenario = ScenarioSpec.Load(scenarioPath);
        }
        catch (Exception ex)
        {
            return Fail(ExitEvidenceSetupFailure, $"Scenario contract could not be parsed: {ex.Message}");
        }

        outDir ??= "benchmark-artifacts";
        Directory.CreateDirectory(outDir);

        var stopwatch = Stopwatch.StartNew();
        var runs = new List<RunEvidence>();
        string? determinismFailure = null;
        var budgetBreaches = new List<string>();
        double memoryPeakBytes = 0;

        foreach (int size in scenario.SessionSizes)
        {
            foreach (TransportProfile profile in scenario.Profiles)
            {
                Guid domainMatchId = Guid.NewGuid();
                Guid[] playerIds = Enumerable.Range(0, size).Select(_ => Guid.NewGuid()).ToArray();

                ScenarioRun first = await ScenarioRun.ExecuteAsync(scenario, size, profile, domainMatchId, playerIds);
                ScenarioRun second = await ScenarioRun.ExecuteAsync(scenario, size, profile, domainMatchId, playerIds);

                memoryPeakBytes = Math.Max(memoryPeakBytes, GC.GetTotalMemory(forceFullCollection: true));

                if (first.CanonicalJson != second.CanonicalJson)
                {
                    determinismFailure =
                        $"size={size} profile={profile.Id}: canonical replay snapshot differs between two identical runs.";
                }

                budgetBreaches.AddRange(EvaluateBudgets(scenario, size, profile, first));

                runs.Add(new RunEvidence(size, profile.Id, first, second));
                Console.WriteLine(
                    $"size={size} profile={profile.Id}: scheduled={first.Scheduled} accepted={first.Accepted} " +
                    $"duplicateRejected={first.DuplicateRejected} dropped={first.Dropped} " +
                    $"latencyP95={first.LatencyP95Ms:F1}ms");
            }
        }

        stopwatch.Stop();

        var evidence = new EvidenceDocument(
            SourceCommit: sourceCommit,
            ScenarioId: scenario.ScenarioId,
            SchemaVersion: scenario.SchemaVersion,
            Seed: scenario.Seed,
            Runtime: $".NET {Environment.Version}; in-memory deterministic harness (no real adapter/provider)",
            Platform: System.Runtime.InteropServices.RuntimeInformation.OSDescription,
            StartedAt: DateTimeOffset.UtcNow,
            RunId: Guid.NewGuid(),
            MeasurementKind: "in-memory-harness",
            WallClockSeconds: stopwatch.Elapsed.TotalSeconds,
            MemoryPeakBytes: memoryPeakBytes,
            Runs: runs,
            HarnessModel:
                "Transport impairment (latency/jitter/loss/duplicate/reorder) is simulated on a fixed-step " +
                "20 tick/s clock by a seeded in-process model between command emission and Core admission. " +
                "Latency and reconnect times are simulated milliseconds, not wall-clock network measurements. " +
                "These numbers characterize the bounded Host/admission/mailbox path only and must not be read as " +
                "adapter or provider performance.",
            BudgetBreaches: budgetBreaches,
            DeterminismFailure: determinismFailure);

        string jsonPath = Path.Combine(outDir, "transport-benchmark-evidence.json");
        File.WriteAllText(jsonPath, evidence.ToPrettyJson());
        File.WriteAllText(Path.Combine(outDir, "transport-benchmark-summary.md"), evidence.ToMarkdownSummary());
        Console.WriteLine($"evidence written: {jsonPath}");

        if (determinismFailure is not null)
            return Fail(ExitDeterminismFailure, determinismFailure);
        if (budgetBreaches.Count > 0)
            return Fail(ExitMetricBudgetExceeded, $"Metric budget breaches: {string.Join("; ", budgetBreaches)}");
        if (stopwatch.Elapsed.TotalSeconds > wallBudgetSeconds)
            return Fail(ExitWallClockBudgetExceeded,
                $"Benchmark wall-clock {stopwatch.Elapsed.TotalSeconds:F1}s exceeded budget {wallBudgetSeconds:F1}s.");

        return ExitSuccess;
    }

    private static List<string> EvaluateBudgets(ScenarioSpec scenario, int size, TransportProfile profile, ScenarioRun run)
    {
        var breaches = new List<string>();
        double? latencyP95Budget = profile.Id switch
        {
            "degraded-mobile" => scenario.LatencyP95BudgetDegradedMs,
            _ => scenario.LatencyP95BudgetNominalMs,
        };
        if (latencyP95Budget is not null && run.LatencyP95Ms > latencyP95Budget)
            breaches.Add($"size={size} profile={profile.Id}: latency p95 {run.LatencyP95Ms:F1}ms > budget {latencyP95Budget}ms");

        double? reconnectP95Budget = profile.Id switch
        {
            "degraded-mobile" => scenario.ReconnectP95BudgetDegradedMs,
            _ => scenario.ReconnectP95BudgetNominalMs,
        };
        if (profile.ReconnectAttempts > 0 && reconnectP95Budget is not null &&
            run.ReconnectTimesMs.Count > 0 && run.ReconnectP95Ms > reconnectP95Budget)
            breaches.Add($"size={size} profile={profile.Id}: reconnect p95 {run.ReconnectP95Ms:F1}ms > budget {reconnectP95Budget}ms");

        double messagesPerPlayerSecond = size > 0 ? run.Scheduled / (size * scenario.DurationSeconds) : 0;
        if (scenario.MaxMessagesPerPlayerSecond is not null && messagesPerPlayerSecond > scenario.MaxMessagesPerPlayerSecond)
            breaches.Add($"size={size} profile={profile.Id}: emission rate {messagesPerPlayerSecond:F2}/player/s > budget {scenario.MaxMessagesPerPlayerSecond}");

        if (scenario.MemoryPeakBudgetBytes is not null && run.MemoryPeakBytes > scenario.MemoryPeakBudgetBytes)
            breaches.Add($"size={size} profile={profile.Id}: memory peak {run.MemoryPeakBytes} bytes > budget {scenario.MemoryPeakBudgetBytes}");

        return breaches;
    }

    private static int Fail(int code, string message)
    {
        Console.Error.WriteLine($"transport-benchmark: {message}");
        return code;
    }

    private sealed record ScenarioSpec(
        int SchemaVersion,
        string ScenarioId,
        uint Seed,
        int TickHz,
        double DurationSeconds,
        double CommandRatePerPlayerPerSecond,
        int[] SessionSizes,
        TransportProfile[] Profiles,
        double? LatencyP95BudgetNominalMs,
        double? LatencyP95BudgetDegradedMs,
        double? ReconnectP95BudgetNominalMs,
        double? ReconnectP95BudgetDegradedMs,
        double? MaxMessagesPerPlayerSecond,
        double? MemoryPeakBudgetBytes)
    {
        public static ScenarioSpec Load(string path)
        {
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = document.RootElement;
            JsonElement simulation = root.GetProperty("simulation");

            double? latencyNominal = null;
            double? latencyDegraded = null;
            double? reconnectNominal = null;
            double? reconnectDegraded = null;
            double? maxMessagesPerPlayerSecond = null;
            double? memoryPeakBudgetBytes = null;

            foreach (JsonElement metric in root.GetProperty("metrics").EnumerateArray())
            {
                string id = metric.GetProperty("id").GetString()!;
                if (!metric.TryGetProperty("budget", out JsonElement budget))
                    continue;

                if (id == "command_latency")
                {
                    latencyNominal = GetOptionalNumber(budget, "nominal-mobile_p95");
                    latencyDegraded = GetOptionalNumber(budget, "degraded-mobile_p95");
                }
                else if (id == "reconnect_time")
                {
                    reconnectNominal = GetOptionalNumber(budget, "nominal-mobile_p95");
                    reconnectDegraded = GetOptionalNumber(budget, "degraded-mobile_p95");
                }
                else if (id == "messages_sent")
                {
                    maxMessagesPerPlayerSecond = GetOptionalNumber(budget, "maximum_per_player_second");
                }
                else if (id == "memory_peak")
                {
                    memoryPeakBudgetBytes = GetOptionalNumber(budget, "maximum");
                }
            }

            return new ScenarioSpec(
                SchemaVersion: root.GetProperty("schema_version").GetInt32(),
                ScenarioId: root.GetProperty("scenario_id").GetString()!,
                Seed: (uint)simulation.GetProperty("seed").GetInt64(),
                TickHz: simulation.GetProperty("tick_hz").GetInt32(),
                DurationSeconds: simulation.GetProperty("duration_seconds").GetDouble(),
                CommandRatePerPlayerPerSecond: simulation.GetProperty("command_rate_per_player_per_second").GetDouble(),
                SessionSizes: simulation.GetProperty("session_sizes").EnumerateArray().Select(e => e.GetInt32()).ToArray(),
                Profiles: root.GetProperty("profiles").EnumerateArray()
                    .Select(p => new TransportProfile(
                        Id: p.GetProperty("id").GetString()!,
                        OneWayLatencyMs: p.GetProperty("one_way_latency_ms").GetDouble(),
                        JitterMs: p.GetProperty("jitter_ms").GetDouble(),
                        PacketLossRate: p.GetProperty("packet_loss_rate").GetDouble(),
                        DuplicateRate: p.GetProperty("duplicate_rate").GetDouble(),
                        ReorderRate: p.GetProperty("reorder_rate").GetDouble(),
                        ReconnectAttempts: p.GetProperty("reconnect_attempts").GetInt32()))
                    .ToArray(),
                LatencyP95BudgetNominalMs: latencyNominal,
                LatencyP95BudgetDegradedMs: latencyDegraded,
                ReconnectP95BudgetNominalMs: reconnectNominal,
                ReconnectP95BudgetDegradedMs: reconnectDegraded,
                MaxMessagesPerPlayerSecond: maxMessagesPerPlayerSecond,
                MemoryPeakBudgetBytes: memoryPeakBudgetBytes);
        }

        private static double? GetOptionalNumber(JsonElement element, string name)
        {
            return element.TryGetProperty(name, out JsonElement value) ? value.GetDouble() : null;
        }
    }

    private sealed record TransportProfile(
        string Id,
        double OneWayLatencyMs,
        double JitterMs,
        double PacketLossRate,
        double DuplicateRate,
        double ReorderRate,
        int ReconnectAttempts);

    private sealed record ScenarioRun
    {
        public required int SessionSize { get; init; }
        public required string ProfileId { get; init; }
        public required int Scheduled { get; init; }
        public required int Dropped { get; init; }
        public required int Delivered { get; init; }
        public required int DuplicateDelivered { get; init; }
        public required int Accepted { get; init; }
        public required int DuplicateRejected { get; init; }
        public required int Unauthorized { get; init; }
        public required int RejectedOther { get; init; }
        public required int HandlerSucceeded { get; init; }
        public required int HandlerFailed { get; init; }
        public required double LatencyP50Ms { get; init; }
        public required double LatencyP95Ms { get; init; }
        public required double LatencyMaxMs { get; init; }
        public required List<double> ReconnectTimesMs { get; init; }
        public required double ReconnectP95Ms { get; init; }
        public required double MemoryPeakBytes { get; init; }
        public required IReadOnlyList<string> FinalStateDigest { get; init; }
        public required string CanonicalJson { get; init; }
        public required string CanonicalHash { get; init; }

        public static async Task<ScenarioRun> ExecuteAsync(
            ScenarioSpec scenario,
            int sessionSize,
            TransportProfile profile,
            Guid domainMatchId,
            Guid[] domainPlayerIds)
        {
            var rng = new DeterministicRandom(scenario.Seed);
            double tickMs = 1000.0 / scenario.TickHz;
            int durationTicks = (int)Math.Round(scenario.DurationSeconds * scenario.TickHz);
            int emissionPeriod = Math.Max(1, (int)Math.Round(scenario.TickHz / scenario.CommandRatePerPlayerPerSecond));

            var matchId = new MatchId(910);
            CoreComposition composition = CoreComposition.Create(matchId);
            SessionRegistry sessions = composition.CreateSessionRegistry(sessionSize * 8);
            IMatchPlayerRegistry membership = composition.CreateMatchPlayerRegistry(matchId, sessionSize);
            CommandAdmissionQueue<string> queue =
                composition.CreateCommandAdmissionQueue<string>(32, sessionSize * 4, sessionSize * 8);
            IMatchCommandAdmissionService<string> admission =
                composition.CreateMatchCommandAdmissionService(sessions, membership, queue);

            var actors = new ActorId[sessionSize];
            var sequences = new uint[sessionSize];
            var currentSessions = new ISessionLifecycle[sessionSize];
            uint sessionIdCounter = 0;

            for (int i = 0; i < sessionSize; i++)
            {
                actors[i] = new ActorId((ulong)(i + 1));
                ISessionLifecycle lifecycle = composition.CreateSessionLifecycle(new SessionId(++sessionIdCounter));
                AssertRegistry(sessions.Register(lifecycle));
                AssertRegistry(lifecycle.TryAuthenticate(actors[i]));
                currentSessions[i] = lifecycle;
            }

            var clock = new ManualClock();
            var mappings = new IdentityMappingRegistry();
            var runtime = new TrustedMatchRuntime(
                matchId,
                domainMatchId,
                new MatchConfig { PlayerCount = sessionSize },
                clock,
                membership,
                mappings,
                mailboxCapacity: sessionSize * 32,
                maximumFrameDeltaSignalSeconds: 1.0);
            Task consumer = runtime.RunAsync();

            for (int i = 0; i < sessionSize; i++)
            {
                AssertMailbox(runtime.TryAddPlayer(actors[i], domainPlayerIds[i], out Task<Result<Guid>>? add));
                Result<Guid> added = await add!.WaitAsync(TimeSpan.FromSeconds(10));
                AssertRegistry(added.IsSuccess ? Result.Success() : Result.Failure(added.ErrorCode));
            }

            AssertMailbox(runtime.TryStartMatch(out Task<Result>? start));
            Result started = await start!.WaitAsync(TimeSpan.FromSeconds(10));
            AssertRegistry(started);

            var scheduledFrames = new List<PendingFrame>();
            int scheduled = 0;
            int dropped = 0;
            int delivered = 0;
            int duplicateDelivered = 0;
            int accepted = 0;
            int duplicateRejected = 0;
            int unauthorized = 0;
            int rejectedOther = 0;
            int handlerSucceeded = 0;
            int handlerFailed = 0;
            var latencySamples = new List<double>();
            var reconnectTimesMs = new List<double>();
            var reconnectPending = new List<(int Attempt, long DisconnectTick)>();
            int reconnectsDone = 0;

            for (int tick = 1; tick <= durationTicks; tick++)
            {
                if (profile.ReconnectAttempts > 0 && reconnectsDone < profile.ReconnectAttempts)
                {
                    long nextDisconnectTick = durationTicks * (reconnectsDone + 1) / (profile.ReconnectAttempts + 1);
                    if (tick >= nextDisconnectTick)
                    {
                        AssertRegistry(currentSessions[0].TryDisconnect());
                        ISessionLifecycle fresh = composition.CreateSessionLifecycle(new SessionId(++sessionIdCounter));
                        AssertRegistry(sessions.Register(fresh));
                        AssertRegistry(fresh.TryAuthenticate(actors[0]));
                        currentSessions[0] = fresh;
                        sequences[0] = 0;
                        reconnectPending.Add((reconnectsDone, tick));
                        reconnectsDone++;
                    }
                }

                for (int player = 0; player < sessionSize; player++)
                {
                    if ((tick + player) % emissionPeriod != 0)
                        continue;

                    scheduled++;
                    sequences[player]++;

                    if (rng.NextDouble() < profile.PacketLossRate)
                    {
                        dropped++;
                        continue;
                    }

                    double latencyMs = profile.OneWayLatencyMs + (rng.NextDouble() * 2.0 - 1.0) * profile.JitterMs;
                    int latencyTicks = Math.Max(0, (int)Math.Round(latencyMs / tickMs));
                    bool duplicated = rng.NextDouble() < profile.DuplicateRate;

                    int firstExtraTicks = rng.NextDouble() < profile.ReorderRate ? 1 + rng.Next(2) : 0;
                    scheduledFrames.Add(new PendingFrame(tick, tick + latencyTicks + firstExtraTicks, player, sequences[player], false));

                    if (duplicated)
                        scheduledFrames.Add(new PendingFrame(tick, tick + latencyTicks + 1 + rng.Next(2), player, sequences[player], true));
                }

                List<PendingFrame> dueFrames = scheduledFrames.Where(frame => frame.DeliveryTick <= tick).ToList();
                if (dueFrames.Count > 0)
                {
                    scheduledFrames.RemoveAll(frame => frame.DeliveryTick <= tick);
                }

                foreach (PendingFrame frame in dueFrames)
                {
                    delivered++;
                    if (frame.IsDuplicate)
                        duplicateDelivered++;

                    ISessionLifecycle frameSession = currentSessions[frame.Player];
                    Result admitted = admission.TryAdmit(new CommandEnvelope<string>(
                        frameSession.SessionId,
                        new CommandSequenceId(frame.Sequence),
                        new ServerTick((ulong)tick),
                        $"p{frame.Player}-s{frame.Sequence}"));

                    if (admitted.IsSuccess)
                    {
                        accepted++;
                        latencySamples.Add((tick - frame.ScheduledTick) * tickMs);

                        if (frame.Player == 0 && reconnectPending.Count > 0)
                        {
                            long disconnectTick = reconnectPending[^1].DisconnectTick;
                            reconnectTimesMs.Add((tick - disconnectTick) * tickMs);
                            reconnectPending.RemoveAt(reconnectPending.Count - 1);
                        }
                    }
                    else if (admitted.ErrorCode == CoreErrorCode.InvalidState)
                    {
                        duplicateRejected++;
                    }
                    else if (admitted.ErrorCode == CoreErrorCode.Unauthorized)
                    {
                        unauthorized++;
                    }
                    else
                    {
                        rejectedOther++;
                    }
                }

                while (queue.PendingCount > 0)
                {
                    Result<AuthenticatedCommand<string>> handoff = admission.TryTakeNext();
                    if (!handoff.IsSuccess)
                        break;

                    AssertMailbox(runtime.TryExecuteForActor<int>(
                        handoff.Value.ActorId,
                        static (_, _) => Result<int>.Success(1),
                        out Task<Result<int>>? operation));
                    Result<int> outcome = await operation!.WaitAsync(TimeSpan.FromSeconds(10));
                    if (outcome.IsSuccess)
                        handlerSucceeded++;
                    else
                        handlerFailed++;
                }

                clock.Advance(1.0 / scenario.TickHz);
                AssertMailbox(runtime.TryTick(1.0 / scenario.TickHz, out Task<Result>? tickResult));
                Result ticked = await tickResult!.WaitAsync(TimeSpan.FromSeconds(10));
                AssertRegistry(ticked);
            }

            SnapshotDigest digest = await CaptureDigestAsync(runtime, actors[0]);
            await runtime.StopAsync().WaitAsync(TimeSpan.FromSeconds(10));
            await consumer.WaitAsync(TimeSpan.FromSeconds(10));

            double memoryPeakBytes = GC.GetTotalMemory(forceFullCollection: true);
            var latency = latencySamples.Order().ToList();
            double latencyP50 = Percentile(latency, 0.50);
            double latencyP95 = Percentile(latency, 0.95);
            double latencyMax = latency.Count > 0 ? latency[^1] : 0;
            var reconnectOrdered = reconnectTimesMs.Order().ToList();

            var canonical = new Dictionary<string, object?>
            {
                ["scenario_id"] = scenario.ScenarioId,
                ["schema_version"] = scenario.SchemaVersion,
                ["seed"] = scenario.Seed,
                ["session_size"] = sessionSize,
                ["profile_id"] = profile.Id,
                ["scheduled"] = scheduled,
                ["dropped"] = dropped,
                ["delivered"] = delivered,
                ["duplicate_delivered"] = duplicateDelivered,
                ["accepted"] = accepted,
                ["duplicate_rejected"] = duplicateRejected,
                ["unauthorized"] = unauthorized,
                ["rejected_other"] = rejectedOther,
                ["handler_succeeded"] = handlerSucceeded,
                ["handler_failed"] = handlerFailed,
                ["latency_p50_ms"] = Math.Round(latencyP50, 3),
                ["latency_p95_ms"] = Math.Round(latencyP95, 3),
                ["latency_max_ms"] = Math.Round(latencyMax, 3),
                ["reconnect_times_ms"] = reconnectTimesMs.Select(v => Math.Round(v, 3)).ToList(),
                ["final_state_digest"] = digest.Strings,
            };

            string canonicalJson = JsonSerializer.Serialize(canonical);
            string canonicalHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalJson)));

            return new ScenarioRun
            {
                SessionSize = sessionSize,
                ProfileId = profile.Id,
                Scheduled = scheduled,
                Dropped = dropped,
                Delivered = delivered,
                DuplicateDelivered = duplicateDelivered,
                Accepted = accepted,
                DuplicateRejected = duplicateRejected,
                Unauthorized = unauthorized,
                RejectedOther = rejectedOther,
                HandlerSucceeded = handlerSucceeded,
                HandlerFailed = handlerFailed,
                LatencyP50Ms = latencyP50,
                LatencyP95Ms = latencyP95,
                LatencyMaxMs = latencyMax,
                ReconnectTimesMs = reconnectTimesMs,
                ReconnectP95Ms = Percentile(reconnectOrdered, 0.95),
                MemoryPeakBytes = memoryPeakBytes,
                FinalStateDigest = digest.Strings,
                CanonicalJson = canonicalJson,
                CanonicalHash = canonicalHash,
            };
        }

        private static async Task<SnapshotDigest> CaptureDigestAsync(TrustedMatchRuntime runtime, ActorId actorId)
        {
            AssertMailbox(runtime.TryExecuteForActor<SnapshotDigest>(
                actorId,
                static (match, _) => Result<SnapshotDigest>.Success(SnapshotDigest.Capture(match)),
                out Task<Result<SnapshotDigest>>? snapshot));
            Result<SnapshotDigest> result = await snapshot!.WaitAsync(TimeSpan.FromSeconds(10));
            if (!result.IsSuccess)
                throw new InvalidOperationException($"Snapshot capture failed: {result.ErrorCode}");
            return result.Value;
        }

        private static double Percentile(List<double> ordered, double percentile)
        {
            if (ordered.Count == 0)
                return 0;
            int index = Math.Clamp((int)Math.Ceiling(percentile * ordered.Count) - 1, 0, ordered.Count - 1);
            return ordered[index];
        }

        private static void AssertRegistry(Result result)
        {
            if (!result.IsSuccess)
                throw new InvalidOperationException($"Harness registry operation failed: {result.ErrorCode}");
        }

        private static void AssertMailbox(MailboxPostResult result)
        {
            if (result != MailboxPostResult.Accepted)
                throw new InvalidOperationException($"Harness mailbox post failed: {result}");
        }

        private readonly record struct PendingFrame(
            long ScheduledTick,
            long DeliveryTick,
            int Player,
            uint Sequence,
            bool IsDuplicate);

        private sealed class DeterministicRandom
        {
            private ulong _state;

            public DeterministicRandom(uint seed)
            {
                _state = (seed * 2685821657736338717UL) ^ 0x9E3779B97F4A7C15UL;
            }

            private ulong NextUInt64()
            {
                _state ^= _state >> 12;
                _state ^= _state << 25;
                _state ^= _state >> 27;
                return _state * 2685821657736338717UL;
            }

            public double NextDouble()
            {
                return (NextUInt64() >> 11) * (1.0 / 9007199254740992.0);
            }

            public int Next(int maxExclusive)
            {
                return (int)(NextUInt64() % (ulong)maxExclusive);
            }
        }

    private sealed record SnapshotDigest(IReadOnlyList<string> Strings)
    {
        public static SnapshotDigest Capture(DomainMatch match)
        {
            var states = new List<string>();
            foreach (KeyValuePair<Guid, DomainPlayer> entry in match.Players)
            {
                DomainPlayer player = entry.Value;
                states.Add(
                    $"{entry.Key}|{player.State}|{player.Vitality.ToString("R", CultureInfo.InvariantCulture)}|" +
                    $"{player.BetrayalPoints.ToString("R", CultureInfo.InvariantCulture)}|" +
                    $"{string.Join(';', player.Debuffs.Select(d => d.Id))}");
            }

            return new SnapshotDigest(states);
        }
    }
    }

    private sealed record RunEvidence(int SessionSize, string ProfileId, ScenarioRun First, ScenarioRun Second);

    private sealed record EvidenceDocument(
        string SourceCommit,
        string ScenarioId,
        int SchemaVersion,
        uint Seed,
        string Runtime,
        string Platform,
        DateTimeOffset StartedAt,
        Guid RunId,
        string MeasurementKind,
        double WallClockSeconds,
        double MemoryPeakBytes,
        List<RunEvidence> Runs,
        string HarnessModel,
        List<string> BudgetBreaches,
        string? DeterminismFailure)
    {
        public string ToPrettyJson()
        {
            var document = new Dictionary<string, object?>
            {
                ["source_commit"] = SourceCommit,
                ["scenario_id"] = ScenarioId,
                ["schema_version"] = SchemaVersion,
                ["seed"] = Seed,
                ["runtime"] = Runtime,
                ["platform"] = Platform,
                ["started_at"] = StartedAt.ToString("O", CultureInfo.InvariantCulture),
                ["run_id"] = RunId,
                ["measurement_kind"] = MeasurementKind,
                ["wall_clock_seconds"] = Math.Round(WallClockSeconds, 3),
                ["memory_peak_bytes"] = MemoryPeakBytes,
                ["harness_model"] = HarnessModel,
                ["budget_breaches"] = BudgetBreaches,
                ["determinism_failure"] = DeterminismFailure,
                ["runs"] = Runs.Select(run => new Dictionary<string, object?>
                {
                    ["session_size"] = run.SessionSize,
                    ["profile_id"] = run.ProfileId,
                    ["run_1"] = run.First.CanonicalJson,
                    ["run_1_canonical_hash"] = run.First.CanonicalHash,
                    ["run_2_canonical_hash"] = run.Second.CanonicalHash,
                    ["metrics"] = new Dictionary<string, object?>
                    {
                        ["scheduled"] = run.First.Scheduled,
                        ["dropped"] = run.First.Dropped,
                        ["delivered"] = run.First.Delivered,
                        ["duplicate_delivered"] = run.First.DuplicateDelivered,
                        ["command_outcomes"] = new Dictionary<string, object?>
                        {
                            ["accepted"] = run.First.Accepted,
                            ["duplicate"] = run.First.DuplicateRejected,
                            ["unauthorized"] = run.First.Unauthorized,
                            ["rejected_other"] = run.First.RejectedOther,
                            ["handler_succeeded"] = run.First.HandlerSucceeded,
                            ["handler_failed"] = run.First.HandlerFailed,
                        },
                        ["command_latency_ms"] = new Dictionary<string, object?>
                        {
                            ["p50"] = Math.Round(run.First.LatencyP50Ms, 3),
                            ["p95"] = Math.Round(run.First.LatencyP95Ms, 3),
                            ["max"] = Math.Round(run.First.LatencyMaxMs, 3),
                        },
                        ["reconnect_time_ms"] = new Dictionary<string, object?>
                        {
                            ["samples"] = run.First.ReconnectTimesMs.Select(v => Math.Round(v, 3)).ToList(),
                            ["p95"] = Math.Round(run.First.ReconnectP95Ms, 3),
                        },
                        ["memory_peak_bytes"] = run.First.MemoryPeakBytes,
                    },
                }).ToList(),
            };

            return JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true });
        }

        public string ToMarkdownSummary()
        {
            var builder = new StringBuilder();
            builder.AppendLine("# Transport Benchmark Evidence (in-memory harness)");
            builder.AppendLine();
            builder.AppendLine("> **Scope:** these are in-memory deterministic-harness measurements of the bounded");
            builder.AppendLine("> Host/admission/mailbox path. They are **not** real adapter or provider measurements and");
            builder.AppendLine("> do not approve any network provider (ADR-107 remains PROPOSED).");
            builder.AppendLine();
            builder.AppendLine($"- `scenario_id`: {ScenarioId} (schema `{SchemaVersion}`), seed `{Seed}`");
            builder.AppendLine($"- `source_commit`: `{SourceCommit}`");
            builder.AppendLine($"- `run_id`: `{RunId}`");
            builder.AppendLine($"- `started_at`: {StartedAt:O}");
            builder.AppendLine($"- platform: {Platform}");
            builder.AppendLine($"- wall clock: {WallClockSeconds:F2}s, memory peak: {MemoryPeakBytes:F0} bytes");
            builder.AppendLine();
            builder.AppendLine("| size | profile | scheduled | dropped | delivered | accepted | duplicate rej. | latency p50/p95/max (ms) | reconnect p95 (ms) | canonical hash |");
            builder.AppendLine("|---:|---|---:|---:|---:|---:|---:|---|---:|---|");
            foreach (RunEvidence run in Runs)
            {
                string reconnect = run.First.ReconnectTimesMs.Count > 0
                    ? run.First.ReconnectP95Ms.ToString("F1", CultureInfo.InvariantCulture)
                    : "n/a";
                builder.AppendLine(
                    $"| {run.SessionSize} | {run.ProfileId} | {run.First.Scheduled} | {run.First.Dropped} | " +
                    $"{run.First.Delivered} | {run.First.Accepted} | {run.First.DuplicateRejected} | " +
                    $"{run.First.LatencyP50Ms:F1}/{run.First.LatencyP95Ms:F1}/{run.First.LatencyMaxMs:F1} | {reconnect} | " +
                    $"`{run.First.CanonicalHash[..12]}` |");
            }

            builder.AppendLine();
            builder.AppendLine($"- determinism: {(DeterminismFailure is null ? "PASS (identical canonical snapshots across two runs per config)" : $"FAIL: {DeterminismFailure}")}");
            builder.AppendLine($"- metric budgets: {(BudgetBreaches.Count == 0 ? "PASS" : $"FAIL: {string.Join("; ", BudgetBreaches)}")}");
            return builder.ToString();
        }
    }
}
