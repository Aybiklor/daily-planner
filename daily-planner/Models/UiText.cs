namespace daily_planner.Models;

public static class UiText
{
    public static string TaskCount(int count)
    {
        var lastTwo = count % 100;
        var last = count % 10;
        var word = lastTwo is >= 11 and <= 14 ? "задач"
            : last == 1 ? "задача"
            : last is >= 2 and <= 4 ? "задачи" : "задач";
        return $"{count} {word}";
    }
}
