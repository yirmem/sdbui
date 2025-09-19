using System;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace sdbui.Models;

public class DbConnection
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; } // 这是主键，服务会自动识别
    [Required]
    [MaxLength(30)]
    public string Name { get; set; }
    public string Host { get; set; }
    public int Port { get; set; }
    public string UserName { get; set; }
    public string Password { get; set; }
    
    public string DbType { get; set; }
    
    public string DbPath { get; set; }
    
    
    [NotMapped]
    public ObservableCollection<DbConnection> Children { get; set; } = new();

    public override string ToString()
    {
        return Id+Name+Host+Port+UserName;
    }
}