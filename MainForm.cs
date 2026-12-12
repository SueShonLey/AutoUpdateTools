using AutoUpdateTools.Crud;
using AutoUpdateTools.Ext;
using AutoUpdateTools.Models;
using FreeSql;
using WinformLib;

namespace AutoUpdateTools
{
    public partial class MainForm : Form
    {
        EasyCrud _easyCrud = EasyCrudSingleton.Instance;
        public MainForm()
        {
            InitializeComponent();
            this.SetCommon();
            QueryInfos();
        }

        /// <summary>
        /// 查询
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button1_Click(object sender, EventArgs e)
        {
            QueryInfos();
        }

        /// <summary>
        /// 查询基础信息
        /// </summary>
        /// <exception cref="NotImplementedException"></exception>
        private void QueryInfos()
        {
            var list = _easyCrud.GetList<SystemInfo>()
                        .OrderBy(x => x.SystemName)
                        .WhereIfControls(textBox1, x => x.SystemName.Contains(textBox1.Text));
            dataGridView1.SetCommonWithCell(new DataGridViewExtentions.DataDisplayEntityCell<SystemInfo>
            {
                DataList = list,
                ButtonList = new List<(string ButtonName, string TitileName, int Width)>
                {
                    ("编辑","操作",50),
                    ("更新","操作",50),
                    ("打开","操作",50),
                    ("删除","操作",50),
                },
                HeadtextList = new List<(System.Linq.Expressions.Expression<Func<SystemInfo, object>> Feild, string TitileName, int Width)>
                {
                    (x=> x.SystemName,"系统名称",150),
                    (x=> x.FullPath,"系统路径",420)
                }
            });
        }

        /// <summary>
        /// 新增
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void button2_Click(object sender, EventArgs e)
        {
            var dict = this.SetCustomizeFormsEXT(GetEdit());
            if (dict.Count != 0)
            {
                var full = dict["可执行文件路径(exe)"];
                var FileDetail = FileExtentions.SplitFileName(full.Trim());
                var entity = new SystemInfo()
                {
                    SystemName = dict["系统名称"],
                    FullPath = full,
                    DirPath = FileDetail.DirectoryName,
                    FilePath = FileDetail.FullFileName,
                    NoBackupFolders = dict["无需备份文件夹"],
                    AutoRunOrStop = dict["更新设置"].Contains("自动启停")
                };
                _easyCrud.Insert(entity);
                QueryInfos();
            }
        }

        private CustomizeFormInputEXT GetEdit()
        {
            return new CustomizeFormInputEXT
            {
                FormTitle = "请填写系统信息",
                inputs = new List<CustomizeFormsExtentions.CustomizeValueInput>
                {
                    new CustomizeFormsExtentions.CustomizeValueInput
                    {
                        Label = "系统名称",
                        PlaceholderText="例如:数据清洗工具",
                    },
                    new CustomizeFormsExtentions.CustomizeValueInput
                    {
                        Label = "可执行文件路径(exe)",
                        PlaceholderText="F:\\DEMO\\test.exe",
                        Height = 70
                    },
                    new CustomizeFormsExtentions.CustomizeValueInput
                    {
                        Label = "无需备份文件夹",
                        DefaultValue = "Log,Logs"
                    },
                    new CustomizeFormsExtentions.CustomizeValueInput
                    {
                        Label = "更新设置",
                        FormControlType = CustomizeFormsExtentions.FormControlType.CheckBox,
                        Value=  new List<string>{ "自动启停" },
                        DefaultValue = "自动启停"
                    },
                },
                DefualtControlWidth = 500,
                funsBeforeClose = (d) =>
                {
                    bool flag = false;
                    if (d.Count != 0)
                    {
                        var full = d["可执行文件路径(exe)"];
                        flag = File.Exists(full.Trim());
                    }
                    if (!flag)
                    {
                        this.PopUpTips("该可执行文件路径(exe)不存在，请重新编辑!");
                        return false;
                    }
                    return true;
                }
            };
        }

        /// <summary>
        /// 点击
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            var edit = dataGridView1.GetCommonByButton<SystemInfo>("编辑", e);
            var del = dataGridView1.GetCommonByButton<SystemInfo>("删除", e);
            var update = dataGridView1.GetCommonByButton<SystemInfo>("更新", e);
            var open = dataGridView1.GetCommonByButton<SystemInfo>("打开", e);
            if (edit != null)
            {
                var editEntity = GetEdit();
                editEntity.inputs[0].DefaultValue = edit.SystemName;
                editEntity.inputs[1].DefaultValue = edit.FullPath;
                editEntity.inputs[2].DefaultValue = edit.NoBackupFolders;
                editEntity.inputs[3].DefaultValue = edit.AutoRunOrStop ? "自动启停" : "";
                var dict = this.SetCustomizeFormsEXT(editEntity);
                if (dict.Count != 0)
                {
                    var full = dict["可执行文件路径(exe)"];
                    var FileDetail = FileExtentions.SplitFileName(full);
                    var entity = new SystemInfo()
                    {
                        SystemName = dict["系统名称"],
                        FullPath = full.Trim(),
                        DirPath = FileDetail.DirectoryName,
                        FilePath = FileDetail.FullFileName,
                        NoBackupFolders = dict["无需备份文件夹"],
                        AutoRunOrStop = dict["更新设置"].Contains("自动启停"),
                        ID = edit.ID
                    };
                    _easyCrud.Update(entity);
                    QueryInfos();
                }
            }
            else if (del != null && this.PopUpDialog($"您确定要取消维护【{del.SystemName}】吗？"))
            {
                _easyCrud.Delete(del);
                QueryInfos();
            }
            else if (open != null)
            {
                var detail = FileExtentions.SplitFileName(open?.FullPath);
                FileExtentions.OpenFolder(detail.DirectoryName);
            }
            else if (update != null)
            {
                //update
                var entity = new UpdateForm(update);
                this.ShowOnlyOne(entity);
            }
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            QueryInfos();
        }
    }
}
