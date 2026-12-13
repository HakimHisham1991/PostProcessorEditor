namespace PostProcessorEditor;

public static class AppPaths
{
    public static string Directory
    {
        get
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(path))
            {
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                    return directory;
            }

            return AppContext.BaseDirectory;
        }
    }

    public static string ProductVersion
    {
        get
        {
            var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            return version == null ? "1.0.0" : version.Major + "." + version.Minor + "." + version.Build;
        }
    }
}
