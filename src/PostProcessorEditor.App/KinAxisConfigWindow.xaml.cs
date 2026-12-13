namespace PostProcessorEditor;

public partial class KinAxisConfigWindow : Window
{
    readonly Snapshot _original;

    public sealed class Snapshot
    {
        public string Type4 { get; set; } = "Head";
        public string Plane4 { get; set; } = "ZX";
        public string Leader4 { get; set; } = "A";
        public string Type5 { get; set; } = "Table";
        public string Plane5 { get; set; } = "XY";
        public string Leader5 { get; set; } = "B";
        public string MaxDpm { get; set; } = "3000";
        public string Pivot { get; set; } = "0.0";
        public string LimitAction { get; set; } = "Warning";
        public string LinearizationMethod { get; set; } = "angle";
        public string LinearizationTol { get; set; } = "0.001";
    }

    public KinAxisConfigWindow(Snapshot values)
    {
        InitializeComponent();
        _original = Clone(values);
        foreach (var item in new[] { "XY", "YZ", "ZX" })
        {
            Plane4Box.Items.Add(item);
            Plane5Box.Items.Add(item);
        }

        Apply(values);
    }

    public Snapshot Result => Capture();

    void Apply(Snapshot values)
    {
        // Head/Table come from the post template and stay read-only here.
        Type4Text.Text = Prefer(_original.Type4, "Head");
        Type5Text.Text = Prefer(_original.Type5, "Table");
        Plane4Box.Text = Prefer(values.Plane4, "ZX");
        Leader4Box.Text = values.Leader4;
        Plane5Box.Text = Prefer(values.Plane5, "XY");
        Leader5Box.Text = values.Leader5;
        MaxDpmBox.Text = values.MaxDpm;
        PivotBox.Text = values.Pivot;
        LinTolBox.Text = values.LinearizationTol;
        var action = values.LimitAction;
        LimitWarning.IsChecked = action.Contains("Warning", StringComparison.OrdinalIgnoreCase) || action.Length == 0;
        LimitRetract.IsChecked = action.Contains("Retract", StringComparison.OrdinalIgnoreCase);
        LimitUser.IsChecked = action.Contains("User", StringComparison.OrdinalIgnoreCase);
        var method = values.LinearizationMethod;
        var toolAxis = method.Contains("tool", StringComparison.OrdinalIgnoreCase);
        LinAngle.IsChecked = !toolAxis;
        LinTool.IsChecked = toolAxis;
    }

    Snapshot Capture() => new()
    {
        Type4 = Prefer(_original.Type4, "Head"),
        Plane4 = Plane4Box.Text.Trim(),
        Leader4 = Leader4Box.Text.Trim(),
        Type5 = Prefer(_original.Type5, "Table"),
        Plane5 = Plane5Box.Text.Trim(),
        Leader5 = Leader5Box.Text.Trim(),
        MaxDpm = MaxDpmBox.Text.Trim(),
        Pivot = PivotBox.Text.Trim(),
        LimitAction = LimitRetract.IsChecked == true
            ? "Retract / Reengage"
            : LimitUser.IsChecked == true ? "User Defined" : "Warning",
        LinearizationMethod = LinTool.IsChecked == true ? "tool_axis" : "angle",
        LinearizationTol = LinTolBox.Text.Trim()
    };

    void Default_Click(object sender, RoutedEventArgs e)
    {
        Apply(new Snapshot
        {
            Type4 = _original.Type4,
            Plane4 = "ZX",
            Leader4 = "B",
            Type5 = _original.Type5,
            Plane5 = "XY",
            Leader5 = "C",
            MaxDpm = "3000",
            Pivot = "0.0",
            LimitAction = "Warning",
            LinearizationMethod = "angle",
            LinearizationTol = "0.001"
        });
    }

    void Restore_Click(object sender, RoutedEventArgs e) => Apply(_original);

    void Handler_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            "User-defined limit handlers are edited as procedures in the event handler.",
            "Handler");
    }

    void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    static Snapshot Clone(Snapshot source) => new()
    {
        Type4 = source.Type4,
        Plane4 = source.Plane4,
        Leader4 = source.Leader4,
        Type5 = source.Type5,
        Plane5 = source.Plane5,
        Leader5 = source.Leader5,
        MaxDpm = source.MaxDpm,
        Pivot = source.Pivot,
        LimitAction = source.LimitAction,
        LinearizationMethod = source.LinearizationMethod,
        LinearizationTol = source.LinearizationTol
    };

    static string Prefer(string value, string fallback) => value.Trim().Length == 0 ? fallback : value.Trim();
}
