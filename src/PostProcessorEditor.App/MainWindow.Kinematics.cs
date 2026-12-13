namespace PostProcessorEditor;

public partial class MainWindow
{
    static readonly (string Value, string Label)[] AxisDirections =
    [
        ("MAGNITUDE_DETERMINES_DIRECTION", "Magnitude Determines Direction"),
        ("SIGN_DETERMINES_DIRECTION", "Sign Determines Direction")
    ];

    void EnsureKinDirectionLists()
    {
        if (Kin4Direction.Items.Count > 0)
            return;
        foreach (var item in AxisDirections)
        {
            Kin4Direction.Items.Add(new ComboBoxItem { Content = item.Label, Tag = item.Value });
            Kin5Direction.Items.Add(new ComboBoxItem { Content = item.Label, Tag = item.Value });
        }
    }

    void ShowKinGeneral()
    {
        BeginKin("General Parameters", "Machine travel, units, circular output, home, and spindle axis.");
        KinGeneralPanel.Visibility = Visibility.Visible;
        var kin = ReadKin();
        var unit = KinValue(kin, "$mom_kin_output_unit");
        KinUnitButton.Content = unit.Equals("IN", StringComparison.OrdinalIgnoreCase)
            ? "Post Output Unit : Inch"
            : "Post Output Unit : Metric";
        var arc = KinValue(kin, "$mom_kin_arc_output_mode");
        KinArcYes.IsChecked = !arc.Equals("LINEAR", StringComparison.OrdinalIgnoreCase);
        KinArcNo.IsChecked = arc.Equals("LINEAR", StringComparison.OrdinalIgnoreCase);
        KinLimitX.Text = KinValue(kin, "$mom_kin_x_axis_limit");
        KinLimitY.Text = KinValue(kin, "$mom_kin_y_axis_limit");
        KinLimitZ.Text = KinValue(kin, "$mom_kin_z_axis_limit");
        KinHomeX.Text = KinValue(kin, "$mom_kin_machine_zero_offset(0)");
        KinHomeY.Text = KinValue(kin, "$mom_kin_machine_zero_offset(1)");
        KinHomeZ.Text = KinValue(kin, "$mom_kin_machine_zero_offset(2)");
        KinResolution.Text = KinValue(kin, "$mom_kin_machine_resolution");
        KinRapid.Text = KinValue(kin, "$mom_kin_rapid_feed_rate");
        KinSpindleI.Text = KinValue(kin, "$mom_kin_spindle_axis(0)");
        KinSpindleJ.Text = KinValue(kin, "$mom_kin_spindle_axis(1)");
        KinSpindleK.Text = KinValue(kin, "$mom_kin_spindle_axis(2)");
        KinDiaX.IsChecked = SysFactor("mom_sys_lathe_x_double") == "2";
        KinDiaY.IsChecked = SysFactor("mom_sys_lathe_y_double") == "2";
        KinDiaI.IsChecked = SysFactor("mom_sys_lathe_i_double") == "2";
        KinDiaJ.IsChecked = SysFactor("mom_sys_lathe_j_double") == "2";
        KinMirX.IsChecked = SysFactor("mom_sys_lathe_x_factor") == "-1";
        KinMirY.IsChecked = SysFactor("mom_sys_lathe_y_factor") == "-1";
        KinMirZ.IsChecked = SysFactor("mom_sys_lathe_z_factor") == "-1";
        KinMirI.IsChecked = SysFactor("mom_sys_lathe_i_factor") == "-1";
        KinMirJ.IsChecked = SysFactor("mom_sys_lathe_j_factor") == "-1";
        KinMirK.IsChecked = SysFactor("mom_sys_lathe_k_factor") == "-1";
    }

    void ShowKinFourth()
    {
        BeginKin("Fourth Axis", "Rotary limits, offsets, and direction for the fourth axis.");
        KinFourthPanel.Visibility = Visibility.Visible;
        EnsureKinDirectionLists();
        var kin = ReadKin();
        Kin4OffX.Text = KinValue(kin, "$mom_kin_4th_axis_center_offset(0)");
        Kin4OffY.Text = KinValue(kin, "$mom_kin_4th_axis_center_offset(1)");
        Kin4OffZ.Text = KinValue(kin, "$mom_kin_4th_axis_center_offset(2)");
        Kin4Incr.Text = KinValue(kin, "$mom_kin_4th_axis_min_incr");
        Kin4Ang.Text = KinValue(kin, "$mom_kin_4th_axis_ang_offset");
        SetRotation(Kin4RotNormal, Kin4RotReversed, KinValue(kin, "$mom_kin_4th_axis_rotation"));
        SetDirection(Kin4Direction, KinValue(kin, "$mom_kin_4th_axis_direction"));
        Kin4Max.Text = KinValue(kin, "$mom_kin_4th_axis_max_limit");
        Kin4Min.Text = KinValue(kin, "$mom_kin_4th_axis_min_limit");
        Kin4Incremental.IsChecked = KinValue(kin, "$mom_kin_4th_axis_incr_switch").Equals("ON", StringComparison.OrdinalIgnoreCase);
    }

    void ShowKinFifth()
    {
        BeginKin("Fifth Axis", "Rotary limits, offsets, and direction for the fifth axis.");
        KinFifthPanel.Visibility = Visibility.Visible;
        EnsureKinDirectionLists();
        var kin = ReadKin();
        Kin5OffX.Text = KinValue(kin, "$mom_kin_5th_axis_center_offset(0)");
        Kin5OffY.Text = KinValue(kin, "$mom_kin_5th_axis_center_offset(1)");
        Kin5OffZ.Text = KinValue(kin, "$mom_kin_5th_axis_center_offset(2)");
        Kin5Incr.Text = KinValue(kin, "$mom_kin_5th_axis_min_incr");
        Kin5Ang.Text = KinValue(kin, "$mom_kin_5th_axis_ang_offset");
        SetRotation(Kin5RotNormal, Kin5RotReversed, KinValue(kin, "$mom_kin_5th_axis_rotation"));
        SetDirection(Kin5Direction, KinValue(kin, "$mom_kin_5th_axis_direction"));
        Kin5Max.Text = KinValue(kin, "$mom_kin_5th_axis_max_limit");
        Kin5Min.Text = KinValue(kin, "$mom_kin_5th_axis_min_limit");
        Kin5Incremental.IsChecked = KinValue(kin, "$mom_kin_5th_axis_incr_switch").Equals("ON", StringComparison.OrdinalIgnoreCase);
    }

    void BeginKin(string title, string hint)
    {
        PageTitle.Text = title;
        PageHint.Text = hint;
        KinPanel.Visibility = Visibility.Visible;
        KinGeneralPanel.Visibility = Visibility.Collapsed;
        KinFourthPanel.Visibility = Visibility.Collapsed;
        KinFifthPanel.Visibility = Visibility.Collapsed;
        EnsureKinDirectionLists();
        RefreshMachineDisplay();
    }

    void RefreshMachineDisplay()
    {
        if (_post == null)
        {
            KinMachineImage.Source = null;
            KinMachineMissing.Visibility = Visibility.Visible;
            KinMachineCaption.Text = "";
            return;
        }

        var kin = ReadKin();
        var machineType = KinValue(kin, "$mom_kin_machine_type");
        var type4 = KinValue(kin, "$mom_kin_4th_axis_type");
        var lead4 = KinValue(kin, "$mom_kin_4th_axis_leader");
        var type5 = KinValue(kin, "$mom_kin_5th_axis_type");
        var lead5 = KinValue(kin, "$mom_kin_5th_axis_leader");
        var min4 = KinValue(kin, "$mom_kin_4th_axis_min_limit");
        var max4 = KinValue(kin, "$mom_kin_4th_axis_max_limit");
        var min5 = KinValue(kin, "$mom_kin_5th_axis_min_limit");
        var max5 = KinValue(kin, "$mom_kin_5th_axis_max_limit");
        // Prefer live form values when those pages are open.
        if (KinFourthPanel.Visibility == Visibility.Visible)
        {
            if (Kin4Min.Text.Trim().Length > 0) min4 = Kin4Min.Text.Trim();
            if (Kin4Max.Text.Trim().Length > 0) max4 = Kin4Max.Text.Trim();
        }

        if (KinFifthPanel.Visibility == Visibility.Visible)
        {
            if (Kin5Min.Text.Trim().Length > 0) min5 = Kin5Min.Text.Trim();
            if (Kin5Max.Text.Trim().Length > 0) max5 = Kin5Max.Text.Trim();
        }

        var path = MachineDisplay.ResolveImagePath(AppPaths.Directory, machineType, type4, lead4, type5, lead5);
        if (path == null)
        {
            KinMachineImage.Source = null;
            KinMachineMissing.Visibility = Visibility.Visible;
            KinMachineCaption.Text = machineType;
            return;
        }

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            KinMachineImage.Source = bitmap;
            KinMachineMissing.Visibility = Visibility.Collapsed;
        }
        catch
        {
            KinMachineImage.Source = null;
            KinMachineMissing.Visibility = Visibility.Visible;
        }

        var parts = new List<string>();
        if (lead4.Length > 0 || min4.Length > 0 || max4.Length > 0)
            parts.Add((lead4.Length == 0 ? "4th" : lead4) + ": " + min4 + " .. " + max4);
        if (HasFifthAxis() && (lead5.Length > 0 || min5.Length > 0 || max5.Length > 0))
            parts.Add((lead5.Length == 0 ? "5th" : lead5) + ": " + min5 + " .. " + max5);
        KinMachineCaption.Text = string.Join("   |   ", parts);
    }

    void CommitKinGeneral()
    {
        var kin = ReadKin();
        var unit = KinUnitButton.Content?.ToString()?.Contains("Inch", StringComparison.OrdinalIgnoreCase) == true ? "IN" : "MM";
        SetKin(kin, "$mom_kin_output_unit", unit);
        SetKin(kin, "$mom_kin_post_data_unit", unit);
        if (KinArcNo.IsChecked == true)
            SetKin(kin, "$mom_kin_arc_output_mode", "LINEAR");
        else if (KinValue(kin, "$mom_kin_arc_output_mode").Equals("LINEAR", StringComparison.OrdinalIgnoreCase))
            SetKin(kin, "$mom_kin_arc_output_mode", "FULL_CIRCLE");
        SetKin(kin, "$mom_kin_x_axis_limit", KinLimitX.Text.Trim());
        SetKin(kin, "$mom_kin_y_axis_limit", KinLimitY.Text.Trim());
        SetKin(kin, "$mom_kin_z_axis_limit", KinLimitZ.Text.Trim());
        SetKin(kin, "$mom_kin_machine_zero_offset(0)", KinHomeX.Text.Trim());
        SetKin(kin, "$mom_kin_machine_zero_offset(1)", KinHomeY.Text.Trim());
        SetKin(kin, "$mom_kin_machine_zero_offset(2)", KinHomeZ.Text.Trim());
        SetKin(kin, "$mom_kin_machine_resolution", KinResolution.Text.Trim());
        SetKin(kin, "$mom_kin_rapid_feed_rate", KinRapid.Text.Trim());
        SetKin(kin, "$mom_kin_spindle_axis(0)", KinSpindleI.Text.Trim());
        SetKin(kin, "$mom_kin_spindle_axis(1)", KinSpindleJ.Text.Trim());
        SetKin(kin, "$mom_kin_spindle_axis(2)", KinSpindleK.Text.Trim());
        WriteKin(kin);
        SetSysFactor("mom_sys_lathe_x_double", KinDiaX.IsChecked == true ? "2" : "1");
        SetSysFactor("mom_sys_lathe_y_double", KinDiaY.IsChecked == true ? "2" : "1");
        SetSysFactor("mom_sys_lathe_i_double", KinDiaI.IsChecked == true ? "2" : "1");
        SetSysFactor("mom_sys_lathe_j_double", KinDiaJ.IsChecked == true ? "2" : "1");
        SetSysFactor("mom_sys_lathe_x_factor", KinMirX.IsChecked == true ? "-1" : "1");
        SetSysFactor("mom_sys_lathe_y_factor", KinMirY.IsChecked == true ? "-1" : "1");
        SetSysFactor("mom_sys_lathe_z_factor", KinMirZ.IsChecked == true ? "-1" : "1");
        SetSysFactor("mom_sys_lathe_i_factor", KinMirI.IsChecked == true ? "-1" : "1");
        SetSysFactor("mom_sys_lathe_j_factor", KinMirJ.IsChecked == true ? "-1" : "1");
        SetSysFactor("mom_sys_lathe_k_factor", KinMirK.IsChecked == true ? "-1" : "1");
        CodeSync.SyncLinkedFiles(_post!);
    }

    void CommitKinFourth()
    {
        var kin = ReadKin();
        SetKin(kin, "$mom_kin_4th_axis_center_offset(0)", Kin4OffX.Text.Trim());
        SetKin(kin, "$mom_kin_4th_axis_center_offset(1)", Kin4OffY.Text.Trim());
        SetKin(kin, "$mom_kin_4th_axis_center_offset(2)", Kin4OffZ.Text.Trim());
        SetKin(kin, "$mom_kin_4th_axis_min_incr", Kin4Incr.Text.Trim());
        SetKin(kin, "$mom_kin_4th_axis_ang_offset", Kin4Ang.Text.Trim());
        SetKin(kin, "$mom_kin_4th_axis_rotation", Kin4RotReversed.IsChecked == true ? "reverse" : "standard");
        SetKin(kin, "$mom_kin_4th_axis_direction", DirectionValue(Kin4Direction));
        SetKin(kin, "$mom_kin_4th_axis_max_limit", Kin4Max.Text.Trim());
        SetKin(kin, "$mom_kin_4th_axis_min_limit", Kin4Min.Text.Trim());
        SetKin(kin, "$mom_kin_4th_axis_incr_switch", Kin4Incremental.IsChecked == true ? "ON" : "OFF");
        WriteKin(kin);
        CodeSync.SyncLinkedFiles(_post!);
    }

    void CommitKinFifth()
    {
        var kin = ReadKin();
        SetKin(kin, "$mom_kin_5th_axis_center_offset(0)", Kin5OffX.Text.Trim());
        SetKin(kin, "$mom_kin_5th_axis_center_offset(1)", Kin5OffY.Text.Trim());
        SetKin(kin, "$mom_kin_5th_axis_center_offset(2)", Kin5OffZ.Text.Trim());
        SetKin(kin, "$mom_kin_5th_axis_min_incr", Kin5Incr.Text.Trim());
        SetKin(kin, "$mom_kin_5th_axis_ang_offset", Kin5Ang.Text.Trim());
        SetKin(kin, "$mom_kin_5th_axis_rotation", Kin5RotReversed.IsChecked == true ? "reverse" : "standard");
        SetKin(kin, "$mom_kin_5th_axis_direction", DirectionValue(Kin5Direction));
        SetKin(kin, "$mom_kin_5th_axis_max_limit", Kin5Max.Text.Trim());
        SetKin(kin, "$mom_kin_5th_axis_min_limit", Kin5Min.Text.Trim());
        SetKin(kin, "$mom_kin_5th_axis_incr_switch", Kin5Incremental.IsChecked == true ? "ON" : "OFF");
        WriteKin(kin);
        CodeSync.SyncLinkedFiles(_post!);
    }

    void KinUnit_Click(object sender, RoutedEventArgs e)
    {
        if (Loading || _post == null)
            return;
        var inch = KinUnitButton.Content?.ToString()?.Contains("Inch", StringComparison.OrdinalIgnoreCase) == true;
        KinUnitButton.Content = inch ? "Post Output Unit : Metric" : "Post Output Unit : Inch";
        MarkDirty();
    }

    void KinDefault_Click(object sender, RoutedEventArgs e)
    {
        if (_post == null || Loading)
            return;
        _loadDepth++;
        try
        {
            if (_page == "kin-general")
            {
                KinArcYes.IsChecked = true;
                KinHomeX.Text = "0";
                KinHomeY.Text = "0";
                KinHomeZ.Text = "0";
                KinSpindleI.Text = "0.0";
                KinSpindleJ.Text = "0.0";
                KinSpindleK.Text = "1.0";
                KinDiaX.IsChecked = KinDiaY.IsChecked = KinDiaI.IsChecked = KinDiaJ.IsChecked = false;
                KinMirX.IsChecked = KinMirY.IsChecked = KinMirZ.IsChecked = false;
                KinMirI.IsChecked = KinMirJ.IsChecked = KinMirK.IsChecked = false;
                var metric = KinUnitButton.Content?.ToString()?.Contains("Metric", StringComparison.OrdinalIgnoreCase) == true;
                KinResolution.Text = metric ? "0.001" : "0.0001";
                KinRapid.Text = metric ? "10000" : "400";
            }
            else if (_page == "kin-4th")
            {
                Kin4OffX.Text = Kin4OffY.Text = Kin4OffZ.Text = "0";
                Kin4Incr.Text = "0.001";
                Kin4Ang.Text = "0.0";
                Kin4RotNormal.IsChecked = true;
                SetDirection(Kin4Direction, "MAGNITUDE_DETERMINES_DIRECTION");
                Kin4Max.Text = "360";
                Kin4Min.Text = "0";
                Kin4Incremental.IsChecked = false;
            }
            else if (_page == "kin-5th")
            {
                Kin5OffX.Text = Kin5OffY.Text = Kin5OffZ.Text = "0";
                Kin5Incr.Text = "0.001";
                Kin5Ang.Text = "0.0";
                Kin5RotNormal.IsChecked = true;
                SetDirection(Kin5Direction, "MAGNITUDE_DETERMINES_DIRECTION");
                Kin5Max.Text = "360";
                Kin5Min.Text = "0";
                Kin5Incremental.IsChecked = false;
            }
        }
        finally
        {
            _loadDepth--;
        }

        MarkDirty();
        RefreshMachineDisplay();
    }

    void KinRestore_Click(object sender, RoutedEventArgs e)
    {
        if (_post == null)
            return;
        _pageTouched = false;
        ShowPage(_page);
        Status("Restored values from the open project.");
    }

    void KinConfigure4_Click(object sender, RoutedEventArgs e) => ConfigureRotaryAxes();

    void KinConfigure5_Click(object sender, RoutedEventArgs e) => ConfigureRotaryAxes();

    void ConfigureRotaryAxes()
    {
        if (_post == null)
            return;
        var kin = ReadKin();
        var values = new KinAxisConfigWindow.Snapshot
        {
            Type4 = KinValue(kin, "$mom_kin_4th_axis_type"),
            Axis4 = RotaryAxisPlane.Read(kin, _post.Tcl, 4),
            Leader4 = KinValue(kin, "$mom_kin_4th_axis_leader"),
            Type5 = KinValue(kin, "$mom_kin_5th_axis_type"),
            Axis5 = RotaryAxisPlane.Read(kin, _post.Tcl, 5),
            Leader5 = KinValue(kin, "$mom_kin_5th_axis_leader"),
            MaxDpm = KinValue(kin, "$mom_kin_max_dpm"),
            Pivot = FirstNonEmpty(KinValue(kin, "$mom_kin_pivot_gauge_offset"), KinValue(kin, "$mom_kin_pivot_guage_offset")),
            LimitAction = KinValue(kin, "$mom_kin_4th_axis_limit_action"),
            LinearizationMethod = SysFactor("mom_sys_linearization_method"),
            LinearizationTol = KinValue(kin, "$mom_kin_linearization_tol")
        };
        if (values.LinearizationMethod == "1" || values.LinearizationMethod.Length == 0)
            values.LinearizationMethod = "angle";
        var dialog = new KinAxisConfigWindow(values) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;
        var result = dialog.Result;
        RotaryAxisPlane.Apply(kin, _post.Tcl, 4, values.Axis4, result.Axis4);
        SetKin(kin, "$mom_kin_4th_axis_leader", result.Leader4);
        RotaryAxisPlane.Apply(kin, _post.Tcl, 5, values.Axis5, result.Axis5);
        SetKin(kin, "$mom_kin_5th_axis_leader", result.Leader5);
        SetKin(kin, "$mom_kin_max_dpm", result.MaxDpm);
        SetKin(kin, "$mom_kin_pivot_gauge_offset", result.Pivot);
        SetKin(kin, "$mom_kin_4th_axis_limit_action", result.LimitAction);
        SetKin(kin, "$mom_kin_5th_axis_limit_action", result.LimitAction);
        SetKin(kin, "$mom_kin_linearization_tol", result.LinearizationTol);
        WriteKin(kin);
        SetSysFactor("mom_sys_linearization_method", result.LinearizationMethod);
        CodeSync.SyncLinkedFiles(_post);
        MarkDirty();
        RefreshMachineDisplay();
        Status("Updated rotary axis configuration.");
    }

    static string FirstNonEmpty(params string[] values)
    {
        foreach (var value in values)
        {
            if (value.Trim().Length > 0)
                return value.Trim();
        }

        return "";
    }

    void MarkEditedCombo(object sender, SelectionChangedEventArgs e)
    {
        if (Loading)
            return;
        MarkDirty();
    }

    List<PuiCodec.Pair> ReadKin()
    {
        var section = _post!.Pui.Find("KINEMATIC VARIABLES");
        return section == null ? [] : PuiCodec.ReadPairs(section.Body);
    }

    void WriteKin(List<PuiCodec.Pair> pairs)
    {
        var section = _post!.Pui.Find("KINEMATIC VARIABLES") ?? _post.Pui.Add("KINEMATIC VARIABLES", "");
        var body = PuiCodec.WritePairs(section.Body, pairs, _post.Pui.Newline);
        if (TextFiles.Canon(body) == TextFiles.Canon(section.Body))
            return;
        section.Body = body;
        section.BodyDirty = true;
        MarkDirty();
    }

    static string KinValue(IEnumerable<PuiCodec.Pair> pairs, string key) =>
        pairs.FirstOrDefault(pair => pair.Key.Equals(key, StringComparison.Ordinal))?.Value ?? "";

    static void SetKin(List<PuiCodec.Pair> pairs, string key, string value)
    {
        var pair = pairs.FirstOrDefault(item => item.Key.Equals(key, StringComparison.Ordinal));
        if (pair == null)
        {
            pairs.Add(new PuiCodec.Pair { Key = key, Value = value, Structural = true });
            return;
        }

        if (pair.Value == value)
            return;
        pair.Value = value;
        pair.Structural = true;
    }

    string SysFactor(string variable)
    {
        foreach (var gap in _post!.Tcl.Gaps)
        {
            var match = System.Text.RegularExpressions.Regex.Match(gap, @"(?m)^[ \t]*set\s+" + System.Text.RegularExpressions.Regex.Escape(variable) + @"\s+""([^""]*)""");
            if (match.Success)
                return match.Groups[1].Value;
        }

        foreach (var proc in _post.Tcl.Procs)
        {
            var match = System.Text.RegularExpressions.Regex.Match(proc.Text, @"(?m)^[ \t]*set\s+" + System.Text.RegularExpressions.Regex.Escape(variable) + @"\s+""([^""]*)""");
            if (match.Success)
                return match.Groups[1].Value;
        }

        return "1";
    }

    void SetSysFactor(string variable, string value)
    {
        if (CodeSync.SetQuoted(_post!, variable, value, insertIfMissing: true, firstOnly: true))
            MarkDirty();
    }

    static void SetRotation(RadioButton normal, RadioButton reversed, string value)
    {
        var reverse = value.Contains("reverse", StringComparison.OrdinalIgnoreCase);
        normal.IsChecked = !reverse;
        reversed.IsChecked = reverse;
    }

    static void SetDirection(ComboBox box, string value)
    {
        foreach (ComboBoxItem item in box.Items)
        {
            if (string.Equals(item.Tag as string, value, StringComparison.OrdinalIgnoreCase))
            {
                box.SelectedItem = item;
                return;
            }
        }

        if (box.Items.Count > 0)
            box.SelectedIndex = 0;
    }

    static string DirectionValue(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Tag as string ?? "MAGNITUDE_DETERMINES_DIRECTION";

    string MachineType()
    {
        if (_post == null)
            return "";
        return KinValue(ReadKin(), "$mom_kin_machine_type");
    }

    bool HasFourthAxis()
    {
        var type = MachineType();
        return type.Contains("4_axis", StringComparison.OrdinalIgnoreCase)
            || type.Contains("5_axis", StringComparison.OrdinalIgnoreCase);
    }

    bool HasFifthAxis()
    {
        var type = MachineType();
        return type.Contains("5_axis", StringComparison.OrdinalIgnoreCase);
    }

    string MachineFolderTitle()
    {
        var type = MachineType();
        if (type.Contains("lathe", StringComparison.OrdinalIgnoreCase))
            return "Machine Tool - Lathe";
        if (type.Contains("wedm", StringComparison.OrdinalIgnoreCase))
            return "Machine Tool - Wire EDM";
        if (type.Contains("5_axis", StringComparison.OrdinalIgnoreCase))
            return "Machine Tool - 5-Axis Mill";
        if (type.Contains("4_axis", StringComparison.OrdinalIgnoreCase))
            return "Machine Tool - 4-Axis Mill";
        if (type.Contains("3_axis", StringComparison.OrdinalIgnoreCase))
            return "Machine Tool - 3-Axis Mill";
        return "Machine Tool";
    }
}
