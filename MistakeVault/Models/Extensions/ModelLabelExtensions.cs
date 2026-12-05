using MistakeVault.Models.Enums;

namespace MistakeVault.Models.Extensions;

public static class ModelLabelExtensions
{
    public static string Label(this ErrorType t) => t switch
    {
        ErrorType.Careless => "Careless",
        ErrorType.DidntUnderstand => "Didn't Understand",
        ErrorType.MisreadQuestion => "Misread Question",
        ErrorType.RanOutOfTime => "Ran Out of Time",
        _ => t.ToString()
    };

    public static string Css(this ErrorType t) => t switch
    {
        ErrorType.Careless => "e-careless",
        ErrorType.DidntUnderstand => "e-gap",
        ErrorType.MisreadQuestion => "e-misread",
        ErrorType.RanOutOfTime => "e-time",
        _ => string.Empty
    };

    public static string Label(this MistakeSource s) => s switch
    {
        MistakeSource.PracticeTest => "Practice Test",
        _ => s.ToString()
    };
}