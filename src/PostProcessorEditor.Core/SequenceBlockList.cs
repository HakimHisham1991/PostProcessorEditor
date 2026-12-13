namespace PostProcessorEditor;

public static class SequenceBlockList
{
    // Keep Tcl-quoted names and escaped spaces together; only list separators become newlines.
    static readonly Regex TokenPattern = new("""(?:\\[^\r\n]|"(?:\\[^\r\n]|[^"\\\r\n])*"|[^\s])+""", RegexOptions.Compiled);

    public static string ToEditorLines(string blocks) => string.Join("\n", Tokens(blocks));

    public static string ToPostValue(string editorText, string? original = null)
    {
        var edited = Tokens(editorText);
        return original != null && edited.SequenceEqual(Tokens(original), StringComparer.Ordinal)
            ? original
            : string.Join(" ", edited);
    }

    static IEnumerable<string> Tokens(string list) => TokenPattern.Matches(list).Select(match => match.Value);
}
