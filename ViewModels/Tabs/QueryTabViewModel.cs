using CommunityToolkit.Mvvm.Input;
using sdbui.Models;

namespace sdbui.ViewModels.Tabs;

public class QueryTabViewModel: TabViewModelBase
{
    public DbConnection Connection { get; }

    public QueryTabViewModel(DbConnection connection, IRelayCommand<TabViewModelBase> closeTabCommand)
        : base($"{connection.Name} - 查询", closeTabCommand)
    {
        Connection = connection;
    }
}