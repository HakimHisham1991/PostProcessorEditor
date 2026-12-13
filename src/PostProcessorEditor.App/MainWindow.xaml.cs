using System.Collections.ObjectModel;

namespace PostProcessorEditor;

public partial class MainWindow : Window
{
    readonly ObservableCollection<GridRow> _rows = [];
    readonly ObservableCollection<GridRow> _splitRows = [];
    SettingsStore.Model _settings = new();
    PostSet? _post;
    string _page = "";
    GridRow? _split;
    List<PuiCodec.MomGroup> _momGroups = [];
    bool _dirty;
    bool _pageTouched;
    int _loadDepth;
    bool _suppressNav;

    bool Loading => _loadDepth > 0;

    public MainWindow()
    {
        InitializeComponent();
        _settings = SettingsStore.Load(AppPaths.Directory);
        BuildNav();
        RebuildRecent();
        UpdateTitle();
        var args = Environment.GetCommandLineArgs();
        if (args.Length > 1 && File.Exists(args[1]))
            OpenPath(args[1]);
    }

    void BuildNav()
    {
        _suppressNav = true;
        Nav.Items.Clear();
        Nav.Items.Add(Page(PostPropertiesTitle, "info"));
        Nav.Items.Add(Page("Listing", "listing"));
        var machine = Folder(MachineFolderTitle());
        machine.Items.Add(Page("General Parameters", "kin-general"));
        if (_post == null || HasFourthAxis())
            machine.Items.Add(Page("Fourth Axis", "kin-4th"));
        if (_post == null || HasFifthAxis())
            machine.Items.Add(Page("Fifth Axis", "kin-5th"));
        machine.Items.Add(Page("Simulation", "simulation"));
        Nav.Items.Add(machine);
        var data = Folder("NC data");
        data.Items.Add(Page("Formats", "formats"));
        data.Items.Add(Page("Addresses", "addresses"));
        data.Items.Add(Page("Block templates", "blocks"));
        data.Items.Add(Page("Word sequence", "master"));
        data.Items.Add(Page("G codes", "gcodes"));
        data.Items.Add(Page("M codes", "mcodes"));
        data.Items.Add(Page("Code numbers", "numbers"));
        data.Items.Add(Page("Word values", "mom"));
        Nav.Items.Add(data);
        var program = Folder("Program");
        program.Items.Add(Page("Program sequence", "sequence"));
        program.Items.Add(Page("Cycles", "cycles"));
        program.Items.Add(Page("Event execution", "execution"));
        program.Items.Add(Page("Event interface", "interface"));
        Nav.Items.Add(program);
        Nav.Items.Add(Page("Procedures", "procedures"));
        Nav.Items.Add(Page("User events", "ude"));
        Nav.Items.Add(Page("Dialog layout", "dialog"));
        var source = Folder("Source");
        source.Items.Add(Page("Definition", "def"));
        source.Items.Add(Page("Event handler", "tcl"));
        source.Items.Add(Page("Project", "pui"));
        Nav.Items.Add(source);
        _suppressNav = false;
    }

    static TreeViewItem Folder(string title) => new() { Header = title, IsExpanded = true };

    static TreeViewItem Page(string title, string id) => new() { Header = title, Tag = id };

    void RebuildRecent()
    {
        RecentMenu.Items.Clear();
        if (_settings.Recent.Count == 0)
        {
            RecentMenu.Items.Add(new MenuItem { Header = "(empty)", IsEnabled = false });
            return;
        }

        foreach (var path in _settings.Recent)
        {
            var item = new MenuItem { Header = path, Tag = path };
            item.Click += Recent_Click;
            RecentMenu.Items.Add(item);
        }
    }

    void UpdateTitle()
    {
        var name = _post == null ? "PostProcessorEditor" : _post.BaseName + ".pui";
        Title = (_dirty ? name + "*" : name) + (_post == null ? "" : " — PostProcessorEditor");
        CloseMenu.IsEnabled = _post != null;
    }

    void Status(string text) => StatusText.Text = text;

    bool ConfirmDiscard()
    {
        if (!_dirty)
            return true;
        var answer = MessageBox.Show(this, "Save changes to this post?", "PostProcessorEditor", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (answer == MessageBoxResult.Cancel)
            return false;
        if (answer == MessageBoxResult.No)
            return true;
        return Save();
    }

    void OpenPath(string path)
    {
        try
        {
            _post = PostRepository.Load(path);
            _dirty = false;
            _page = "";
            SettingsStore.Remember(_settings, path);
            SettingsStore.Save(AppPaths.Directory, _settings);
            RebuildRecent();
            BuildNav();
            SelectNav("info");
            Status(_post.Summary() + "  " + _post.PuiPath);
            UpdateTitle();
            if (_post.LoadWarnings.Count > 0)
                MessageBox.Show(this, string.Join(Environment.NewLine, _post.LoadWarnings), "Open");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Open");
        }
    }

    void SelectNav(string id)
    {
        _suppressNav = true;
        Walk(Nav, item =>
        {
            if (item.Tag as string == id)
                item.IsSelected = true;
        });
        _suppressNav = false;
        ShowPage(id);
    }

    static void Walk(ItemsControl parent, Action<TreeViewItem> visit)
    {
        foreach (var obj in parent.Items)
        {
            if (obj is not TreeViewItem item)
                continue;
            visit(item);
            Walk(item, visit);
        }
    }

    void New_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscard())
            return;
        var dialog = new NewPostWindow(false) { Owner = this };
        if (!string.IsNullOrWhiteSpace(_settings.LibraryFolder) && Directory.Exists(_settings.LibraryFolder))
            dialog.SetFolder(_settings.LibraryFolder);
        if (dialog.ShowDialog() != true)
            return;
        CreateAndOpen(dialog, null);
    }

    void Template_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscard())
            return;
        var open = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Post projects (*.pui)|*.pui|All files|*.*",
            Title = "Choose a template project"
        };
        if (Directory.Exists(_settings.LibraryFolder))
            open.InitialDirectory = _settings.LibraryFolder;
        if (open.ShowDialog(this) != true)
            return;
        PostSet template;
        try
        {
            template = PostRepository.Load(open.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "New from template");
            return;
        }

        var dialog = new NewPostWindow(true, Path.GetFileNameWithoutExtension(open.FileName) + "_copy") { Owner = this };
        if (dialog.ShowDialog() != true)
            return;
        CreateAndOpen(dialog, template);
    }

    void CreateAndOpen(NewPostWindow dialog, PostSet? template)
    {
        try
        {
            var set = template ?? PostFactory.Create(dialog.Kind, dialog.PostName, dialog.Unit, dialog.Controller, dialog.Description);
            PostRepository.SaveAs(set, dialog.Folder, dialog.PostName, _settings.Author, AppPaths.ProductVersion);
            OpenPath(Path.Combine(dialog.Folder, dialog.PostName + ".pui"));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "New post");
        }
    }

    void Open_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmDiscard())
            return;
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Post projects (*.pui)|*.pui|All files|*.*"
        };
        if (dialog.ShowDialog(this) == true)
            OpenPath(dialog.FileName);
    }

    void Recent_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem item || item.Tag is not string path)
            return;
        if (!File.Exists(path))
        {
            MessageBox.Show(this, "That file is no longer there.", "Open");
            return;
        }

        if (!ConfirmDiscard())
            return;
        OpenPath(path);
    }

    void Save_Click(object sender, RoutedEventArgs e) => Save();

    void SaveAs_Click(object sender, RoutedEventArgs e) => SaveAs();

    void Close_Click(object sender, RoutedEventArgs e)
    {
        if (_post == null)
            return;
        if (!ConfirmDiscard())
            return;
        ClosePost();
    }

    void ClosePost()
    {
        _loadDepth++;
        try
        {
            try
            {
                Grid.CancelEdit(DataGridEditingUnit.Cell);
                Grid.CancelEdit(DataGridEditingUnit.Row);
            }
            catch (InvalidOperationException)
            {
            }

            _post = null;
            _dirty = false;
            _pageTouched = false;
            _momGroups = [];
            _split = null;
            _rows.Clear();
            _splitRows.Clear();
            Grid.ItemsSource = null;
            SplitList.ItemsSource = null;
            InfoDescription.Text = "";
            InfoController.Text = "";
            InfoControllerType.Text = "";
            InfoAxes.Text = "";
            InfoMachine.Text = "";
            InfoDef.Text = "";
            InfoTcl.Text = "";
            InfoHistory.Text = "";
            FilterBox.Text = "";
            FindBox.Text = "";
            SplitFilter.Text = "";
            SplitName.Text = "";
            SplitArgs.Text = "";
            SplitBody.Text = "";
            RawText.Text = "";
            KinPanel.Visibility = Visibility.Collapsed;
        }
        finally
        {
            _loadDepth--;
        }

        BuildNav();
        ShowPage(_page.Length == 0 ? "info" : _page);
        Status("No post open.");
    }

    bool Save()
    {
        if (_post == null)
        {
            MessageBox.Show(this, "Open or create a post first.", "Save");
            return false;
        }

        if (string.IsNullOrWhiteSpace(_post.PuiPath))
            return SaveAs();

        try
        {
            CommitPage();
            PostRepository.Save(_post, _settings.Author, AppPaths.ProductVersion);
            _dirty = false;
            UpdateTitle();
            Status("Saved " + _post.PuiPath);
            if (_page == "info")
                ShowPage("info");
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Save");
            return false;
        }
    }

    bool SaveAs()
    {
        if (_post == null)
        {
            MessageBox.Show(this, "Open or create a post first.", "Save As");
            return false;
        }

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "Post projects (*.pui)|*.pui",
            FileName = _post.BaseName + ".pui",
            AddExtension = true,
            DefaultExt = ".pui"
        };
        if (dialog.ShowDialog(this) != true)
            return false;

        try
        {
            CommitPage();
            var directory = Path.GetDirectoryName(dialog.FileName)!;
            var name = Path.GetFileNameWithoutExtension(dialog.FileName);
            PostRepository.SaveAs(_post, directory, name, _settings.Author, AppPaths.ProductVersion);
            _dirty = false;
            SettingsStore.Remember(_settings, _post.PuiPath!);
            SettingsStore.Save(AppPaths.Directory, _settings);
            RebuildRecent();
            UpdateTitle();
            Status("Saved " + _post.PuiPath);
            if (_page == "info")
                ShowPage("info");
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Save As");
            return false;
        }
    }

    void Validate_Click(object sender, RoutedEventArgs e)
    {
        if (_post == null)
            return;
        CommitPage();
        var issues = PostValidator.Check(_post);
        MessageBox.Show(this, issues.Count == 0 ? "No problems found." : string.Join(Environment.NewLine, issues), "Validate");
    }

    void Mom_Click(object sender, RoutedEventArgs e) => new MomBrowserWindow { Owner = this }.Show();

    void Options_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OptionsWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;
        _settings.Author = dialog.Author;
        _settings.LibraryFolder = dialog.Library;
        SettingsStore.Save(AppPaths.Directory, _settings);
        Status("Options saved next to the program.");
    }

    void About_Click(object sender, RoutedEventArgs e) => new AboutWindow { Owner = this }.ShowDialog();

    void Exit_Click(object sender, RoutedEventArgs e) => Close();

    void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!ConfirmDiscard())
            e.Cancel = true;
    }

    void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.S)
        {
            SaveAs();
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers != ModifierKeys.Control)
            return;
        if (e.Key == Key.N)
        {
            New_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.O)
        {
            Open_Click(sender, e);
            e.Handled = true;
        }
        else if (e.Key == Key.S)
        {
            Save();
            e.Handled = true;
        }
        else if (e.Key == Key.W)
        {
            Close_Click(sender, e);
            e.Handled = true;
        }
    }

    void Window_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files)
            return;
        var path = files.FirstOrDefault(file => file.EndsWith(".pui", StringComparison.OrdinalIgnoreCase));
        if (path == null || !ConfirmDiscard())
            return;
        OpenPath(path);
    }

    void Nav_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (_suppressNav || e.NewValue is not TreeViewItem item || item.Tag is not string id || id == _page)
            return;
        CommitPage();
        ShowPage(id);
    }

    void FindBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;
        if (TablePanel.Visibility == Visibility.Visible)
            FilterBox.Text = FindBox.Text;
        else if (SplitPanel.Visibility == Visibility.Visible)
            SplitFilter.Text = FindBox.Text;
        else if (RawText.Visibility == Visibility.Visible)
            FindInRaw();
    }

    void FindInRaw()
    {
        var query = FindBox.Text;
        if (query.Length == 0)
            return;
        var start = RawText.SelectionStart + RawText.SelectionLength;
        var index = RawText.Text.IndexOf(query, start, StringComparison.OrdinalIgnoreCase);
        if (index < 0 && start > 0)
            index = RawText.Text.IndexOf(query, 0, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
            return;
        RawText.Focus();
        RawText.Select(index, query.Length);
    }

    void MarkEdited(object sender, TextChangedEventArgs e)
    {
        if (Loading)
            return;
        MarkDirty();
    }

    void MarkEdited(object sender, RoutedEventArgs e)
    {
        if (Loading)
            return;
        MarkDirty();
    }

    void MarkDirty()
    {
        _pageTouched = true;
        _dirty = true;
        UpdateTitle();
        if (KinPanel.Visibility == Visibility.Visible)
            RefreshMachineDisplay();
    }
}
