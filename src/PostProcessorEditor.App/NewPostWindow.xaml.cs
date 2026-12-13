namespace PostProcessorEditor;

public partial class NewPostWindow : Window
{
    public string PostName => NameBox.Text.Trim();
    public string Folder => FolderBox.Text.Trim();
    public PostFactory.Kind Kind => KindBox.SelectedItem is KindItem item ? item.Kind : PostFactory.Kind.Mill3;
    public string Unit => (UnitBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "MM";
    public string Controller => ControllerBox.Text.Trim();
    public string Description => DescriptionBox.Text.Trim();

    public void SetFolder(string folder) => FolderBox.Text = folder;

    public NewPostWindow(bool fromTemplate, string? suggestedName = null)
    {
        InitializeComponent();
        foreach (var kind in PostFactory.Kinds)
            KindBox.Items.Add(new KindItem(kind.Kind, kind.Label));
        KindBox.SelectedIndex = 0;
        FolderBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (!string.IsNullOrWhiteSpace(suggestedName))
            NameBox.Text = suggestedName;
        if (!fromTemplate)
            return;
        Title = "New post from template";
        KindPanel.Visibility = Visibility.Collapsed;
        UnitPanel.Visibility = Visibility.Collapsed;
        DescriptionLabel.Visibility = Visibility.Collapsed;
        DescriptionBox.Visibility = Visibility.Collapsed;
    }

    void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog { InitialDirectory = FolderBox.Text };
        if (dialog.ShowDialog(this) == true)
            FolderBox.Text = dialog.FolderName;
    }

    void Create_Click(object sender, RoutedEventArgs e)
    {
        if (PostName.Length == 0 || PostName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            MessageBox.Show(this, "Enter a file name for the post.", "New post");
            return;
        }

        if (!System.IO.Directory.Exists(Folder))
        {
            MessageBox.Show(this, "Choose a folder that exists.", "New post");
            return;
        }

        DialogResult = true;
    }

    sealed class KindItem(PostFactory.Kind kind, string label)
    {
        public PostFactory.Kind Kind { get; } = kind;
        public override string ToString() => label;
    }
}
