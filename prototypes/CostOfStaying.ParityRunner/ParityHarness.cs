using System.Globalization;
using CostOfStaying.Domain;

namespace CostOfStaying.ParityRunner;

internal static class ParityHarness
{
    public static int RunSimulation(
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

    public static (int maxSteps, double stepSeconds) ParseArguments(string[] args)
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
}
