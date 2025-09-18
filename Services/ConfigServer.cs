using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace sdbui.Services;

public class ConfigServer
{
    private static IConfigurationRoot _configuration;
        private static string _configFilePath;
        private static Dictionary<string, object> _inMemoryConfig = new Dictionary<string, object>();

        /// <summary>
        /// 初始化配置系统
        /// </summary>
        /// <param name="configFileName">配置文件名称（默认：appsettings.json）</param>
        /// <param name="optional">是否可选（文件不存在是否抛出异常）</param>
        /// <param name="reloadOnChange">是否监听文件变化自动重载</param>
        public static void Initialize(string configFileName = "appsettings.json", bool optional = false, bool reloadOnChange = true)
        {
            try
            {
                // 确定配置文件路径
                _configFilePath = Path.Combine(AppContext.BaseDirectory, configFileName);
                
                // 如果配置文件不存在且不是可选的，则创建默认文件
                if (!File.Exists(_configFilePath) && !optional)
                {
                    CreateDefaultConfigFile(_configFilePath);
                }

                // 构建配置
                _configuration = new ConfigurationBuilder()
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile(configFileName, optional: optional, reloadOnChange: reloadOnChange)
                    .Build();

                // 加载现有配置到内存字典
                LoadConfigToMemory();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"配置初始化失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 获取字符串配置值
        /// </summary>
        public static string GetString(string key, string defaultValue = null)
        {
            if (_inMemoryConfig.TryGetValue(key, out var value))
            {
                return value?.ToString();
            }

            var configValue = _configuration?[key];
            return configValue ?? defaultValue;
        }

        /// <summary>
        /// 获取整数配置值
        /// </summary>
        public static int GetInt(string key, int defaultValue = 0)
        {
            var value = GetString(key);
            if (int.TryParse(value, out int result))
            {
                return result;
            }
            return defaultValue;
        }

        /// <summary>
        /// 获取布尔配置值
        /// </summary>
        public static bool GetBool(string key, bool defaultValue = false)
        {
            var value = GetString(key);
            if (bool.TryParse(value, out bool result))
            {
                return result;
            }
            return defaultValue;
        }

        /// <summary>
        /// 获取配置节（用于复杂对象）
        /// </summary>
        public static IConfigurationSection GetSection(string key)
        {
            return _configuration?.GetSection(key);
        }

        /// <summary>
        /// 绑定配置到对象
        /// </summary>
        public static T? Get<T>(string key = null) where T : new()
        {
            if (string.IsNullOrEmpty(key))
            {
                return _configuration.Get<T>();
            }
            else
            {
                return _configuration.GetSection(key).Get<T>();
            }
        }

        /// <summary>
        /// 设置配置值（内存中）
        /// </summary>
        public static void Set(string key, object value)
        {
            _inMemoryConfig[key] = value;
        }

        /// <summary>
        /// 保存配置到文件
        /// </summary>
        public static void Save()
        {
            try
            {
                // 读取现有配置文件
                Dictionary<string, object> configDict;
                if (File.Exists(_configFilePath))
                {
                    var json = File.ReadAllText(_configFilePath);
                    configDict = JsonSerializer.Deserialize<Dictionary<string, object>>(json) ?? new Dictionary<string, object>();
                }
                else
                {
                    configDict = new Dictionary<string, object>();
                }

                // 更新内存中的配置值
                foreach (var kvp in _inMemoryConfig)
                {
                    UpdateNestedKey(configDict, kvp.Key, kvp.Value);
                }

                // 保存到文件
                var options = new JsonSerializerOptions { 
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping  
                };
                var newJson = JsonSerializer.Serialize(configDict, options);
                File.WriteAllText(_configFilePath, newJson);

                // 清空内存配置
                _inMemoryConfig.Clear();

                // 重新加载配置
                Reload();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"配置保存失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 重新加载配置文件
        /// </summary>
        public static void Reload()
        {
            if (_configuration != null)
            {
                _configuration.Reload();
                LoadConfigToMemory();
            }
        }

        #region 私有方法

        private static void CreateDefaultConfigFile(string filePath)
        {
            var defaultConfig = new
            {
                
            };

            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(defaultConfig, options);
            File.WriteAllText(filePath, json);
        }

        private static void LoadConfigToMemory()
        {
            _inMemoryConfig.Clear();
            if (_configuration != null)
            {
                foreach (var child in _configuration.GetChildren())
                {
                    FlattenConfiguration(child, string.Empty);
                }
            }
        }

        private static void FlattenConfiguration(IConfigurationSection section, string parentPath)
        {
            var path = string.IsNullOrEmpty(parentPath) ? section.Key : $"{parentPath}:{section.Key}";

            if (section.Value != null)
            {
                _inMemoryConfig[path] = section.Value;
            }

            foreach (var child in section.GetChildren())
            {
                FlattenConfiguration(child, path);
            }
        }

        private  static void UpdateNestedKey(Dictionary<string, object> dict, string key, object value)
        {
            // 1. 按冒号分割键
            string[] parts = key.Split(':');
    
            // 2. 将当前操作的字典指针指向根字典
            var currentDict = dict;

            // 3. 遍历除最后一个部分外的所有部分（这些都是路径）
            for (int i = 0; i < parts.Length - 1; i++)
            {
                string part = parts[i];

                // 检查当前层级是否存在这个键
                if (currentDict.TryGetValue(part, out object existingValue))
                {
                    // 如果存在，但它不是一个字典，这是一个冲突。
                    // 例如，你试图设置 "App:Name:Version"，但 "App:Name" 已经是一个字符串值了。
                    if (existingValue is not Dictionary<string, object> nestedDict)
                    {
                        throw new InvalidOperationException($"配置路径冲突：键 '{part}' 已经存在一个非字典类型的值。");
                    }
                    // 如果它是一个字典，就将指针移到下一层
                    currentDict = nestedDict;
                }
                else
                {
                    // 如果不存在，就创建一个新的字典作为下一层
                    var newDict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                    currentDict[part] = newDict;
                    // 将指针移到这个新创建的字典
                    currentDict = newDict;
                }
            }

            // 4. 获取最后一个部分，这是我们要设置值的最终键
            string finalKey = parts[parts.Length - 1];
    
            // 5. 在当前（最深层）的字典中设置最终的值
            currentDict[finalKey] = value;
        }

        #endregion
}