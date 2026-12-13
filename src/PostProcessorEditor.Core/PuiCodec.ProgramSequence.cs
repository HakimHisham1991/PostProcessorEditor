namespace PostProcessorEditor;

public static partial class PuiCodec
{
    public enum SequenceGroup
    {
        ProgramStart,
        OperationStart,
        MachineControl,
        Motion,
        CannedCycles,
        Miscellaneous,
        OperationEnd,
        ProgramEnd
    }

    static readonly string[] SequenceGroupMarkers =
    [
        "Program Start Sequence", "Operation Start Sequence", "Control Functions", "Motions",
        "Cycles", "Misc", "Operation End Sequence", "Program End Sequence"
    ];

    internal static string CreateGroupedSequence(IEnumerable<(SequenceGroup Group, string Row)> rows, string newline)
    {
        var grouped = rows.ToLookup(row => row.Group, row => row.Row);
        var body = new StringBuilder();
        foreach (var group in Enum.GetValues<SequenceGroup>())
        {
            if (group == SequenceGroup.MachineControl)
                body.Append("##Tool Path Start").Append(newline);
            var marker = SequenceGroupMarkers[(int)group];
            body.Append('#').Append(marker).Append(" Start").Append(newline);
            foreach (var row in grouped[group])
                body.Append(row).Append(newline);
            body.Append('#').Append(marker).Append(" End").Append(newline);
            if (group == SequenceGroup.Miscellaneous)
                body.Append("##Tool Path End").Append(newline);
        }
        return body.ToString();
    }

    public static (List<SequenceLine> Rows, bool CanInsert) ReadSequenceGroup(string body, SequenceGroup group)
    {
        var lines = Lines(body);
        var (slots, insertAt) = SequenceGroupSlots(lines, group);
        return (slots.Select(i => ParseSequenceLine(lines[i].Content)!).ToList(), insertAt.HasValue);
    }

    public static string WriteSequenceGroup(string body, SequenceGroup group, IReadOnlyList<SequenceLine> rows, string newline)
    {
        var lines = Lines(body);
        var (slots, insertAt) = SequenceGroupSlots(lines, group);
        if (rows.Count > slots.Count && insertAt == null)
            throw new ArgumentException("Adding events to a group requires its Post Builder start and end markers.", nameof(rows));

        var selected = slots.ToHashSet();
        var next = 0;
        var result = new StringBuilder(body.Length);
        for (var i = 0; i < lines.Count; i++)
        {
            if (i == insertAt)
            {
                while (next < rows.Count)
                    result.Append(RenderGroupedSequence(rows[next++])).Append(newline);
            }

            var line = lines[i];
            if (!selected.Contains(i))
                result.Append(line.Content).Append(line.Ending);
            else if (next < rows.Count)
                result.Append(RenderGroupedSequence(rows[next++])).Append(line.Ending);
        }

        return result.ToString();
    }

    static (List<int> Slots, int? InsertAt) SequenceGroupSlots(List<TextLine> lines, SequenceGroup group)
    {
        var slots = new List<int>();
        var fallback = new List<int>();
        SequenceGroup? active = null;
        int? insertAt = null;
        var hasGroups = false;
        var inOtherSequence = false;
        for (var i = 0; i < lines.Count; i++)
        {
            var text = lines[i].Content.Trim();
            if (text.StartsWith('#'))
            {
                var marker = text.TrimStart('#', ' ', '\t');
                var isStart = marker.EndsWith(" Start", StringComparison.OrdinalIgnoreCase);
                var isEnd = marker.EndsWith(" End", StringComparison.OrdinalIgnoreCase);
                if (!isStart && !isEnd)
                    continue;
                var name = marker[..^(isStart ? 6 : 4)];
                var index = Array.FindIndex(SequenceGroupMarkers, item => item.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (index >= 0)
                {
                    hasGroups = true;
                    var markedGroup = (SequenceGroup)index;
                    if (isEnd && active == markedGroup && active == group)
                        insertAt = i;
                    active = isStart ? markedGroup : null;
                    inOtherSequence = false;
                }
                else if (name.EndsWith(" Sequence", StringComparison.OrdinalIgnoreCase))
                {
                    active = null;
                    inOtherSequence = isStart;
                }
                else if (name.Equals("Tool Path", StringComparison.OrdinalIgnoreCase))
                {
                    active = null;
                }
                continue;
            }

            if (active == group && ParseSequenceLine(lines[i].Content) != null)
                slots.Add(i);
            else if (!hasGroups && !inOtherSequence && ParseSequenceLine(lines[i].Content) is { } row && ClassifyUngrouped(row) == group)
                fallback.Add(i);
        }

        if (!hasGroups)
            return (fallback, null);
        return (slots, slots.Count > 0 && insertAt <= slots[^1] ? null : insertAt);
    }

    static SequenceGroup ClassifyUngrouped(SequenceLine row)
    {
        var label = row.Label.ToLowerInvariant();
        var name = row.Event.ToLowerInvariant();
        if (label.StartsWith("$gpb(event,start_prog,") || name == "start of program")
            return SequenceGroup.ProgramStart;
        if (label.StartsWith("$gpb(event,end_prog,") || name == "end of program")
            return SequenceGroup.ProgramEnd;
        if (label.StartsWith("$gpb(event,opr_start,") || name is "start of path" or "from move" or "initial move" or "first move")
            return SequenceGroup.OperationStart;
        if (label.StartsWith("$gpb(event,opr_end,") || name is "end of path" or "retract move" or "return move" or "gohome move")
            return SequenceGroup.OperationEnd;
        if (label.StartsWith("$gpb(event,motion,") || name is "linear move" or "circular move" or "rapid move" or "helix move" or "nurbs move")
            return SequenceGroup.Motion;
        if (label.StartsWith("$gpb(event,cycle,") || row.Tail.Contains("{CYCLE_EVENT}", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("cycle ") || name.StartsWith("drill") || name.StartsWith("tap") || name.StartsWith("bore"))
            return SequenceGroup.CannedCycles;
        if (label.StartsWith("$gpb(event,misc,") || name is "start of subop path" or "end of subop path" or "user defined axis limit action")
            return SequenceGroup.Miscellaneous;
        return SequenceGroup.MachineControl;
    }

    static string RenderGroupedSequence(SequenceLine row)
    {
        var original = row.OriginalLine;
        var match = SequencePattern.Match(original.Trim());
        if (!match.Success)
            return FormatSequence(row);
        var indent = original.Length - original.TrimStart().Length;
        var values = new[] { row.Event, row.Blocks, row.Label, row.Tail };
        var result = new StringBuilder(original);
        for (var i = values.Length - 1; i >= 0; i--)
        {
            var field = match.Groups[i + 1];
            if ((i == 3 ? field.Value : field.Value.Trim()) == values[i])
                continue;
            result.Remove(indent + field.Index, field.Length).Insert(indent + field.Index, values[i]);
        }
        return result.ToString();
    }
}
