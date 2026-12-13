namespace PostProcessorEditor;

public partial class KinAxisConfigWindow : Window
{
    readonly Snapshot _original;

    public sealed class Snapshot
    {
        public string Type4 { get; set; } = "Head";
        public RotaryAxisPlane Axis4 { get; set; } = RotaryAxisPlane.Default(4);
        public string Leader4 { get; set; } = "A";
        public string Type5 { get; set; } = "Table";
        public RotaryAxisPlane Axis5 { get; set; } = RotaryAxisPlane.Default(5);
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
        MaxHeight = Math.Max(MinHeight, SystemParameters.WorkArea.Height - 16);
        _original = Clone(values);
        Plane4Box.ItemsSource = RotaryAxisPlane.Choices;
        Plane5Box.ItemsSource = RotaryAxisPlane.Choices;
        Apply(values);
    }

    public Snapshot Result => Capture();

    void Apply(Snapshot values)
    {
        // Head/Table come from the post template and stay read-only here.
        Type4Text.Text = Prefer(_original.Type4, "Head");
        Type5Text.Text = Prefer(_original.Type5, "Table");
        Plane4Box.SelectedItem = values.Axis4.Plane;
        Leader4Box.Text = values.Leader4;
        Plane5Box.SelectedItem = values.Axis5.Plane;
        Leader5Box.Text = values.Leader5;
        SetNormal4(values.Axis4.Normal);
        SetNormal5(values.Axis5.Normal);
        NormalError.Visibility = Visibility.Collapsed;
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
        Axis4 = new(SelectedPlane(Plane4Box, 4), new(Normal4I.Text.Trim(), Normal4J.Text.Trim(), Normal4K.Text.Trim())),
        Leader4 = Leader4Box.Text.Trim(),
        Type5 = Prefer(_original.Type5, "Table"),
        Axis5 = new(SelectedPlane(Plane5Box, 5), new(Normal5I.Text.Trim(), Normal5J.Text.Trim(), Normal5K.Text.Trim())),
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
            Axis4 = RotaryAxisPlane.Default(4),
            Leader4 = "B",
            Type5 = _original.Type5,
            Axis5 = RotaryAxisPlane.Default(5),
            Leader5 = "C",
            MaxDpm = "3000",
            Pivot = "0.0",
            LimitAction = "Warning",
            LinearizationMethod = "angle",
            LinearizationTol = "0.001"
        });
    }

    void Restore_Click(object sender, RoutedEventArgs e) => Apply(_original);

    void Plane_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Normal4Group == null || Normal5Group == null || NormalError == null)
            return;
        Normal4Group.Visibility = Equals(Plane4Box.SelectedItem, RotaryAxisPlane.Other) ? Visibility.Visible : Visibility.Collapsed;
        Normal5Group.Visibility = Equals(Plane5Box.SelectedItem, RotaryAxisPlane.Other) ? Visibility.Visible : Visibility.Collapsed;
        NormalError.Visibility = Visibility.Collapsed;
    }

    void Normal4Default_Click(object sender, RoutedEventArgs e) => SetNormal4(RotaryAxisPlane.Default(4).Normal);
    void Normal5Default_Click(object sender, RoutedEventArgs e) => SetNormal5(RotaryAxisPlane.Default(5).Normal);
    void Normal4Restore_Click(object sender, RoutedEventArgs e) => SetNormal4(_original.Axis4.Normal);
    void Normal5Restore_Click(object sender, RoutedEventArgs e) => SetNormal5(_original.Axis5.Normal);

    void SetNormal4(RotaryAxisPlane.Vector value) => (Normal4I.Text, Normal4J.Text, Normal4K.Text) = (value.I, value.J, value.K);
    void SetNormal5(RotaryAxisPlane.Vector value) => (Normal5I.Text, Normal5J.Text, Normal5K.Text) = (value.I, value.J, value.K);

    static string SelectedPlane(ComboBox box, int axis) => box.SelectedItem as string ?? RotaryAxisPlane.Default(axis).Plane;

    void Handler_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            "User-defined limit handlers are edited as procedures in the event handler.",
            "Handler");
    }

    void Ok_Click(object sender, RoutedEventArgs e)
    {
        var result = Capture();
        var invalidAxis = result.Axis4.IsOther && !result.Axis4.Normal.IsValid ? "4th" :
            result.Axis5.IsOther && !result.Axis5.Normal.IsValid ? "5th" : null;
        if (invalidAxis != null)
        {
            NormalError.Text = $"{invalidAxis} Axis: enter three finite numbers (use a decimal point). The vector cannot be all zero.";
            NormalError.Visibility = Visibility.Visible;
            (invalidAxis == "4th" ? Normal4I : Normal5I).Focus();
            return;
        }
        DialogResult = true;
    }

    static Snapshot Clone(Snapshot source) => new()
    {
        Type4 = source.Type4,
        Axis4 = source.Axis4,
        Leader4 = source.Leader4,
        Type5 = source.Type5,
        Axis5 = source.Axis5,
        Leader5 = source.Leader5,
        MaxDpm = source.MaxDpm,
        Pivot = source.Pivot,
        LimitAction = source.LimitAction,
        LinearizationMethod = source.LinearizationMethod,
        LinearizationTol = source.LinearizationTol
    };

    static string Prefer(string value, string fallback) => value.Trim().Length == 0 ? fallback : value.Trim();
}
