namespace PostProcessorEditor;

public sealed record LinkedPostInfo(string? EnabledFlag, IReadOnlyList<(string Head, string Post)> Entries, string? UnparsedValue)
{
    static readonly Regex EntryPattern = new(@"\G\s*\{\{([^{}]*)\}\s+\{([^{}]*)\}\}", RegexOptions.Compiled);

    public static LinkedPostInfo Read(PuiDocument project)
    {
        var groups = PuiCodec.ReadMom(project.Find("MOM SYS VARIABLES")?.Body ?? "");
        var fields = groups.SelectMany(group => group.Rows).ToLookup(row => row.Expression, StringComparer.Ordinal);
        var enabled = fields["$is_linked_post"].FirstOrDefault()?.Value;
        var value = fields["$linked_posts_list"].FirstOrDefault()?.Value.Trim() ?? "";
        var entries = new List<(string, string)>();
        var position = 0;
        foreach (Match match in EntryPattern.Matches(value))
        {
            entries.Add((match.Groups[1].Value, match.Groups[2].Value));
            position += match.Length;
        }

        return position == value.Length ? new(enabled, entries, null) : new(enabled, [], value);
    }
}
