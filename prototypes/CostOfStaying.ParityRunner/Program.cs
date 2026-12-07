using System.Text.Json;
using CostOfStaying.Domain;
using CostOfStaying.ParityRunner;

const double transferAtSeconds = 21.0;
(int maxSteps, double stepSeconds) = ParityHarness.ParseArguments(args);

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

int executedSteps = ParityHarness.RunSimulation(match, clock, playerIds, maxSteps, stepSeconds, transferAtSeconds);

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

