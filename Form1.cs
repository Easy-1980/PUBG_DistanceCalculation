using PUBG_CalculateDistance;
using System.Runtime.InteropServices;

namespace PUBG_DistanceCalculation
{
    public partial class PUBG_Dist : Form
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int WM_HOTKEY = 0x0312;
        private const int OverlayHotKeyId = 0x5043;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_NOREPEAT = 0x4000;
        private const uint VK_OEM_3 = 0xC0;

        private bool isOverlayRunning;
        private bool isOverlayStopping;
        private bool isClosing;
        private bool allowClose;
        private bool isOverlayHotKeyRegistered;
        private bool hasShownHotKeyError;
        private PUBG_Overlay? activeOverlay;
        private Task? overlayTask;

        public PUBG_Dist()
        {
            InitializeComponent();
        }

        private void Setup_Click(object sender, EventArgs e)
        {
            StartOverlay();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            isOverlayHotKeyRegistered = RegisterHotKey(
                Handle,
                OverlayHotKeyId,
                MOD_CONTROL | MOD_NOREPEAT,
                VK_OEM_3);

            if (!isOverlayHotKeyRegistered && !hasShownHotKeyError)
            {
                hasShownHotKeyError = true;
                BeginInvoke((MethodInvoker)(() =>
                {
                    if (!IsDisposed)
                    {
                        MessageBox.Show(this,
                            "无法注册全局快捷键 Ctrl+`，可能已被其他程序占用。\n仍可点击“开始测距”按钮使用。",
                            "PUBG测距工具",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                    }
                }));
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (isOverlayHotKeyRegistered)
            {
                UnregisterHotKey(Handle, OverlayHotKeyId);
                isOverlayHotKeyRegistered = false;
            }

            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == OverlayHotKeyId)
            {
                ToggleOverlay();
                return;
            }

            base.WndProc(ref m);
        }

        private void ToggleOverlay()
        {
            if (isClosing || IsDisposed) return;

            if (!isOverlayRunning)
            {
                StartOverlay();
                return;
            }

            if (isOverlayStopping) return;

            isOverlayStopping = true;
            activeOverlay?.Close();
        }

        private void StartOverlay()
        {
            if (isClosing || isOverlayRunning || IsDisposed) return;

            overlayTask = RunOverlayAsync();
        }

        private async Task RunOverlayAsync()
        {
            isOverlayRunning = true;
            isOverlayStopping = false;
            Setup.Enabled = false;
            WindowState = FormWindowState.Minimized;

            try
            {
                // Overlay.Run() 自己管理渲染线程，不需要再套一层 Task.Run。
                using (var overlay = new PUBG_Overlay())
                {
                    activeOverlay = overlay;
                    await overlay.Run();
                }
            }
            catch (Exception ex)
            {
                if (!isClosing)
                {
                    MessageBox.Show(this, $"Overlay 运行出错：{ex.Message}", "PUBG测距工具",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                activeOverlay = null;
                isOverlayRunning = false;
                isOverlayStopping = false;

                // 绘图层关闭后主窗口继续保持最小化，只恢复“开始测距”按钮。
                if (!isClosing && !IsDisposed)
                {
                    Setup.Enabled = true;
                }
            }
        }

        private async void PUBG_Dist_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (allowClose) return;

            if (isClosing)
            {
                e.Cancel = true;
                return;
            }

            Task? runningTask = overlayTask;
            if (runningTask == null || runningTask.IsCompleted) return;

            e.Cancel = true;
            isClosing = true;
            isOverlayStopping = true;
            Setup.Enabled = false;
            activeOverlay?.Close();

            try
            {
                await runningTask;
            }
            finally
            {
                allowClose = true;
                Close();
            }
        }
    }
}
