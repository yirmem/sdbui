using System;

namespace sdbui.ViewModels.Nodes;

public class ConnectionNodeViewModel : ConnectionNodeViewModelBase
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    
    // 重写这个属性，返回 true
    public override bool IsConnectionNode => true;

    public ConnectionNodeViewModel(IServiceProvider serviceProvider) : base(serviceProvider)
    {
        IsExpanded = false; 
    }
    
    public ConnectionNodeViewModel(string name,IServiceProvider serviceProvider) : base(name,serviceProvider)
    {
        IsExpanded = false; 
    }
}