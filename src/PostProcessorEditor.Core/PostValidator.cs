namespace PostProcessorEditor;

public static class PostValidator
{
    public static List<string> Check(PostSet set)
    {
        var issues = new List<string>();
        if (set.Def.Machine.Length == 0)
            issues.Add("The definition has no MACHINE line.");

        var handler = set.Pui.Find("POST EVENT HANDLER");
        if (handler == null)
            issues.Add("The project file has no POST EVENT HANDLER section.");
        else
        {
            var links = PuiCodec.ReadLinks(handler.Body);
            if (links.DefFile.Length == 0)
                issues.Add("The project file does not name a definition file.");
            if (links.TclFile.Length == 0)
                issues.Add("The project file does not name an event handler.");
        }

        Duplicate(issues, "format", set.Def.Formats.Select(item => item.Name));
        Duplicate(issues, "address", set.Def.Addresses.Select(item => item.Name));
        Duplicate(issues, "block", set.Def.Blocks.Select(item => item.Name));
        Duplicate(issues, "procedure", set.Tcl.Procs.Select(item => item.Name));

        foreach (var proc in set.Tcl.Procs)
        {
            if (!BraceBalanced(proc.Body))
                issues.Add("Procedure " + proc.Name + " has unbalanced braces.");
        }

        foreach (var block in set.Def.Blocks)
        {
            if (block.Name.Length == 0)
                issues.Add("A block template has an empty name.");
        }

        return issues;
    }

    static void Duplicate(List<string> issues, string kind, IEnumerable<string> names)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            if (name.Length == 0 || !seen.Add(name))
                issues.Add("Duplicate " + kind + " name: " + name);
        }
    }

    public static bool BraceBalanced(string text)
    {
        var depth = 0;
        var quote = false;
        for (var i = 0; i < text.Length; i++)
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
                if (depth < 0)
                    return false;
            }
        }

        return depth == 0;
    }
}
