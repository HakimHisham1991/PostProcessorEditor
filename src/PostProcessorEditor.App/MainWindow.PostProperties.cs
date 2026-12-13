namespace PostProcessorEditor;

public partial class MainWindow
{
    const string PostPropertiesTitle = "Post Properties";
    bool _infoWasDirty;
    string? _infoDefaultDescription;

    void ShowInfo()
    {
        var post = _post!;
        _infoWasDirty = _dirty;
        PageTitle.Text = PostPropertiesTitle + " — " + post.BaseName;
        PageHint.Visibility = Visibility.Collapsed;
        InfoPanel.Visibility = Visibility.Visible;

        var kin = ReadKin();
        var kinematics = PostProperties.Kinematics(KinValue(kin, "$mom_kin_machine_type"));
        InfoKinematics.Text = FirstNonEmpty(kinematics.Label, "—");
        InfoOutputUnit.Text = FirstNonEmpty(PostProperties.UnitLabel(KinValue(kin, "$mom_kin_output_unit")), "—");
        _infoDefaultDescription = kinematics.DefaultDescription;
        InfoDefaultButton.IsEnabled = _infoDefaultDescription != null;

        var fields = PuiCodec.ReadInfo(post.Pui.Find("POST INFORMATION")?.Body ?? "");
        InfoDescription.Text = InfoField(fields, "DESCRIPTION");
        InfoController.Text = InfoField(fields, "CONTROLLER");
        InfoControllerType.Text = InfoField(fields, "CONTROLLER TYPE");
        InfoAxes.Text = InfoField(fields, "MACHINE AXIS");
        InfoHistory.Text = InfoField(fields, "HISTORY");
        InfoMachine.Text = post.Def.Machine;
        InfoMachineType.Text = FirstNonEmpty(PostProperties.MachineLabel(InfoMachine.Text), "—");
        var links = PuiCodec.ReadLinks(post.Pui.Find("POST EVENT HANDLER")?.Body ?? "");
        InfoDef.Text = links.DefFile;
        InfoTcl.Text = links.TclFile;
    }

    void CommitInfo()
    {
        var post = _post!;
        var info = post.Pui.Find("POST INFORMATION");
        var fields = PuiCodec.ReadInfo(info?.Body ?? "");
        var changed = new List<PuiCodec.InfoField>();
        TrackInfo(changed, fields, "DESCRIPTION", InfoDescription.Text, post.Pui.Newline);
        TrackInfo(changed, fields, "CONTROLLER", InfoController.Text, post.Pui.Newline);
        TrackInfo(changed, fields, "CONTROLLER TYPE", InfoControllerType.Text, post.Pui.Newline);
        TrackInfo(changed, fields, "MACHINE AXIS", InfoAxes.Text, post.Pui.Newline);
        TrackInfo(changed, fields, "HISTORY", InfoHistory.Text, post.Pui.Newline);
        if (changed.Count > 0)
        {
            info ??= post.Pui.Add("POST INFORMATION", "");
            info.Body = PuiCodec.WriteInfo(info.Body, changed, post.Pui.Newline);
            info.BodyDirty = true;
        }

        var machine = InfoMachine.Text.Trim();
        var machineChanged = !string.Equals(post.Def.Machine, machine, StringComparison.Ordinal);
        if (machineChanged)
            post.Def.Machine = machine;

        var handler = post.Pui.Find("POST EVENT HANDLER");
        var links = PuiCodec.ReadLinks(handler?.Body ?? "");
        var newLinks = (InfoDef.Text.Trim(), InfoTcl.Text.Trim());
        var linksChanged = links != newLinks;
        if (linksChanged)
        {
            handler ??= post.Pui.Add("POST EVENT HANDLER", "");
            handler.Body = PuiCodec.WriteLinks(handler.Body, newLinks.Item1, newLinks.Item2, post.Pui.Newline);
            handler.BodyDirty = true;
        }

        _dirty = _infoWasDirty || changed.Count > 0 || machineChanged || linksChanged;
        _infoWasDirty = _dirty;
        _pageTouched = false;
        UpdateTitle();
    }

    void InfoDefault_Click(object sender, RoutedEventArgs e)
    {
        if (_infoDefaultDescription is { } description)
            InfoDescription.Text = description.ReplaceLineEndings(_post!.Pui.Newline);
    }

    void InfoRestore_Click(object sender, RoutedEventArgs e)
    {
        _dirty = _infoWasDirty;
        ShowPage("info");
        Status("Restored Post Properties from the open project.");
    }

    void InfoMachine_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (Loading)
            return;
        InfoMachineType.Text = FirstNonEmpty(PostProperties.MachineLabel(InfoMachine.Text), "—");
        MarkDirty();
    }

    static string InfoField(List<PuiCodec.InfoField> fields, string title) =>
        fields.FirstOrDefault(item => item.Title.Equals(title, StringComparison.OrdinalIgnoreCase))?.Body ?? "";

    static void TrackInfo(List<PuiCodec.InfoField> changed, List<PuiCodec.InfoField> fields, string title, string value, string newline)
    {
        value = value.TrimEnd('\r', '\n');
        if (TextFiles.Canon(InfoField(fields, title)) != TextFiles.Canon(value))
            changed.Add(new PuiCodec.InfoField { Title = title, Body = value.ReplaceLineEndings(newline) });
    }
}
