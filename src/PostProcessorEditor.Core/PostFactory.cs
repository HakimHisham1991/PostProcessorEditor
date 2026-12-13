using SequenceGroup = PostProcessorEditor.PuiCodec.SequenceGroup;

namespace PostProcessorEditor;

public static class PostFactory
{
    public enum Kind
    {
        Mill3,
        Mill4Table,
        Mill4Head,
        Mill5HeadTable,
        Mill5DualTable,
        Mill5DualHead,
        Lathe,
        Wedm2,
        Wedm4
    }

    public static IReadOnlyList<(Kind Kind, string Label)> Kinds { get; } =
    [
        (Kind.Mill3, "3-axis mill"),
        (Kind.Mill4Table, "4-axis mill, rotary table"),
        (Kind.Mill4Head, "4-axis mill, rotary head"),
        (Kind.Mill5HeadTable, "5-axis mill, head and table"),
        (Kind.Mill5DualTable, "5-axis mill, dual table"),
        (Kind.Mill5DualHead, "5-axis mill, dual head"),
        (Kind.Lathe, "Lathe"),
        (Kind.Wedm2, "2-axis wire EDM"),
        (Kind.Wedm4, "4-axis wire EDM")
    ];

    public static PostSet Create(Kind kind, string name, string unit, string controller, string description)
    {
        var newline = "\r\n";
        var machine = MachineToken(kind);
        var kinType = KinematicType(kind);
        var output = unit.Equals("IN", StringComparison.OrdinalIgnoreCase) ? "IN" : "MM";
        var set = new PostSet
        {
            Pui = new PuiDocument { Newline = newline, Version = "2012.0.1.0" },
            Def = BuildDef(machine, output, newline),
            Tcl = BuildTcl(kind, kinType, output, newline),
            PbText = "# Dialog layout for " + name + newline + "# Maintained by PostProcessorEditor." + newline,
            HadPb = true
        };

        var header = "## POSTBUILDER_VERSION=2012.0.1.0" + newline +
                     "##############################################################################" + newline +
                     "#  Post project created by PostProcessorEditor." + newline +
                     "##############################################################################" + newline + newline;
        set.Pui.Pieces.Add(new PuiDocument.Literal { Text = header });
        set.Pui.Add("POST EVENT HANDLER", "def_file  " + name + ".def" + newline + "tcl_file  " + name + ".tcl" + newline);
        var info = "#  DESCRIPTION START" + newline + description.Trim() + newline + "#  DESCRIPTION END" + newline +
                   "#  CONTROLLER START" + newline + controller.Trim() + newline + "#  CONTROLLER END" + newline +
                   "#  CONTROLLER TYPE START" + newline + "generic" + newline + "#  CONTROLLER TYPE END" + newline +
                   "#  MACHINE AXIS START" + newline + AxisText(kind) + newline + "#  MACHINE AXIS END" + newline +
                   "#  HISTORY START" + newline + "#  HISTORY END" + newline;
        set.Pui.Add("POST INFORMATION", info);
        set.Pui.Add("LISTING FILE", Listing(name, newline));
        set.Pui.Add("KINEMATIC VARIABLES", Kinematics(kind, kinType, output, newline));
        set.Pui.Add("MOM SIM VARIABLES", Sim(newline));
        set.Pui.Add("GCODES", CodeMap(GCodes, newline));
        set.Pui.Add("MCODES", CodeMap(MCodes, newline));
        set.Pui.Add("MASTER SEQUENCE", Master(newline));
        set.Pui.Add("CYCLE EVENT", Cycle(newline));
        set.Pui.Add("SEQUENCE", Sequence(newline));
        set.Pui.Add("EVENTS ELEMENT EXECUTION", "");
        set.Pui.Add("EVENTS USER INTERFACE", "");
        set.Pui.Add("MOM SYS VARIABLES", MomSys(newline));
        return set;
    }

    static DefDocument BuildDef(string machine, string unit, string newline)
    {
        var picture = unit == "IN" ? "&__4.4_" : "&__5.3_";
        var text = new StringBuilder();
        text.Append("MACHINE  ").Append(machine).Append(newline).Append(newline);
        text.Append("FORMATTING").Append(newline).Append('{').Append(newline);
        text.Append("  WORD_SEPARATOR \" \"").Append(newline);
        text.Append("  END_OF_LINE \"\"").Append(newline);
        text.Append("  SEQUENCE sequence_number 10  10 1 9999").Append(newline).Append(newline);
        foreach (var format in new[] { ("AbsCoord", picture), ("Coordinate", picture), ("Digit_2", "&_02_00"), ("Digit_4", "&_04_00"), ("Feed", "&__7.2_"), ("Rotary", "&__5.3_"), ("String", "%s"), ("Zero_real", "&_01.10") })
            text.Append("  FORMAT ").Append(format.Item1).Append(" \"").Append(format.Item2).Append('"').Append(newline);
        text.Append(newline);
        Address(text, "G_motion", "Digit_2", "off", "\"G\"", newline);
        Address(text, "G_mode", "Digit_2", "off", "\"G\"", newline);
        Address(text, "G_plane", "Digit_2", "off", "\"G\"", newline);
        Address(text, "X", "AbsCoord", "off", "\"X\"", newline);
        Address(text, "Y", "AbsCoord", "off", "\"Y\"", newline);
        Address(text, "Z", "AbsCoord", "off", "\"Z\"", newline);
        Address(text, "fourth_axis", "Rotary", "off", "\"A\"", newline);
        Address(text, "fifth_axis", "Rotary", "off", "\"B\"", newline);
        Address(text, "I", "Coordinate", "off", "\"I\"", newline);
        Address(text, "J", "Coordinate", "off", "\"J\"", newline);
        Address(text, "K", "Coordinate", "off", "\"K\"", newline);
        Address(text, "F", "Feed", "off", "\"F\"", newline);
        Address(text, "S", "Digit_4", "off", "\"S\"", newline);
        Address(text, "T", "Digit_2", "off", "\"T\"", newline);
        Address(text, "M", "Digit_2", "off", "\"M\"", newline);
        Address(text, "M_spindle", "Digit_2", "off", "\"M\"", newline);
        Address(text, "M_coolant", "Digit_2", "off", "\"M\"", newline);
        Address(text, "N", "Digit_4", "off", "\"N\"", newline);
        text.Append(newline);
        Block(text, "sequence_number", ["       N[$mom_seqnum]"], newline);
        Block(text, "rapid_move", ["       G_motion[$mom_sys_rapid_code]", "       X[$mom_pos(0)]", "       Y[$mom_pos(1)]", "       Z[$mom_pos(2)]"], newline);
        Block(text, "linear_move", ["       G_motion[$mom_sys_linear_code]", "       X[$mom_pos(0)]", "       Y[$mom_pos(1)]", "       Z[$mom_pos(2)]", "       F[$feed]"], newline);
        Block(text, "circular_move", ["       G_motion[$mom_sys_circle_code($mom_arc_direction)]", "       X[$mom_pos(0)]", "       Y[$mom_pos(1)]", "       Z[$mom_pos(2)]", "       I[$mom_pos_arc_center(0) - $mom_prev_pos(0)]", "       J[$mom_pos_arc_center(1) - $mom_prev_pos(1)]", "       K[$mom_pos_arc_center(2) - $mom_prev_pos(2)]", "       F[$feed]"], newline);
        Block(text, "spindle_rpm", ["       S[$mom_spindle_speed]", "       M_spindle[$mom_sys_spindle_direction_code($mom_spindle_direction)]\\opt"], newline);
        Block(text, "coolant_on", ["       M_coolant[$mom_sys_coolant_code($mom_coolant_status)]"], newline);
        Block(text, "coolant_off", ["       M_coolant[$mom_sys_coolant_code(OFF)]"], newline);
        Block(text, "tool_change", ["       T[$mom_tool_number]", "       M[$mom_sys_tool_change_code]"], newline);
        Block(text, "end_of_program", ["       M[$mom_sys_end_of_program_code]"], newline);
        text.Append('}').Append(newline);
        var doc = DefCodec.Parse(text.ToString());
        doc.Newline = newline;
        return doc;
    }

    static void Address(StringBuilder text, string name, string format, string force, string leader, string newline)
    {
        text.Append("  ADDRESS ").Append(name).Append(newline);
        text.Append("  {").Append(newline);
        text.Append("      FORMAT      ").Append(format).Append(newline);
        text.Append("      FORCE       ").Append(force).Append(newline);
        text.Append("      LEADER      ").Append(leader).Append(newline);
        text.Append("  }").Append(newline).Append(newline);
    }

    static void Block(StringBuilder text, string name, IEnumerable<string> lines, string newline)
    {
        text.Append("  BLOCK_TEMPLATE ").Append(name).Append(newline);
        text.Append("  {").Append(newline);
        foreach (var line in lines)
            text.Append(line).Append(newline);
        text.Append("  }").Append(newline).Append(newline);
    }

    static TclDocument BuildTcl(Kind kind, string kinType, string unit, string newline)
    {
        var sb = new StringBuilder();
        sb.Append("# Event handler created by PostProcessorEditor.").Append(newline).Append(newline);
        sb.Append("proc MOM_start_of_program { } {").Append(newline);
        sb.Append("  MOM_output_literal \"%\"").Append(newline);
        foreach (var code in Codes)
            sb.Append("  set ").Append(code.Variable.PadRight(42)).Append('"').Append(code.Value).Append('"').Append(newline);
        sb.Append(newline).Append("####### KINEMATIC VARIABLE DECLARATIONS ##############").Append(newline);
        foreach (var pair in KinematicPairs(kind, kinType, unit))
            sb.Append("  set ").Append(pair.Item1[1..].PadRight(42)).Append('"').Append(pair.Item2).Append('"').Append(newline);
        sb.Append(newline).Append("####### SIMULATION VARIABLE DECLARATIONS ##############").Append(newline);
        foreach (var pair in SimPairs())
            sb.Append("  set ").Append(pair.Item1[1..].PadRight(42)).Append('"').Append(pair.Item2).Append('"').Append(newline);
        sb.Append('}').Append(newline).Append(newline);
        Proc(sb, "PB_CMD_program_header", "  MOM_output_literal \"(POST PROCESSOR)\"", newline);
        Proc(sb, "MOM_start_of_path", "  MOM_do_template sequence_number", newline);
        Proc(sb, "MOM_rapid_move", "  MOM_do_template rapid_move", newline);
        Proc(sb, "MOM_linear_move", "  MOM_do_template linear_move", newline);
        Proc(sb, "MOM_circular_move", "  MOM_do_template circular_move", newline);
        Proc(sb, "MOM_spindle_rpm", "  MOM_do_template spindle_rpm", newline);
        Proc(sb, "MOM_coolant_on", "  MOM_do_template coolant_on", newline);
        Proc(sb, "MOM_coolant_off", "  MOM_do_template coolant_off", newline);
        Proc(sb, "MOM_tool_change", "  MOM_do_template tool_change", newline);
        Proc(sb, "MOM_end_of_program", "  MOM_do_template end_of_program\r\n  MOM_output_literal \"%\"".Replace("\r\n", newline, StringComparison.Ordinal), newline);
        var doc = TclCodec.Parse(sb.ToString());
        doc.Newline = newline;
        return doc;
    }

    static void Proc(StringBuilder sb, string name, string body, string newline)
    {
        sb.Append("proc ").Append(name).Append(" { } {").Append(newline);
        foreach (var line in body.Split('\n'))
            sb.Append(line.TrimEnd('\r')).Append(newline);
        sb.Append('}').Append(newline).Append(newline);
    }

    static string Listing(string name, string newline)
    {
        return "Listfileflag_warn              OFF" + newline +
               "Listfileflag                   OFF" + newline +
               "Listfileflag_alt_unit_post_name " + name + newline +
               "Listfileflag_ncfile_ext        ptp" + newline +
               "Listfileflag_lpt_ext           lpt" + newline +
               "Listfilename                   listfile.lpt" + newline +
               "Listfilelines                  40" + newline +
               "Listfilecolumn                 30" + newline;
    }

    static string Kinematics(Kind kind, string type, string unit, string newline)
    {
        var sb = new StringBuilder();
        foreach (var pair in KinematicPairs(kind, type, unit))
            sb.Append(PuiLine(pair.Item1, pair.Item2)).Append(newline);
        return sb.ToString();
    }

    static (string, string)[] KinematicPairs(Kind kind, string type, string unit)
    {
        var leader4 = kind == Kind.Lathe ? "C" : "A";
        var leader5 = "B";
        var fourth = kind is Kind.Mill4Head or Kind.Mill5DualHead ? "Head" : "Table";
        return
        [
            ("$mom_kin_machine_type", type),
            ("$mom_kin_output_unit", unit),
            ("$mom_kin_post_data_unit", unit),
            ("$mom_kin_4th_axis_leader", leader4),
            ("$mom_kin_5th_axis_leader", leader5),
            ("$mom_kin_4th_axis_type", fourth),
            ("$mom_kin_5th_axis_type", "Table"),
            ("$mom_kin_4th_axis_plane", "YZ"),
            ("$mom_kin_5th_axis_plane", "ZX"),
            ("$mom_kin_4th_axis_min_limit", "0"),
            ("$mom_kin_4th_axis_max_limit", "360"),
            ("$mom_kin_5th_axis_min_limit", "0"),
            ("$mom_kin_5th_axis_max_limit", "360"),
            ("$mom_kin_4th_axis_min_incr", "0.001"),
            ("$mom_kin_5th_axis_min_incr", "0.001"),
            ("$mom_kin_rapid_feed_rate", unit == "IN" ? "400" : "10000"),
            ("$mom_kin_machine_resolution", unit == "IN" ? "0.0001" : "0.001"),
            ("$mom_kin_linearization_flag", "1"),
            ("$mom_kin_linearization_tol", "0.001"),
            ("$mom_kin_arc_output_mode", "FULL_CIRCLE"),
            ("$mom_kin_spindle_axis(0)", "0.0"),
            ("$mom_kin_spindle_axis(1)", "0.0"),
            ("$mom_kin_spindle_axis(2)", "1.0"),
            ("$mom_kin_x_axis_limit", unit == "IN" ? "40" : "1000"),
            ("$mom_kin_y_axis_limit", unit == "IN" ? "20" : "500"),
            ("$mom_kin_z_axis_limit", unit == "IN" ? "20" : "500"),
            ("$mom_kin_tool_change_time", "10.0")
        ];
    }

    static string Sim(string newline)
    {
        var sb = new StringBuilder();
        foreach (var pair in SimPairs())
            sb.Append(PuiLine(pair.Item1, pair.Item2)).Append(newline);
        return sb.ToString();
    }

    static (string, string)[] SimPairs() =>
    [
        ("$mom_sim_initial_motion", "RAPID"),
        ("$mom_sim_spindle_mode", "REV_PER_MIN"),
        ("$mom_sim_spindle_direction", "CLW"),
        ("$mom_sim_input_mode", "ABS"),
        ("$mom_sim_stroke_limit", "ON"),
        ("$mom_sim_prog_rewind_stop_code", "%"),
        ("$mom_sim_vnc_msg_prefix", "VNC_MSG::")
    ];

    static string CodeMap(IEnumerable<(string Variable, string Value, string Description)> codes, string newline)
    {
        var sb = new StringBuilder();
        foreach (var code in codes)
            sb.Append(PuiLine("$" + code.Variable, code.Value)).Append(newline);
        return sb.ToString();
    }

    static string Master(string newline)
    {
        var words = new (string Address, string Expression, string Label)[]
        {
            ("G_motion", "$mom_sys_linear_code", "Motion G-Code"),
            ("G_mode", "$mom_sys_output_code($mom_output_mode)", "Positioning Mode G-code"),
            ("X", "$mom_sys_blank_code", "X Axis Position"),
            ("Y", "$mom_sys_blank_code", "Y Axis Position"),
            ("Z", "$mom_sys_blank_code", "Z Axis Position"),
            ("fourth_axis", "$mom_sys_blank_code", "4th Axis Position"),
            ("fifth_axis", "$mom_sys_blank_code", "5th Axis Position"),
            ("I", "$mom_sys_blank_code", "Arc center I"),
            ("J", "$mom_sys_blank_code", "Arc center J"),
            ("K", "$mom_sys_blank_code", "Arc center K"),
            ("F", "$mom_sys_blank_code", "Feedrate"),
            ("S", "$mom_sys_blank_code", "Spindle Speed"),
            ("T", "$mom_sys_blank_code", "Tool Select"),
            ("M_spindle", "$mom_sys_spindle_direction_code($mom_spindle_direction)", "Spindle Direction M-Code"),
            ("M_coolant", "$mom_sys_coolant_code($mom_coolant_status)", "Coolant M-Code"),
            ("M", "$mom_sys_optional_stop_code", "Other M-Codes"),
            ("N", "", "Sequence Number")
        };
        var sb = new StringBuilder();
        foreach (var word in words)
            sb.Append(word.Address.PadRight(18)).Append('"').Append(word.Expression).Append("\"  0  \"").Append(word.Label).Append("\"  0").Append(newline);
        return sb.ToString();
    }

    static string Cycle(string newline)
    {
        return "{Drill} \\" + newline + "{Drill Dwell} \\" + newline + "{Drill Deep} \\" + newline + "{Tap} \\" + newline + "{Bore}" + newline;
    }

    static string Sequence(string newline) => PuiCodec.CreateGroupedSequence(
    [
        (SequenceGroup.ProgramStart, "{Start of Program} {PB_CMD_program_header} {$gPB(event,start_prog,name)}"),
        (SequenceGroup.OperationStart, "{Start of Path} {} {$gPB(event,opr_start,start_path,name)}"),
        (SequenceGroup.OperationStart, "{Initial Move} {rapid_move} {$gPB(event,opr_start,init_move,name)}"),
        (SequenceGroup.MachineControl, "{Tool Change} {tool_change} {$gPB(event,tool_change,name)}"),
        (SequenceGroup.MachineControl, "{Spindle RPM} {spindle_rpm} {$gPB(event,spindle_rpm,name)}"),
        (SequenceGroup.MachineControl, "{Coolant On} {coolant_on} {$gPB(event,coolant_on,name)}"),
        (SequenceGroup.MachineControl, "{Coolant Off} {coolant_off} {$gPB(event,coolant_off,name)}"),
        (SequenceGroup.Motion, "{Linear Move} {linear_move} {$gPB(event,motion,linear,name)}"),
        (SequenceGroup.Motion, "{Circular Move} {circular_move} {$gPB(event,motion,circular,name)}"),
        (SequenceGroup.Motion, "{Rapid Move} {rapid_move} {$gPB(event,motion,rapid,name)}"),
        (SequenceGroup.OperationEnd, "{End of Path} {} {$gPB(event,opr_end,end_path,name)}"),
        (SequenceGroup.ProgramEnd, "{End of Program} {end_of_program} {$gPB(event,end_prog,name)}")
    ], newline);

    static string MomSys(string newline)
    {
        var sb = new StringBuilder();
        sb.Append("{G_motion} \\").Append(newline);
        AppendRow(sb, "$mom_sys_rapid_code", "0", "Rapid Move", false, newline);
        AppendRow(sb, "$mom_sys_linear_code", "1", "Linear Move", false, newline);
        AppendRow(sb, "$mom_sys_circle_code($mom_arc_direction)", "\\$mom_sys_circle_code(CLW)", "Circular Interpolation (CLW/CCLW)", false, newline);
        AppendRow(sb, "$mom_sys_circle_code(CLW)", "2", "Circular Interpolation CLW", false, newline);
        AppendRow(sb, "$mom_sys_circle_code(CCLW)", "3", "Circular Interpolation CCLW", true, newline);
        sb.Append("{G_mode} \\").Append(newline);
        AppendRow(sb, "$mom_sys_output_code(ABSOLUTE)", "90", "Absolute Mode", false, newline);
        AppendRow(sb, "$mom_sys_output_code(INCREMENTAL)", "91", "Incremental Mode", true, newline);
        sb.Append("{M_spindle} \\").Append(newline);
        AppendRow(sb, "$mom_sys_spindle_direction_code(CLW)", "3", "Spindle CLW", false, newline);
        AppendRow(sb, "$mom_sys_spindle_direction_code(CCLW)", "4", "Spindle CCLW", false, newline);
        AppendRow(sb, "$mom_sys_spindle_direction_code(OFF)", "5", "Spindle Off", true, newline);
        sb.Append("{M_coolant} \\").Append(newline);
        AppendRow(sb, "$mom_sys_coolant_code(ON)", "8", "Coolant On", false, newline);
        AppendRow(sb, "$mom_sys_coolant_code(FLOOD)", "8", "Flood", false, newline);
        AppendRow(sb, "$mom_sys_coolant_code(MIST)", "7", "Mist", false, newline);
        AppendRow(sb, "$mom_sys_coolant_code(OFF)", "9", "Coolant Off", true, newline);
        sb.Append("{M} \\").Append(newline);
        AppendRow(sb, "$mom_sys_program_stop_code", "0", "Program Stop", false, newline);
        AppendRow(sb, "$mom_sys_optional_stop_code", "1", "Optional Stop", false, newline);
        AppendRow(sb, "$mom_sys_end_of_program_code", "2", "End of Program", false, newline);
        AppendRow(sb, "$mom_sys_tool_change_code", "6", "Tool Change", true, newline);
        return sb.ToString();
    }

    static void AppendRow(StringBuilder sb, string expression, string value, string description, bool last, string newline)
    {
        sb.Append("      {\"").Append(expression).Append("\" \"").Append(value).Append("\" \"").Append(description).Append("\"}");
        if (!last)
            sb.Append(" \\").Append(newline);
        else
            sb.Append(newline);
    }

    static string PuiLine(string key, string value)
    {
        var left = "\"" + key + "\"";
        return left + new string(' ', Math.Max(2, 46 - left.Length)) + "\"" + value + "\"";
    }

    static string MachineToken(Kind kind) => kind switch
    {
        Kind.Lathe => "lathe",
        Kind.Wedm2 or Kind.Wedm4 => "wedm",
        _ => "mill"
    };

    static string KinematicType(Kind kind) => kind switch
    {
        Kind.Mill3 => "3_axis_mill",
        Kind.Mill4Table => "4_axis_table",
        Kind.Mill4Head => "4_axis_head",
        Kind.Mill5HeadTable => "5_axis_head_table",
        Kind.Mill5DualTable => "5_axis_dual_table",
        Kind.Mill5DualHead => "5_axis_dual_head",
        Kind.Lathe => "2_axis_lathe",
        Kind.Wedm2 => "2_axis_wedm",
        Kind.Wedm4 => "4_axis_wedm",
        _ => "3_axis_mill"
    };

    static string AxisText(Kind kind) => kind switch
    {
        Kind.Mill3 => "3",
        Kind.Mill4Table => "4T",
        Kind.Mill4Head => "4H",
        Kind.Mill5HeadTable => "5HT",
        Kind.Mill5DualTable => "5TT",
        Kind.Mill5DualHead => "5HH",
        Kind.Lathe => "2",
        Kind.Wedm4 => "4",
        _ => "2"
    };

    static readonly (string Variable, string Value, string Description)[] Codes =
    [
        ("mom_sys_rapid_code", "0", "Rapid"),
        ("mom_sys_linear_code", "1", "Linear"),
        ("mom_sys_circle_code(CLW)", "2", "Arc CLW"),
        ("mom_sys_circle_code(CCLW)", "3", "Arc CCLW"),
        ("mom_sys_output_code(ABSOLUTE)", "90", "Absolute"),
        ("mom_sys_output_code(INCREMENTAL)", "91", "Incremental"),
        ("mom_sys_spindle_direction_code(CLW)", "3", "Spindle CLW"),
        ("mom_sys_spindle_direction_code(CCLW)", "4", "Spindle CCLW"),
        ("mom_sys_spindle_direction_code(OFF)", "5", "Spindle off"),
        ("mom_sys_coolant_code(ON)", "8", "Coolant on"),
        ("mom_sys_coolant_code(OFF)", "9", "Coolant off"),
        ("mom_sys_program_stop_code", "0", "Stop"),
        ("mom_sys_optional_stop_code", "1", "Optional stop"),
        ("mom_sys_end_of_program_code", "2", "End"),
        ("mom_sys_tool_change_code", "6", "Tool change")
    ];

    static IEnumerable<(string Variable, string Value, string Description)> GCodes => Codes.Where(code => code.Variable.Contains("code", StringComparison.Ordinal) && !code.Variable.Contains("spindle_direction", StringComparison.Ordinal) && !code.Variable.Contains("coolant", StringComparison.Ordinal) && !code.Variable.Contains("stop", StringComparison.Ordinal) && !code.Variable.Contains("end_of_program", StringComparison.Ordinal) && !code.Variable.Contains("tool_change", StringComparison.Ordinal));

    static IEnumerable<(string Variable, string Value, string Description)> MCodes => Codes.Where(code => code.Variable.Contains("spindle_direction", StringComparison.Ordinal) || code.Variable.Contains("coolant", StringComparison.Ordinal) || code.Variable.Contains("stop", StringComparison.Ordinal) || code.Variable.Contains("end_of_program", StringComparison.Ordinal) || code.Variable.Contains("tool_change", StringComparison.Ordinal));
}
