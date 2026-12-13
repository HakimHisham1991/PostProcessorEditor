namespace PostProcessorEditor;

public sealed class PostSet
{
    public string? PuiPath { get; set; }
    public PuiDocument Pui { get; set; } = new();
    public DefDocument Def { get; set; } = new();
    public TclDocument Tcl { get; set; } = new();
    public string PbText { get; set; } = "";
    public bool HadPb { get; set; }
    public TextFiles.Payload PbEncoding { get; set; } = new();
    public Dictionary<string, string> CdlFiles { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, TextFiles.Payload> CdlEncodings { get; } = new(StringComparer.OrdinalIgnoreCase);
    public string? ActiveCdl { get; set; }
    public List<string> LoadWarnings { get; } = [];

    public string BaseName => Path.GetFileNameWithoutExtension(PuiPath ?? "post");

    public string Directory => PuiPath == null ? "" : Path.GetDirectoryName(PuiPath) ?? "";

    public string Summary()
    {
        return MachineLabel() + " · " + Def.Formats.Count() + " formats · " + Def.Addresses.Count() + " addresses · " + Def.Blocks.Count() + " blocks · " + Tcl.Procs.Count + " procedures";
    }

    public string MachineLabel()
    {
        var machine = Def.Machine;
        var kin = Pui.Find("KINEMATIC VARIABLES");
        var type = "";
        if (kin != null)
        {
            var pair = PuiCodec.ReadPairs(kin.Body).FirstOrDefault(item => item.Key.Contains("mom_kin_machine_type", StringComparison.Ordinal));
            if (pair != null)
                type = pair.Value;
        }

        if (machine.Length == 0 && type.Length == 0)
            return "Post";
        if (type.Length == 0)
            return machine;
        if (machine.Length == 0)
            return type;
        return machine + " / " + type;
    }
}
