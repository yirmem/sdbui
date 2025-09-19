using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;

namespace sdbui.Services;

public class SqliteDataService<T> where T : new()
{
        private readonly string _connectionString;
        private readonly string _tableName;
        private readonly PropertyInfo[] _properties;
        private readonly PropertyInfo _primaryKeyProperty;

        /// <summary>
        /// 初始化一个新的数据服务实例。
        /// </summary>
        /// <param name="databaseFileName">数据库文件名，例如 "app.db"</param>
        public SqliteDataService(string databaseFileName = "app.db")
        {
            var dbPath = Path.Combine(AppContext.BaseDirectory, databaseFileName);
            _connectionString = $"Data Source={dbPath}";
            _tableName = typeof(T).Name + "s"; // 例如，ConnectionProfile -> ConnectionProfiles
            _properties = typeof(T).GetProperties().Where(p => p.GetCustomAttribute<NotMappedAttribute>() == null).ToArray();;
            
            // 约定：使用名为 Id 或带有 [Key] 特性的属性作为主键
            _primaryKeyProperty = _properties.FirstOrDefault(p => 
                p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase) || 
                p.GetCustomAttribute<KeyAttribute>() != null);

            if (_primaryKeyProperty == null)
            {
                throw new InvalidOperationException($"类型 '{typeof(T).Name}' 必须包含一个名为 'Id' 或标记了 [Key] 特性的主键属性。");
            }

            // 初始化时检查并创建表
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = new SqliteConnection(_connectionString);
            connection.Open();

            var sb = new StringBuilder();
            sb.Append($"CREATE TABLE IF NOT EXISTS {_tableName} (");

            foreach (var prop in _properties)
            {
                var columnName = prop.Name;
                var columnType = GetSqliteType(prop); // 传递整个 PropertyInfo
                sb.Append($"{columnName} {columnType}");

                if (prop == _primaryKeyProperty)
                {
                    sb.Append(" PRIMARY KEY");
                    // 检查是否有自增特性
                    var dbGeneratedAttr = prop.GetCustomAttribute<DatabaseGeneratedAttribute>();
                    if (dbGeneratedAttr?.DatabaseGeneratedOption == DatabaseGeneratedOption.Identity)
                    {
                        // SQLite 的自增语法
                        sb.Append(" AUTOINCREMENT");
                    }
                }
                
                // 检查是否有 [Required] 特性
                if (prop.GetCustomAttribute<RequiredAttribute>() != null)
                {
                    sb.Append(" NOT NULL");
                }

                sb.Append(", ");
            }

            sb.Length -= 2; // 移除最后的 ", "
            sb.Append(");");

            connection.Execute(sb.ToString());
        }

        public int Insert(T item)
        {
            // 过滤掉自增的主键
            var insertProperties = _properties.Where(p => p.GetCustomAttribute<DatabaseGeneratedAttribute>()?.DatabaseGeneratedOption != DatabaseGeneratedOption.Identity).ToArray();

            var columns = string.Join(", ", insertProperties.Select(p => p.Name));
            var values = string.Join(", ", insertProperties.Select(p => "@" + p.Name));
            var sql = $"INSERT INTO {_tableName} ({columns}) VALUES ({values});";
            
            using var connection = new SqliteConnection(_connectionString);
            return connection.Execute(sql, item);
        }

        // 修改 GetSqliteType 方法以接收 PropertyInfo
        private string GetSqliteType(PropertyInfo prop)
        {
            var type = prop.PropertyType;
            type = Nullable.GetUnderlyingType(type) ?? type;

            if (type == typeof(int) || type == typeof(long) || type == typeof(bool))
                return "INTEGER";
            if (type == typeof(float) || type == typeof(double) || type == typeof(decimal))
                return "REAL";
            if (type == typeof(DateTime) || type == typeof(Guid))
                return "TEXT";
            
            if (type == typeof(string))
            {
                // 检查 [MaxLength] 特性
                var maxLengthAttr = prop.GetCustomAttribute<MaxLengthAttribute>();
                if (maxLengthAttr != null)
                {
                    // 虽然 SQLite 的 TEXT 类型没有硬性长度限制，但可以在应用层使用这个信息
                    // 并且生成 VARCHAR(N) 在其他数据库中是兼容的
                    return $"VARCHAR({maxLengthAttr.Length})";
                }
                return "TEXT";
            }

            return "TEXT";
        }
        

        /// <summary>
        /// 更新一条现有记录。
        /// </summary>
        /// <param name="item">要更新的对象，主键必须有值</param>
        /// <returns>受影响的行数 (通常是 1)</returns>
        public int Update(T item)
        {
            var setClauses = string.Join(", ", _properties
                .Where(p => p != _primaryKeyProperty)
                .Select(p => $"{p.Name} = @{p.Name}"));
            var sql = $"UPDATE {_tableName} SET {setClauses} WHERE {_primaryKeyProperty.Name} = @{_primaryKeyProperty.Name};";
            
            using var connection = new SqliteConnection(_connectionString);
            return connection.Execute(sql, item);
        }

        /// <summary>
        /// 删除一条记录。
        /// </summary>
        /// <param name="id">要删除记录的主键 ID</param>
        /// <returns>受影响的行数 (通常是 1)</returns>
        public int Delete(object id)
        {
            var sql = $"DELETE FROM {_tableName} WHERE {_primaryKeyProperty.Name} = @Id;";
            using var connection = new SqliteConnection(_connectionString);
            return connection.Execute(sql, new { Id = id });
        }

        /// <summary>
        /// 获取一条记录。
        /// </summary>
        /// <param name="id">要获取记录的主键 ID</param>
        /// <returns>找到的对象，如果不存在则返回 null</returns>
        public T Get(object id)
        {
            var sql = $"SELECT * FROM {_tableName} WHERE {_primaryKeyProperty.Name} = @Id;";
            using var connection = new SqliteConnection(_connectionString);
            return connection.QueryFirstOrDefault<T>(sql, new { Id = id });
        }

        /// <summary>
        /// 获取所有记录。
        /// </summary>
        /// <returns>所有记录的列表</returns>
        public List<T> List()
        {
            var sql = $"SELECT * FROM {_tableName};";
            using var connection = new SqliteConnection(_connectionString);
            return connection.Query<T>(sql).ToList();
        }

        /// <summary>
        /// 根据条件查询记录。
        /// </summary>
        /// <param name="whereClause">SQL WHERE 子句 (不含 "WHERE" 关键字)，例如 "Name = @Name AND Port > @Port"</param>
        /// <param name="parameters">查询参数的匿名对象，例如 new { Name = "test", Port = 3306 }</param>
        /// <returns>符合条件的记录列表</returns>
        public List<T> List(string whereClause, object parameters = null)
        {
            if (string.IsNullOrWhiteSpace(whereClause))
            {
                return List();
            }
            var sql = $"SELECT * FROM {_tableName} WHERE {whereClause};";
            using var connection = new SqliteConnection(_connectionString);
            return connection.Query<T>(sql, parameters).ToList();
        }

}