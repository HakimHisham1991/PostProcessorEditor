namespace PostProcessorEditor;

public partial class MomBrowserWindow : Window
{
    readonly List<MomCatalog.Entry> _rows = [];

    public MomBrowserWindow()
    {
        InitializeComponent();
        _rows.AddRange(MomCatalog.BuiltIns);
        ApplyFilter();
    }

    void Load_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "CSV files (*.csv;*.txt)|*.csv;*.txt|All files|*.*"
        };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            _rows.Clear();
            _rows.AddRange(MomCatalog.ReadCsv(File.ReadAllText(dialog.FileName)));
            ApplyFilter();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "MOM variables");
        }
    }

    void Filter_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    void ApplyFilter()
    {
        var query = FilterBox.Text.Trim();
        Grid.ItemsSource = query.Length == 0
            ? _rows
            : _rows.Where(row => row.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || row.Description.Contains(query, StringComparison.OrdinalIgnoreCase) || row.Group.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
    }
}
