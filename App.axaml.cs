using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using AvaloniaMenuApp.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using sdbui.Models;
using sdbui.Services;
using sdbui.ViewModels;
using sdbui.Views;
using System;
using sdbui.ViewModels.Nodes;

namespace sdbui;

public partial class App : Application
{
    public IServiceProvider ServiceProvider { get; private set; }
    
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        ConfigureServices();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Avoid duplicate validations from both Avalonia and the CommunityToolkit. 
            // More info: https://docs.avaloniaui.net/docs/guides/development-guides/data-validation#manage-validationplugins
            DisableAvaloniaDataAnnotationValidation();
            desktop.MainWindow = new MainWindow
            {
                DataContext = ServiceProvider.GetRequiredService<MainWindowViewModel>()
            };
        }
        base.OnFrameworkInitializationCompleted();
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        // Get an array of plugins to remove
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        // remove each entry found
        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
    
    private void ConfigureServices()
    {
        var services = new ServiceCollection();

        // 3. 注册你的服务
        // AddSingleton 意味着在整个应用的生命周期中，只会有一个 SqliteDataService<ConnectionProfile> 实例
        services.AddSingleton(new SqliteDataService<DbConnection>("app.db"));
        
        // 如果你有其他服务，也在这里注册
        // services.AddSingleton<ISomeOtherService, SomeOtherService>();

        // 4. 注册你的 ViewModels
        // AddTransient 意味着每次请求时都会创建一个新的 ViewModel 实例
        services.AddTransient<MainWindowViewModel>();
        services.AddTransient<NewConnectionViewModel>(); 
        services.AddTransient<ConnectionsViewModel>(); 
        services.AddTransient<ConnectionNodeViewModel>(); 
        
        // ... 注册所有其他的 ViewModel

        ServiceProvider = services.BuildServiceProvider();
    }
}