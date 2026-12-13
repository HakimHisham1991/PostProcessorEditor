using SequenceGroup = PostProcessorEditor.PuiCodec.SequenceGroup;

namespace PostProcessorEditor;

public partial class MainWindow
{
    const string SequencePagePrefix = "program-sequence-";

    static TreeViewItem ProgramToolPathFolder()
    {
        var toolPath = Folder("Tool Path");
        toolPath.Items.Add(SequencePage(SequenceGroup.MachineControl));
        toolPath.Items.Add(SequencePage(SequenceGroup.Motion));
        toolPath.Items.Add(SequencePage(SequenceGroup.CannedCycles));
        toolPath.Items.Add(SequencePage(SequenceGroup.Miscellaneous));

        var program = Folder("Program");
        program.Items.Add(SequencePage(SequenceGroup.ProgramStart));
        program.Items.Add(SequencePage(SequenceGroup.OperationStart));
        program.Items.Add(toolPath);
        program.Items.Add(SequencePage(SequenceGroup.OperationEnd));
        program.Items.Add(SequencePage(SequenceGroup.ProgramEnd));

        var root = Folder("Program & Toolpath");
        root.Items.Add(program);
        root.Items.Add(Page("G-Codes", "gcodes"));
        root.Items.Add(Page("M-Codes", "mcodes"));
        root.Items.Add(Page("Word Summary", "word-summary"));
        root.Items.Add(Page("Word Sequencing", "master"));
        root.Items.Add(Page("Custom Command", "custom-command"));
        root.Items.Add(Page("Linked Post", "linked-post"));
        root.Items.Add(Page("Macro", "macro"));
        return root;
    }

    static TreeViewItem SequencePage(SequenceGroup group) => Page(SequencePageTitle(group), SequencePagePrefix + group);

    static string SequencePageTitle(SequenceGroup group) => group switch
    {
        SequenceGroup.ProgramStart => "Program Start Sequence",
        SequenceGroup.OperationStart => "Operation Start Sequence",
        SequenceGroup.MachineControl => "Machine Control",
        SequenceGroup.Motion => "Motion",
        SequenceGroup.CannedCycles => "Canned Cycles",
        SequenceGroup.Miscellaneous => "Miscellaneous",
        SequenceGroup.OperationEnd => "Operation End Sequence",
        SequenceGroup.ProgramEnd => "Program End Sequence",
        _ => throw new ArgumentOutOfRangeException(nameof(group))
    };

    static bool TrySequencePage(string id, out SequenceGroup group)
    {
        group = default;
        return id.StartsWith(SequencePagePrefix, StringComparison.Ordinal) &&
               Enum.TryParse(id.AsSpan(SequencePagePrefix.Length), out group) && Enum.IsDefined(group);
    }

    void ShowSequenceGroup(SequenceGroup group)
    {
        var body = _post!.Pui.Find("SEQUENCE")?.Body ?? "";
        var (rows, canInsert) = PuiCodec.ReadSequenceGroup(body, group);
        var hint = canInsert
            ? "Blocks and commands are listed one per line, in execution order."
            : "Edit existing blocks and commands one per line. Use Program sequence (all events) under Source to add events to this ungrouped post.";
        BeginTable(SequencePageTitle(group), hint);
        TableAddButton.Visibility = canInsert ? Visibility.Visible : Visibility.Collapsed;
        Columns(("Event", "A", false, !canInsert), ("Blocks and commands", "B", true, false),
                ("Label", "C", false, !canInsert), ("Tail", "D", false, !canInsert));
        Grid.Background = new SolidColorBrush(Color.FromRgb(193, 234, 219));
        Grid.RowHeight = double.NaN;
        Grid.MinRowHeight = 30;
        Grid.Columns[0].Width = new DataGridLength(158);
        Grid.Columns[1].MinWidth = 240;
        Grid.Columns[1].Width = DataGridLength.SizeToCells;
        Grid.Columns[2].Width = new DataGridLength(168);
        Grid.Columns[3].Width = new DataGridLength(80);
        var blockText = new Style(typeof(TextBlock));
        blockText.Setters.Add(new Setter(TextBlock.FontFamilyProperty, new FontFamily("Consolas")));
        blockText.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.NoWrap));
        blockText.Setters.Add(new Setter(TextBlock.MarginProperty, new Thickness(4)));
        var editor = new Style(typeof(TextBox), DataGridTextColumn.DefaultEditingElementStyle);
        editor.Setters.Add(new Setter(Control.FontFamilyProperty, new FontFamily("Consolas")));
        editor.Setters.Add(new Setter(TextBox.AcceptsReturnProperty, true));
        editor.Setters.Add(new Setter(TextBox.TextWrappingProperty, TextWrapping.NoWrap));
        editor.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Auto));
        var blockColumn = (DataGridTextColumn)Grid.Columns[1];
        blockColumn.ElementStyle = blockText;
        blockColumn.EditingElementStyle = editor;
        foreach (var line in rows)
            _rows.Add(new GridRow { A = line.Event, B = SequenceBlockList.ToEditorLines(line.Blocks), C = line.Label, D = line.Tail, Source = line });
        ApplyFilter();
    }

    void CommitSequenceGroup(SequenceGroup group)
    {
        var pui = _post!.Pui;
        var section = pui.Find("SEQUENCE");
        if (section == null)
            return;
        ReplaceBody(section, PuiCodec.WriteSequenceGroup(section.Body, group, SequenceRows(multilineBlocks: true), pui.Newline));
    }

    List<PuiCodec.SequenceLine> SequenceRows(bool multilineBlocks = false) => _rows.Where(row => row.A.Trim().Length > 0).Select(row => new PuiCodec.SequenceLine
    {
        Event = row.A.Trim(),
        Blocks = multilineBlocks ? SequenceBlockList.ToPostValue(row.B, (row.Source as PuiCodec.SequenceLine)?.Blocks) : row.B.Trim(),
        Label = row.C.Trim(),
        Tail = row.D,
        OriginalLine = (row.Source as PuiCodec.SequenceLine)?.OriginalLine ?? "",
        Parsed = true
    }).ToList();

    void ShowProgramCodes(string title, string sectionName)
    {
        var post = _post!;
        BeginTable(title, "Project code mappings with the stored code values. Edit numeric assignments under NC Data Definition → Code numbers.");
        Columns(("Variable", "A", false, false), ("Label", "B", true, false), ("Code", "C", false, true));

        var mom = ProgramMomRows().ToLookup(row => row.Expression, StringComparer.Ordinal);
        var handler = CodeSync.Read(post).ToDictionary(row => "$" + row.Variable, StringComparer.Ordinal);
        foreach (var pair in PuiCodec.ReadPairs(post.Pui.Find(sectionName)?.Body ?? ""))
        {
            var stored = mom[pair.Key].FirstOrDefault(row => PuiCodec.IsLiteral(row.Value));
            handler.TryGetValue(pair.Key, out var assignment);
            _rows.Add(new GridRow { A = pair.Key, B = pair.Value, C = stored?.Value ?? assignment?.Value ?? "", Source = pair });
        }
        ApplyFilter();
    }

    void ShowWordSummary()
    {
        var post = _post!;
        BeginTable("Word Summary", "Address leaders, output formats, and expressions. Edit addresses and formats under NC Data Definition.");
        TableButtons.Visibility = Visibility.Collapsed;
        Columns(("Word", "A", false, true), ("Leader", "B", false, true), ("Format", "C", false, true),
                ("Picture", "D", false, true), ("Expression", "E", true, true));
        var formats = post.Def.Formats.ToLookup(item => item.Name, StringComparer.Ordinal);
        var words = PuiCodec.ReadMaster(post.Pui.Find("MASTER SEQUENCE")?.Body ?? "")
            .Where(item => item.Parsed).ToLookup(item => item.Address, StringComparer.Ordinal);
        foreach (var address in post.Def.Addresses)
        {
            var format = address.Field("FORMAT");
            _rows.Add(new GridRow
            {
                A = address.Name, B = address.Field("LEADER"), C = format,
                D = formats[format].FirstOrDefault()?.Picture ?? "",
                E = words[address.Name].FirstOrDefault()?.Expression ?? ""
            });
        }
        ApplyFilter();
    }

    void ShowLinkedPost()
    {
        var links = LinkedPostInfo.Read(_post!.Pui);
        var hint = links.EnabledFlag switch
        {
            "1" => "Link Other Posts to This Post: enabled.",
            "0" => "Link Other Posts to This Post: disabled.",
            _ => "This post does not specify whether linking is enabled."
        };
        if (links.UnparsedValue != null)
            hint += " The link list uses an unrecognized format. Its original value is available under Source → Project.";
        else if (links.Entries.Count == 0)
            hint += " No linked posts are listed.";

        BeginTable("Linked Post", hint);
        TableButtons.Visibility = Visibility.Collapsed;
        Columns(("Head", "A", false, true), ("Post", "B", true, true));
        foreach (var (head, post) in links.Entries)
            _rows.Add(new GridRow { A = head, B = post });
        ApplyFilter();
    }

    IEnumerable<PuiCodec.MomRow> ProgramMomRows() =>
        PuiCodec.ReadMom(_post!.Pui.Find("MOM SYS VARIABLES")?.Body ?? "").SelectMany(group => group.Rows);
}
