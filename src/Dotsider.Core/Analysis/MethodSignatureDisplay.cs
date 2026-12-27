namespace Dotsider.Core.Analysis;

/// <summary>
/// Joins a method name to its decoded signature for display.
/// </summary>
internal static class MethodSignatureDisplay
{
    /// <summary>
    /// Formats a method as <c>Name(parameters) : ReturnType</c>. Decoded signatures lead with the
    /// return type (<c>void(int, string)</c>), so appending one to a name would run the two together.
    /// </summary>
    /// <param name="name">The method name, optionally qualified.</param>
    /// <param name="signature">The decoded signature, or null when metadata is unavailable.</param>
    /// <returns>The display text, or the name alone when there is no signature.</returns>
    internal static string Format(string name, string? signature)
    {
        if (string.IsNullOrEmpty(signature)) return name;

        var parameters = ParameterListStart(signature);
        return parameters switch
        {
            < 0 => $"{name} : {signature}",
            0 => $"{name}{signature}",
            _ => $"{name}{signature[parameters..]} : {signature[..parameters]}",
        };
    }

    /// <summary>
    /// Finds the parenthesis that opens the trailing parameter list. The scan runs backwards
    /// because a function pointer return type carries parentheses of its own.
    /// </summary>
    private static int ParameterListStart(string signature)
    {
        if (signature[^1] != ')') return -1;

        var depth = 0;
        for (var i = signature.Length - 1; i >= 0; i--)
        {
            if (signature[i] == ')') depth++;
            else if (signature[i] == '(' && --depth == 0) return i;
        }

        return -1;
    }
}
