using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoUpdateTools.Models
{
    [Table("SystemInfo")]
    public class SystemInfo
    {

        [FreeSql.DataAnnotations.Column(IsPrimary = true, IsIdentity = true, Name = "ID")]
        public int ID { get; set; }

        [Column("SystemName")]
        public string SystemName { get; set; } = string.Empty;

        /// <summary>
        /// 可执行文件路径(exe)（目录+exe）
        /// </summary>
        [Column("FullPath")]
        public string FullPath { get; set; } = string.Empty;

        /// <summary>
        /// 可执行文件路径(exe)的目录
        /// </summary>
        [Column("DirPath")]
        public string DirPath { get; set; } = string.Empty;

        /// <summary>
        /// 可执行文件路径(exe)的exe
        /// </summary>
        [Column("FilePath")]
        public string FilePath { get; set; } = string.Empty;

        [Column("NoBackupFolders")]
        public string NoBackupFolders { get; set; } = string.Empty;
        public bool AutoRunOrStop { get; set; } = false;
    }

    [Table("UpdateInfo")]
    public class UpdateInfo
    {

        [FreeSql.DataAnnotations.Column(IsPrimary = true, IsIdentity = true, Name = "ID")]
        public int ID { get; set; }

        [Column("UpdateName")]
        public string UpdateName { get; set; } = string.Empty;

        [Column("SysID")]
        public int SysID { get; set; }

        /// <summary>
        /// 更新的备份
        /// </summary>
        [Column("UpdateFullPath")]
        public string UpdateFullPath { get; set; } = string.Empty;

        /// <summary>
        /// 执行更新前的全目录备份（不含排除文件夹）
        /// </summary>
        public string BackupFullPath { get; set; } = string.Empty;

        [Column("UpdateTimeStr")]
        public string UpdateTimeStr { get; set; } = string.Empty;

        [Column("UpdateTime")]
        public DateTime UpdateTime { get; set; } 

    }

}
