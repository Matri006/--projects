namespace RectangleTrainer.Tests;

internal static class TestAssert
{
    public static int Passed { get; private set; }

    public static void Check(bool condition, string name)
    {
        if (!condition)
            throw new InvalidOperationException("FAIL: " + name);
        Passed++;
        Console.WriteLine("PASS: " + name);
    }
}
