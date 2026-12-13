namespace PostProcessorEditor;

public sealed class TclDocument
{
    public string Newline { get; set; } = "\r\n";
    public List<string> Gaps { get; } = [];
    public string Tail { get; set; } = "";
    public List<Proc> Procs { get; } = [];
    public TextFiles.Payload Encoding { get; set; } = new();

    public sealed class Proc
    {
        public string Name { get; set; } = "";
        public string Arguments { get; set; } = "";
        public string Text { get; set; } = "";

        public string Body
        {
            get
            {
                if (!TryRanges(Text, out _, out _, out var start, out var end))
                    return "";
                return Text[start..end];
            }
        }

        public void SetBody(string body)
        {
            if (!TryRanges(Text, out _, out _, out var start, out var end))
            {
                Text = "proc " + Name + " {" + Arguments + "} {" + "\n" + body + "\n}\n";
                return;
            }

            Text = Text[..start] + body + Text[end..];
        }

        public void SetSignature(string name, string arguments, string body, string newline)
        {
            Name = name.Trim();
            Arguments = arguments;
            var interior = body;
            if (interior.Length > 0 && !interior.EndsWith('\n'))
                interior += newline;
            if (interior.Length > 0 && !interior.StartsWith('\n') && !interior.StartsWith('\r'))
                interior = newline + interior;
            Text = "proc " + Name + " {" + Arguments + "} {" + interior + "}" + newline;
        }

        public bool ReplaceAssignment(string variable, string value, bool firstOnly = false)
        {
            if (!ReplaceQuotedAssignment(Text, variable, value, firstOnly, out var updated))
                return false;
            Text = updated;
            return true;
        }
    }

    /// <summary>
    /// Replace quoted <c>set var "value"</c> assignments in document order (gap, proc, gap, proc, tail).
    /// Commented lines are skipped. When <paramref name="firstOnly"/> is true, only the first live assignment is updated.
    /// </summary>
    public bool ReplaceAssignmentEverywhere(string variable, string value, bool firstOnly = false)
    {
        var changed = false;
        for (var i = 0; i < Procs.Count; i++)
        {
            if (i < Gaps.Count && TryReplacePiece(Gaps, i, variable, value, firstOnly, ref changed))
                return changed;
            if (TryReplaceProc(Procs[i], variable, value, firstOnly, ref changed))
                return changed;
        }

        for (var i = Procs.Count; i < Gaps.Count; i++)
        {
            if (TryReplacePiece(Gaps, i, variable, value, firstOnly, ref changed))
                return changed;
        }

        if (HasQuotedAssignment(Tail, variable))
        {
            if (ReplaceQuotedAssignment(Tail, variable, value, firstOnly, out var tail))
            {
                Tail = tail;
                changed = true;
            }

            return changed;
        }

        return changed;
    }

    static bool TryReplacePiece(List<string> pieces, int index, string variable, string value, bool firstOnly, ref bool changed)
    {
        if (!HasQuotedAssignment(pieces[index], variable))
            return false;
        if (ReplaceQuotedAssignment(pieces[index], variable, value, firstOnly, out var updated))
        {
            pieces[index] = updated;
            changed = true;
        }

        return firstOnly;
    }

    static bool TryReplaceProc(Proc proc, string variable, string value, bool firstOnly, ref bool changed)
    {
        if (!HasQuotedAssignment(proc.Text, variable))
            return false;
        if (ReplaceQuotedAssignment(proc.Text, variable, value, firstOnly, out var updated))
        {
            proc.Text = updated;
            changed = true;
        }

        return firstOnly;
    }

    public bool HasQuotedAssignment(string variable)
    {
        if (Gaps.Any(gap => HasQuotedAssignment(gap, variable)))
            return true;
        if (Procs.Any(proc => HasQuotedAssignment(proc.Text, variable)))
            return true;
        return HasQuotedAssignment(Tail, variable);
    }

    internal string? ReadFirstQuotedValue(string variable)
    {
        var match = AssignmentPattern(variable).Match(Compose());
        return match.Success ? match.Groups[3].Value : null;
    }

    internal void InsertMissingQuotedDeclarations(
        IEnumerable<(string Variable, string Value)> declarations, params string[] anchors)
    {
        var text = Compose();
        var missing = declarations.Where(item =>
            !Regex.IsMatch(text, @"(?m)^[ \t]*set[ \t]+(?:::)?"
                + Regex.Escape(item.Variable) + @"(?=[ \t\r\n;]|$)")).ToList();
        if (missing.Count == 0)
            return;

        foreach (var anchor in anchors)
        {
            var pattern = new Regex(@"(?m)^([ \t]*)set[ \t]+" + Regex.Escape(anchor) +
                                    "[ \t]+\"[^\"\\r\\n]*\"[^\\r\\n]*(\\r?\\n|\\r|$)");
            string? InsertAfter(string piece)
            {
                var match = pattern.Match(piece);
                if (!match.Success)
                    return null;
                var ending = match.Groups[2].Value;
                var newline = ending.Length == 0 ? Newline : ending;
                var indent = match.Groups[1].Value;
                var insert = new StringBuilder(ending.Length == 0 ? newline : "");
                foreach (var (variable, value) in missing)
                    insert.Append(indent).Append("set ").Append(variable.PadRight(42))
                        .Append('"').Append(value).Append('"').Append(newline);
                return piece.Insert(match.Index + match.Length, insert.ToString());
            }

            for (var i = 0; i < Math.Max(Gaps.Count, Procs.Count); i++)
            {
                if (i < Gaps.Count && InsertAfter(Gaps[i]) is { } gap)
                {
                    Gaps[i] = gap;
                    return;
                }
                if (i < Procs.Count && InsertAfter(Procs[i].Text) is { } proc)
                {
                    Procs[i].Text = proc;
                    return;
                }
            }
            if (InsertAfter(Tail) is { } tail)
            {
                Tail = tail;
                return;
            }
        }
    }

    public static bool ReplaceQuotedAssignment(string text, string variable, string value, bool firstOnly, out string updated)
    {
        updated = text;
        var pattern = AssignmentPattern(variable);
        var changed = false;
        var count = firstOnly ? 1 : int.MaxValue;
        updated = pattern.Replace(text, match =>
        {
            if (match.Groups[3].Value == value)
                return match.Value;
            changed = true;
            // Keep leading indent and spacing before the opening quote.
            return match.Groups[1].Value + match.Groups[2].Value + value + match.Groups[4].Value;
        }, count);
        return changed;
    }

    public static bool HasQuotedAssignment(string text, string variable) =>
        AssignmentPattern(variable).IsMatch(text);

    static Regex AssignmentPattern(string variable) =>
        new("(?m)^([ \\t]*)(set\\s+" + Regex.Escape(variable) + "\\s+\")([^\"]*)(\")");

    public string Compose()
    {
        var sb = new StringBuilder();
        for (var i = 0; i < Procs.Count; i++)
        {
            if (i < Gaps.Count)
                sb.Append(Gaps[i]);
            sb.Append(Procs[i].Text);
        }

        sb.Append(Tail);
        return sb.ToString();
    }

    public Proc Add(string name, string arguments, string body)
    {
        var proc = new Proc();
        proc.SetSignature(name, arguments, body, Newline);
        if (Gaps.Count == Procs.Count)
            Gaps.Add(Procs.Count == 0 ? Tail : Newline);
        if (Procs.Count == 0)
            Tail = "";
        Procs.Add(proc);
        return proc;
    }

    public void Remove(Proc proc)
    {
        var index = Procs.IndexOf(proc);
        if (index < 0)
            return;
        if (index < Gaps.Count && index + 1 < Gaps.Count)
            Gaps[index + 1] = Gaps[index] + Gaps[index + 1];
        if (index < Gaps.Count)
            Gaps.RemoveAt(index);
        Procs.RemoveAt(index);
        if (Procs.Count == 0)
        {
            Tail = string.Concat(Gaps) + Tail;
            Gaps.Clear();
        }
    }

    public static bool TryRanges(string text, out string name, out string arguments, out int bodyStart, out int bodyEnd)
    {
        name = "";
        arguments = "";
        bodyStart = 0;
        bodyEnd = 0;
        var match = Regex.Match(text, @"^\s*proc\s+(\S+)\s+");
        if (!match.Success)
            return false;
        name = match.Groups[1].Value;
        var i = match.Length;
        while (i < text.Length && char.IsWhiteSpace(text[i]))
            i++;
        if (i >= text.Length)
            return false;
        if (text[i] == '{')
        {
            var close = BraceScan.FindMatch(text, i, tclComments: true);
            if (close < 0)
                return false;
            arguments = text[(i + 1)..close];
            i = close + 1;
        }
        else
        {
            var start = i;
            while (i < text.Length && !char.IsWhiteSpace(text[i]))
                i++;
            arguments = text[start..i];
        }

        while (i < text.Length && text[i] != '{')
            i++;
        if (i >= text.Length)
            return false;
        var bodyClose = BraceScan.FindMatch(text, i, tclComments: true);
        if (bodyClose < 0)
            return false;
        bodyStart = i + 1;
        bodyEnd = bodyClose;
        return true;
    }
}
