using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoUpdateTools.Crud
{
    public class Consts
    {
        public const string sql = @"-- 表 SystemInfo 不存在则创建
CREATE TABLE IF NOT EXISTS SystemInfo (
    ID INTEGER PRIMARY KEY AUTOINCREMENT,
    SystemName TEXT NOT NULL,
    FullPath TEXT,
    DirPath TEXT,
    FilePath TEXT,
    NoBackupFolders TEXT,
    AutoRunOrStop INTEGER NOT NULL DEFAULT 0
);

-- 表 UpdateInfo 不存在则创建
CREATE TABLE IF NOT EXISTS UpdateInfo (
    ID INTEGER PRIMARY KEY AUTOINCREMENT,
    UpdateName TEXT,
    SysID INTEGER,
    UpdateFullPath TEXT,
    BackupFullPath TEXT,
    UpdateTime TEXT,
    UpdateTimeStr TEXT
);
";

        /*
         SystemInfo
ID
ID
系统名称
SystemName
系统全路径
FullPath
系统目录路径
DirPath
系统文件路径
FilePath
不备份文件夹(逗号分隔)
NoBackupFolders

UpdateInfo
ID
UpdateName
SysID
UpdateFiles
AddFiles
UpdateFolders
AddFolders
UpdateTime
UpdateTimeStr
         */
    }
}
