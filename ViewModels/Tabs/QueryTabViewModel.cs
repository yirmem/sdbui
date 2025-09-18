using CommunityToolkit.Mvvm.Input;
using sdbui.ViewModels.Nodes;

namespace sdbui.ViewModels.Tabs;

public class QueryTabViewModel: TabViewModelBase
{
    public ConnectionNodeViewModel Connection { get; }

    public QueryTabViewModel(ConnectionNodeViewModel connection, IRelayCommand<TabViewModelBase> closeTabCommand)
        : base($"{connection.Name} - 查询", closeTabCommand)
    {
        Connection = connection;
    }
}