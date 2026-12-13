namespace PostProcessorEditor;

public partial class KinAxisConfigWindow : Window
{
    public KinAxisConfigWindow(
        int axis,
        string type,
        string leader,
        string plane,
        string vectorI,
        string vectorJ,
        string vectorK,
        string zero,
        string limitAction)
    {
        InitializeComponent();
        AxisTitle.Text = axis == 4 ? "Fourth axis" : "Fifth axis";
        foreach (var item in new[] { "Head", "Table" })
            TypeBox.Items.Add(item);
        foreach (var item in new[] { "XY", "YZ", "ZX" })
            PlaneBox.Items.Add(item);
        foreach (var item in new[] { "Warning", "Retract / Reengage", "User Defined" })
            LimitBox.Items.Add(item);
        TypeBox.Text = type.Length == 0 ? "Table" : type;
        LeaderBox.Text = leader;
        PlaneBox.Text = plane.Length == 0 ? "XY" : plane;
        VectorIBox.Text = vectorI;
        VectorJBox.Text = vectorJ;
        VectorKBox.Text = vectorK;
        ZeroBox.Text = zero;
        LimitBox.Text = limitAction.Length == 0 ? "Warning" : limitAction;
    }

    public string AxisType => TypeBox.Text.Trim();
    public string Leader => LeaderBox.Text.Trim();
    public string Plane => PlaneBox.Text.Trim();
    public string VectorI => VectorIBox.Text.Trim();
    public string VectorJ => VectorJBox.Text.Trim();
    public string VectorK => VectorKBox.Text.Trim();
    public string Zero => ZeroBox.Text.Trim();
    public string LimitAction => LimitBox.Text.Trim();

    void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
