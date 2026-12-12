using AutoUpdateTools.Crud;
using AutoUpdateTools.Ext;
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
            this.Text = $"正在对【{_update.SystemName}】进行自动化更新操作";
            button1.Enabled = false;
            panel1.ReceiveFiles((a) =>
            {
                _fileUpload = a;
                string name = FileExtentions.SplitFileName(a).FullFileName;
                string tips = $"已接收到【{name}】";
                label2.Text = tips;
                SetTips(tips);
                button1.Enabled = true;
            });
        }

        /// <summary>
        /// 点击开始更新
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void button1_Click(object sender, EventArgs e)
        {
            // 常规变量
            string nowzipPath = _fileUpload;
            string backupPath = GetUpdatePath(_update);//更新内容的【目录】
            string allBackUpPath = GetBackUpPath(_update);//更新前备份【目录】
            string nobackupFolders = _update.NoBackupFolders;//不需要备份的目录

            //问询更新信息
            var dict = this.SetCustomizeForms(new CustomizeFormsExtentions.CustomizeFormInput
            {
                inputs = new List<CustomizeFormsExtentions.CustomizeValueInput>
                {
                    new CustomizeFormsExtentions.CustomizeValueInput
                    {
                        Label= "更新名称"
                    }
                },
                FormTitle = $"【{_update.SystemName}】更新"
            });
            if (dict.Count == 0)
            {
                SetTips("您已取消更新！");
                return;
            }

            try
            {
                button1.Enabled = false;
                #region 核心步骤
                //00 自动启停实例
                if (_update.AutoRunOrStop)
                {
                    await StopApp();
                }

                int allProcess = 3;
                int nowProcess = 1;
                //01 解压操作
                void UnZip()
                {
                    SetTips($"正在解压缩Zip...请稍后({nowProcess}/{allProcess})");
                    new FastZip().ExtractZip(nowzipPath, backupPath, null);  //解压到更新内容目录
                    SetTips("解压缩Zip完毕！");
                    nowProcess++;
                }
                ;

                //02 备份操作
                void BackUp()
                {
                    SetTips($"正在备份中...请稍后({nowProcess}/{allProcess})");
                    CopyDirectoryExcept(_update.DirPath, allBackUpPath, nobackupFolders);//更新前备份
                    SetTips("备份完毕！");
                    nowProcess++;
                }
                ;


                //03 真更新操作
                async void Update()
                {
                    SetTips($"正在更新中...请稍后({nowProcess}/{allProcess})");
                    CopyDirectoryExcept(backupPath, _update.DirPath, nobackupFolders);//解压的文件复制到原本目录上（真更新）
                    //START入库和查询
                    var entity = new UpdateInfo
                    {
                        SysID = _update.ID,
                        UpdateFullPath = backupPath,
                        BackupFullPath = allBackUpPath,
                        UpdateName = dict["更新名称"],
                        UpdateTime = DateTime.Now,
                        UpdateTimeStr = DateTime.Now.ToString("yyyy年MM月dd日 HH时mm分ss秒"),
                    };
                    _easyCrud.Insert(entity);
                    QueryInfos();
                    //END
                    if (_update.AutoRunOrStop)//自动启停实例
                    {
                        await StarApp();
                    }
                    else
                    {
                        SetTips("更新完成！");
                    }
                }

                //多线程操作
                // 并行跑 UnZip、BackUp，两个全部完成之后再跑 Update
                var t1 = Task.Run(UnZip);
                var t2 = Task.Run(BackUp);

                await Task.WhenAll(t1, t2);
                await Task.Run(Update);
                #endregion
            }
            catch (Exception ex)
            {
                this.PopUpTips(ex.ToString());
            }
            finally
            {
                button1.Enabled = true;
            }


        }

        private async Task StopApp()
        {
            SetTips("正在停止当前运行实例！");
            await TaskExtentions.TaskRunWithUIAsync(this, () =>
            {
                ExeHelper.StopExeByPath(_update.FullPath);
            }, () =>
            {
                SetTips("已停止当前运行实例！");
            });
        }

        private async Task StarApp()
        {
            SetTips("正在启动当前运行实例！");
            await TaskExtentions.TaskRunWithUIAsync(this, () =>
            {
                ExeHelper.StartExe(_update.FullPath);
            }, () =>
            {
                SetTips("已启动当前运行实例！");
            });
        }

        private void QueryInfos()
        {
            var list = _easyCrud.GetFreeSql().Select<UpdateInfo>()
                .Where(x => x.SysID == _update.ID)
                .Take(10)//只取前10条
                .OrderByDescending(x => x.UpdateTime)
                .ToList();
            this.UISafeInvoke(() =>
            {
                dataGridView1.SetCommonWithCell<UpdateInfo>(new DataGridViewExtentions.DataDisplayEntityCell<UpdateInfo>
                {
                    DataList = list,
                    HeadtextList =             {
                (x=> x.UpdateName,"更新名称",280),
                (x=> x.UpdateTimeStr,"更新时间",250),
                },
                    ButtonList = new List<(string ButtonName, string TitileName, int Width)>
                {
                    ("编辑","操作",50),
                    ("打开更新","操作",80),
                    ("打开备份","操作",80),
                    ("回退","操作",50),
                }
                });
            });
        }

        private void SetTips(string data)
        {
            this.UISafeInvoke(() =>
            {
                label1.Text = data;
            });
            Debug.WriteLine($"【输出】{data}");
        }

        /// <summary>
        /// 获取这个系统此时此刻的备份地址
        /// </summary>
        private string GetBackUpPath(SystemInfo update)
        {
            var dir = Path.Combine(Directory.GetCurrentDirectory(), "BackUpOrUpdateData", update.SystemName, "BackUp", DateTime.Now.ToString("yyyy-MM-dd.HH-mm-ss"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>
        /// 获取这个系统此时此刻的更新地址
        /// </summary>
        private string GetUpdatePath(SystemInfo update)
        {
            var dir = Path.Combine(Directory.GetCurrentDirectory(), "BackUpOrUpdateData", update.SystemName, "Update", DateTime.Now.ToString("yyyy-MM-dd.HH-mm-ss"));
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

        private async void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            var open = dataGridView1.GetCommonByButton<UpdateInfo>("打开更新", e);
            var open2 = dataGridView1.GetCommonByButton<UpdateInfo>("打开备份", e);
            var edit = dataGridView1.GetCommonByButton<UpdateInfo>("编辑", e);
            var back = dataGridView1.GetCommonByButton<UpdateInfo>("回退", e);
            if (open != null || open2 != null)
            {
                string FolderPath = open != null ? open.UpdateFullPath : open2.BackupFullPath;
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
                    FormTitle = $"【{_update.SystemName}】更新"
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
                var backupPath = back.BackupFullPath;//备份目录
                var nowPath = _update.DirPath; //系统所在的目录
                var nobackupFolders = _update.NoBackupFolders;//不需要备份的目录
                SetTips("正在决定是否回退...");
                if (this.PopUpDialog($"您确定要将【{_update.SystemName}】回退到版本【{back.UpdateName}】更新之前吗？选择是则立即回退，将版本还原。"))
                {
                    await StopApp();
                    SetTips("正在回退中...");
                    await this.TaskRunWithUIAsync(() =>
                    {
                        CopyDirectoryExcept(backupPath, nowPath, nobackupFolders);//回退到更新前
                    }, () =>
                    {
                        SetTips($"回退成功！已回退到【{back.UpdateName}】版本更新前的状态！");
                    });
                    await StarApp();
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

        private void UpdateForm_Load(object sender, EventArgs e)
        {
            QueryInfos();
        }
    }
}
