namespace PostProcessorEditor;

public static class BraceScan
{
    public static int FindMatch(string text, int openIndex, bool tclComments)
    {
        if (openIndex < 0 || openIndex >= text.Length || text[openIndex] != '{')
            return -1;

        var depth = 0;
        var quote = false;
        for (var i = openIndex; i < text.Length; i++)
        {
            var c = text[i];
            if (quote)
            {
                if (c == '\\')
                {
                    i++;
                    continue;
                }

                if (c == '"')
                    quote = false;
                continue;
            }

            if (tclComments && c == '#' && IsComment(text, i))
            {
                while (i < text.Length && text[i] != '\n')
                    i++;
                continue;
            }

            if (c == '\\')
            {
                i++;
                continue;
            }

            if (c == '"')
            {
                quote = true;
                continue;
            }

            if (c == '{')
                depth++;
            else if (c == '}')
            {
                depth--;
                if (depth == 0)
                    return i;
            }
        }

        return -1;
    }

    public static bool IsComment(string text, int index)
    {
        var i = index - 1;
        while (i >= 0 && (text[i] == ' ' || text[i] == '\t'))
            i--;
        return i < 0 || text[i] == '\n' || text[i] == ';';
    }
}
