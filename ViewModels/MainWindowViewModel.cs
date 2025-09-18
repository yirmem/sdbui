using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using AvaloniaMenuApp.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using sdbui.Views;

namespace sdbui.ViewModels;

public partial class MainWindowViewModel : ViewModelBase, IRecipient<OpenNewTabMessage>
{
    private readonly IServiceProvider _serviceProvider;

    [ObservableProperty] private ConnectionsViewModel _connectionsPane;
    public MainContentViewModel ContentPane { get; }
    
    public MainWindowViewModel(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        ConnectionsPane = _serviceProvider.GetRequiredService<ConnectionsViewModel>();
        ContentPane = new MainContentViewModel();
        // 注册以接收消息
        WeakReferenceMessenger.Default.Register<OpenNewTabMessage>(this);
        
    }
    
    // 实现消息接收接口的方法
    public void Receive(OpenNewTabMessage message)
    {
        if (message.Payload is Nodes.ConnectionNodeViewModel connection)
        {
            // 当接收到消息时，调用 ContentPane 的方法来打开标签
            ContentPane.OpenNewQueryTab(connection);
        }
    }
    
    [RelayCommand]
    private async Task OpenNewConnection(Window owner)
    {
        var vm = _serviceProvider.GetRequiredService<NewConnectionViewModel>();
        var window = new NewConnectionWindow
        {
            DataContext = vm
        };
        // 使用传递进来的 owner 作为父窗口
        await window.ShowDialog(owner);
    }
    
    [RelayCommand]
    private async Task OpenAbout(Window owner)
    {
        var vm = new AboutViewModel();
        var window = new AboutWindow
        {
            DataContext = vm
        };
        await window.ShowDialog(owner);
    }
    
    [RelayCommand]
    private async Task OpenNewConnectionDialog(Window owner)
    {
        await ConnectionsPane.AddNewConnectionCommand.ExecuteAsync(owner);
    }
}
