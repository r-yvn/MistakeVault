using System.Globalization;

namespace MistakeVault.Services;

public static class Fmt
{
    /// <summary>Culture-safe number for CSS/SVG values (always uses a dot).</summary>
    public static string Num(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>CSS class for a 0-100 mastery value.</summary>
    public static string MasteryClass(double m) => m < 40 ? "bad" : m < 70 ? "warn" : "ok";
}
