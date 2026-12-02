// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;

#if UNITY_EDITOR_WIN
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
#endif

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Diagnostics for the "editor main thread is blocked" case (typically a modal
    /// dialog such as "The open scene(s) have been modified externally"). Everything
    /// here runs on BACKGROUND threads — that is the whole point: when the main
    /// thread is wedged, these are the only diagnostics we can still produce.
    ///
    /// Windows-only where it matters; on other editor platforms the probes return
    /// null and the caller falls back to a generic message.
    /// </summary>
    internal static class BlockedEditorProbe
    {
        #region Public Methods

        /// <summary>
        /// Returns the title of the dialog window that appears to be blocking the
        /// editor, or null when none is found (or on non-Windows editors).
        /// </summary>
        public static string DescribeBlockingDialog()
        {
#if UNITY_EDITOR_WIN
            try
            {
                return FindDialogTitle();
            }
            catch
            {
                return null;
            }
#else
            return null;
#endif
        }

        /// <summary>
        /// Captures the editor main window's on-screen pixels from a background
        /// thread and returns the standard image sentinel JSON
        /// ({"__image":true,"base64":...,"media_type":"image/png"}), or null when
        /// capture is not possible (non-Windows, minimised window, GDI failure).
        /// Because this reads the screen, whatever dialog is covering the editor
        /// is included — which is exactly what the client needs to see.
        /// </summary>
        public static string TryCaptureEditorScreenPng()
        {
#if UNITY_EDITOR_WIN
            try
            {
                byte[] png = CaptureMainWindowPng();
                if (png == null) return null;
                return "{\"__image\":true,\"base64\":\"" + Convert.ToBase64String(png) +
                       "\",\"media_type\":\"image/png\"}";
            }
            catch
            {
                return null;
            }
#else
            return null;
#endif
        }

        /// <summary>
        /// Wakes the editor's OS message loop so EditorApplication.update ticks even
        /// while the editor is unfocused and idle. WM_NULL is a no-op message, but
        /// posting it wakes the pump, and Unity runs a tick when it processes
        /// messages. Safe from any thread; does nothing on non-Windows editors.
        /// </summary>
        public static void NudgeEditorMessagePump()
        {
#if UNITY_EDITOR_WIN
            try
            {
                IntPtr mainWindow = Process.GetCurrentProcess().MainWindowHandle;
                if (mainWindow != IntPtr.Zero)
                    PostMessage(mainWindow, WM_NULL, IntPtr.Zero, IntPtr.Zero);
            }
            catch { }
#endif
        }

        /// <summary>
        /// Closes any socket handle in THIS process still locally bound to a port in
        /// [<paramref name="minPort"/>, <paramref name="maxPort"/>]. When a domain
        /// reload kills the server while requests are in flight, the old domain can
        /// leak its listener and connection sockets: the handles survive the domain,
        /// nothing ever answers on the port again (connects hang, so clients see
        /// timeouts), and no amount of waiting frees it — previously only a full
        /// editor restart recovered. The handles belong to this process, so they can
        /// be enumerated (NtQueryInformationProcess) and closed without any
        /// elevation; sockets in other processes are untouchable by construction.
        /// NOT CALLED BY THE SERVER since 1.3.1: closing sockets by raw handle
        /// beneath Mono's runtime was confirmed live (2026-08-22) to poison the
        /// socket IO layer process-wide — a hung, abandoned reclaim walk was
        /// immediately followed by every bind on every port hanging until the
        /// editor was restarted. Kept for MANUAL diagnostics only; prefer the
        /// managed endpoint sweep in UnityMcpServer.ForceCloseMonoEndpointSockets.
        /// Returns the number of handles closed (0 on non-Windows editors).
        /// </summary>
        public static int TryReclaimOwnPortSockets(int minPort, int maxPort, out string summary)
        {
#if UNITY_EDITOR_WIN
            try
            {
                return ReclaimOwnPortSockets(minPort, maxPort, out summary);
            }
            catch (Exception ex)
            {
                summary = "reclaim threw: " + ex.GetType().Name + ": " + ex.Message;
                return 0;
            }
#else
            summary = "not supported on this platform";
            return 0;
#endif
        }

        #endregion

#if UNITY_EDITOR_WIN
        #region Private Methods — leaked socket reclaim

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(
            IntPtr processHandle, int processInformationClass,
            IntPtr processInformation, int processInformationLength, out int returnLength);

        [DllImport("ws2_32.dll", SetLastError = true)]
        private static extern int getsockname(IntPtr socket, byte[] name, ref int nameLen);

        [DllImport("ws2_32.dll")]
        private static extern int closesocket(IntPtr socket);

        private static int ReclaimOwnPortSockets(int minPort, int maxPort, out string summary)
        {
            const int PROCESS_HANDLE_INFORMATION    = 51;                      // Win8+
            const int STATUS_INFO_LENGTH_MISMATCH   = unchecked((int)0xC0000004);
            const int HEADER_SIZE = 16;   // PROCESS_HANDLE_SNAPSHOT_INFORMATION x64: NumberOfHandles + Reserved
            const int ENTRY_SIZE  = 40;   // PROCESS_HANDLE_TABLE_ENTRY_INFO x64
            IntPtr self = (IntPtr)(-1);   // GetCurrentProcess pseudo-handle

            int size = 256 * 1024;
            IntPtr buffer = IntPtr.Zero;
            try
            {
                int status;
                while (true)
                {
                    buffer = Marshal.AllocHGlobal(size);
                    status = NtQueryInformationProcess(
                        self, PROCESS_HANDLE_INFORMATION, buffer, size, out int returnLength);
                    if (status != STATUS_INFO_LENGTH_MISMATCH) break;
                    Marshal.FreeHGlobal(buffer);
                    buffer = IntPtr.Zero;
                    size = Math.Max(size * 2, returnLength + 64 * 1024);
                }
                if (status != 0)
                {
                    summary = $"handle enumeration failed, NTSTATUS 0x{status:X8}";
                    return 0;
                }

                long handleCount = Marshal.ReadIntPtr(buffer).ToInt64();
                int sockets = 0, matched = 0, closed = 0;
                var addr = new byte[128]; // sockaddr_storage

                for (long i = 0; i < handleCount; i++)
                {
                    IntPtr handle = Marshal.ReadIntPtr(buffer, (int)(HEADER_SIZE + i * ENTRY_SIZE));

                    // Non-socket handles fail getsockname (WSAENOTSOCK) and are skipped.
                    int len = addr.Length;
                    if (getsockname(handle, addr, ref len) != 0) continue;

                    // Only TCP/IP families: for anything else (unix sockets, hyper-v)
                    // bytes 2-3 are not a port and a coincidental match would close
                    // an unrelated live socket.
                    int family = addr[0] | (addr[1] << 8);
                    if (family != 2 && family != 23) continue; // AF_INET / AF_INET6
                    sockets++;

                    // sockaddr layout is family (2 bytes) then port in network byte
                    // order (2 bytes) for both AF_INET and AF_INET6.
                    int boundPort = (addr[2] << 8) | addr[3];
                    if (boundPort < minPort || boundPort > maxPort) continue;
                    matched++;

                    if (closesocket(handle) == 0) closed++;
                }
                summary = $"{handleCount} handles, {sockets} inet sockets, " +
                          $"{matched} bound to ports {minPort}–{maxPort}, {closed} closed";
                return closed;
            }
            finally
            {
                if (buffer != IntPtr.Zero) Marshal.FreeHGlobal(buffer);
            }
        }

        #endregion

        #region Private Methods — dialog probe

        private const uint WM_NULL = 0x0000;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool IsWindowEnabled(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect lpRect);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }

        private static string FindDialogTitle()
        {
            FindDialogWindow(out string title);
            return title;
        }

        private static IntPtr FindDialogWindow(out string title)
        {
            int pid = Process.GetCurrentProcess().Id;
            IntPtr mainWindow = Process.GetCurrentProcess().MainWindowHandle;
            IntPtr dialog = IntPtr.Zero;
            string found = null;

            EnumWindows((hWnd, lParam) =>
            {
                if (hWnd == mainWindow || !IsWindowVisible(hWnd) || !IsWindowEnabled(hWnd))
                    return true;

                GetWindowThreadProcessId(hWnd, out uint windowPid);
                if (windowPid != pid)
                    return true;

                // Native dialogs use the #32770 window class; that is what Unity's
                // "modified externally" / "save scene" prompts are.
                var className = new StringBuilder(64);
                GetClassName(hWnd, className, className.Capacity);
                if (className.ToString() != "#32770")
                    return true;

                var text = new StringBuilder(256);
                GetWindowText(hWnd, text, text.Capacity);
                if (text.Length > 0)
                {
                    dialog = hWnd;
                    found = text.ToString();
                    return false; // stop enumerating
                }
                return true;
            }, IntPtr.Zero);

            title = found;
            return dialog;
        }

        #endregion

        #region Private Methods — screen capture

        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);

        private const uint PW_RENDERFULLCONTENT = 0x00000002; // include DWM/GPU-composited content
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BitmapInfo pbmi, uint usage, out IntPtr ppvBits, IntPtr hSection, uint offset);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);
        [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr hdcDest, int x, int y, int cx, int cy, IntPtr hdcSrc, int x1, int y1, uint rop);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr ho);

        private const uint SRCCOPY = 0x00CC0020;

        [StructLayout(LayoutKind.Sequential)]
        private struct BitmapInfo
        {
            public int Size;
            public int Width;
            public int Height;
            public short Planes;
            public short BitCount;
            public int Compression;
            public int SizeImage;
            public int XPelsPerMeter;
            public int YPelsPerMeter;
            public int ClrUsed;
            public int ClrImportant;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
            public byte[] Colors;
        }

        private static byte[] CaptureMainWindowPng()
        {
            IntPtr mainWindow = Process.GetCurrentProcess().MainWindowHandle;
            if (mainWindow == IntPtr.Zero || !GetWindowRect(mainWindow, out NativeRect rect))
                return null;

            int width = rect.Right - rect.Left;
            int height = rect.Bottom - rect.Top;
            if (width <= 0 || height <= 0 || width > 8192 || height > 8192)
                return null;

            IntPtr screenDc = GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero) return null;

            IntPtr memDc = IntPtr.Zero, dib = IntPtr.Zero, oldObj = IntPtr.Zero;
            try
            {
                memDc = CreateCompatibleDC(screenDc);
                dib = CreateDib(memDc, width, height, out IntPtr bits);
                if (dib == IntPtr.Zero || bits == IntPtr.Zero) return null;
                oldObj = SelectObject(memDc, dib);

                // PrintWindow renders the editor's own surface even when another
                // application's window is covering it on screen — a screen-region
                // blit would capture the occluding window instead of the editor.
                bool captured = PrintWindow(mainWindow, memDc, PW_RENDERFULLCONTENT);
                if (!captured)
                    captured = BitBlt(memDc, 0, 0, width, height, screenDc, rect.Left, rect.Top, SRCCOPY);
                if (!captured) return null;

                // The blocking dialog is its own top-level window, so composite it
                // over the editor at its on-screen offset.
                IntPtr dialogWindow = FindDialogWindow(out _);
                if (dialogWindow != IntPtr.Zero && GetWindowRect(dialogWindow, out NativeRect dialogRect))
                {
                    int dw = dialogRect.Right - dialogRect.Left;
                    int dh = dialogRect.Bottom - dialogRect.Top;
                    if (dw > 0 && dh > 0 && dw <= width && dh <= height)
                    {
                        IntPtr dlgDc = IntPtr.Zero, dlgDib = IntPtr.Zero, dlgOld = IntPtr.Zero;
                        try
                        {
                            dlgDc = CreateCompatibleDC(screenDc);
                            dlgDib = CreateDib(dlgDc, dw, dh, out IntPtr dlgBits);
                            if (dlgDib != IntPtr.Zero)
                            {
                                dlgOld = SelectObject(dlgDc, dlgDib);
                                if (PrintWindow(dialogWindow, dlgDc, PW_RENDERFULLCONTENT))
                                {
                                    int dx = dialogRect.Left - rect.Left;
                                    int dy = dialogRect.Top - rect.Top;
                                    // Clamp fully inside the editor image; a dialog centred on
                                    // another monitor still lands somewhere visible.
                                    dx = Math.Max(0, Math.Min(dx, width - dw));
                                    dy = Math.Max(0, Math.Min(dy, height - dh));
                                    BitBlt(memDc, dx, dy, dw, dh, dlgDc, 0, 0, SRCCOPY);
                                }
                            }
                        }
                        finally
                        {
                            if (dlgOld != IntPtr.Zero) SelectObject(dlgDc, dlgOld);
                            if (dlgDib != IntPtr.Zero) DeleteObject(dlgDib);
                            if (dlgDc != IntPtr.Zero) DeleteDC(dlgDc);
                        }
                    }
                }

                var bgra = new byte[width * height * 4];
                Marshal.Copy(bits, bgra, 0, bgra.Length);
                return EncodePng(bgra, width, height);
            }
            finally
            {
                if (oldObj != IntPtr.Zero) SelectObject(memDc, oldObj);
                if (dib != IntPtr.Zero) DeleteObject(dib);
                if (memDc != IntPtr.Zero) DeleteDC(memDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private static IntPtr CreateDib(IntPtr dc, int width, int height, out IntPtr bits)
        {
            var bmi = new BitmapInfo
            {
                Size = 40, // BITMAPINFOHEADER
                Width = width,
                Height = -height, // negative = top-down rows
                Planes = 1,
                BitCount = 32,
                Compression = 0, // BI_RGB
                Colors = new byte[4]
            };
            return CreateDIBSection(dc, ref bmi, 0, out bits, IntPtr.Zero, 0);
        }

        #endregion

        #region Private Methods — minimal PNG encoder

        /// <summary>
        /// Minimal RGB PNG encoder (color type 2, filter 0, zlib via DeflateStream).
        /// Texture2D.EncodeToPNG needs the main thread — the one thing we don't have.
        /// </summary>
        private static byte[] EncodePng(byte[] bgra, int width, int height)
        {
            // Raw scanlines: filter byte 0 + RGB triplets (drop the junk GDI alpha).
            var raw = new byte[height * (1 + width * 3)];
            int p = 0;
            for (int y = 0; y < height; y++)
            {
                raw[p++] = 0;
                int row = y * width * 4;
                for (int x = 0; x < width; x++)
                {
                    int i = row + x * 4;
                    raw[p++] = bgra[i + 2]; // R
                    raw[p++] = bgra[i + 1]; // G
                    raw[p++] = bgra[i];     // B
                }
            }

            byte[] deflated;
            using (var ms = new MemoryStream())
            {
                using (var ds = new DeflateStream(ms, CompressionMode.Compress, true))
                {
                    ds.Write(raw, 0, raw.Length);
                }
                deflated = ms.ToArray();
            }

            // zlib wrapper: header + raw deflate + adler32 of the uncompressed data
            var idat = new byte[2 + deflated.Length + 4];
            idat[0] = 0x78;
            idat[1] = 0x01;
            Buffer.BlockCopy(deflated, 0, idat, 2, deflated.Length);
            WriteBigEndian(idat, idat.Length - 4, Adler32(raw));

            using (var png = new MemoryStream())
            {
                png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);

                var ihdr = new byte[13];
                WriteBigEndian(ihdr, 0, (uint)width);
                WriteBigEndian(ihdr, 4, (uint)height);
                ihdr[8] = 8;  // bit depth
                ihdr[9] = 2;  // color type: truecolor RGB
                WriteChunk(png, "IHDR", ihdr);
                WriteChunk(png, "IDAT", idat);
                WriteChunk(png, "IEND", new byte[0]);
                return png.ToArray();
            }
        }

        private static void WriteChunk(Stream s, string type, byte[] data)
        {
            var header = new byte[8];
            WriteBigEndian(header, 0, (uint)data.Length);
            header[4] = (byte)type[0];
            header[5] = (byte)type[1];
            header[6] = (byte)type[2];
            header[7] = (byte)type[3];
            s.Write(header, 0, 8);
            s.Write(data, 0, data.Length);

            uint crc = Crc32(header, 4, 4, 0xFFFFFFFF);
            crc = Crc32(data, 0, data.Length, crc);
            var crcBytes = new byte[4];
            WriteBigEndian(crcBytes, 0, crc ^ 0xFFFFFFFF);
            s.Write(crcBytes, 0, 4);
        }

        private static void WriteBigEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset]     = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8);
            buffer[offset + 3] = (byte)value;
        }

        private static uint Adler32(byte[] data)
        {
            const uint MOD = 65521;
            uint a = 1, b = 0;
            for (int i = 0; i < data.Length; i++)
            {
                a = (a + data[i]) % MOD;
                b = (b + a) % MOD;
            }
            return (b << 16) | a;
        }

        private static uint[] _crcTable;

        private static uint Crc32(byte[] data, int offset, int count, uint crc)
        {
            if (_crcTable == null)
            {
                _crcTable = new uint[256];
                for (uint n = 0; n < 256; n++)
                {
                    uint c = n;
                    for (int k = 0; k < 8; k++)
                        c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
                    _crcTable[n] = c;
                }
            }
            for (int i = 0; i < count; i++)
                crc = _crcTable[(crc ^ data[offset + i]) & 0xFF] ^ (crc >> 8);
            return crc;
        }

        #endregion
#endif
    }
}
