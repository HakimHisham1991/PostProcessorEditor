namespace PostProcessorEditor;

public static class MomCatalog
{
    public sealed class Entry
    {
        public string Name { get; init; } = "";
        public string Group { get; init; } = "";
        public string Description { get; init; } = "";
        public string Type { get; init; } = "";
    }

    static readonly Entry[] BuiltIn =
    [
        new() { Name = "mom_pos", Group = "Motion", Type = "array(3)", Description = "Tool tip position in the current output coordinate system." },
        new() { Name = "mom_prev_pos", Group = "Motion", Type = "array(3)", Description = "Tool tip position before the current move." },
        new() { Name = "mom_feed_rate", Group = "Motion", Type = "number", Description = "Programmed feed for the current move." },
        new() { Name = "mom_spindle_speed", Group = "Spindle", Type = "number", Description = "Programmed spindle speed." },
        new() { Name = "mom_spindle_direction", Group = "Spindle", Type = "string", Description = "Spindle direction token such as CLW, CCLW, or OFF." },
        new() { Name = "mom_tool_number", Group = "Tool", Type = "number", Description = "Current tool number." },
        new() { Name = "mom_next_tool_number", Group = "Tool", Type = "number", Description = "Next tool number when a preload is programmed." },
        new() { Name = "mom_tool_adjust_register", Group = "Tool", Type = "number", Description = "Length compensation register for the current tool." },
        new() { Name = "mom_kin_machine_type", Group = "Kinematic", Type = "string", Description = "Machine configuration, for example 3_axis_mill or 5_axis_head_table." },
        new() { Name = "mom_kin_output_unit", Group = "Kinematic", Type = "string", Description = "Output units, IN or MM." },
        new() { Name = "mom_kin_4th_axis_type", Group = "Kinematic", Type = "string", Description = "Fourth axis mount: Table or Head." },
        new() { Name = "mom_kin_5th_axis_type", Group = "Kinematic", Type = "string", Description = "Fifth axis mount: Table or Head." },
        new() { Name = "mom_out_angle_pos", Group = "Kinematic", Type = "array", Description = "Rotary axis positions selected for output." },
        new() { Name = "mom_sys_rapid_code", Group = "Code", Type = "string", Description = "G code for rapid positioning." },
        new() { Name = "mom_sys_linear_code", Group = "Code", Type = "string", Description = "G code for linear interpolation." },
        new() { Name = "mom_sys_circle_code", Group = "Code", Type = "array", Description = "G codes for clockwise and counter-clockwise arcs." },
        new() { Name = "mom_sys_cutcom_code", Group = "Code", Type = "array", Description = "Cutter compensation G codes for OFF, LEFT, and RIGHT." },
        new() { Name = "mom_sys_coolant_code", Group = "Code", Type = "array", Description = "Coolant M codes keyed by mode." },
        new() { Name = "mom_cycle_feed_to", Group = "Cycle", Type = "number", Description = "Canned-cycle feed depth measured along the cycle axis." },
        new() { Name = "mom_cycle_rapid_to", Group = "Cycle", Type = "number", Description = "Canned-cycle rapid clearance measured along the cycle axis." },
        new() { Name = "mom_cycle_retract_to", Group = "Cycle", Type = "number", Description = "Canned-cycle retract clearance measured along the cycle axis." },
        new() { Name = "mom_operation_name", Group = "Operation", Type = "string", Description = "Name of the operation being posted." },
        new() { Name = "mom_path_name", Group = "Operation", Type = "string", Description = "Tool path name for the current operation." },
        new() { Name = "mom_sim_nc_register", Group = "Simulation", Type = "array", Description = "Virtual-NC register values used by the simulator." },
        new() { Name = "mom_sim_nc_func", Group = "Simulation", Type = "array", Description = "Virtual-NC function codes interpreted by the simulator." }
    ];

    public static IReadOnlyList<Entry> BuiltIns => BuiltIn;

    public static List<Entry> ReadCsv(string text)
    {
        var rows = new List<Entry>();
        foreach (var record in SplitRecords(text))
        {
            var cells = SplitCsv(record);
            if (cells.Count == 0)
                continue;
            var name = cells[0].Trim();
            if (name.Length == 0 || name.StartsWith('#') || name.Equals("Mom Variable", StringComparison.OrdinalIgnoreCase))
                continue;
            rows.Add(new Entry
            {
                Name = name,
                Group = cells.Count > 1 ? cells[1].Trim() : "",
                Description = cells.Count > 2 ? cells[2].Trim() : "",
                Type = cells.Count > 4 ? cells[4].Trim() : ""
            });
        }

        return rows;
    }

    static List<string> SplitRecords(string text)
    {
        var records = new List<string>();
        var current = new StringBuilder();
        var quote = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '"')
            {
                quote = !quote;
                current.Append(c);
                continue;
            }

            if (!quote && (c == '\n' || c == '\r'))
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
                records.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.Append(c);
        }

        if (current.Length > 0)
            records.Add(current.ToString());
        return records;
    }

    static List<string> SplitCsv(string record)
    {
        var cells = new List<string>();
        var current = new StringBuilder();
        var quote = false;
        for (var i = 0; i < record.Length; i++)
        {
            var c = record[i];
            if (c == '"')
            {
                if (quote && i + 1 < record.Length && record[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                    continue;
                }

                quote = !quote;
                continue;
            }

            if (c == ',' && !quote)
            {
                cells.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.Append(c);
        }

        cells.Add(current.ToString());
        return cells;
    }
}
