using System.Globalization;
using System.Text.Json;
using CostOfStaying.Domain;

const double transferAtSeconds = 21.0;
(int maxSteps, double stepSeconds) = ParseArguments(args);

var config = new MatchConfig();
var clock = new ManualClock();
var match = new Match(Guid.Parse("10000000-0000-0000-0000-000000000001"), config, clock);
var playerIds = new List<Guid>(config.PlayerCount);
for (int i = 0; i < config.PlayerCount; i++)
{
    Guid id = Guid.Parse($"20000000-0000-0000-0000-{i + 1:000000000000}");
    playerIds.Add(id);
    match.AddPlayer(id);
}
match.Start();

int executedSteps = RunSimulation(match, clock, playerIds, maxSteps, stepSeconds, transferAtSeconds);

var players = playerIds.Select((id, index) =>
{
    Player player = match.Players[id];
    return new { id = $"P{index}", state = player.State.ToString(), betrayal = player.BetrayalPoints, vitality = Math.Round(player.Vitality, 6) };
}).ToArray();

var output = new
{
    outcome = match.Outcome.ToString(),
    executedSteps,
    elapsedSeconds = clock.NowSeconds,
    config = new
    {
        startingVitality = config.StartingVitality,
        baseDecayPerSecond = config.BaseDecayPerSecond,
        collapseDecayIncreasePerSecond = config.CollapseDecayIncreasePerSecond,
        collapseIntervalSeconds = config.CollapseIntervalSeconds,
        collapseIntervalThreeAliveSeconds = config.CollapseIntervalThreeAliveSeconds,
        debuffDurationSeconds = config.DebuffDurationSeconds,
        debuffDecayBonusPerSecond = config.DebuffDecayBonusPerSecond,
        transferCooldownSeconds = config.TransferCooldownSeconds,
        maxActiveDebuffs = config.MaxActiveDebuffs,
        transferRangeMeters = config.TransferRangeMeters,
        voteDurationSeconds = config.VoteDurationSeconds,
        matchTimeLimitSeconds = config.MatchTimeLimitSeconds,
        playerCount = config.PlayerCount,
        hintCooldownSeconds = config.HintCooldownSeconds,
        stepSeconds,
        maxSteps
    },
    players
};
Console.WriteLine(JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }));

static int RunSimulation(
    Match match,
    ManualClock clock,
    List<Guid> playerIds,
    int maxSteps,
    double stepSeconds,
    double transferAtSeconds)
{
    bool transferAttempted = false;
    int executedSteps = 0;
    for (int step = 1; step <= maxSteps && match.State != MatchState.Completed; step++)
    {
        clock.Advance(stepSeconds);
        match.Tick(stepSeconds);
        executedSteps++;
        if (!transferAttempted && clock.NowSeconds + 1e-9 >= transferAtSeconds && playerIds.Count >= 2)
        {
            match.TryTransfer(playerIds[0], playerIds[1], 1.0, "parity-req-1");
            transferAttempted = true;
        }
    }
    return executedSteps;
}

static (int maxSteps, double stepSeconds) ParseArguments(string[] args)
{
    int maxSteps = 250;
    double stepSeconds = 0.1;
    int argIndex = 0;
    while (argIndex < args.Length)
    {
        string name = args[argIndex];
        if (argIndex + 1 >= args.Length)
            throw new ArgumentException($"Missing value for {name}.");
        string value = args[argIndex + 1];
        switch (name)
        {
            case "--steps":
                if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int parsedSteps) || parsedSteps <= 0)
                    throw new ArgumentException("--steps must be a positive integer.");
                maxSteps = parsedSteps;
                break;
            case "--step-seconds":
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedStepSeconds) ||
                    double.IsNaN(parsedStepSeconds) || double.IsInfinity(parsedStepSeconds) || parsedStepSeconds <= 0)
                    throw new ArgumentException("--step-seconds must be finite and positive.");
                stepSeconds = parsedStepSeconds;
                break;
            default:
                throw new ArgumentException($"Unknown argument: {name}");
        }
        argIndex += 2;
    }
    return (maxSteps, stepSeconds);
}
