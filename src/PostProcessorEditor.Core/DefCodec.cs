namespace PostProcessorEditor;

public static class DefCodec
{
    public static DefDocument Parse(string text)
    {
        var doc = new DefDocument
        {
            Newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n"
        };

        var open = FindFormattingBrace(text);
        if (open < 0)
        {
            doc.Prefix = text;
            return doc;
        }

        var close = BraceScan.FindMatch(text, open, tclComments: false);
        if (close < 0)
        {
            doc.Prefix = text;
            return doc;
        }

        var content = open + 1;
        if (content < text.Length && text[content] == '\r')
            content++;
        if (content < text.Length && text[content] == '\n')
            content++;

        doc.Prefix = text[..content];
        doc.Suffix = text[close..];
        ParseInterior(text, content, close, doc);
        return doc;
    }

    static int FindFormattingBrace(string text)
    {
        var match = Regex.Match(text, @"(?m)^FORMATTING\s*$");
        if (!match.Success)
            match = Regex.Match(text, @"(?m)^FORMATTING\b");
        if (!match.Success)
            return -1;
        return text.IndexOf('{', match.Index);
    }

    static void ParseInterior(string text, int start, int end, DefDocument doc)
    {
        var i = start;
        while (i < end)
        {
            var lineEnd = NextLineContentEnd(text, i, end);
            var line = text[i..lineEnd];
            var trimmed = line.TrimStart();
            if (trimmed.StartsWith("FORMAT ", StringComparison.Ordinal) || trimmed.StartsWith("FORMAT\t", StringComparison.Ordinal))
            {
                var chunkEnd = ConsumeLine(text, i, end);
                doc.Chunks.Add(ParseFormat(text[i..chunkEnd]));
                i = chunkEnd;
                continue;
            }

            if (trimmed.StartsWith("ADDRESS ", StringComparison.Ordinal) || trimmed.StartsWith("ADDRESS\t", StringComparison.Ordinal))
            {
                var chunkEnd = ConsumeBraced(text, i, end);
                doc.Chunks.Add(chunkEnd < 0 ? new DefDocument.RawChunk { Original = text[i..ConsumeLine(text, i, end)] } : ParseAddress(text[i..chunkEnd]));
                i = chunkEnd < 0 ? ConsumeLine(text, i, end) : chunkEnd;
                continue;
            }

            if (trimmed.StartsWith("BLOCK_TEMPLATE ", StringComparison.Ordinal) || trimmed.StartsWith("BLOCK_TEMPLATE\t", StringComparison.Ordinal))
            {
                var chunkEnd = ConsumeBraced(text, i, end);
                doc.Chunks.Add(chunkEnd < 0 ? new DefDocument.RawChunk { Original = text[i..ConsumeLine(text, i, end)] } : ParseBlock(text[i..chunkEnd]));
                i = chunkEnd < 0 ? ConsumeLine(text, i, end) : chunkEnd;
                continue;
            }

            var rawEnd = ConsumeLine(text, i, end);
            doc.Chunks.Add(new DefDocument.RawChunk { Original = text[i..rawEnd] });
            i = rawEnd;
        }
    }

    static DefDocument.FormatChunk ParseFormat(string chunk)
    {
        var match = Regex.Match(chunk, @"^(\s*)FORMAT\s+(\S+)\s+(?:""([^""]*)""|(\S+))");
        var format = new DefDocument.FormatChunk { Original = chunk, Indent = match.Success ? match.Groups[1].Value : "  " };
        if (!match.Success)
        {
            format.Name = "FORMAT";
            format.Dirty = false;
            return format;
        }

        format.Name = match.Groups[2].Value;
        format.Quoted = match.Groups[3].Success;
        format.Picture = match.Groups[3].Success ? match.Groups[3].Value : match.Groups[4].Value;
        return format;
    }

    static DefDocument.AddressChunk ParseAddress(string chunk)
    {
        var header = Regex.Match(chunk, @"^(\s*)ADDRESS\s+(\S+)");
        var address = new DefDocument.AddressChunk
        {
            Original = chunk,
            Indent = header.Success ? header.Groups[1].Value : "  ",
            Name = header.Success ? header.Groups[2].Value : "address"
        };
        FillInterior(chunk, address.Interior);
        return address;
    }

    static DefDocument.BlockChunk ParseBlock(string chunk)
    {
        var header = Regex.Match(chunk, @"^(\s*)BLOCK_TEMPLATE\s+(\S+)");
        var block = new DefDocument.BlockChunk
        {
            Original = chunk,
            Indent = header.Success ? header.Groups[1].Value : "  ",
            Name = header.Success ? header.Groups[2].Value : "block"
        };
        block.Body = InteriorText(chunk);
        return block;
    }

    static void FillInterior(string chunk, List<string> lines)
    {
        var text = InteriorText(chunk);
        if (text.Length == 0)
            return;
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        if (normalized.EndsWith('\n'))
            normalized = normalized[..^1];
        if (normalized.Length == 0)
            return;
        lines.AddRange(normalized.Split('\n'));
    }

    static string InteriorText(string chunk)
    {
        var open = chunk.IndexOf('{');
        if (open < 0)
            return "";
        var close = chunk.LastIndexOf('}');
        if (close < open)
            return "";
        var inner = open + 1;
        if (inner < chunk.Length && chunk[inner] == '\r')
            inner++;
        if (inner < chunk.Length && chunk[inner] == '\n')
            inner++;
        return inner <= close ? chunk[inner..close] : "";
    }

    static int ConsumeLine(string text, int start, int end)
    {
        var i = start;
        while (i < end && text[i] != '\n')
            i++;
        if (i < end && text[i] == '\n')
            i++;
        return i;
    }

    static int NextLineContentEnd(string text, int start, int end)
    {
        var i = start;
        while (i < end && text[i] != '\n' && text[i] != '\r')
            i++;
        return i;
    }

    static int ConsumeBraced(string text, int start, int end)
    {
        var open = text.IndexOf('{', start, end - start);
        if (open < 0)
            return -1;
        var close = BraceScan.FindMatch(text, open, tclComments: false);
        if (close < 0 || close >= end)
            return -1;
        var i = close + 1;
        if (i < end && text[i] == '\r')
            i++;
        if (i < end && text[i] == '\n')
            i++;
        return i;
    }
}
