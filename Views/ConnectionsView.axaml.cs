using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace sdbui.Views;

public partial class ConnectionsView : UserControl
{
    public ConnectionsView()
    {
        InitializeComponent();
        this.DataContextChanged += (sender, args) =>
        {
            // 在这里设置一个断点
        };
    }
}