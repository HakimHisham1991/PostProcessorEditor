namespace PostProcessorEditor;

public static class TclCodec
{
    public static TclDocument Parse(string text)
    {
        var doc = new TclDocument
        {
            Newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n"
        };

        var spans = FindProcs(text);
        var cursor = 0;
        foreach (var span in spans)
        {
            doc.Gaps.Add(text[cursor..span.Start]);
            var slice = text[span.Start..span.End];
            if (!TclDocument.TryRanges(slice, out var name, out var arguments, out _, out _))
                continue;
            doc.Procs.Add(new TclDocument.Proc { Name = name, Arguments = arguments, Text = slice });
            cursor = span.End;
        }

        doc.Tail = text[cursor..];
        if (doc.Procs.Count == 0)
        {
            doc.Gaps.Clear();
            doc.Tail = text;
        }

        return doc;
    }

    public readonly record struct Span(int Start, int End);

    public static List<Span> FindProcs(string text)
    {
        var spans = new List<Span>();
        var depth = 0;
        var quote = false;
        var i = 0;
        while (i < text.Length)
        {
            if (!quote && depth == 0 && AtLineStart(text, i) && StartsWithProc(text, i))
            {
                var end = ProcEnd(text, i);
                if (end > i)
                {
                    spans.Add(new Span(i, end));
                    i = end;
                    continue;
                }
            }

            var c = text[i];
            if (quote)
            {
                if (c == '\\')
                {
                    i += 2;
                    continue;
                }

                if (c == '"')
                    quote = false;
                i++;
                continue;
            }

            if (c == '#' && BraceScan.IsComment(text, i))
            {
                while (i < text.Length && text[i] != '\n')
                    i++;
                continue;
            }

            if (c == '\\')
            {
                i += 2;
                continue;
            }

            if (c == '"')
            {
                quote = true;
                i++;
                continue;
            }

            if (c == '{')
                depth++;
            else if (c == '}' && depth > 0)
                depth--;
            i++;
        }

        return spans;
    }

    static bool AtLineStart(string text, int index)
    {
        return index == 0 || text[index - 1] == '\n';
    }

    static bool StartsWithProc(string text, int index)
    {
        var i = index;
        while (i < text.Length && (text[i] == ' ' || text[i] == '\t'))
            i++;
        return i + 5 <= text.Length && text.AsSpan(i, 4).SequenceEqual("proc") && char.IsWhiteSpace(text[i + 4]);
    }

    static int ProcEnd(string text, int start)
    {
        if (!TclDocument.TryRanges(text[start..], out _, out _, out _, out var bodyEnd))
            return -1;
        var close = start + bodyEnd;
        if (close >= text.Length || text[close] != '}')
            return -1;
        var i = close + 1;
        if (i < text.Length && text[i] == '\r')
            i++;
        if (i < text.Length && text[i] == '\n')
            i++;
        return i;
    }
}
