using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using AvaloniaMenuApp.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using sdbui.Messages;
using sdbui.Models;
using sdbui.Services;
using sdbui.Views;

namespace sdbui.ViewModels;

public sealed record OpenNewTabMessage(object Payload);
public partial class ConnectionsViewModel: ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<DbConnection> _connections;
    
    private readonly IServiceProvider _serviceProvider;

    public ConnectionsViewModel(IServiceProvider serviceProvider)
    {
        Connections = new ObservableCollection<DbConnection>();
        _serviceProvider = serviceProvider;
        initData();
        WeakReferenceMessenger.Default.Register<ConnectionSavedMessage>(this, (recipient, message) =>
        {
            // 这是收到消息后要执行的代码
            initData();
        });
    }

    [RelayCommand]
    private async Task AddNewConnection(Window owner)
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
    private void AddNewGroup()
    {
    }
    
    [RelayCommand]
    public void NewQuery(DbConnection connection)
    {
        // 不再直接操作标签页集合，而是发送一个消息
        // MainWindowViewModel 将会监听这个消息并让 MainContentViewModel 打开新标签
        WeakReferenceMessenger.Default.Send(new OpenNewTabMessage(connection));
    }

    private void initData()
    {
        Connections.Clear();
        var sqliteDataService = _serviceProvider.GetRequiredService<SqliteDataService<DbConnection>>();
        var connectionNodeViewModel = new DbConnection();
        connectionNodeViewModel.Name = "mysql";

        var dbConnections = sqliteDataService.List();
        foreach (var dbConnection in dbConnections)
        {
            connectionNodeViewModel.Children.Add(dbConnection);
        }
        Connections.Add(connectionNodeViewModel);
    }
    
    [RelayCommand]
    private void EditConnection(DbConnection connectionToEdit)
    {
        if (connectionToEdit == null) return;

        Console.WriteLine($"准备编辑连接: {connectionToEdit.Name} (ID: {connectionToEdit.Id})");

        // 在这里，你会打开一个编辑窗口
        // 并且将 connectionToEdit 对象传递给编辑窗口的 ViewModel
        
        // 示例：
        // var editVM = _serviceProvider.GetRequiredService<EditConnectionViewModel>();
        // editVM.LoadConnection(connectionToEdit);
        // var editWindow = new EditConnectionWindow { DataContext = editVM };
        // editWindow.ShowDialog(...);
    }

    [RelayCommand]
    private void DeleteConnection(DbConnection connectionToDelete)
    {
        if (connectionToDelete == null) return;

        Console.WriteLine($"准备删除连接: {connectionToDelete.Name} (ID: {connectionToDelete.Id})");

        // 1. 从数据库删除
        var dbService = _serviceProvider.GetRequiredService<SqliteDataService<DbConnection>>();
        dbService.Delete(connectionToDelete.Id);

    }
    
    
    [RelayCommand]
    private void Refresh()
    {
        initData();
    }
    
}