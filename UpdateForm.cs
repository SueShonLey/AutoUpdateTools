using AutoUpdateTools.Crud;
using AutoUpdateTools.Models;
using ICSharpCode.SharpZipLib.Zip;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using WinformLib;

namespace AutoUpdateTools
{
    public partial class UpdateForm : Form
    {
        SystemInfo _update = new SystemInfo();
        EasyCrud _easyCrud = EasyCrudSingleton.Instance;
        List<UpdateInfo> _UpdateInfoList = new List<UpdateInfo>();
        string _fileUpload = string.Empty;
        public UpdateForm(Models.SystemInfo update)
        {
            InitializeComponent();
            _update = update;
            _UpdateInfoList = _easyCrud.GetList<UpdateInfo>(x => x.SysID == update.ID).OrderByDescending(x => x.UpdateTime).ToList();
            button2.Visible = _UpdateInfoList.Count == 0;
            this.Text = $"正在对【{_update.SystemName}】进行自动化更新操作";
            QueryInfos();
            button1.Enabled = false;
            panel1.ReceiveFiles((a) =>
            {
                _fileUpload = a;
                string name = FileExtentions.SplitFileName(a).FullFileName;
                label2.Text =$"已接收到【{name}】";
                button1.Enabled = true;
            });
        }

        /// <summary>
        /// 点击开始更新
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button1_Click(object sender, EventArgs e)
        {
            if (_UpdateInfoList.Count == 0)
            {
                this.PopUpTips("请先进行【首次备份】，再选择开始更新！");
                return;
            }
            var nowzipPath = _fileUpload;
            var backupPath = GetBackUpPath(_update);//应该备份到的目录
                                                    //SharpZilLib将nowzipPath给的zip文件直接解压缩到指定目录backupPath
            SetTips("正在解压缩Zip...请稍后");
            this.TaskRunWithUI(() =>
            {

                var fastZip = new FastZip();
                fastZip.ExtractZip(nowzipPath, backupPath, null);
            }, () =>
            {
                SetTips("解压缩Zip完毕！");
            });
            var nobackupFolders = _update.NoBackupFolders;//不需要备份的目录
            var dict = this.SetCustomizeForms(new CustomizeFormsExtentions.CustomizeFormInput
            {
                inputs = new List<CustomizeFormsExtentions.CustomizeValueInput>
                {
                    new CustomizeFormsExtentions.CustomizeValueInput
                    {
                        Label= "更新名称"
                    }
                },
                FormTitle = "请输入更新的信息："
            });
            if (dict.Count == 0)
            {
                return;
            }
            SetTips("正在更新中...请稍后");
            this.TaskRunWithUI(() =>
            {
                CopyDirectoryExcept(backupPath, _update.DirPath, nobackupFolders);//解压的文件复制到原本目录上（真更新）
            }, () =>
            {
                var entity = new UpdateInfo
                {
                    SysID = _update.ID,
                    UpdateFullPath = backupPath,
                    UpdateName = dict["更新名称"],
                    UpdateTime = DateTime.Now,
                    UpdateTimeStr = DateTime.Now.ToString("yyyy年MM月dd日 HH时mm分ss秒"),
                };
                _easyCrud.Insert(entity);
                QueryInfos();
                SetTips("更新完成！");
                button2.Visible = false;
            });

        }

        /// <summary>
        /// 首次备份
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button2_Click(object sender, EventArgs e)
        {
            var backupPath = GetBackUpPath(_update);//应该备份到的目录
            var nowPath = _update.DirPath; //系统所在的目录
            var nobackupFolders = _update.NoBackupFolders;//不需要备份的目录
            SetTips("正在备份中...请稍后");
            this.TaskRunWithUI(() =>
            {
                CopyDirectoryExcept(nowPath, backupPath, nobackupFolders);
            }, () =>
            {
                var entity = new UpdateInfo
                {
                    SysID = _update.ID,
                    UpdateFullPath = backupPath,
                    UpdateName = "首次备份",
                    UpdateTime = DateTime.Now,
                    UpdateTimeStr = DateTime.Now.ToString("yyyy年MM月dd日 HH时mm分ss秒"),
                };
                _easyCrud.Insert(entity);
                QueryInfos();
                SetTips("备份成功！");
                button2.Visible = false;
            });
        }

        private void QueryInfos()
        {
            var list = _easyCrud.GetList<UpdateInfo>(x => x.SysID == _update.ID)
                .OrderByDescending(x => x.UpdateTime)
                .ToList();
            dataGridView1.SetCommonWithCell<UpdateInfo>(new DataGridViewExtentions.DataDisplayEntityCell<UpdateInfo>
            {
                DataList = list,
                HeadtextList =             {
                (x=> x.UpdateName,"更新名称",280),
                (x=> x.UpdateTimeStr,"更新时间",250),
            },
                ButtonList = new List<(string ButtonName, string TitileName, int Width)>
                {
                    ("打开","操作",50),
                    ("编辑","操作",50),
                    ("回退此版本","操作",100),
                }
            });
        }

        private void SetTips(string data)
        {
            label1.Text = data;
        }

        /// <summary>
        /// 获取这个系统此时此刻的备份地址
        /// </summary>
        private string GetBackUpPath(SystemInfo update)
        {
            var dir = Path.Combine(Directory.GetCurrentDirectory(), "BackUp", update.SystemName, DateTime.Now.ToString("yyyy-MM-dd.HH-mm-ss"));
            Directory.CreateDirectory(dir);
            return dir;
        }


        /// <summary>
        /// 备份目录，排除不需要备份的文件夹
        /// </summary>
        /// <param name="sourceDir">原目录 nowPath</param>
        /// <param name="targetDir">备份目录 backupPath</param>
        /// <param name="noBackupFoldersStr">不需要备份的文件夹名称，逗号分隔</param>
        public void CopyDirectoryExcept(string sourceDir, string targetDir, string noBackupFoldersStr)
        {
            try
            {
                if (!Directory.Exists(sourceDir))
                    throw new DirectoryNotFoundException($"源目录不存在：{sourceDir}");

                // 解析排除列表，去空格
                var excludeFolderNames = noBackupFoldersStr
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                // 递归复制
                void CopyDir(string src, string dst)
                {
                    Directory.CreateDirectory(dst);

                    // 复制文件
                    foreach (var file in Directory.GetFiles(src))
                    {
                        var destFile = Path.Combine(dst, Path.GetFileName(file));
                        File.Copy(file, destFile, overwrite: true);
                    }

                    // 遍历子文件夹
                    foreach (var subDir in Directory.GetDirectories(src))
                    {
                        var folderName = Path.GetFileName(subDir);
                        if (excludeFolderNames.Contains(folderName))
                            continue; // 跳过排除目录

                        var destSub = Path.Combine(dst, folderName);
                        CopyDir(subDir, destSub);
                    }
                }

                CopyDir(sourceDir, targetDir);
            }
            catch (Exception ex)
            {
                this.PopUpTips($"更新失败，请查看是否关闭当前实例！失败日志已导入剪切板。");
                this.UISafeInvoke(() =>
                {
                    SetTips("回退失败!");
                    ex.ToString().ToClipboard();
                });
                throw;
            }

        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            var open = dataGridView1.GetCommonByButton<UpdateInfo>("打开", e);
            var edit = dataGridView1.GetCommonByButton<UpdateInfo>("编辑", e);
            var back = dataGridView1.GetCommonByButton<UpdateInfo>("回退此版本", e);
            if (open != null)
            {
                string FolderPath = open.UpdateFullPath;
                if (File.Exists(FolderPath))
                {
                    FolderPath = Path.GetDirectoryName(FolderPath);
                }

                if (Directory.Exists(FolderPath))
                {
                    Process.Start(Environment.GetEnvironmentVariable("WINDIR") + "\\explorer.exe", FolderPath);
                    return;
                }
            }
            if (edit != null)
            {
                var dict = this.SetCustomizeForms(new CustomizeFormsExtentions.CustomizeFormInput
                {
                    inputs = new List<CustomizeFormsExtentions.CustomizeValueInput>
                {
                    new CustomizeFormsExtentions.CustomizeValueInput
                    {
                        Label= "更新名称",
                        DefaultValue = edit.UpdateName
                    }
                },
                    FormTitle = "请编辑名称："
                });
                if (dict.Count != 0)
                {
                    edit.UpdateName = dict["更新名称"];
                    _easyCrud.Update(edit);
                    QueryInfos();
                }
            }
            if (back != null)
            {
                var backupPath = back.UpdateFullPath;//应该备份到的目录
                var nowPath = _update.DirPath; //系统所在的目录
                var nobackupFolders = _update.NoBackupFolders;//不需要备份的目录
                SetTips("正在决定是否回退...");
                if (this.PopUpDialog($"您确定要将【{_update.SystemName}】回退到版本【{back.UpdateName}】吗？选择是则立即回退，将版本还原。"))
                {
                    this.TaskRunWithUI(() =>
                    {
                        this.UISafeInvoke(() =>
                        {
                            SetTips("正在回退中...");
                        });
                        CopyDirectoryExcept(backupPath, nowPath, nobackupFolders);
                    }, () =>
                    {
                        SetTips("回退成功！");
                    });
                }
                else
                {
                    SetTips("未选择回退！");
                }
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            FileExtentions.OpenFile(_update.FullPath);
        }
    }
}
