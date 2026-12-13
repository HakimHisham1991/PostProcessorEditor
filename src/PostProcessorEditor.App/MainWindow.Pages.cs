using System.Windows.Data;

namespace PostProcessorEditor;

public partial class MainWindow
{
    void ShowPage(string id)
    {
        _page = id;
        _split = null;
        _rows.Clear();
        _splitRows.Clear();
        InfoPanel.Visibility = Visibility.Collapsed;
        PageHint.Visibility = Visibility.Visible;
        TablePanel.Visibility = Visibility.Collapsed;
        SplitPanel.Visibility = Visibility.Collapsed;
        RawText.Visibility = Visibility.Collapsed;
        KinPanel.Visibility = Visibility.Collapsed;
        if (_post == null)
        {
            PageTitle.Text = "No post open";
            PageHint.Text = "Create a post or open a .pui project. The definition, event handler, dialog layout, and user-event files are saved beside it.";
            UpdateTitle();
            return;
        }

        _loadDepth++;
        try
        {
            switch (id)
            {
                case "info":
                    ShowInfo();
                    break;
                case "listing":
                    ShowListing();
                    break;
                case "kin-general":
                    ShowKinGeneral();
                    break;
                case "kin-4th":
                    ShowKinFourth();
                    break;
                case "kin-5th":
                    ShowKinFifth();
                    break;
                case "kinematics":
                    ShowKinGeneral();
                    break;
                case "simulation":
                    ShowPairs("Simulation", "ISV and VNC variables stored in MOM SIM VARIABLES and mirrored into the event handler.", "MOM SIM VARIABLES");
                    break;
                case "formats":
                    ShowFormats();
                    break;
                case "addresses":
                    ShowAddresses();
                    break;
                case "blocks":
                    ShowBlocks();
                    break;
                case "master":
                    ShowMaster();
                    break;
                case "gcodes":
                    ShowProgramCodes("G-Codes", "GCODES");
                    break;
                case "mcodes":
                    ShowProgramCodes("M-Codes", "MCODES");
                    break;
                case "word-summary":
                    ShowWordSummary();
                    break;
                case "linked-post":
                    ShowLinkedPost();
                    break;
                case "macro":
                    ShowRaw("Macro", "Post Builder macro definitions stored in FUNCTION INFO. Edit the original records as text.", "FUNCTION INFO");
                    break;
                case "numbers":
                    ShowNumbers();
                    break;
                case "mom":
                    ShowMom();
                    break;
                case "sequence":
                    ShowSequence();
                    break;
                case var sequenceId when TrySequencePage(sequenceId, out var group):
                    ShowSequenceGroup(group);
                    break;
                case "cycles":
                    ShowRaw("Cycles", "Cycle event text from CYCLE EVENT. It is saved with the project.", "CYCLE EVENT");
                    break;
                case "execution":
                    ShowRaw("Event execution", "Which block runs for each event. Saved in EVENTS ELEMENT EXECUTION.", "EVENTS ELEMENT EXECUTION");
                    break;
                case "interface":
                    ShowRaw("Event interface", "Event dialog questions stored in EVENTS USER INTERFACE.", "EVENTS USER INTERFACE");
                    break;
                case "procedures":
                    ShowProcedures();
                    break;
                case "custom-command":
                    ShowProcedures(customOnly: true);
                    break;
                case "ude":
                    ShowUde();
                    break;
                case "dialog":
                    ShowDialogLayout();
                    break;
                case "def":
                    ShowDocument("Definition", "The .def file. Word separator, end of line, and sequence number live here with the formats and blocks. Leaving this page reparses it.", _post.Def.Compose());
                    break;
                case "tcl":
                    ShowDocument("Event handler", "The .tcl file. Leaving this page reparses procedures and mom_sys assignments.", _post.Tcl.Compose());
                    break;
                case "pui":
                    ShowDocument("Project", "The .pui file. Leaving this page reparses every section.", _post.Pui.Compose());
                    break;
                default:
                    PageTitle.Text = "Post";
                    PageHint.Text = "";
                    break;
            }
        }
        finally
        {
            _loadDepth--;
        }

        _pageTouched = false;
        UpdateTitle();
    }

    void CommitPage()
    {
        if (_post == null || _page.Length == 0)
            return;
        try
        {
            Grid.CommitEdit(DataGridEditingUnit.Cell, true);
            Grid.CommitEdit(DataGridEditingUnit.Row, true);
        }
        catch (InvalidOperationException)
        {
        }

        if (!_pageTouched)
            return;

        switch (_page)
        {
            case "info":
                CommitInfo();
                break;
            case "listing":
                CommitListing();
                break;
            case "kin-general":
            case "kinematics":
                CommitKinGeneral();
                break;
            case "kin-4th":
                CommitKinFourth();
                break;
            case "kin-5th":
                CommitKinFifth();
                break;
            case "simulation":
                CommitPairs("MOM SIM VARIABLES");
                CodeSync.SyncLinkedFiles(_post!);
                break;
            case "formats":
                CommitFormats();
                break;
            case "addresses":
                CommitAddresses();
                break;
            case "blocks":
                CommitBlocks();
                break;
            case "master":
                CommitMaster();
                break;
            case "gcodes":
                CommitPairs("GCODES");
                break;
            case "mcodes":
                CommitPairs("MCODES");
                break;
            case "numbers":
                CommitNumbers();
                break;
            case "mom":
                CommitMom();
                break;
            case "sequence":
                CommitSequence();
                break;
            case var sequenceId when TrySequencePage(sequenceId, out var group):
                CommitSequenceGroup(group);
                break;
            case "cycles":
                CommitRaw("CYCLE EVENT");
                break;
            case "execution":
                CommitRaw("EVENTS ELEMENT EXECUTION");
                break;
            case "interface":
                CommitRaw("EVENTS USER INTERFACE");
                break;
            case "procedures":
                CommitProcedures();
                break;
            case "custom-command":
                FlushSplit();
                break;
            case "macro":
                CommitRaw("FUNCTION INFO");
                break;
            case "ude":
                CommitUde();
                break;
            case "dialog":
                CommitDialog();
                break;
            case "def":
                CommitDocument(text =>
                {
                    var encoding = _post.Def.Encoding;
                    var parsed = DefCodec.Parse(text);
                    parsed.Encoding = encoding;
                    parsed.Newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
                    if (TextFiles.Canon(parsed.Compose()) == TextFiles.Canon(_post.Def.Compose()) && TextFiles.Canon(text) == TextFiles.Canon(_post.Def.Compose()))
                        return;
                    _post.Def = parsed;
                    MarkDirty();
                }, _post.Def.Compose(), _post.Def.Newline);
                break;
            case "tcl":
                CommitDocument(text =>
                {
                    var encoding = _post.Tcl.Encoding;
                    var parsed = TclCodec.Parse(text);
                    parsed.Encoding = encoding;
                    parsed.Newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
                    _post.Tcl = parsed;
                    MarkDirty();
                }, _post.Tcl.Compose(), _post.Tcl.Newline);
                break;
            case "pui":
                CommitDocument(text =>
                {
                    var encoding = _post.Pui.Encoding;
                    var parsed = PuiCodec.Parse(text);
                    parsed.Encoding = encoding;
                    parsed.Newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
                    _post.Pui = parsed;
                    MarkDirty();
                }, _post.Pui.Compose(), _post.Pui.Newline);
                break;
        }
    }

    void ShowListing()
    {
        BeginTable("Listing", "Listing-file switches. Each row is one key and its value.");
        Columns(("Key", "A", false, false), ("Value", "B", true, false));
        var section = _post!.Pui.Find("LISTING FILE");
        if (section == null)
            return;
        foreach (var flag in ListingTable.Read(section.Body))
            _rows.Add(new GridRow { A = flag.Key, B = flag.Value, Source = flag });
        ApplyFilter();
    }

    void CommitListing()
    {
        var section = _post!.Pui.Find("LISTING FILE") ?? _post.Pui.Add("LISTING FILE", "");
        var flags = _rows.Where(row => row.A.Trim().Length > 0).Select(row => new ListingTable.Flag
        {
            Key = row.A.Trim(),
            Value = row.B.Trim(),
            OriginalLine = row.Source is ListingTable.Flag flag ? flag.OriginalLine : ""
        }).ToList();
        ReplaceBody(section, ListingTable.Write(section.Body, flags, _post.Pui.Newline));
    }

    void ShowPairs(string title, string hint, string sectionName)
    {
        BeginTable(title, hint);
        Columns(("Name", "A", false, false), ("Value", "B", true, false));
        var section = _post!.Pui.Find(sectionName);
        if (section == null)
            return;
        foreach (var pair in PuiCodec.ReadPairs(section.Body))
            _rows.Add(new GridRow { A = pair.Key, B = pair.Value, Source = pair });
        ApplyFilter();
    }

    void CommitPairs(string sectionName)
    {
        var section = _post!.Pui.Find(sectionName) ?? _post.Pui.Add(sectionName, "");
        var pairs = _rows.Where(row => row.A.Trim().Length > 0).Select(row =>
        {
            var original = row.Source as PuiCodec.Pair;
            var changed = original == null || original.Key != row.A.Trim() || original.Value != row.B;
            return new PuiCodec.Pair { Key = row.A.Trim(), Value = row.B, Structural = changed, OriginalLine = original?.OriginalLine ?? "" };
        }).ToList();
        ReplaceBody(section, PuiCodec.WritePairs(section.Body, pairs, _post.Pui.Newline));
    }

    void ShowFormats()
    {
        BeginTable("Formats", "FORMAT pictures from the definition. Word separator, end of line, and sequence number are on the Definition page.");
        Columns(("Name", "A", false, false), ("Picture", "B", true, false));
        foreach (var format in _post!.Def.Formats)
            _rows.Add(new GridRow { A = format.Name, B = format.Picture, Source = format });
        ApplyFilter();
    }

    void CommitFormats()
    {
        var keep = new HashSet<DefDocument.FormatChunk>();
        foreach (var row in _rows)
        {
            if (row.A.Trim().Length == 0)
                continue;
            if (row.Source is not DefDocument.FormatChunk chunk)
            {
                _post!.Def.AddFormat(row.A, row.B);
                keep.Add(_post.Def.Formats.Last());
                MarkDirty();
                continue;
            }

            keep.Add(chunk);
            if (chunk.Name == row.A.Trim() && chunk.Picture == row.B.Trim())
                continue;
            chunk.Name = row.A.Trim();
            chunk.Picture = row.B.Trim();
            chunk.Dirty = true;
            MarkDirty();
        }

        foreach (var chunk in _post!.Def.Formats.ToList())
        {
            if (keep.Contains(chunk))
                continue;
            _post.Def.Remove(chunk);
            MarkDirty();
        }
    }

    void ShowAddresses()
    {
        BeginTable("Addresses", "Address name, format, force, leader, and limits. Other lines inside an address stay in the definition.");
        Columns(("Name", "A", false, false), ("Format", "B", false, false), ("Force", "C", false, false), ("Leader", "D", false, false), ("Maximum", "E", false, false), ("Minimum", "F", true, false));
        foreach (var address in _post!.Def.Addresses)
        {
            _rows.Add(new GridRow
            {
                A = address.Name,
                B = address.Field("FORMAT"),
                C = address.Field("FORCE"),
                D = address.Field("LEADER"),
                E = address.Field("MAX"),
                F = address.Field("MIN"),
                Source = address
            });
        }

        ApplyFilter();
    }

    void CommitAddresses()
    {
        var keep = new HashSet<DefDocument.AddressChunk>();
        foreach (var row in _rows)
        {
            if (row.A.Trim().Length == 0)
                continue;
            DefDocument.AddressChunk chunk;
            if (row.Source is DefDocument.AddressChunk existing)
            {
                chunk = existing;
            }
            else
            {
                _post!.Def.AddAddress(row.A);
                chunk = _post.Def.Addresses.Last();
                MarkDirty();
            }

            keep.Add(chunk);
            if (chunk.Name != row.A.Trim())
            {
                chunk.Name = row.A.Trim();
                chunk.Dirty = true;
                MarkDirty();
            }

            SetAddress(chunk, "FORMAT", row.B.Trim());
            SetAddress(chunk, "FORCE", row.C.Trim());
            SetAddress(chunk, "LEADER", row.D.Trim());
            SetAddress(chunk, "MAX", row.E.Trim());
            SetAddress(chunk, "MIN", row.F.Trim());
        }

        foreach (var chunk in _post!.Def.Addresses.ToList())
        {
            if (keep.Contains(chunk))
                continue;
            _post.Def.Remove(chunk);
            MarkDirty();
        }
    }

    void SetAddress(DefDocument.AddressChunk chunk, string key, string value)
    {
        if (chunk.Field(key) == value)
            return;
        chunk.SetField(key, value);
        MarkDirty();
    }

    void ShowMaster()
    {
        BeginTable("Word Sequencing", "Master word order. Use Up and Down to move an address in the output order.");
        Columns(("Address", "A", false, false), ("Expression", "B", true, false), ("Flag", "C", false, false), ("Label", "D", false, false), ("Flag", "E", false, false));
        var section = _post!.Pui.Find("MASTER SEQUENCE");
        if (section == null)
            return;
        foreach (var word in PuiCodec.ReadMaster(section.Body).Where(item => item.Parsed))
            _rows.Add(new GridRow { A = word.Address, B = word.Expression, C = word.FlagA, D = word.Label, E = word.FlagB, Source = word });
        ApplyFilter();
    }

    void CommitMaster()
    {
        var section = _post!.Pui.Find("MASTER SEQUENCE") ?? _post.Pui.Add("MASTER SEQUENCE", "");
        var words = _rows.Where(row => row.A.Trim().Length > 0).Select(row => new PuiCodec.MasterWord
        {
            Address = row.A.Trim(),
            Expression = row.B,
            FlagA = row.C.Trim().Length == 0 ? "0" : row.C.Trim(),
            Label = row.D,
            FlagB = row.E.Trim().Length == 0 ? "0" : row.E.Trim(),
            Parsed = true
        }).ToList();
        ReplaceBody(section, PuiCodec.WriteMaster(section.Body, words, _post.Pui.Newline));
    }

    void ShowNumbers()
    {
        BeginTable("Code numbers", "mom_sys values found in the event handler. A changed value is written into every matching set command and into a literal MOM SYS row.");
        Columns(("Variable", "A", false, false), ("Value", "B", false, false), ("Description", "C", true, true));
        foreach (var row in CodeSync.Read(_post!))
            _rows.Add(new GridRow { A = row.Variable, B = row.Value, C = row.Description, OriginalValue = row.OriginalValue, Source = row });
        ApplyFilter();
    }

    void CommitNumbers()
    {
        foreach (var row in _rows)
        {
            var variable = row.A.Trim();
            if (variable.Length == 0)
                continue;
            if (row.Source != null && row.B == row.OriginalValue && variable == (row.Source as CodeSync.Row)?.Variable)
                continue;
            if (CodeSync.Apply(_post!, variable, row.B))
                MarkDirty();
        }
    }

    void ShowMom()
    {
        BeginTable("Word values", "Rows stored in MOM SYS VARIABLES. Code numbers writes the same literal values into the event handler.");
        Columns(("Group", "A", false, false), ("Expression", "B", false, false), ("Value", "C", false, false), ("Description", "D", true, false));
        var section = _post!.Pui.Find("MOM SYS VARIABLES");
        _momGroups = section == null ? [] : PuiCodec.ReadMom(section.Body);
        foreach (var group in _momGroups)
        {
            foreach (var row in group.Rows)
                _rows.Add(new GridRow { A = group.Name, B = row.Expression, C = row.Value, D = row.Description, Source = row, Owner = group });
        }

        ApplyFilter();
    }

    void CommitMom()
    {
        var section = _post!.Pui.Find("MOM SYS VARIABLES") ?? _post.Pui.Add("MOM SYS VARIABLES", "");
        foreach (var group in _momGroups)
        {
            var removed = group.Rows.Where(row => !_rows.Any(item => item.Source == row)).ToList();
            foreach (var row in removed)
                group.Rows.Remove(row);
            if (removed.Count > 0)
                group.Dirty = true;
        }

        foreach (var row in _rows)
        {
            if (row.B.Trim().Length == 0 && row.C.Trim().Length == 0)
                continue;
            if (row.Source is PuiCodec.MomRow mom && row.Owner is PuiCodec.MomGroup group)
            {
                if (row.A.Trim().Length > 0 && group.Name != row.A.Trim())
                {
                    group.Name = row.A.Trim();
                    group.Dirty = true;
                }

                if (mom.Expression == row.B && mom.Value == row.C && mom.Description == row.D)
                    continue;
                mom.Expression = row.B;
                mom.Value = row.C;
                mom.Description = row.D;
                group.Dirty = true;
                continue;
            }

            var name = row.A.Trim().Length == 0 ? "Custom" : row.A.Trim();
            var target = _momGroups.FirstOrDefault(group => group.Parsed && group.Name == name && group.Rows.Count > 0);
            if (target == null)
            {
                target = new PuiCodec.MomGroup { Name = name, Parsed = true, Dirty = true };
                _momGroups.Add(target);
            }

            target.Rows.Add(new PuiCodec.MomRow { Expression = row.B, Value = row.C, Description = row.D });
            target.Dirty = true;
            target.Parsed = true;
        }

        ReplaceBody(section, PuiCodec.WriteMom(_momGroups, _post.Pui.Newline));
        CodeSync.SyncLinkedFiles(_post);
    }

    void ShowSequence()
    {
        BeginTable("Program sequence (all events)", "The entire sequence, including events outside the standard groups. For inserting or moving events within a group, use its Program & Toolpath page.");
        Columns(("Event", "A", false, false), ("Blocks", "B", true, false), ("Label", "C", false, false), ("Tail", "D", false, false));
        var section = _post!.Pui.Find("SEQUENCE");
        if (section == null)
            return;
        foreach (var line in PuiCodec.ReadSequence(section.Body).Where(item => item.Parsed))
            _rows.Add(new GridRow { A = line.Event, B = line.Blocks, C = line.Label, D = line.Tail, Source = line });
        ApplyFilter();
    }

    void CommitSequence()
    {
        var section = _post!.Pui.Find("SEQUENCE") ?? _post.Pui.Add("SEQUENCE", "");
        ReplaceBody(section, PuiCodec.WriteSequence(section.Body, SequenceRows(), _post.Pui.Newline));
    }

    void ShowBlocks()
    {
        BeginSplit("Block templates", "Each block is a line of addresses. The text inside the braces is the block body.", "Block", false);
        foreach (var block in _post!.Def.Blocks)
            _splitRows.Add(new GridRow { A = block.Name, Body = block.Body, Source = block });
        RefreshSplit(selectFirst: true);
    }

    void CommitBlocks()
    {
        FlushSplit();
        var keep = new HashSet<DefDocument.BlockChunk>();
        foreach (var row in _splitRows)
        {
            if (row.Source is DefDocument.BlockChunk chunk)
                keep.Add(chunk);
        }

        foreach (var chunk in _post!.Def.Blocks.ToList())
        {
            if (keep.Contains(chunk))
                continue;
            _post.Def.Remove(chunk);
            MarkDirty();
        }
    }

    void ShowProcedures(bool customOnly = false)
    {
        BeginSplit(customOnly ? "Custom Command" : "Procedures",
            customOnly ? "Edit Post Builder custom commands (PB_CMD_ procedures)." :
                "MOM events and custom commands. The body is the Tcl inside the procedure braces.",
            customOnly ? "Command" : "Procedure", true);
        foreach (var proc in _post!.Tcl.Procs)
        {
            if (!customOnly || proc.Name.StartsWith("PB_CMD_", StringComparison.Ordinal))
                _splitRows.Add(new GridRow { A = proc.Name, B = proc.Arguments, Body = proc.Body, Source = proc });
        }
        RefreshSplit(selectFirst: true);
    }

    void CommitProcedures()
    {
        FlushSplit();
        var keep = new HashSet<TclDocument.Proc>();
        foreach (var row in _splitRows)
        {
            if (row.Source is TclDocument.Proc proc)
                keep.Add(proc);
        }

        foreach (var proc in _post!.Tcl.Procs.ToList())
        {
            if (keep.Contains(proc))
                continue;
            _post.Tcl.Remove(proc);
            MarkDirty();
        }
    }

    void ShowUde()
    {
        BeginSplit("User events", "CDL files found beside the project. Add creates a new file. The text is saved as written.", "File", false);
        foreach (var name in _post!.CdlFiles.Keys.OrderBy(item => item, StringComparer.OrdinalIgnoreCase))
            _splitRows.Add(new GridRow { A = name, Body = _post.CdlFiles[name], Source = name });
        RefreshSplit(selectFirst: true);
    }

    void CommitUde() => FlushSplit();

    void ShowDialogLayout()
    {
        ShowDocument("Dialog layout", "The .pb file saved beside the project. Post Builder stores the event-dialog layout here.", _post!.PbText);
    }

    void CommitDialog()
    {
        var newline = _post!.PbEncoding.Newline.Length == 0 ? _post.Pui.Newline : _post.PbEncoding.Newline;
        var text = TextFiles.WithNewline(RawText.Text, newline);
        if (TextFiles.Canon(text) == TextFiles.Canon(_post.PbText))
            return;
        _post.PbText = text;
        MarkDirty();
    }

    void ShowRaw(string title, string hint, string sectionName)
    {
        PageTitle.Text = title;
        PageHint.Text = hint;
        RawText.Visibility = Visibility.Visible;
        RawText.Text = _post!.Pui.Find(sectionName)?.Body ?? "";
    }

    void CommitRaw(string sectionName)
    {
        var current = _post!.Pui.Find(sectionName)?.Body ?? "";
        var text = TextFiles.WithNewline(RawText.Text, _post.Pui.Newline);
        if (TextFiles.Canon(text) == TextFiles.Canon(current))
            return;
        var section = _post.Pui.Find(sectionName) ?? _post.Pui.Add(sectionName, "");
        section.Body = text;
        section.BodyDirty = true;
        MarkDirty();
    }

    void ShowDocument(string title, string hint, string text)
    {
        PageTitle.Text = title;
        PageHint.Text = hint;
        RawText.Visibility = Visibility.Visible;
        RawText.Text = text;
    }

    void CommitDocument(Action<string> apply, string current, string newline)
    {
        var text = TextFiles.WithNewline(RawText.Text, newline);
        if (TextFiles.Canon(text) == TextFiles.Canon(current))
            return;
        apply(text);
    }

    void ReplaceBody(PuiDocument.Section section, string updated)
    {
        if (TextFiles.Canon(updated) == TextFiles.Canon(section.Body))
            return;
        section.Body = updated;
        section.BodyDirty = true;
        MarkDirty();
    }

    void BeginTable(string title, string hint)
    {
        PageTitle.Text = title;
        PageHint.Text = hint;
        TablePanel.Visibility = Visibility.Visible;
        TableButtons.Visibility = Visibility.Visible;
        TableAddButton.Visibility = Visibility.Visible;
        Grid.ClearValue(Control.BackgroundProperty);
        Grid.ClearValue(DataGrid.RowHeightProperty);
        Grid.ClearValue(DataGrid.MinRowHeightProperty);
        FilterBox.Text = "";
    }

    void Columns(params (string Header, string Path, bool Star, bool ReadOnly)[] columns)
    {
        Grid.Columns.Clear();
        foreach (var column in columns)
        {
            Grid.Columns.Add(new DataGridTextColumn
            {
                Header = column.Header,
                IsReadOnly = column.ReadOnly,
                Binding = new Binding(column.Path) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged, Mode = BindingMode.TwoWay },
                Width = column.Star ? new DataGridLength(1, DataGridLengthUnitType.Star) : DataGridLength.Auto
            });
        }
    }

    void ApplyFilter()
    {
        var query = FilterBox.Text.Trim();
        Grid.ItemsSource = query.Length == 0 ? _rows : _rows.Where(row => row.Matches(query)).ToList();
    }

    void FilterBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    void Grid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (Loading || e.EditAction == DataGridEditAction.Cancel)
            return;
        MarkDirty();
    }

    void Add_Click(object sender, RoutedEventArgs e)
    {
        if (_post == null || TablePanel.Visibility != Visibility.Visible)
            return;
        var row = new GridRow();
        if (_page == "numbers")
            row.A = "mom_sys_";
        _rows.Add(row);
        ApplyFilter();
        Grid.SelectedItem = row;
        Grid.ScrollIntoView(row);
        MarkDirty();
    }

    void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (Grid.SelectedItem is not GridRow row)
            return;
        _rows.Remove(row);
        ApplyFilter();
        MarkDirty();
    }

    void Up_Click(object sender, RoutedEventArgs e) => Move(-1);

    void Down_Click(object sender, RoutedEventArgs e) => Move(1);

    void Move(int delta)
    {
        if (Grid.SelectedItem is not GridRow row)
            return;
        var index = _rows.IndexOf(row);
        var target = index + delta;
        if (index < 0 || target < 0 || target >= _rows.Count)
            return;
        _rows.Move(index, target);
        ApplyFilter();
        Grid.SelectedItem = row;
        MarkDirty();
    }

    void BeginSplit(string title, string hint, string nameLabel, bool arguments)
    {
        PageTitle.Text = title;
        PageHint.Text = hint;
        SplitPanel.Visibility = Visibility.Visible;
        SplitLabelA.Text = nameLabel;
        SplitLabelB.Visibility = arguments ? Visibility.Visible : Visibility.Collapsed;
        SplitArgs.Visibility = arguments ? Visibility.Visible : Visibility.Collapsed;
        SplitFilter.Text = "";
        SplitName.Text = "";
        SplitArgs.Text = "";
        SplitBody.Text = "";
    }

    void RefreshSplit(bool selectFirst)
    {
        _loadDepth++;
        var query = SplitFilter.Text.Trim();
        var view = query.Length == 0 ? _splitRows.ToList() : _splitRows.Where(row => row.Matches(query)).ToList();
        SplitList.ItemsSource = view;
        if (selectFirst && _split == null)
            _split = view.FirstOrDefault();
        SplitList.SelectedItem = _split != null && view.Contains(_split) ? _split : null;
        LoadSplitEditor();
        _loadDepth--;
    }

    void LoadSplitEditor()
    {
        if (_split == null)
        {
            SplitName.Text = "";
            SplitArgs.Text = "";
            SplitBody.Text = "";
            return;
        }

        SplitName.Text = _split.A;
        SplitArgs.Text = _split.B;
        SplitBody.Text = _split.Body;
    }

    void FlushSplit()
    {
        if (_post == null || _split == null)
            return;
        var name = SplitName.Text.Trim();
        var args = SplitArgs.Text;
        var body = SplitBody.Text;
        if (_split.Source is DefDocument.BlockChunk block)
        {
            var text = TextFiles.WithNewline(body, _post.Def.Newline);
            if (block.Name == name && TextFiles.Canon(block.Body) == TextFiles.Canon(text))
            {
                _split.A = name;
                return;
            }

            block.Name = name.Length == 0 ? block.Name : name;
            block.Body = text;
            block.Dirty = true;
            _split.A = block.Name;
            _split.Body = text;
            MarkDirty();
            return;
        }

        if (_split.Source is TclDocument.Proc proc)
        {
            var text = TextFiles.WithNewline(body, _post.Tcl.Newline);
            if (proc.Name == name && proc.Arguments == args && TextFiles.Canon(proc.Body) == TextFiles.Canon(text))
            {
                _split.A = name;
                return;
            }

            if (proc.Name == name && proc.Arguments == args)
                proc.SetBody(text);
            else
                proc.SetSignature(name.Length == 0 ? proc.Name : name, args, text, _post.Tcl.Newline);
            _split.A = proc.Name;
            _split.B = proc.Arguments;
            _split.Body = proc.Body;
            MarkDirty();
            return;
        }

        if (_split.Source is string fileName && _post.CdlFiles.ContainsKey(fileName))
        {
            var newline = _post.CdlEncodings.TryGetValue(fileName, out var encoding) && encoding.Newline.Length > 0 ? encoding.Newline : _post.Pui.Newline;
            var text = TextFiles.WithNewline(body, newline);
            if (TextFiles.Canon(_post.CdlFiles[fileName]) != TextFiles.Canon(text))
            {
                _post.CdlFiles[fileName] = text;
                _split.Body = text;
                MarkDirty();
            }

            if (name.Length == 0 || name.Equals(fileName, StringComparison.OrdinalIgnoreCase) || _post.CdlFiles.ContainsKey(name))
                return;
            _post.CdlFiles[name] = _post.CdlFiles[fileName];
            _post.CdlFiles.Remove(fileName);
            if (_post.CdlEncodings.TryGetValue(fileName, out var moved))
            {
                _post.CdlEncodings.Remove(fileName);
                _post.CdlEncodings[name] = moved;
            }

            if (string.Equals(_post.ActiveCdl, fileName, StringComparison.OrdinalIgnoreCase))
                _post.ActiveCdl = name;
            _split.Source = name;
            _split.A = name;
            MarkDirty();
        }
    }

    void SplitList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Loading)
            return;
        if (SplitList.SelectedItem is not GridRow row || ReferenceEquals(row, _split))
            return;
        FlushSplit();
        _split = row;
        _loadDepth++;
        LoadSplitEditor();
        _loadDepth--;
    }

    void SplitFilter_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (Loading)
            return;
        RefreshSplit(selectFirst: false);
    }

    void SplitAdd_Click(object sender, RoutedEventArgs e)
    {
        if (_post == null || SplitPanel.Visibility != Visibility.Visible)
            return;
        FlushSplit();
        GridRow row;
        if (_page == "blocks")
        {
            _post.Def.AddBlock("new_block", "");
            var chunk = _post.Def.Blocks.Last();
            row = new GridRow { A = chunk.Name, Source = chunk };
        }
        else if (_page is "procedures" or "custom-command")
        {
            var name = "PB_CMD_custom";
            var suffix = 2;
            while (_post.Tcl.Procs.Any(item => item.Name == name))
                name = "PB_CMD_custom_" + suffix++;
            var proc = _post.Tcl.Add(name, " ", "");
            row = new GridRow { A = proc.Name, B = proc.Arguments, Source = proc };
        }
        else if (_page == "ude")
        {
            var name = "user.cdl";
            var number = 2;
            while (_post.CdlFiles.ContainsKey(name))
                name = "user" + number++ + ".cdl";
            var text = "# User events" + _post.Pui.Newline;
            _post.CdlFiles[name] = text;
            _post.CdlEncodings[name] = new TextFiles.Payload { Newline = _post.Pui.Newline };
            _post.ActiveCdl ??= name;
            row = new GridRow { A = name, Body = text, Source = name };
        }
        else
        {
            return;
        }

        _splitRows.Add(row);
        _split = row;
        RefreshSplit(selectFirst: false);
        MarkDirty();
    }

    void SplitRemove_Click(object sender, RoutedEventArgs e)
    {
        if (_split == null)
            return;
        FlushSplit();
        if (_split.Source is DefDocument.BlockChunk block)
            _post!.Def.Remove(block);
        else if (_split.Source is TclDocument.Proc proc)
            _post!.Tcl.Remove(proc);
        else if (_split.Source is string fileName)
        {
            _post!.CdlFiles.Remove(fileName);
            _post.CdlEncodings.Remove(fileName);
            if (string.Equals(_post.ActiveCdl, fileName, StringComparison.OrdinalIgnoreCase))
                _post.ActiveCdl = _post.CdlFiles.Keys.FirstOrDefault();
        }

        _splitRows.Remove(_split);
        _split = null;
        RefreshSplit(selectFirst: true);
        MarkDirty();
    }
}
