namespace PostProcessorEditor;

public static partial class PuiCodec
{
    public sealed class Pair
    {
        public string Key { get; set; } = "";
        public string Value { get; set; } = "";
        public string OriginalLine { get; set; } = "";
        public bool Structural { get; set; }
    }

    public sealed class MasterWord
    {
        public string Address { get; set; } = "";
        public string Expression { get; set; } = "";
        public string FlagA { get; set; } = "0";
        public string Label { get; set; } = "";
        public string FlagB { get; set; } = "0";
        public string OriginalLine { get; set; } = "";
        public bool Parsed { get; set; }
    }

    public sealed class MomRow
    {
        public string Expression { get; set; } = "";
        public string Value { get; set; } = "";
        public string Description { get; set; } = "";
    }

    public sealed class MomGroup
    {
        public string Name { get; set; } = "";
        public string Original { get; set; } = "";
        public bool Parsed { get; set; }
        public bool Dirty { get; set; }
        public List<MomRow> Rows { get; } = [];
    }

    public sealed class SequenceLine
    {
        public string Event { get; set; } = "";
        public string Blocks { get; set; } = "";
        public string Label { get; set; } = "";
        public string Tail { get; set; } = "";
        public string OriginalLine { get; set; } = "";
        public bool Parsed { get; set; }
    }

    public sealed class InfoField
    {
        public string Title { get; set; } = "";
        public string Body { get; set; } = "";
    }

    static readonly Regex PairPattern = new("^\\s*\"([^\"]*)\"\\s+\"(.*)\"\\s*$", RegexOptions.Compiled);
    static readonly Regex MasterPattern = new("^(\\S+)\\s+\"([^\"]*)\"\\s+(\\S+)\\s+\"([^\"]*)\"\\s+(\\S+)\\s*$", RegexOptions.Compiled);
    static readonly Regex SequencePattern = new("^\\{([^{}]*)\\}\\s+\\{([^{}]*)\\}\\s+\\{([^{}]*)\\}(.*)$", RegexOptions.Compiled);
    static readonly Regex MomRowPattern = new("\\{\"((?:\\\\.|[^\"\\\\])*)\"\\s+\"((?:\\\\.|[^\"\\\\])*)\"\\s+\"((?:\\\\.|[^\"\\\\])*)\"\\}", RegexOptions.Compiled);

    public static PuiDocument Parse(string text)
    {
        var doc = new PuiDocument
        {
            Newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n"
        };
        var version = Regex.Match(text, @"(?m)^## POSTBUILDER_VERSION=(\S+)");
        if (version.Success)
            doc.Version = version.Groups[1].Value;

        var starts = Regex.Matches(text, @"(?m)^## (?<name>.+?) START[ \t]*\r?$");
        var cursor = 0;
        foreach (Match start in starts)
        {
            var name = start.Groups["name"].Value.Trim();
            var end = Regex.Match(text[start.Index..], @"(?m)^## " + Regex.Escape(name) + @" END[ \t]*\r?$");
            if (!end.Success)
                continue;
            var endIndex = start.Index + end.Index;
            if (endIndex < cursor)
                continue;
            if (start.Index > cursor)
                doc.Pieces.Add(new PuiDocument.Literal { Text = text[cursor..start.Index] });

            var startMarker = TakeLine(text, start.Index, out var markerEnd);
            var endMarker = TakeLine(text, endIndex, out var afterEnd);

            var body = markerEnd <= endIndex ? text[markerEnd..endIndex] : "";
            doc.Pieces.Add(new PuiDocument.Section
            {
                Name = name,
                Body = body,
                StartMarker = startMarker,
                EndMarker = endMarker,
                Text = text[start.Index..afterEnd]
            });
            cursor = afterEnd;
        }

        if (cursor < text.Length || doc.Pieces.Count == 0)
            doc.Pieces.Add(new PuiDocument.Literal { Text = text[cursor..] });
        return doc;
    }

    static string TakeLine(string text, int index, out int next)
    {
        var i = index;
        while (i < text.Length && text[i] != '\n' && text[i] != '\r')
            i++;
        if (i < text.Length && text[i] == '\r')
            i++;
        if (i < text.Length && text[i] == '\n')
            i++;
        next = i;
        return text[index..i];
    }

    public static List<InfoField> ReadInfo(string body)
    {
        var fields = new List<InfoField>();
        var matches = Regex.Matches(body, @"(?m)^#\s{2}(?<title>.+?)\s+START\s*$");
        foreach (Match match in matches)
        {
            var title = match.Groups["title"].Value.Trim();
            var end = Regex.Match(body[match.Index..], @"(?m)^#\s{2}" + Regex.Escape(title) + @"\s+END\s*$");
            if (!end.Success)
                continue;
            var contentStart = match.Index + match.Length;
            if (contentStart < body.Length && body[contentStart] == '\r')
                contentStart++;
            if (contentStart < body.Length && body[contentStart] == '\n')
                contentStart++;
            var contentEnd = match.Index + end.Index;
            fields.Add(new InfoField { Title = title, Body = body[contentStart..contentEnd].TrimEnd('\r', '\n') });
        }

        return fields;
    }

    public static string WriteInfo(string body, IReadOnlyList<InfoField> fields, string newline)
    {
        var result = body;
        foreach (var field in fields)
        {
            var start = Regex.Match(result, @"(?m)^#\s{2}" + Regex.Escape(field.Title) + @"\s+START\s*$");
            var end = Regex.Match(result, @"(?m)^#\s{2}" + Regex.Escape(field.Title) + @"\s+END\s*$");
            var content = field.Body.TrimEnd('\r', '\n');
            if (content.Length > 0)
                content += newline;
            if (start.Success && end.Success && end.Index >= start.Index)
            {
                var contentStart = NextLine(result, start.Index + start.Length);
                result = result[..contentStart] + content + result[end.Index..];
                continue;
            }

            result = result.TrimEnd('\r', '\n') + newline + "#  " + field.Title + " START" + newline + content + "#  " + field.Title + " END" + newline;
        }

        return result;
    }

    public static string AppendHistory(string body, string line, string newline)
    {
        var fields = ReadInfo(body);
        var history = fields.FirstOrDefault(field => field.Title.Equals("HISTORY", StringComparison.OrdinalIgnoreCase));
        if (history == null)
        {
            fields.Add(new InfoField { Title = "HISTORY", Body = line });
            return WriteInfo(body, fields, newline);
        }

        history.Body = history.Body.TrimEnd('\r', '\n');
        history.Body = history.Body.Length == 0 ? line : history.Body + newline + line;
        return WriteInfo(body, [history], newline);
    }

    public static (string DefFile, string TclFile) ReadLinks(string body)
    {
        var def = Regex.Match(body, @"(?m)^def_file\s+(\S+)");
        var tcl = Regex.Match(body, @"(?m)^tcl_file\s+(\S+)");
        return (def.Success ? def.Groups[1].Value : "", tcl.Success ? tcl.Groups[1].Value : "");
    }

    public static string WriteLinks(string body, string defFile, string tclFile, string newline)
    {
        var result = body;
        result = ReplaceOrAppend(result, "def_file", defFile, newline);
        result = ReplaceOrAppend(result, "tcl_file", tclFile, newline);
        return result;
    }

    public static List<Pair> ReadPairs(string body)
    {
        var pairs = new List<Pair>();
        foreach (var line in Lines(body))
        {
            var match = PairPattern.Match(line.Content);
            if (!match.Success)
                continue;
            pairs.Add(new Pair { Key = match.Groups[1].Value, Value = Unescape(match.Groups[2].Value), OriginalLine = line.Content });
        }

        return pairs;
    }

    public static string WritePairs(string body, IReadOnlyList<Pair> pairs, string newline)
    {
        var lines = Lines(body);
        var pairIndex = 0;
        var sb = new StringBuilder();
        foreach (var line in lines)
        {
            if (!PairPattern.IsMatch(line.Content))
            {
                sb.Append(line.Content).Append(line.Ending);
                continue;
            }

            if (pairIndex >= pairs.Count)
                continue;
            var pair = pairs[pairIndex++];
            var ending = line.Ending.Length > 0 ? line.Ending : newline;
            if (pair.Key == PairKey(line.Content) && pair.Value == Unescape(PairValue(line.Content)))
                sb.Append(line.Content).Append(ending);
            else if (pair.Key == PairKey(line.Content))
                sb.Append(ReplacePairValue(line.Content, pair.Value)).Append(ending);
            else
                sb.Append(FormatPair(pair.Key, pair.Value)).Append(newline);
        }

        while (pairIndex < pairs.Count)
            sb.Append(FormatPair(pairs[pairIndex].Key, pairs[pairIndex++].Value)).Append(newline);
        return sb.ToString();
    }

    public static List<MasterWord> ReadMaster(string body)
    {
        var words = new List<MasterWord>();
        foreach (var line in Lines(body))
        {
            var match = MasterPattern.Match(line.Content);
            if (!match.Success)
            {
                if (line.Content.Trim().Length > 0)
                    words.Add(new MasterWord { OriginalLine = line.Content, Label = line.Content });
                continue;
            }

            words.Add(new MasterWord
            {
                Address = match.Groups[1].Value,
                Expression = match.Groups[2].Value,
                FlagA = match.Groups[3].Value,
                Label = match.Groups[4].Value,
                FlagB = match.Groups[5].Value,
                OriginalLine = line.Content,
                Parsed = true
            });
        }

        return words;
    }

    public static string WriteMaster(string body, IReadOnlyList<MasterWord> words, string newline)
    {
        var edited = words.Where(word => word.Parsed).ToList();
        var lines = Lines(body);
        var index = 0;
        var sb = new StringBuilder();
        foreach (var line in lines)
        {
            if (!MasterPattern.IsMatch(line.Content))
            {
                sb.Append(line.Content).Append(line.Ending);
                continue;
            }

            if (index >= edited.Count)
                continue;
            var word = edited[index++];
            var ending = line.Ending.Length > 0 ? line.Ending : newline;
            sb.Append(MasterUnchanged(line.Content, word) ? line.Content : FormatMaster(word)).Append(ending);
        }

        while (index < edited.Count)
            sb.Append(FormatMaster(edited[index++])).Append(newline);
        return sb.ToString();
    }

    public static List<MomGroup> ReadMom(string body)
    {
        var groups = new List<MomGroup>();
        var current = new StringBuilder();
        foreach (var line in Lines(body))
        {
            current.Append(line.Content).Append(line.Ending);
            if (line.Content.TrimEnd().EndsWith('\\'))
                continue;
            var piece = current.ToString();
            current.Clear();
            if (piece.Trim().Length == 0)
            {
                groups.Add(new MomGroup { Original = piece });
                continue;
            }

            var name = Regex.Match(piece, @"\{([^{}]+)\}");
            var group = new MomGroup { Name = name.Success ? name.Groups[1].Value.Trim() : "", Original = piece, Parsed = name.Success };
            foreach (Match row in MomRowPattern.Matches(piece))
            {
                group.Rows.Add(new MomRow
                {
                    Expression = Unescape(row.Groups[1].Value),
                    Value = Unescape(row.Groups[2].Value),
                    Description = Unescape(row.Groups[3].Value)
                });
            }

            groups.Add(group);
        }

        if (current.Length > 0)
            groups.Add(new MomGroup { Original = current.ToString() });
        return groups;
    }

    public static string WriteMom(IReadOnlyList<MomGroup> groups, string newline)
    {
        var sb = new StringBuilder();
        foreach (var group in groups)
        {
            if (!group.Dirty || !group.Parsed)
            {
                sb.Append(group.Original);
                continue;
            }

            if (group.Rows.Count == 0)
                continue;

            sb.Append('{').Append(group.Name).Append('}');
            for (var i = 0; i < group.Rows.Count; i++)
            {
                var row = group.Rows[i];
                var last = i == group.Rows.Count - 1;
                sb.Append(last ? newline : " \\" + newline);
                sb.Append("      {\"").Append(Escape(row.Expression)).Append("\" \"").Append(Escape(row.Value)).Append("\" \"").Append(Escape(row.Description)).Append("\"}");
            }

            sb.Append(newline);
        }

        return sb.ToString();
    }

    public static bool SetMomLiteral(IReadOnlyList<MomGroup> groups, string expression, string value)
    {
        var changed = false;
        foreach (var group in groups)
        {
            foreach (var row in group.Rows)
            {
                if (!row.Expression.Equals(expression, StringComparison.Ordinal))
                    continue;
                if (!IsLiteral(row.Value) || row.Value == value)
                    continue;
                row.Value = value;
                group.Dirty = true;
                changed = true;
            }
        }

        return changed;
    }

    public static List<SequenceLine> ReadSequence(string body)
    {
        var rows = new List<SequenceLine>();
        foreach (var line in Lines(body))
        {
            if (ParseSequenceLine(line.Content) is { } row)
                rows.Add(row);
            else if (line.Content.Trim().Length > 0)
                rows.Add(new SequenceLine { OriginalLine = line.Content, Event = line.Content.Trim() });
        }

        return rows;
    }

    static SequenceLine? ParseSequenceLine(string line)
    {
        var match = SequencePattern.Match(line.Trim());
        return match.Success ? new SequenceLine
        {
            Event = match.Groups[1].Value.Trim(),
            Blocks = match.Groups[2].Value.Trim(),
            Label = match.Groups[3].Value.Trim(),
            Tail = match.Groups[4].Value,
            OriginalLine = line,
            Parsed = true
        } : null;
    }

    public static string WriteSequence(string body, IReadOnlyList<SequenceLine> rows, string newline)
    {
        var edited = rows.Where(row => row.Parsed).ToList();
        var lines = Lines(body);
        var index = 0;
        var sb = new StringBuilder();
        foreach (var line in lines)
        {
            if (!SequencePattern.IsMatch(line.Content.Trim()))
            {
                sb.Append(line.Content).Append(line.Ending);
                continue;
            }

            if (index >= edited.Count)
                continue;
            var row = edited[index++];
            var ending = line.Ending.Length > 0 ? line.Ending : newline;
            sb.Append(SequenceUnchanged(line.Content, row) ? line.Content : FormatSequence(row)).Append(ending);
        }

        while (index < edited.Count)
            sb.Append(FormatSequence(edited[index++])).Append(newline);
        return sb.ToString();
    }

    static bool SequenceUnchanged(string line, SequenceLine row)
    {
        var match = SequencePattern.Match(line.Trim());
        return match.Success
            && match.Groups[1].Value.Trim() == row.Event
            && match.Groups[2].Value.Trim() == row.Blocks
            && match.Groups[3].Value.Trim() == row.Label
            && match.Groups[4].Value == row.Tail;
    }

    static string FormatSequence(SequenceLine row)
    {
        return "{" + row.Event + "} {" + row.Blocks + "} {" + row.Label + "}" + row.Tail;
    }

    static bool MasterUnchanged(string line, MasterWord word)
    {
        var match = MasterPattern.Match(line);
        return match.Success
            && match.Groups[1].Value == word.Address
            && match.Groups[2].Value == word.Expression
            && match.Groups[3].Value == word.FlagA
            && match.Groups[4].Value == word.Label
            && match.Groups[5].Value == word.FlagB;
    }

    public static bool IsLiteral(string value)
    {
        var trimmed = value.Trim();
        return trimmed.Length == 0 || (!trimmed.StartsWith('$') && !trimmed.StartsWith('\\'));
    }

    static string FormatPair(string key, string value)
    {
        var left = "\"" + key + "\"";
        var pad = Math.Max(2, 46 - left.Length);
        return left + new string(' ', pad) + "\"" + Escape(value) + "\"";
    }

    static string ReplacePairValue(string originalLine, string value)
    {
        var first = originalLine.IndexOf('"');
        if (first < 0)
            return originalLine;
        var keyEnd = originalLine.IndexOf('"', first + 1);
        if (keyEnd < 0)
            return originalLine;
        var valueStart = originalLine.IndexOf('"', keyEnd + 1);
        if (valueStart < 0)
            return originalLine;
        var valueEnd = originalLine.LastIndexOf('"');
        if (valueEnd <= valueStart)
            return originalLine;
        return originalLine[..(valueStart + 1)] + Escape(value) + originalLine[valueEnd..];
    }

    static string FormatMaster(MasterWord word)
    {
        return word.Address.PadRight(18) + "\"" + word.Expression + "\"  " + word.FlagA + "  \"" + word.Label + "\"  " + word.FlagB;
    }

    static string ReplaceOrAppend(string body, string key, string value, string newline)
    {
        if (value.Length == 0)
            return body;
        var pattern = new Regex(@"(?m)^" + key + @"\s+\S+");
        if (pattern.IsMatch(body))
            return pattern.Replace(body, key + "  " + value, 1);
        var trimmed = body.TrimEnd('\r', '\n');
        return (trimmed.Length == 0 ? "" : trimmed + newline) + key + "  " + value + newline;
    }

    static int NextLine(string text, int index)
    {
        var i = index;
        if (i < text.Length && text[i] == '\r')
            i++;
        if (i < text.Length && text[i] == '\n')
            i++;
        return i;
    }

    static string PairKey(string line)
    {
        var match = PairPattern.Match(line);
        return match.Success ? match.Groups[1].Value : "";
    }

    static string PairValue(string line)
    {
        var match = PairPattern.Match(line);
        return match.Success ? match.Groups[2].Value : "";
    }

    static string Escape(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal);

    static string Unescape(string value) => Regex.Replace(value, @"\\(.)", "$1");

    readonly record struct TextLine(string Content, string Ending);

    static List<TextLine> Lines(string body)
    {
        var lines = new List<TextLine>();
        var i = 0;
        while (i < body.Length)
        {
            var start = i;
            while (i < body.Length && body[i] != '\n' && body[i] != '\r')
                i++;
            var content = body[start..i];
            var ending = "";
            if (i < body.Length && body[i] == '\r')
            {
                ending = "\r";
                i++;
            }

            if (i < body.Length && body[i] == '\n')
            {
                ending += "\n";
                i++;
            }

            lines.Add(new TextLine(content, ending));
        }

        return lines;
    }
}
