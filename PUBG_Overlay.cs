using System;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using ClickableTransparentOverlay;
using ImGuiNET;

namespace PUBG_CalculateDistance
{
    public class PUBG_Overlay : Overlay
    {
        private enum OperationState
        {
            WaitingCalibrationStart,
            WaitingCalibrationEnd,
            WaitingMeasurementStart,
            WaitingMeasurementEnd
        }

        // ================= Windows API =================
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int nIndex);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X; public int Y; }
        private const int SM_CXSCREEN = 0;
        private const int SM_CYSCREEN = 1;

        private const int VK_LBUTTON = 0x01;
        private const int VK_RBUTTON = 0x02;
        private const int VK_SHIFT = 0x10;
        private const int VK_CONTROL = 0x11;
        private const int VK_MENU = 0x12;
        private const int VK_ESCAPE = 0x1B;
        private const int VK_M = 0x4D;
        private const int VK_S = 0x53;

        private const int IdleFPSLimit = 10;
        private const int ActiveFPSLimit = 60;

        // 变量
        private Vector2? calibrationStart;
        private Vector2? calibrationEnd;
        private Vector2? measurementStart;
        private Vector2? measurementEnd;
        private OperationState operationState = OperationState.WaitingCalibrationStart;
        private bool wasMouseDown = false;
        private bool wasActivateDown = false;
        private bool wasClearDown = false;
        private bool wasResetDown = false;
        private bool wasSaveDown = false;
        private bool isFirstFrame = true;
        private readonly DateTime startupTime = DateTime.Now;
        private const float VisualScale = 1.3f;
        private double CurrentPixelsPer100m = 0;
        private string notificationText = "";
        private DateTime notificationUntil = DateTime.MinValue;
        private static readonly string ConfigDirectory = AppContext.BaseDirectory;
        private static readonly string ConfigFile = Path.Combine(ConfigDirectory, "calibration.txt");
        private int currentFPSLimit = IdleFPSLimit;

        public PUBG_Overlay() : base("PUBG Distance Calculator")
        {
            // Overlay 默认是 60 FPS。先归还默认的 1ms 计时器请求，再以空闲帧率重新启用，
            // 避免重复设置正数 FPS 导致 timeBeginPeriod/timeEndPeriod 不配对。
            FPSLimit = 0;
            FPSLimit = IdleFPSLimit;
            LoadConfig();
        }

        private void SetDynamicFPSLimit(int fps)
        {
            if (currentFPSLimit == fps) return;

            // ClickableTransparentOverlay 每次设置正数都会申请一次 1ms 计时器精度。
            // 仅在状态变化时先归还旧请求，再应用新的帧率，保证请求始终配对。
            FPSLimit = 0;
            FPSLimit = fps;
            currentFPSLimit = fps;
        }

        private void LoadConfig()
        {
            if (!File.Exists(ConfigFile)) return;

            try
            {
                string content = File.ReadAllText(ConfigFile);
                if (double.TryParse(content, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                    && IsValidCalibration(value))
                {
                    CurrentPixelsPer100m = value;
                    operationState = OperationState.WaitingMeasurementStart;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private bool SaveConfig()
        {
            if (!IsValidCalibration(CurrentPixelsPer100m)) return false;

            string tempFile = ConfigFile + ".tmp";
            try
            {
                Directory.CreateDirectory(ConfigDirectory);
                File.WriteAllText(tempFile, CurrentPixelsPer100m.ToString("R", CultureInfo.InvariantCulture));
                File.Move(tempFile, ConfigFile, true);
                ShowNotification("CONFIG SAVED!");
                return true;
            }
            catch (IOException ex)
            {
                TryDeleteTempFile(tempFile);
                ShowNotification($"SAVE FAILED: {ex.Message}");
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                TryDeleteTempFile(tempFile);
                ShowNotification($"SAVE FAILED: {ex.Message}");
                return false;
            }
        }

        private void ResetCalibration()
        {
            ClearAllLines();
            CurrentPixelsPer100m = 0;
            operationState = OperationState.WaitingCalibrationStart;

            try
            {
                if (File.Exists(ConfigFile)) File.Delete(ConfigFile);
                ShowNotification("CALIBRATION RESET!");
            }
            catch (IOException ex)
            {
                ShowNotification($"RESET FAILED: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowNotification($"RESET FAILED: {ex.Message}");
            }
        }

        private static bool IsValidCalibration(double value) =>
            double.IsFinite(value) && value > 1.0 && value < 10000.0;

        private void ClearAllLines()
        {
            calibrationStart = null;
            calibrationEnd = null;
            measurementStart = null;
            measurementEnd = null;
            operationState = CurrentPixelsPer100m > 0
                ? OperationState.WaitingMeasurementStart
                : OperationState.WaitingCalibrationStart;
        }

        private void CancelIncompleteLine()
        {
            switch (operationState)
            {
                case OperationState.WaitingCalibrationEnd:
                    calibrationStart = null;
                    calibrationEnd = null;
                    operationState = OperationState.WaitingCalibrationStart;
                    break;

                case OperationState.WaitingMeasurementEnd:
                    measurementStart = null;
                    measurementEnd = null;
                    operationState = OperationState.WaitingMeasurementStart;
                    break;
            }
        }

        private void ShowNotification(string text)
        {
            notificationText = text;
            notificationUntil = DateTime.Now.AddSeconds(1.5);
        }

        private static void TryDeleteTempFile(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }

        protected override void Render()
        {
            if (isFirstFrame)
            {
                int realW = GetSystemMetrics(SM_CXSCREEN);
                int realH = GetSystemMetrics(SM_CYSCREEN);
                this.Position = new System.Drawing.Point(0, 0);
                this.Size = new System.Drawing.Size(realW, realH);
                isFirstFrame = false;
            }

            var drawList = ImGui.GetBackgroundDrawList();

            bool isCtrlDown = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
            SetDynamicFPSLimit(isCtrlDown ? ActiveFPSLimit : IdleFPSLimit);

            bool isShiftDown = (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0;
            bool isAltDown = (GetAsyncKeyState(VK_MENU) & 0x8000) != 0;
            bool isLeftDown = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
            bool isRightDown = (GetAsyncKeyState(VK_RBUTTON) & 0x8000) != 0;
            bool isSDown = (GetAsyncKeyState(VK_S) & 0x8000) != 0;
            bool isEscapeDown = (GetAsyncKeyState(VK_ESCAPE) & 0x8000) != 0;
            bool isMDown = (GetAsyncKeyState(VK_M) & 0x8000) != 0;

            bool isActivateDown = isCtrlDown;
            bool isSaveDown = isCtrlDown && !isShiftDown && !isAltDown && isSDown;
            bool isClearDown = isEscapeDown || isMDown;
            bool isResetDown = isCtrlDown && isShiftDown && !isAltDown && isRightDown;
            Vector2 mousePos = Vector2.Zero;

            // 空闲时不查询光标位置，减少不必要的 Win32 调用。
            if (isActivateDown)
            {
                GetCursorPos(out POINT winPoint);
                mousePos = new Vector2(winPoint.X, winPoint.Y);
            }

            // 启动提示
            if ((DateTime.Now - startupTime).TotalSeconds < 2)
            {
                drawList.AddText(ImGui.GetFont(), 30.0f * VisualScale, new Vector2(50, 50), 0xFF00FF00, "PUBG Overlay Running!");
                drawList.AddText(ImGui.GetFont(), 20.0f * VisualScale, new Vector2(50, 90), 0xFFFFFFFF,
                    "Hold [Ctrl] to use");
            }

            if (isActivateDown)
            {
                string status = (CurrentPixelsPer100m > 0) ? $"Ready ({CurrentPixelsPer100m:F1}px/100m)" : "Need Calibration";
                string tip = "";

                switch (operationState)
                {
                    case OperationState.WaitingCalibrationStart:
                        tip = "[Calibrate] Grid Start";
                        break;
                    case OperationState.WaitingCalibrationEnd:
                        tip = "[Calibrate] Grid End";
                        break;
                    case OperationState.WaitingMeasurementStart:
                        tip = measurementEnd.HasValue
                            ? "[Click 1] Start New Line"
                            : $"[Click 1] Start\n{status}";
                        break;
                    case OperationState.WaitingMeasurementEnd:
                        tip = "[Click 2] End";
                        break;
                }

                if (CurrentPixelsPer100m > 0)
                {
                    tip += "\n[Esc / M] Clear Lines";
                    tip += " | [Ctrl+Shift+R-Click] Reset Config";
                }
                else
                {
                    tip += "\n[Esc / M] Clear Points";
                }
                tip += "\n[Ctrl+S] Save";
                tip += " | [Ctrl+`] Close Overlay";

                drawList.AddText(ImGui.GetFont(), 18.0f * VisualScale, mousePos + new Vector2(20, 20), 0xFF00FFFF, tip);

                if (isLeftDown && !wasMouseDown)
                {
                    switch (operationState)
                    {
                        case OperationState.WaitingCalibrationStart:
                            calibrationStart = mousePos;
                            calibrationEnd = null;
                            operationState = OperationState.WaitingCalibrationEnd;
                            break;

                        case OperationState.WaitingCalibrationEnd:
                            if (!calibrationStart.HasValue)
                            {
                                operationState = OperationState.WaitingCalibrationStart;
                                break;
                            }

                            double calibrationDistance = Vector2.Distance(calibrationStart.Value, mousePos);
                            if (IsValidCalibration(calibrationDistance))
                            {
                                calibrationEnd = mousePos;
                                CurrentPixelsPer100m = calibrationDistance;
                                operationState = OperationState.WaitingMeasurementStart;
                            }
                            else
                            {
                                calibrationEnd = null;
                                ShowNotification("CALIBRATION TOO SHORT!");
                            }
                            break;

                        case OperationState.WaitingMeasurementStart:
                            measurementStart = mousePos;
                            measurementEnd = null;
                            operationState = OperationState.WaitingMeasurementEnd;
                            break;

                        case OperationState.WaitingMeasurementEnd:
                            if (!measurementStart.HasValue)
                            {
                                operationState = OperationState.WaitingMeasurementStart;
                                break;
                            }

                            measurementEnd = mousePos;
                            operationState = OperationState.WaitingMeasurementStart;
                            break;
                    }
                }

                if (DateTime.Now < notificationUntil)
                {
                    drawList.AddText(mousePos + new Vector2(20, 80), 0xFF00FF00, notificationText);
                }
            }

            if (isSaveDown && !wasSaveDown && CurrentPixelsPer100m > 0)
            {
                SaveConfig();
            }

            // 重置优先于普通清线，默认的 Ctrl+Shift+右键不会同时执行两项操作。
            if (isResetDown && !wasResetDown)
            {
                ResetCalibration();
            }
            else if (isClearDown && !wasClearDown)
            {
                ClearAllLines();
            }

            // 松开 Ctrl 时取消尚未选取终点的线，避免孤立起点残留在屏幕上。
            if (!isActivateDown && wasActivateDown)
            {
                CancelIncompleteLine();
            }

            wasMouseDown = isLeftDown;
            wasActivateDown = isActivateDown;
            wasClearDown = isClearDown;
            wasResetDown = isResetDown;
            wasSaveDown = isSaveDown;

            // 绘图
            float dotSize = 4.0f * VisualScale;
            float lineThick = 2.0f * VisualScale;

            if (calibrationStart.HasValue)
            {
                drawList.AddCircleFilled(calibrationStart.Value, dotSize, 0xFF00FFFF);
                if (isActivateDown && operationState == OperationState.WaitingCalibrationEnd)
                {
                    drawList.AddLine(calibrationStart.Value, mousePos, 0x8800FFFF, lineThick);
                }
            }
            if (calibrationEnd.HasValue)
            {
                drawList.AddCircleFilled(calibrationEnd.Value, dotSize, 0xFF00FFFF);
            }
            if (calibrationStart.HasValue && calibrationEnd.HasValue)
            {
                drawList.AddLine(calibrationStart.Value, calibrationEnd.Value, 0xFF00FFFF, lineThick);
            }
            if (measurementStart.HasValue)
            {
                drawList.AddCircleFilled(measurementStart.Value, dotSize, 0xFF0000FF);
                if (isActivateDown && operationState == OperationState.WaitingMeasurementEnd)
                {
                    drawList.AddLine(measurementStart.Value, mousePos, 0x880000FF, lineThick);
                }
            }
            if (measurementEnd.HasValue)
            {
                drawList.AddCircleFilled(measurementEnd.Value, dotSize, 0xFF0000FF);
            }
            if (measurementStart.HasValue && measurementEnd.HasValue)
            {
                drawList.AddLine(measurementStart.Value, measurementEnd.Value, 0xFF0000FF, lineThick * 1.5f);
            }

            if (CurrentPixelsPer100m > 0 && measurementStart.HasValue && measurementEnd.HasValue)
            {
                double metersPerPixel = 100.0 / CurrentPixelsPer100m;
                double targetPixelDist = Vector2.Distance(measurementStart.Value, measurementEnd.Value);
                double resultMeters = targetPixelDist * metersPerPixel;

                string text = $"{resultMeters:F0} m";
                Vector2 textPos = measurementEnd.Value + new Vector2(10, 10);
                Vector2 textSize = ImGui.CalcTextSize(text) * (24.0f / 13.0f) * VisualScale;
                drawList.AddRectFilled(textPos, textPos + textSize + new Vector2(10, 5), 0xDD000000);
                drawList.AddText(ImGui.GetFont(), 24.0f * VisualScale, textPos + new Vector2(5, 2), 0xFFFFFFFF, text);
            }
        }
    }
}
