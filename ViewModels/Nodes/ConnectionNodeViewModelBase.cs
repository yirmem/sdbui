using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using sdbui.Models;

namespace sdbui.ViewModels.Nodes;

public abstract partial class ConnectionNodeViewModelBase : ViewModelBase
{
    private readonly IServiceProvider _serviceProvider;
    
    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private bool _isExpanded;

    // 添加这个属性！
    public virtual bool IsConnectionNode => false;

    public ObservableCollection<DbConnection> Children { get; set; } = new();

    protected ConnectionNodeViewModelBase(IServiceProvider serviceProvider){
        _serviceProvider = serviceProvider;
    }
    
    protected ConnectionNodeViewModelBase(string name,IServiceProvider serviceProvider){
        _name = name;
        _serviceProvider = serviceProvider;
    }
}