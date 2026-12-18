using System.Text.Json;
using CostOfStaying.Domain;
using CostOfStaying.ParityRunner;

(int? cliMaxSteps, double? cliStepSeconds, bool scenarioFromStdin) = ParityHarness.ParseArguments(args);

ParityScenario scenario = scenarioFromStdin
    ? ParityHarness.LoadScenario(Console.In.ReadToEnd())
    : ParityHarness.LegacyScenario(cliMaxSteps ?? 250, cliStepSeconds ?? 0.1);
scenario = scenario with
{
    Steps = scenario.Steps ?? cliMaxSteps ?? 250,
    StepSeconds = scenario.StepSeconds ?? cliStepSeconds ?? 0.1,
};

var config = new MatchConfig();
ParityHarness.ApplyConfigOverrides(config, scenario.ConfigOverrides);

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

int executedSteps = ParityHarness.RunSimulation(match, clock, playerIds, scenario);

var playerNames = playerIds
    .Select((id, index) => (id, name: $"P{index}"))
    .ToDictionary(pair => pair.id, pair => pair.name);

var players = playerIds.Select((id, index) =>
{
    Player player = match.Players[id];
    return new { id = $"P{index}", state = player.State.ToString(), betrayal = player.BetrayalPoints, vitality = Math.Round(player.Vitality, 6) };
}).ToArray();

var events = match.Events.Select(e => new
{
    kind = e.Kind.ToString(),
    atSeconds = Math.Round(e.AtSeconds, 6),
    actor = e.PlayerId.HasValue ? playerNames[e.PlayerId.Value] : null,
    target = e.TargetId.HasValue ? playerNames[e.TargetId.Value] : null,
    detail = e.Detail,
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
        stepSeconds = scenario.StepSeconds,
        maxSteps = scenario.Steps
    },
    players,
    events
};
Console.WriteLine(JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }));
