using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using System;
using System.Diagnostics;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;

// 引入我们安装的数据库驱动的命名空间
using MySqlConnector;
using sdbui.Messages;
using sdbui.Models;
using sdbui.Services;
using sdbui.ViewModels;
using StackExchange.Redis;
using TDengine.Data.Client;
using TDengine.Driver;

namespace AvaloniaMenuApp.ViewModels;

public partial class NewConnectionViewModel : ViewModelBase
{
    
    private readonly IServiceProvider _serviceProvider;
    
    [ObservableProperty]
    private string _connectionName = "我的连接";

    [ObservableProperty]
    private string _host = "127.0.0.1";

    [ObservableProperty]
    private int _port = 3306;

    [ObservableProperty]
    private string _userName = "root";

    [ObservableProperty]
    private string _password = "";

    [ObservableProperty]
    private string? _selectedDatabaseType;
    
    public ObservableCollection<string> DatabaseTypes { get; }

    // 用于在UI上显示“正在测试...”状态的属性
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TestConnectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private bool _isTesting;

    public NewConnectionViewModel(IServiceProvider serviceProvider)
    {
        DatabaseTypes = new ObservableCollection<string>
        {
            "MySQL",
            "Sqlite",
            "Redis",
            "TDengine"
        };
        SelectedDatabaseType = DatabaseTypes[0];
        _serviceProvider = serviceProvider;
    }
    
    // CanExecute 会在 IsTesting 变为 true 时返回 false，从而禁用按钮
    private bool CanTestConnection() => !IsTesting;

    [RelayCommand(CanExecute = nameof(CanTestConnection))]
    private async Task TestConnection()
    {
        if (IsTesting) return;

        IsTesting = true;
        string resultMessage;
        string title = "连接测试";
        Icon icon = Icon.Info; // 默认图标

        try
        {
            resultMessage = SelectedDatabaseType switch
            {
                "MySQL" => await TestMySqlConnectionAsync(),
                "Redis" => await TestRedisConnectionAsync(),
                "TDengine" => await TestTDengineConnectionAsync(),
                _ => $"不支持的数据库类型: {SelectedDatabaseType}"
            };
            
            // 根据结果设置图标
            icon = resultMessage.Contains("成功") ? Icon.Success : Icon.Error;
        }
        catch (Exception ex)
        {
            resultMessage = $"发生未知错误: {ex.Message}";
            icon = Icon.Error;
            Debug.WriteLine(ex); // 在调试输出中打印完整异常
        }
        finally
        {
            IsTesting = false;
        }

        var resultBox = MessageBoxManager.GetMessageBoxStandard(title, resultMessage, ButtonEnum.Ok, icon);
        await resultBox.ShowAsync();
    }

    private async Task<string> TestMySqlConnectionAsync()
    {
        try
        {
            var builder = new MySqlConnectionStringBuilder
            {
                Server = this.Host,
                Port = (uint)this.Port,
                UserID = this.UserName,
                Password = this.Password,
                // 设置一个短的连接超时时间，避免长时间等待
                ConnectionTimeout = 5 
            };

            await using var connection = new MySqlConnection(builder.ConnectionString);
            await connection.OpenAsync();
            
            return connection.State == System.Data.ConnectionState.Open 
                ? $"MySQL 连接成功！\n服务器版本: {connection.ServerVersion}" 
                : "MySQL 连接失败：未知状态。";
        }
        catch (MySqlException ex)
        {
            return $"MySQL 连接失败: {ex.Message}";
        }
        catch (Exception ex)
        {
            return $"连接失败: {ex.Message}";
        }
    }

    private async Task<string> TestRedisConnectionAsync()
    {
        try
        {
            var options = new ConfigurationOptions
            {
                EndPoints = { { this.Host, this.Port } },
                Password = string.IsNullOrEmpty(this.Password) ? null : this.Password,
                ConnectTimeout = 5000 // 5秒超时
            };

            var redis = await ConnectionMultiplexer.ConnectAsync(options);
            if (redis.IsConnected)
            {
                // PING 命令是测试Redis连接的最佳方式
                var database = redis.GetDatabase();
                var pingResult = await database.PingAsync();
                redis.Close(); // 测试完立即关闭
                return $"Redis 连接成功！\nPING 耗时: {pingResult.TotalMilliseconds:F2} ms";
            }
            return "Redis 连接失败：未能建立连接。";
        }
        catch (RedisConnectionException ex)
        {
            return $"Redis 连接失败: {ex.Message}";
        }
        catch (Exception ex)
        {
            return $"连接失败: {ex.Message}";
        }
    }

    private async Task<string> TestTDengineConnectionAsync()
    {
        // TDengine 驱动目前主要是同步API，我们在一个后台线程中运行它以避免UI阻塞
        return await Task.Run(() =>
        {
            try
            {
                var builder = new TDengineConnectionStringBuilder($"host={Host};port={Port};username={UserName};password={Password};protocol=Native");

                using var connection = new TDengineConnection(builder.ConnectionString);
                connection.Open();
                
                // 执行一个简单的查询来验证连接
                using var cmd = connection.CreateCommand();
                cmd.CommandText = "SHOW DATABASES;";
                using var reader = cmd.ExecuteReader();

                return connection.State == System.Data.ConnectionState.Open
                    ? $"TDengine 连接成功！\n服务器版本: {connection.ServerVersion}"
                    : "TDengine 连接失败：未知状态。";
            }
            catch (TDengineError ex)
            {
                return $"TDengine 连接失败: {ex.Message}";
            }
            catch (Exception ex)
            {
                return $"连接失败: {ex.Message}";
            }
        });
    }
    
    // 当 IsTesting 变为 true 时，SaveCommand 也会被禁用
    private bool CanSave() => !IsTesting;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save(Window window)
    {
        var dbConnection = new DbConnection();
        dbConnection.UserName = UserName;
        dbConnection.Password = Password;
        dbConnection.Host = Host;
        dbConnection.Name = ConnectionName;
        dbConnection.DbType = SelectedDatabaseType;

        var dbService = _serviceProvider.GetRequiredService<SqliteDataService<DbConnection>>();
        dbService.Insert(dbConnection);
        WeakReferenceMessenger.Default.Send(new ConnectionSavedMessage());
        Console.WriteLine("配置已保存！");
        window.Close();
    }

    [RelayCommand]
    private void Cancel(Window window)
    {
        if (!IsTesting) // 正在测试时不允许取消
        {
            window.Close();
        }
    }
}