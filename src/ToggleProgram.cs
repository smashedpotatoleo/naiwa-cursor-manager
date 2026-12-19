using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace NaiwaCursorManager
{
    static class ToggleProgram
    {
        [STAThread]
        static void Main()
        {
            try
            {
                bool isNaiwaActive = CursorService.IsNaiwaEnabled();

                if (isNaiwaActive)
                {
                    CursorService.RestoreDefaultCursors();
                    ShowNotification("奶蛙指针切换（简洁版）", "已恢复 Windows 默认鼠标指针");
                    return;
                }

                string statusInfo;
                if (!CursorService.EnsureCursorFilesAvailable(out statusInfo))
                {
                    DialogResult answer = MessageBox.Show(
                        "本地未找到奶蛙光标素材文件 (.cur)。\n是否立即从 65636/naiwa-cursor 自动下载？",
                        "奶蛙指针切换（简洁版）",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question
                    );
                    if (answer != DialogResult.Yes)
                    {
                        return;
                    }

                    CursorService.DownloadCursorAssetsFromGitHub();
                }

                CursorService.EnableNaiwaCursors();
                ShowNotification("奶蛙指针切换（简洁版）", "已开启奶蛙鼠标指针 (NaiwaCursors)");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "切换鼠标指针失败：\n" + ex.Message,
                    "奶蛙指针切换（简洁版）",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private static void ShowNotification(string title, string text)
        {
            using (var notifyIcon = new NotifyIcon())
            {
                notifyIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
                notifyIcon.Visible = true;
                notifyIcon.ShowBalloonTip(1500, title, text, ToolTipIcon.Info);
                Thread.Sleep(1800);
                notifyIcon.Visible = false;
            }
        }
    }
}
