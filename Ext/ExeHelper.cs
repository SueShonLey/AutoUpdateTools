using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AutoUpdateTools.Ext
{
    public static class ExeHelper
    {
        /// <summary>
        /// 启动 exe
        /// </summary>
        public static Process StartExe(string fullExePath)
        {
            if (!System.IO.File.Exists(fullExePath))
                throw new FileNotFoundException("文件不存在", fullExePath);

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = fullExePath,
                    UseShellExecute = false,
                    CreateNoWindow = false
                }
            };
            process.Start();
            return process;
        }

        /// <summary>
        /// 根据 exe 完整路径，找到并关闭进程
        /// </summary>
        public static bool StopExeByPath(string fullExePath)
        {
            var targetPath = fullExePath.ToLowerInvariant();
            var processes = Process.GetProcesses()
                .Where(p =>
                {
                    try
                    {
                        return p.MainModule?.FileName?.ToLowerInvariant() == targetPath;
                    }
                    catch
                    {
                        // 权限不足、已经退出的进程直接跳过
                        return false;
                    }
                })
                .ToList();

            if (!processes.Any())
                return false;

            foreach (var p in processes)
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(1000);
                }
                catch
                {
                    // 杀失败跳过
                }
            }
            return true;
        }
    }
}
