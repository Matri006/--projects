using RectangleTrainer.Core.Exercises;
using RectangleTrainer.Core.Training;
using static RectangleTrainer.Tests.TestAssert;

namespace RectangleTrainer.Tests.Core;

internal static class SessionStatisticsTests
{
    public static void Run()
    {
        var stats = new SessionStatistics();
        Exercise task = Exercise.First;
        stats.Record(task, false);
        stats.Record(task, true);
        stats.Record(task, true);
        Check(stats.Checked == 1 && stats.CorrectFirstTry == 0, "Повторная попытка не изменяет первый результат");
        stats.Record(Exercise.First, true);
        Check(stats.Checked == 2 && stats.CorrectFirstTry == 1, "Новое задание учитывается отдельно");
        stats.Reset();
        Check(stats.Checked == 0 && stats.CorrectFirstTry == 0, "Результаты сбрасываются");
    }
}
