namespace MistakeVault.Helpers;

public static class Clock
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);
}