namespace PostProcessorEditor;

public partial class OptionsWindow : Window
{
    public string Author => AuthorBox.Text.Trim();
    public string Library => LibraryBox.Text.Trim();

    public OptionsWindow(SettingsStore.Model settings)
    {
        InitializeComponent();
        AuthorBox.Text = settings.Author;
        LibraryBox.Text = settings.LibraryFolder;
    }

    void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog();
        if (Directory.Exists(LibraryBox.Text))
            dialog.InitialDirectory = LibraryBox.Text;
        if (dialog.ShowDialog(this) == true)
            LibraryBox.Text = dialog.FolderName;
    }

    void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;
}
