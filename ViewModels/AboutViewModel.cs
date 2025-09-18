namespace sdbui.ViewModels;

public class AboutViewModel : ViewModelBase
{
    public string AppName => "SdbUI";
    public string Version => "版本 1.0.0";
    public string Author => "Is Me";
    public string Description => "数据库连接工具\n Avalonia";
}