namespace PostProcessorEditor;

public static class PostProperties
{
    public static string MachineLabel(string machine) => machine.Trim().ToLowerInvariant() switch
    {
        "mill" => "Mill",
        "lathe" => "Lathe",
        "wedm" => "Wire EDM",
        "punch" => "Punch",
        _ => machine.Trim()
    };

    public static string UnitLabel(string unit) => unit.Trim().ToUpperInvariant() switch
    {
        "MM" or "METRIC" => "Metric",
        "IN" or "INCH" => "Inch",
        _ => unit.Trim()
    };

    public static (string Label, string? DefaultDescription) Kinematics(string type) =>
        type.Trim().ToLowerInvariant() switch
        {
            "3_axis_mill" => ("3-Axis", "This is a 3-Axis Milling Machine."),
            "3_axis_mill_turn" => ("3-Axis Mill-Turn (XZC)", "3-Axis Mill-Turn (XZC)"),
            "4_axis_head" => ("4-Axis Head", "This is a 4-Axis Milling Machine With\nRotary Head."),
            "4_axis_table" => ("4-Axis Table", "This is a 4-Axis Milling Machine With\nRotary Table."),
            "5_axis_head_table" => ("5-Axis Head Table", "This is a 5-Axis Milling Machine With\nRotary Head and Table."),
            "5_axis_dual_head" => ("5-Axis Dual Head", "This is a 5-Axis Milling Machine With\nDual Rotary Heads."),
            "5_axis_dual_table" => ("5-Axis Dual Table", "This is a 5-Axis Milling Machine With\nDual Rotary Tables."),
            "lathe" or "2_axis_lathe" => ("2-Axis", "This is a 2-Axis Horizontal Lathe Machine."),
            "4_axis_lathe" => ("4-Axis", "This is a 4-Axis Dependent Lathe Machine."),
            "2_axis_wedm" => ("2-Axis", "This is a 2-Axis Wire EDM Machine."),
            "4_axis_wedm" => ("4-Axis", "This is a 4-Axis Wire EDM Machine."),
            "punch" => ("Punch", "This is a Punch Machine."),
            _ => (type.Trim(), null)
        };
}
