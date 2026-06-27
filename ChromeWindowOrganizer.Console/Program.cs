using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace ChromeWindowOrganizer.ConsoleApp {
    internal class Program {

        /// <summary>
        /// 1行に配置するChromeウィンドウの最大数です。
        /// </summary>
        private const int MaxColumns = 6;

        /// <summary>
        /// 配置対象となるデスクトップ領域です。
        /// </summary>
        private const int DesktopLeft = 0;
        private const int DesktopTop = 0;
        private const int DesktopWidth = 1920;
        private const int DesktopHeight = 1080;

        private const int SwRestore = 9;

        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoZOrder = 0x0004;
        private const uint SwpNoActivate = 0x0010;

        // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2
        private static readonly IntPtr DpiAwarenessContextPerMonitorAwareV2 =
            new IntPtr(-4);

        static void Main(string[] args) {
            EnableDpiAwareness();

            List<ChromeWindow> chromeWindows = GetChromeWindows()
                .OrderBy(window => window.Rect.Top)
                .ThenBy(window => window.Rect.Left)
                .ThenBy(
                    window => window.Title,
                    StringComparer.OrdinalIgnoreCase)
                .ToList();

            System.Console.WriteLine(
                "Chromeウィンドウを {0} 個検出しました。",
                chromeWindows.Count);

            if (chromeWindows.Count == 0) {
                System.Console.WriteLine(
                    "配置対象のChromeウィンドウが見つかりませんでした。");

                WaitForExit();
                return;
            }

            foreach (ChromeWindow window in chromeWindows) {
                System.Console.WriteLine(
                    "Handle=0x{0:X}, 位置=({1}, {2}), タイトル={3}",
                    window.Handle.ToInt64(),
                    window.Rect.Left,
                    window.Rect.Top,
                    window.Title);
            }

            ArrangeWindows(chromeWindows);

            System.Console.WriteLine();
            System.Console.WriteLine(
                "Chromeウィンドウの配置が完了しました。");

            WaitForExit();
        }

        /// <summary>
        /// Chromeウィンドウを、ウィンドウ数に応じて均等に配置します。
        /// </summary>
        /// <param name="chromeWindows">
        /// 配置対象となるChromeウィンドウの一覧です。
        /// </param>
        private static void ArrangeWindows(
            IList<ChromeWindow> chromeWindows) {
            int windowCount = chromeWindows.Count;

            // 1行あたり最大6個になるよう、必要な行数を求める。
            int rowCount =
                (windowCount + MaxColumns - 1) / MaxColumns;

            // 各行に配置する基本個数を求める。
            int baseWindowCountPerRow =
                windowCount / rowCount;

            // 割り切れない分は、上の行から1個ずつ追加する。
            int additionalWindowRowCount =
                windowCount % rowCount;

            System.Console.WriteLine();
            System.Console.WriteLine(
                "配置行数: {0}",
                rowCount);

            int windowIndex = 0;

            for (int row = 0; row < rowCount; row++) {
                int windowCountInCurrentRow =
                    baseWindowCountPerRow +
                    (row < additionalWindowRowCount ? 1 : 0);

                System.Console.WriteLine(
                    "{0}段目のウィンドウ数: {1}",
                    row + 1,
                    windowCountInCurrentRow);

                for (
                    int column = 0;
                    column < windowCountInCurrentRow;
                    column++) {
                    ChromeWindow window =
                        chromeWindows[windowIndex];

                    // 行内のウィンドウ数に応じて、
                    // X座標を均等に割り当てる。
                    int x =
                        DesktopLeft +
                        DesktopWidth *
                        column /
                        windowCountInCurrentRow;

                    // 全行数に応じて、
                    // Y座標を均等に割り当てる。
                    int y =
                        DesktopTop +
                        DesktopHeight *
                        row /
                        rowCount;

                    MoveWindow(
                        window,
                        windowIndex,
                        row,
                        column,
                        x,
                        y);

                    windowIndex++;
                }
            }
        }

        /// <summary>
        /// 指定されたChromeウィンドウを移動します。
        /// </summary>
        private static void MoveWindow(
            ChromeWindow window,
            int windowIndex,
            int row,
            int column,
            int x,
            int y) {
            // 最大化または最小化されている場合は、
            // 座標指定を有効にするため通常表示へ戻す。
            if (IsIconic(window.Handle) ||
                IsZoomed(window.Handle)) {
                ShowWindow(
                    window.Handle,
                    SwRestore);
            }

            bool succeeded = SetWindowPos(
                window.Handle,
                IntPtr.Zero,
                x,
                y,
                0,
                0,
                SwpNoSize |
                SwpNoZOrder |
                SwpNoActivate);

            if (!succeeded) {
                int errorCode =
                    Marshal.GetLastWin32Error();

                System.Console.WriteLine(
                    "[{0:00}] 移動失敗: 行={1}, 列={2}, " +
                    "座標=({3}, {4}), エラーコード={5}, タイトル={6}",
                    windowIndex + 1,
                    row + 1,
                    column + 1,
                    x,
                    y,
                    errorCode,
                    window.Title);

                return;
            }

            System.Console.WriteLine(
                "[{0:00}] 移動完了: 行={1}, 列={2}, " +
                "座標=({3}, {4}), タイトル={5}",
                windowIndex + 1,
                row + 1,
                column + 1,
                x,
                y,
                window.Title);
        }

        /// <summary>
        /// 表示中のトップレベルウィンドウから、
        /// Chromeのウィンドウを取得します。
        /// </summary>
        private static List<ChromeWindow> GetChromeWindows() {
            List<ChromeWindow> result =
                new List<ChromeWindow>();

            EnumWindows(
                delegate (
                    IntPtr windowHandle,
                    IntPtr parameter) {
                        if (!IsWindowVisible(windowHandle)) {
                            return true;
                        }

                        string className =
                            GetWindowClassName(windowHandle);

                        if (!string.Equals(
                                className,
                                "Chrome_WidgetWin_1",
                                StringComparison.Ordinal)) {
                            return true;
                        }

                        uint processId;

                        GetWindowThreadProcessId(
                            windowHandle,
                            out processId);

                        try {
                            using (Process process =
                                   Process.GetProcessById(
                                       (int)processId)) {
                                if (!string.Equals(
                                        process.ProcessName,
                                        "chrome",
                                        StringComparison.OrdinalIgnoreCase)) {
                                    return true;
                                }
                            }
                        } catch (ArgumentException) {
                            // 列挙中にプロセスが終了した場合は無視する。
                            return true;
                        } catch (InvalidOperationException) {
                            return true;
                        }

                        string title =
                            GetWindowTitle(windowHandle);

                        // タイトルのないChrome内部ウィンドウを除外する。
                        if (string.IsNullOrWhiteSpace(title)) {
                            return true;
                        }

                        Rect rect;

                        if (!GetWindowRect(
                                windowHandle,
                                out rect)) {
                            return true;
                        }

                        result.Add(
                            new ChromeWindow(
                                windowHandle,
                                title,
                                rect));

                        return true;
                    },
                IntPtr.Zero);

            return result;
        }

        /// <summary>
        /// ディスプレイの拡大率が100%以外の場合でも、
        /// 物理ピクセルを基準に座標を扱えるようにします。
        /// </summary>
        private static void EnableDpiAwareness() {
            try {
                SetProcessDpiAwarenessContext(
                    DpiAwarenessContextPerMonitorAwareV2);
            } catch (EntryPointNotFoundException) {
                try {
                    SetProcessDPIAware();
                } catch (EntryPointNotFoundException) {
                    // DPI設定に失敗しても配置処理は続行する。
                }
            }
        }

        private static string GetWindowClassName(
            IntPtr windowHandle) {
            StringBuilder builder =
                new StringBuilder(256);

            GetClassName(
                windowHandle,
                builder,
                builder.Capacity);

            return builder.ToString();
        }

        private static string GetWindowTitle(
            IntPtr windowHandle) {
            int length =
                GetWindowTextLength(windowHandle);

            if (length <= 0) {
                return string.Empty;
            }

            StringBuilder builder =
                new StringBuilder(length + 1);

            GetWindowText(
                windowHandle,
                builder,
                builder.Capacity);

            return builder.ToString();
        }

        private static void WaitForExit() {
            System.Console.WriteLine();
            System.Console.WriteLine(
                "Enterキーを押すと終了します。");

            System.Console.ReadLine();
        }

        private sealed class ChromeWindow {
            public ChromeWindow(
                IntPtr handle,
                string title,
                Rect rect) {
                Handle = handle;
                Title = title;
                Rect = rect;
            }

            public IntPtr Handle { get; private set; }

            public string Title { get; private set; }

            public Rect Rect { get; private set; }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private delegate bool EnumWindowsProc(
            IntPtr windowHandle,
            IntPtr parameter);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumWindows(
            EnumWindowsProc enumFunction,
            IntPtr parameter);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(
            IntPtr windowHandle);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(
            IntPtr windowHandle);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsZoomed(
            IntPtr windowHandle);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ShowWindow(
            IntPtr windowHandle,
            int command);

        [DllImport(
            "user32.dll",
            SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(
            IntPtr windowHandle,
            IntPtr insertAfterWindow,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(
            IntPtr windowHandle,
            out uint processId);

        [DllImport(
            "user32.dll",
            CharSet = CharSet.Unicode)]
        private static extern int GetClassName(
            IntPtr windowHandle,
            StringBuilder className,
            int maximumCount);

        [DllImport(
            "user32.dll",
            CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLength(
            IntPtr windowHandle);

        [DllImport(
            "user32.dll",
            CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(
            IntPtr windowHandle,
            StringBuilder windowText,
            int maximumCount);

        [DllImport(
            "user32.dll",
            SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(
            IntPtr windowHandle,
            out Rect rect);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetProcessDpiAwarenessContext(
            IntPtr dpiContext);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetProcessDPIAware();
    }
}
