namespace MistakeVault.Models.Extensions;
public static class Clock
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);
}