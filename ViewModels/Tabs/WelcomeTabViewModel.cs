using CommunityToolkit.Mvvm.Input;

namespace sdbui.ViewModels.Tabs;

public class WelcomeTabViewModel: TabViewModelBase
{
    public WelcomeTabViewModel(IRelayCommand<TabViewModelBase> closeTabCommand) 
        : base("欢迎", closeTabCommand)
    {
    }
}