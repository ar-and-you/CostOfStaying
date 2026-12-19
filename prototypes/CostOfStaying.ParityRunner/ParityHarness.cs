using System.Globalization;
using System.Text.Json;
using CostOfStaying.Domain;

namespace CostOfStaying.ParityRunner;

internal sealed record ParityAction(
    string Type,
    double AtSeconds,
    string? Source,
    string? Target,
    double? Distance,
    string? RequestId,
    string? Voter,
    string? Choice,
    string? EchoId,
    string? Hint);

internal sealed record ParityScenario(
    string Name,
    int Seed,
    int? Steps,
    double? StepSeconds,
    IReadOnlyDictionary<string, JsonElement> ConfigOverrides,
    IReadOnlyList<ParityAction> Actions);

internal static class ParityHarness
{
    private static readonly HashSet<string> AllowedOverrideFields = new()
    {
        "startingVitality", "baseDecayPerSecond", "collapseDecayIncreasePerSecond",
        "collapseIntervalSeconds", "collapseIntervalThreeAliveSeconds", "debuffDurationSeconds",
        "debuffDecayBonusPerSecond", "transferCooldownSeconds", "maxActiveDebuffs",
        "transferRangeMeters", "voteDurationSeconds", "matchTimeLimitSeconds",
        "playerCount", "hintCooldownSeconds",
    };

    public static ParityScenario LoadScenario(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return ParseScenario(document.RootElement);
    }

    private static ParityScenario ParseScenario(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Scenario must contain a JSON object.");
        if (!root.TryGetProperty("seed", out JsonElement seedElement)
            || !seedElement.TryGetInt32(out int seed) || seed < 0)
            throw new ArgumentException("Scenario must declare a non-negative integer 'seed'.");

        return new ParityScenario(
            RequireString(root, "name"),
            seed,
            ReadSteps(root),
            ReadStepSeconds(root),
            ParseOverrides(root),
            ParseActions(root));
    }

    private static int? ReadSteps(JsonElement root)
    {
        if (!root.TryGetProperty("steps", out JsonElement value) || value.ValueKind == JsonValueKind.Null)
            return null;
        if (!value.TryGetInt32(out int steps) || steps <= 0 || steps > 100_000)
            throw new ArgumentException("Scenario 'steps' must be between 1 and 100000.");
        return steps;
    }

    private static double? ReadStepSeconds(JsonElement root)
    {
        if (!root.TryGetProperty("stepSeconds", out JsonElement value) || value.ValueKind == JsonValueKind.Null)
            return null;
        if (!value.TryGetDouble(out double seconds) || !double.IsFinite(seconds)
            || seconds <= 0 || seconds > 3600)
            throw new ArgumentException("Scenario 'stepSeconds' must be finite and between 0 and 3600.");
        return seconds;
    }

    private static Dictionary<string, JsonElement> ParseOverrides(JsonElement root)
    {
        var overrides = new Dictionary<string, JsonElement>();
        if (!root.TryGetProperty("configOverrides", out JsonElement value))
            return overrides;
        if (value.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Scenario 'configOverrides' must be an object.");

        foreach (JsonProperty property in value.EnumerateObject())
        {
            if (!AllowedOverrideFields.Contains(property.Name))
                throw new ArgumentException($"Unknown configOverrides field: {property.Name}");
            if (property.Value.ValueKind != JsonValueKind.Number
                || !property.Value.TryGetDouble(out double number) || !double.IsFinite(number)
                || number < 0)
                throw new ArgumentException($"configOverrides.{property.Name} must be a finite non-negative number.");
            if (property.Name is "maxActiveDebuffs" or "playerCount"
                && !property.Value.TryGetInt32(out _))
                throw new ArgumentException($"configOverrides.{property.Name} must be an integer.");
            overrides[property.Name] = property.Value.Clone();
        }
        return overrides;
    }

    private static List<ParityAction> ParseActions(JsonElement root)
    {
        var actions = new List<ParityAction>();
        if (!root.TryGetProperty("actions", out JsonElement value))
            return actions;
        if (value.ValueKind != JsonValueKind.Array)
            throw new ArgumentException("Scenario 'actions' must be an array.");
        foreach (JsonElement element in value.EnumerateArray())
            actions.Add(ParseAction(element));
        return actions;
    }

    private static ParityAction ParseAction(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Each scenario action must be an object.");
        string type = RequireString(element, "type");
        double atSeconds = RequirePositiveNumber(element, "atSeconds");
        switch (type)
        {
            case "transfer":
                return new ParityAction(
                    type,
                    atSeconds,
                    RequireString(element, "source"),
                    RequireString(element, "target"),
                    RequirePositiveNumber(element, "distance"),
                    RequireString(element, "requestId"),
                    null,
                    null,
                    null,
                    null);
            case "vote":
                return new ParityAction(
                    type,
                    atSeconds,
                    null,
                    null,
                    null,
                    null,
                    RequireString(element, "voter"),
                    RequireString(element, "choice"),
                    null,
                    null);
            case "voteAll":
                return new ParityAction(
                    type,
                    atSeconds,
                    null,
                    null,
                    null,
                    null,
                    null,
                    RequireString(element, "choice"),
                    null,
                    null);
            case "echo":
                return new ParityAction(
                    type,
                    atSeconds,
                    RequireString(element, "source"),
                    null,
                    null,
                    null,
                    null,
                    null,
                    RequireString(element, "echoId"),
                    null);
            case "send_hint":
                return new ParityAction(
                    type,
                    atSeconds,
                    RequireString(element, "source"),
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    RequireString(element, "hint"));
            default:
                throw new ArgumentException($"Unknown scenario action type: {type}");
        }
    }

    private static string RequireString(JsonElement element, string field)
    {
        if (!element.TryGetProperty(field, out JsonElement value)
            || value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
            throw new ArgumentException($"Scenario field '{field}' must be a non-empty string.");
        return value.GetString()!;
    }

    private static double RequirePositiveNumber(JsonElement element, string field)
    {
        if (!element.TryGetProperty(field, out JsonElement value)
            || value.ValueKind != JsonValueKind.Number
            || !value.TryGetDouble(out double number)
            || double.IsNaN(number) || double.IsInfinity(number) || number < 0)
            throw new ArgumentException($"Scenario action field '{field}' must be a finite non-negative number.");
        return number;
    }

    public static void ApplyConfigOverrides(MatchConfig config, IReadOnlyDictionary<string, JsonElement> overrides)
    {
        foreach ((string field, JsonElement value) in overrides)
        {
            switch (field)
            {
                case "startingVitality": config.StartingVitality = value.GetDouble(); break;
                case "baseDecayPerSecond": config.BaseDecayPerSecond = value.GetDouble(); break;
                case "collapseDecayIncreasePerSecond": config.CollapseDecayIncreasePerSecond = value.GetDouble(); break;
                case "collapseIntervalSeconds": config.CollapseIntervalSeconds = value.GetDouble(); break;
                case "collapseIntervalThreeAliveSeconds": config.CollapseIntervalThreeAliveSeconds = value.GetDouble(); break;
                case "debuffDurationSeconds": config.DebuffDurationSeconds = value.GetDouble(); break;
                case "debuffDecayBonusPerSecond": config.DebuffDecayBonusPerSecond = value.GetDouble(); break;
                case "transferCooldownSeconds": config.TransferCooldownSeconds = value.GetDouble(); break;
                case "maxActiveDebuffs": config.MaxActiveDebuffs = value.GetInt32(); break;
                case "transferRangeMeters": config.TransferRangeMeters = value.GetDouble(); break;
                case "voteDurationSeconds": config.VoteDurationSeconds = value.GetDouble(); break;
                case "matchTimeLimitSeconds": config.MatchTimeLimitSeconds = value.GetDouble(); break;
                case "playerCount": config.PlayerCount = value.GetInt32(); break;
                case "hintCooldownSeconds": config.HintCooldownSeconds = value.GetDouble(); break;
                default:
                    throw new ArgumentException($"Unknown configOverrides field: {field}");
            }
        }
    }

    public static ParityScenario LegacyScenario(int maxSteps, double stepSeconds)
    {
        var actions = new List<ParityAction>
        {
            new("transfer", 21.0, "P0", "P1", 1.0, "parity-req-1", null, null, null, null),
        };
        return new ParityScenario("single-transfer", 0, maxSteps, stepSeconds, new Dictionary<string, JsonElement>(), actions);
    }

    public static int RunSimulation(
        Match match,
        ManualClock clock,
        List<Guid> playerIds,
        ParityScenario scenario)
    {
        int executedSteps = 0;
        int actionIndex = 0;
        int maxSteps = scenario.Steps ?? 250;
        double stepSeconds = scenario.StepSeconds ?? 0.1;
        for (int step = 1; step <= maxSteps && match.State != MatchState.Completed; step++)
        {
            clock.Advance(stepSeconds);
            match.Tick(stepSeconds);
            executedSteps++;
            while (
                actionIndex < scenario.Actions.Count
                && clock.NowSeconds + 1e-9 >= scenario.Actions[actionIndex].AtSeconds)
            {
                ApplyAction(match, playerIds, scenario.Actions[actionIndex]);
                actionIndex++;
            }
        }
        return executedSteps;
    }

    private static void ApplyAction(Match match, List<Guid> playerIds, ParityAction action)
    {
        switch (action.Type)
        {
            case "transfer":
                match.TryTransfer(
                    ParsePlayerId(action.Source!),
                    ParsePlayerId(action.Target!),
                    action.Distance!.Value,
                    action.RequestId!);
                break;
            case "vote":
                match.CastVote(ParsePlayerId(action.Voter!), Enum.Parse<VoteChoice>(action.Choice!, false));
                break;
            case "voteAll":
                foreach (Guid playerId in playerIds)
                {
                    if (match.Players.TryGetValue(playerId, out Player? player) && player.State == PlayerState.Alive)
                        match.CastVote(playerId, Enum.Parse<VoteChoice>(action.Choice!, false));
                }
                break;
            case "echo":
                match.CollectEcho(ParsePlayerId(action.Source!), action.EchoId!);
                break;
            case "send_hint":
                match.TrySendHint(ParsePlayerId(action.Source!), action.Hint!);
                break;
            default:
                throw new ArgumentException($"Unknown scenario action type: {action.Type}");
        }
    }

    public static Guid ParsePlayerId(string name)
    {
        if (name.Length < 2 || name[0] != 'P' || !int.TryParse(name.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int index) || index < 0)
            throw new ArgumentException($"Invalid player name: {name}");
        return Guid.Parse($"20000000-0000-0000-0000-{index + 1:000000000000}");
    }

    public static (int? maxSteps, double? stepSeconds, bool scenarioFromStdin) ParseArguments(string[] args)
    {
        int? maxSteps = null;
        double? stepSeconds = null;
        bool scenarioFromStdin = false;
        int argIndex = 0;
        while (argIndex < args.Length)
        {
            string name = args[argIndex];
            switch (name)
            {
                case "--steps":
                    string stepsValue = RequireArgumentValue(args, argIndex, name);
                    if (!int.TryParse(stepsValue, NumberStyles.None, CultureInfo.InvariantCulture, out int parsedSteps)
                        || parsedSteps <= 0 || parsedSteps > 100_000)
                        throw new ArgumentException("--steps must be between 1 and 100000.");
                    maxSteps = parsedSteps;
                    argIndex += 2;
                    break;
                case "--step-seconds":
                    string secondsValue = RequireArgumentValue(args, argIndex, name);
                    if (!double.TryParse(secondsValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedStepSeconds)
                        || !double.IsFinite(parsedStepSeconds) || parsedStepSeconds <= 0 || parsedStepSeconds > 3600)
                        throw new ArgumentException("--step-seconds must be finite and between 0 and 3600.");
                    stepSeconds = parsedStepSeconds;
                    argIndex += 2;
                    break;
                case "--scenario-stdin":
                    if (scenarioFromStdin)
                        throw new ArgumentException("--scenario-stdin may only be specified once.");
                    scenarioFromStdin = true;
                    argIndex++;
                    break;
                default:
                    throw new ArgumentException($"Unknown argument: {name}");
            }
        }
        return (maxSteps, stepSeconds, scenarioFromStdin);
    }

    private static string RequireArgumentValue(string[] args, int index, string name)
    {
        if (index + 1 >= args.Length)
            throw new ArgumentException($"Missing value for {name}.");
        return args[index + 1];
    }
}
