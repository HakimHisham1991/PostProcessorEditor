namespace PostProcessorEditor;

public static class SettingsStore
{
    public sealed class Model
    {
        public List<string> Recent { get; set; } = [];
        public string Backup { get; set; } = "One";
        public string Author { get; set; } = "";
        public string LibraryFolder { get; set; } = "";
    }

    public static string FilePath(string directory) => Path.Combine(directory, "PostProcessorEditor.settings.json");

    public static Model Load(string directory)
    {
        var path = FilePath(directory);
        if (!File.Exists(path))
            return new Model();
        try
        {
            var model = System.Text.Json.JsonSerializer.Deserialize<Model>(File.ReadAllText(path));
            return model ?? new Model();
        }
        catch (System.Text.Json.JsonException)
        {
            return new Model();
        }
    }

    public static void Save(string directory, Model model)
    {
        Directory.CreateDirectory(directory);
        var json = System.Text.Json.JsonSerializer.Serialize(model, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(FilePath(directory), json);
    }

    public static void Remember(Model model, string path)
    {
        var full = Path.GetFullPath(path);
        model.Recent.RemoveAll(item => item.Equals(full, StringComparison.OrdinalIgnoreCase));
        model.Recent.Insert(0, full);
        if (model.Recent.Count > 15)
            model.Recent.RemoveRange(15, model.Recent.Count - 15);
    }
}
