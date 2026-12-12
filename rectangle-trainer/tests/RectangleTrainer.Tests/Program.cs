using Avalonia;
using RectangleTrainer.Tests.Core;
using RectangleTrainer.Tests.UI;

namespace RectangleTrainer.Tests;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            GeometryTests.Run();
            ExerciseTests.Run();
            SessionStatisticsTests.Run();
            TrainingSessionTests.Run();
            if (args.Contains("--core-only"))
            {
                Console.WriteLine($"Passed {TestAssert.Passed} core checks.");
                return 0;
            }

            return AppBuilder.Configure<UiTestApp>().UsePlatformDetect().WithInterFont()
                .StartWithClassicDesktopLifetime(args);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}
