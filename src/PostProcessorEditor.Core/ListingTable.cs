namespace PostProcessorEditor;

public static class ListingTable
{
    public sealed class Flag
    {
        public string Key { get; set; } = "";
        public string Value { get; set; } = "";
        public string OriginalLine { get; set; } = "";
    }

    public static List<Flag> Read(string body)
    {
        var flags = new List<Flag>();
        foreach (var line in body.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
                continue;
            var space = 0;
            while (space < trimmed.Length && !char.IsWhiteSpace(trimmed[space]))
                space++;
            flags.Add(new Flag
            {
                Key = trimmed[..space],
                Value = space < trimmed.Length ? trimmed[space..].Trim() : "",
                OriginalLine = line
            });
        }

        return flags;
    }

    public static string Write(string body, IReadOnlyList<Flag> flags, string newline)
    {
        var lines = body.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var index = 0;
        var sb = new StringBuilder();
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.Trim();
            var last = i == lines.Length - 1 && line.Length == 0 && body.EndsWith('\n');
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                Append(sb, line, newline, i == lines.Length - 1 && !body.EndsWith('\n') && !body.EndsWith("\r\n"));
                continue;
            }

            if (index >= flags.Count)
                continue;
            var flag = flags[index++];
            var key = FirstToken(trimmed);
            if (flag.Key == key && flag.Value == Rest(trimmed) && flag.OriginalLine.Length > 0)
                Append(sb, flag.OriginalLine, newline, false);
            else
                sb.Append(flag.Key.PadRight(32)).Append(flag.Value).Append(newline);
        }

        while (index < flags.Count)
            sb.Append(flags[index].Key.PadRight(32)).Append(flags[index++].Value).Append(newline);
        return sb.ToString();
    }

    static void Append(StringBuilder sb, string line, string newline, bool omitEnding)
    {
        sb.Append(line);
        if (!omitEnding)
            sb.Append(newline);
    }

    static string FirstToken(string trimmed)
    {
        var space = 0;
        while (space < trimmed.Length && !char.IsWhiteSpace(trimmed[space]))
            space++;
        return trimmed[..space];
    }

    static string Rest(string trimmed)
    {
        var space = 0;
        while (space < trimmed.Length && !char.IsWhiteSpace(trimmed[space]))
            space++;
        return space < trimmed.Length ? trimmed[space..].Trim() : "";
    }
}
