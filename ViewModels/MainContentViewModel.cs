using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using sdbui.ViewModels.Nodes;
using sdbui.ViewModels.Tabs;

namespace sdbui.ViewModels;

public partial class MainContentViewModel: ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<TabViewModelBase> _openTabs;

    [ObservableProperty]
    private TabViewModelBase? _selectedTab;
    
    public IRelayCommand<TabViewModelBase> CloseTabCommand { get; }
    
    public MainContentViewModel()
    {
        CloseTabCommand = new RelayCommand<TabViewModelBase>(CloseTab);
        
        OpenTabs = new ObservableCollection<TabViewModelBase>
        {
            new WelcomeTabViewModel(CloseTabCommand)
        };
        SelectedTab = OpenTabs[0];
    }
    
    private void CloseTab(TabViewModelBase? tab)
    {
        if (tab != null)
        {
            OpenTabs.Remove(tab);
        }
    }
    
    // 公开一个方法来处理打开新标签的请求
    public void OpenNewQueryTab(ConnectionNodeViewModel connection)
    {
        var newTab = new QueryTabViewModel(connection, CloseTabCommand);
        OpenTabs.Add(newTab);
        SelectedTab = newTab;
    }
}