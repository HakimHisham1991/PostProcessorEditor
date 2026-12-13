namespace PostProcessorEditor;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "PostProcessorEditor", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }
}
