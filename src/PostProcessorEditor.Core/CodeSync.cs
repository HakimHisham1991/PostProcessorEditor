namespace PostProcessorEditor;

public static class CodeSync
{
    public sealed class Row
    {
        public string Variable { get; init; } = "";
        public string Value { get; set; } = "";
        public string Description { get; init; } = "";
        public string OriginalValue { get; init; } = "";
    }

    public static List<Row> Read(PostSet set)
    {
        var descriptions = Descriptions(set);
        var rows = new List<Row>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pattern = new Regex(@"set\s+(mom_sys_\S+)\s+""([^""]*)""");
        foreach (var proc in set.Tcl.Procs)
        {
            foreach (Match match in pattern.Matches(proc.Text))
            {
                var variable = match.Groups[1].Value;
                if (!seen.Add(variable))
                    continue;
                descriptions.TryGetValue(variable, out var description);
                var value = match.Groups[2].Value;
                rows.Add(new Row { Variable = variable, Value = value, Description = description ?? "", OriginalValue = value });
            }
        }

        rows.Sort((left, right) => string.Compare(left.Variable, right.Variable, StringComparison.OrdinalIgnoreCase));
        return rows;
    }

    public static bool Apply(PostSet set, string variable, string value)
    {
        var updated = SetQuoted(set, variable, value, insertIfMissing: true, firstOnly: false);

        var section = set.Pui.Find("MOM SYS VARIABLES");
        if (section == null)
            return updated;
        var groups = PuiCodec.ReadMom(section.Body);
        if (!PuiCodec.SetMomLiteral(groups, "$" + variable, value))
            return updated;
        section.Body = PuiCodec.WriteMom(groups, set.Pui.Newline);
        section.BodyDirty = true;
        return true;
    }

    /// <summary>
    /// Push kinematic and simulation values from the project into the first live quoted
    /// <c>set</c> declaration in the event handler, matching Post Builder. Later overrides,
    /// commented examples, expression assignments, and MOM SYS rows are left alone.
    /// </summary>
    public static bool SyncLinkedFiles(PostSet set)
    {
        var changed = false;
        changed |= SyncPairSection(set, "KINEMATIC VARIABLES");
        changed |= SyncPairSection(set, "MOM SIM VARIABLES");
        return changed;
    }

    static bool SyncPairSection(PostSet set, string sectionName)
    {
        var section = set.Pui.Find(sectionName);
        if (section == null)
            return false;
        var changed = false;
        foreach (var pair in PuiCodec.ReadPairs(section.Body))
        {
            if (!TryVariable(pair.Key, out var variable))
                continue;
            if (!IsLinkedVariable(variable))
                continue;
            if (SetQuoted(set, variable, pair.Value, insertIfMissing: false, firstOnly: true))
                changed = true;
        }

        return changed;
    }

    public static bool SetQuoted(PostSet set, string variable, string value, bool insertIfMissing, bool firstOnly)
    {
        var found = set.Tcl.HasQuotedAssignment(variable);
        var changed = set.Tcl.ReplaceAssignmentEverywhere(variable, value, firstOnly);
        if (found || !insertIfMissing)
            return changed;
        return Insert(set, variable, value);
    }

    static bool TryVariable(string expression, out string variable)
    {
        variable = "";
        if (!expression.StartsWith('$'))
            return false;
        variable = expression[1..];
        return variable.Length > 0;
    }

    static bool IsLinkedVariable(string variable) =>
        variable.StartsWith("mom_kin_", StringComparison.Ordinal) ||
        variable.StartsWith("mom_sim_", StringComparison.Ordinal);

    static bool Insert(PostSet set, string variable, string value)
    {
        var proc = set.Tcl.Procs.FirstOrDefault(item => item.Name.Equals("MOM_start_of_program", StringComparison.Ordinal));
        var line = "  set " + variable.PadRight(42) + "\"" + value + "\"";
        if (proc == null)
        {
            set.Tcl.Add("MOM_start_of_program", " ", line + set.Tcl.Newline);
            return true;
        }

        var body = proc.Body;
        var newline = body.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : set.Tcl.Newline.Length == 0 ? "\n" : set.Tcl.Newline;
        if (IsLinkedVariable(variable))
        {
            var marker = "####### KINEMATIC VARIABLE DECLARATIONS ##############";
            if (!body.Contains(marker, StringComparison.Ordinal))
            {
                var simMarker = variable.StartsWith("mom_sim_", StringComparison.Ordinal)
                    ? "####### SIMULATION VARIABLE DECLARATIONS ##############"
                    : marker;
                body = body.TrimEnd('\r', '\n') + newline + newline + simMarker + newline;
            }

            proc.SetBody(body.TrimEnd('\r', '\n') + newline + line + newline);
            return true;
        }

        proc.SetBody(newline + line + newline + body.TrimStart('\r', '\n'));
        return true;
    }

    static Dictionary<string, string> Descriptions(PostSet set)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var section = set.Pui.Find("MOM SYS VARIABLES");
        if (section == null)
            return map;
        foreach (var group in PuiCodec.ReadMom(section.Body))
        {
            foreach (var row in group.Rows)
            {
                if (!row.Expression.StartsWith("$mom_sys_", StringComparison.Ordinal))
                    continue;
                if (!PuiCodec.IsLiteral(row.Value))
                    continue;
                var variable = row.Expression[1..];
                if (!map.ContainsKey(variable) && row.Description.Length > 0)
                    map[variable] = row.Description;
            }
        }

        return map;
    }
}
