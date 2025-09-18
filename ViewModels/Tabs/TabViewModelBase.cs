using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace sdbui.ViewModels.Tabs;

public partial class TabViewModelBase: ViewModelBase
{
    [ObservableProperty]
    private string _title;

    // 这个命令将由 MainWindowViewModel 提供
    public IRelayCommand<TabViewModelBase> CloseTabCommand { get; }

    protected TabViewModelBase(string title, IRelayCommand<TabViewModelBase> closeTabCommand)
    {
        _title = title;
        CloseTabCommand = closeTabCommand;
    }
}