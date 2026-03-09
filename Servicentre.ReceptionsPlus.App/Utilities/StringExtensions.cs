namespace Servicentre.ReceptionsPlus.App.Utilities; 
public static class StringExtensions {
    /// <summary>
    /// Truncate & add an truncate indicator (defaults to an ellipsis) if truncated.
    /// The indicator is included within the given maxChars count.
    /// </summary>
    /// <param name="value"></param>
    /// <param name="maxChars"></param>
    /// <param name="truncateIndicator"></param>
    /// <returns></returns>
    public static string Truncate(this string value, int maxChars, string truncateIndicator = "…") {
        return value.Length <= maxChars ? value : value.Substring(0, maxChars - truncateIndicator.Length) + truncateIndicator;
    }
}
