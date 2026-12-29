// Window2Desktop Tray Controller (kurz W2D Tray Controller, früher „Desktop-Werfer“) – Fenster per Ziehen oder Tastenkürzel
// auf einen anderen virtuellen Desktop verschieben.
// © 2026 Andreas Stegmann · MIT-Lizenz
//
// Kompiliert mit dem in Windows enthaltenen csc.exe (C# 5!) – siehe build.bat.
// Optik wie AV Tray Controller: Palette, Theme, ModernRenderer, ModernForm/ModernButton, FluentIcons und die
// Statuskarte sind von dort übernommen (gleiche Maße und Farben).
//
// Windows bietet keine offizielle Schnittstelle, um FREMDE Fenster auf einen anderen Desktop zu schieben.
// Wie alle Tools dieser Art nutzt das Programm die internen Shell-Schnittstellen (IVirtualDesktopManagerInternal).
// Deren Kennungen ändern sich mit großen Windows-Updates → Abschnitt „Virtuelle Desktops“, Tabelle Variants.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using WinTimer = System.Windows.Forms.Timer;

[assembly: AssemblyTitle("Window2Desktop Tray Controller")]
[assembly: AssemblyProduct("Window2Desktop Tray Controller")]
[assembly: AssemblyCopyright("© 2026 Andreas Stegmann")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace W2DTrayController
{
    // =======================================================================
    // Programmstart
    // =======================================================================
    static class Program
    {
        // Name (Andi, 26.12.2026): voll „Window2Desktop Tray Controller“ (Familie mit „AV Tray Controller“),
        // kurz „W2D Tray Controller“ (Tooltip); Id für EXE, Registry, Autostart, Mutex
        public const string Name = "Window2Desktop Tray Controller";
        public const string ShortName = "W2D Tray Controller";
        public const string Id = "W2DTrayController";

        [STAThread]
        static void Main(string[] args)
        {
            // Build-Hilfe: Programmsymbol (Logo) als .ico schreiben – build.bat erzeugt so assets\app.ico aus dem Code,
            // statt es nachzuzeichnen; Installer und EXE bekommen damit dasselbe Symbol wie das Info-Fenster
            if (args.Length == 2 && args[0] == "--write-icon")
            {
                Dpi.Init();
                IconArt.WriteIco(args[1], new[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 });
                return;
            }
            bool created;
            using (var mutex = new Mutex(true, @"Local\" + Id, out created))
            {
                if (!created)
                {
                    L.Init();
                    MessageBox.Show(L.T("app.running"), Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Dpi.Init();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp());
                GC.KeepAlive(mutex);
            }
        }
    }

    // =======================================================================
    // Windows-Funktionen
    // =======================================================================
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int CX, CY; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }
        [StructLayout(LayoutKind.Sequential)]
        public struct WINDOWPLACEMENT { public int length, flags, showCmd; public POINT ptMin, ptMax; public RECT rcNormal; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        public delegate void WinEventProc(IntPtr hook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr mon, int type, out uint x, out uint y);
        [DllImport("ole32.dll")] public static extern int CoCreateInstance(ref Guid clsid, IntPtr outer, uint ctx, ref Guid iid, out IntPtr ppv);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc proc, uint pid, uint tid, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT p, uint flags);
        [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);
        [DllImport("user32.dll")] public static extern bool GetWindowPlacement(IntPtr hwnd, ref WINDOWPLACEMENT wp);
        [DllImport("user32.dll")] public static extern bool SetWindowPlacement(IntPtr hwnd, ref WINDOWPLACEMENT wp);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hwnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int cmd);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint action, uint param, ref bool value, uint ini);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll")]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dst, ref POINT pos, ref SIZE size, IntPtr src,
            ref POINT srcPos, int key, ref BLENDFUNCTION blend, int flags);

        public static bool KeyDown(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

        public static string ClassOf(IntPtr hwnd)
        {
            var sb = new StringBuilder(256);
            GetClassName(hwnd, sb, sb.Capacity);
            return sb.ToString();
        }

        // Fertiges 32-Bit-Bild (mit Alphakanal) in ein Layered Window schieben
        public static void PushLayered(IntPtr hwnd, Bitmap bmp, int x, int y, byte alpha)
        {
            IntPtr screen = GetDC(IntPtr.Zero);
            IntPtr mem = CreateCompatibleDC(screen);
            IntPtr hbmp = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr old = SelectObject(mem, hbmp);
            try
            {
                var size = new SIZE { CX = bmp.Width, CY = bmp.Height };
                var src = new POINT();
                var pos = new POINT { X = x, Y = y };
                var blend = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = alpha, AlphaFormat = 1 };
                UpdateLayeredWindow(hwnd, screen, ref pos, ref size, mem, ref src, 0, ref blend, 2);   // ULW_ALPHA
            }
            finally
            {
                SelectObject(mem, old);
                DeleteObject(hbmp);
                DeleteDC(mem);
                ReleaseDC(IntPtr.Zero, screen);
            }
        }
    }

    // Bildschirmskalierung wie im AV Tray Controller: Prozess „System-DPI“, Fenster in 96-DPI-Einheiten aufgebaut
    // und hochskaliert (Dpi.F). Nur die Desktop-Auswahl rechnet pro Monitor (EnterPerMonitor), weil sie dort
    // erscheint, wo gerade gezogen wird.
    static class Dpi
    {
        public static float F = 1f;
        static bool noThreadContext;

        public static void Init()
        {
            try { Native.SetProcessDPIAware(); } catch (Exception) { }
            try { using (var g = Graphics.FromHwnd(IntPtr.Zero)) F = g.DpiX / 96f; } catch (Exception) { F = 1f; }
        }

        public static int S(int v) { return (int)Math.Round(v * F); }
        public static float S(float v) { return v * F; }
        public static int Logical(int px) { return (int)Math.Ceiling(px / F); }

        public static IntPtr EnterPerMonitor()
        {
            if (noThreadContext) return IntPtr.Zero;
            try
            {
                IntPtr old = Native.SetThreadDpiAwarenessContext(new IntPtr(-4));                    // PER_MONITOR_AWARE_V2
                if (old == IntPtr.Zero) old = Native.SetThreadDpiAwarenessContext(new IntPtr(-3));   // PER_MONITOR_AWARE
                return old;
            }
            catch (EntryPointNotFoundException) { noThreadContext = true; return IntPtr.Zero; }
        }

        public static void Leave(IntPtr old)
        {
            if (old == IntPtr.Zero) return;
            try { Native.SetThreadDpiAwarenessContext(old); } catch (Exception) { }
        }

        public static float ScaleOf(IntPtr monitor)
        {
            try
            {
                uint x, y;
                if (Native.GetDpiForMonitor(monitor, 0, out x, out y) == 0 && x > 0) return x / 96f;
            }
            catch (Exception) { }
            return F;
        }
    }

    // =======================================================================
    // Einstellungen (Registry HKCU\Software\W2DTrayController; frühere Namen DesktopWerfer / W2DController werden übernommen)
    // =======================================================================
    static class Settings
    {
        const string KeyPath = @"Software\W2DTrayController";
        // frühere Namen: „Desktop-Werfer“ (bis 0.4) und kurz „WindowToDesktop Controller“ (0.5-Vorabstand)
        static readonly string[] OldKeyPaths = { @"Software\W2DController", @"Software\DesktopWerfer" };
        static readonly string[] OldRunNames = { "W2DController", "Desktop-Werfer" };
        const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

        // Werte als Text; ältere Versionen schrieben DWORDs – die werden genauso gelesen
        public static string Get(string name, string def)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(KeyPath))
                {
                    object v = k == null ? null : k.GetValue(name);
                    if (v is string) return (string)v;
                    if (v is int) return ((int)v).ToString(CultureInfo.InvariantCulture);
                    return def;
                }
            }
            catch (Exception) { return def; }
        }

        public static void Put(string name, string value)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    if (value == null) k.DeleteValue(name, false);
                    else k.SetValue(name, value, RegistryValueKind.String);
                }
            }
            catch (Exception) { }
        }

        static bool GetBool(string name, bool def) { return Get(name, def ? "1" : "0") == "1"; }
        static void PutBool(string name, bool value) { Put(name, value ? "1" : "0"); }
        static int GetInt(string name, int def)
        {
            int v;
            return int.TryParse(Get(name, null), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
        }
        static void PutInt(string name, int value) { Put(name, value.ToString(CultureInfo.InvariantCulture)); }

        // ältere Werte aufräumen: 0.1 „Trigger“, 0.2/0.3 „DragKey“/„FollowDrag“/„FollowKeys“ (jetzt je zwei Kombinationen)
        public static void Migrate()
        {
            MigrateOldName();
            foreach (var n in new[] { "Trigger", "DragKey" }) Put(n, null);
        }

        // Umbenennung: Einstellungen vom jüngsten früheren Namen übernehmen (erster vorhandener in OldKeyPaths),
        // alte Schlüssel und Autostart-Einträge entfernen; Autostart mit neuem Programmpfad neu anlegen
        static void MigrateOldName()
        {
            try
            {
                bool haveNew;
                using (var nk = Registry.CurrentUser.OpenSubKey(KeyPath)) haveNew = nk != null;
                foreach (var old in OldKeyPaths)
                {
                    if (!haveNew)
                        using (var ok = Registry.CurrentUser.OpenSubKey(old))
                            if (ok != null)
                            {
                                using (var target = Registry.CurrentUser.CreateSubKey(KeyPath))
                                    foreach (var n in ok.GetValueNames()) target.SetValue(n, ok.GetValue(n), ok.GetValueKind(n));
                                haveNew = true;
                            }
                    Registry.CurrentUser.DeleteSubKeyTree(old, false);
                }
            }
            catch (Exception) { }
            try
            {
                bool hadOld = false;
                using (var k = Registry.CurrentUser.OpenSubKey(RunPath, true))
                    if (k != null)
                        foreach (var n in OldRunNames)
                            if (k.GetValue(n) != null) { hadOld = true; k.DeleteValue(n, false); }
                if (hadOld) Autostart = true;   // neuer Eintrag mit dem neuen Programmpfad
            }
            catch (Exception) { }
        }

        // ---------- Ziehen ----------
        // Tasten beim Ziehen (DragCombo-Bitmaske): verschieben und mitwechseln / verschieben, hier bleiben; 0 = nicht belegt
        public static int DragFollow { get { return GetInt("DragFollow", DragCombo.Ctrl); } set { PutInt("DragFollow", value); } }
        public static int DragStay { get { return GetInt("DragStay", DragCombo.Ctrl | DragCombo.Alt); } set { PutInt("DragStay", value); } }
        // Einfacher Modus (Standard): eine Kombination, Schalter „mitwechseln“. Fortgeschritten: zwei Kombinationen.
        public static bool DragExpert { get { return GetBool("DragExpert", false); } set { PutBool("DragExpert", value); } }
        public static bool FollowDrag { get { return GetBool("FollowDrag", true); } set { PutBool("FollowDrag", value); } }
        public static bool ShowNewTile { get { return GetBool("ShowNewTile", true); } set { PutBool("ShowNewTile", value); } }

        // Wann erscheint die Desktop-Auswahl: Taste gedrückt halten / Taste antippen (umschalten) / immer beim Ziehen
        public const string TriggerHold = "hold", TriggerToggle = "toggle", TriggerAuto = "auto";
        public static readonly string[] PickerTriggers = { TriggerHold, TriggerToggle, TriggerAuto };
        public static string PickerTrigger
        {
            get { string v = Get("PickerTrigger", TriggerHold); return Array.IndexOf(PickerTriggers, v) >= 0 ? v : TriggerHold; }
            set { Put("PickerTrigger", value); }
        }
        // Größe der Desktop-Auswahl (Faktor auf Kacheln, Schrift, Abstände)
        public static readonly string[] PickerSizes = { "xs", "s", "m", "l" };   // xs = schmale Leiste
        public static string PickerSize
        {
            get { string v = Get("PickerSize", "m"); return Array.IndexOf(PickerSizes, v) >= 0 ? v : "m"; }
            set { Put("PickerSize", value); }
        }
        // Leiste (xs) mit derselben Schrift wie „klein“ (Faktor 0,8), ihre Kacheln sind eigene Maße
        public static float PickerScale { get { string v = PickerSize; return v == "s" || v == "xs" ? 0.8f : v == "l" ? 1.25f : 1f; } }

        // Position der Desktop-Auswahl: 3 × 3 wie die Meldungen (tl … br) oder am Mauszeiger mit einstellbarem Abstand.
        // Bis 0.5: "top"/"center"/"bottom"/"mouse" – wird als tc/mc/bc bzw. „am Mauszeiger“ gelesen.
        public static string PickerPosition
        {
            get
            {
                string v = Get("PickerPosition", "mc");
                if (Array.IndexOf(MessagePositions, v) >= 0) return v;
                return v == "top" ? "tc" : v == "bottom" ? "bc" : "mc";
            }
            set { Put("PickerPosition", value); }
        }
        public static bool PickerAtMouse
        {
            get { string v = Get("PickerAtMouse", null); return v == null ? Get("PickerPosition", "") == "mouse" : v == "1"; }
            set { PutBool("PickerAtMouse", value); }
        }
        public static readonly string[] PickerDistances = { "s", "m", "l", "xl" };
        public static string PickerDistance
        {
            get { string v = Get("PickerDistance", "m"); return Array.IndexOf(PickerDistances, v) >= 0 ? v : "m"; }
            set { Put("PickerDistance", value); }
        }
        // Abstand zwischen Mauszeiger und Auswahl (logische Pixel); nie 0 – sonst läge die Auswahl unter dem Zeiger
        public static int PickerDistancePixels { get { string v = PickerDistance; return v == "s" ? 16 : v == "l" ? 64 : v == "xl" ? 120 : 32; } }

        // Fenster beim Ziehen verkleinern: aus / solange die Taste gedrückt ist ("picker") / erst über einer Desktop-Kachel
        public const string ShrinkOff = "off", ShrinkPicker = "picker", ShrinkTile = "tile";
        public static readonly string[] ShrinkModes = { ShrinkOff, ShrinkPicker, ShrinkTile };
        public static string ShrinkMode
        {
            get { string v = Get("ShrinkMode", ShrinkTile); return Array.IndexOf(ShrinkModes, v) >= 0 ? v : ShrinkTile; }
            set { Put("ShrinkMode", value); }
        }

        // Größe des verkleinerten Fensters (längere Seite): sehr klein 170, klein 260, mittel 380 px (bei 100 %)
        public static readonly string[] ShrinkSizes = { "xs", "s", "m" };
        public static string ShrinkSize
        {
            get { string v = Get("ShrinkSize", "xs"); return Array.IndexOf(ShrinkSizes, v) >= 0 ? v : "xs"; }   // Standard sehr klein (Andi)
            set { Put("ShrinkSize", value); }
        }
        public static int ShrinkPixels { get { string v = ShrinkSize; return v == "m" ? 380 : v == "s" ? 260 : 170; } }

        // ---------- Tastenkürzel ----------
        public static bool HotkeysEnabled { get { return GetBool("Hotkeys", true); } set { PutBool("Hotkeys", value); } }
        public static bool KeysExpert { get { return GetBool("KeysExpert", false); } set { PutBool("KeysExpert", value); } }
        public static bool FollowKeys { get { return GetBool("FollowKeys", true); } set { PutBool("FollowKeys", value); } }
        // Andi 27.12.: nach „hier bleiben“ per Tastenkürzel den Fokus beim verschobenen Fenster lassen – die Kürzel rechnen
        // dann vom Desktop des Fensters aus (weiter schieben / zurückholen); aus = Fokus an das oberste Fenster hier
        // Andi 29.12.2026: Desktop-Wechsel mit der Gleit-Animation von Windows (Strg + Win + Pfeil nachgespielt)
        public static bool AnimatedSwitch { get { return GetBool("AnimatedSwitch", true); } set { PutBool("AnimatedSwitch", value); } }
        public static bool KeysKeepFocus { get { return GetBool("KeysKeepFocus", true); } set { PutBool("KeysKeepFocus", value); } }

        // ---------- Meldungen ----------
        public static bool Messages { get { return GetBool("Messages", true); } set { PutBool("Messages", value); } }
        // wie AV Tray Controller: 3×3 Positionen, Größe klein/mittel/groß, Dauer in ms (inkl. Ein-/Ausblenden)
        public static readonly string[] MessagePositions = { "tl", "tc", "tr", "ml", "mc", "mr", "bl", "bc", "br" };
        public static string MessagePositionName(int i) { return L.T("pos." + MessagePositions[i]); }
        public static string MessagePosition
        {
            get { string v = Get("MessagePosition", "mc"); return Array.IndexOf(MessagePositions, v) >= 0 ? v : "mc"; }
            set { Put("MessagePosition", value); }
        }
        // Größen beider Meldungen XS/S/M/L (Faktoren siehe ScaleOf). Statusmeldung bis 0.4 unter "MessageSize" (s/m/l),
        // seit 0.5 unter "MessageSize2".
        public static readonly string[] MessageSizes = { "xs", "s", "m", "l" };
        public static string MessageSize
        {
            get
            {
                string v = Get("MessageSize2", null);
                if (v == null) v = Get("MessageSize", "s");   // bis 0.4: s/m/l – heute dieselben Größen (wie AV)
                return Array.IndexOf(MessageSizes, v) >= 0 ? v : "s";
            }
            set { Put("MessageSize2", value); }
        }
        // S/M/L wie AV Tray Controller (1 / 1,3 / 1,6), XS kleiner (Andi 27.12.); gilt für beide Meldungen
        public static float ScaleOf(string size) { return size == "l" ? 1.6f : size == "m" ? 1.3f : size == "xs" ? 0.8f : 1f; }
        public static float MessageScale { get { return ScaleOf(MessageSize); } }
        public static int MessageDuration
        {
            get { return Math.Max(500, Math.Min(10000, GetInt("MessageDuration", 2000))); }
            set { PutInt("MessageDuration", value); }
        }
        // große Einblendung bei jedem Desktop-Wechsel
        public static bool SwitchBanner { get { return GetBool("SwitchBanner", true); } set { PutBool("SwitchBanner", value); } }
        // Andi 27.12.: Name des Desktops in der Meldung zeigen (aus = kompakter); alle Desktops als Leiste statt nur des Ziels
        public static bool SwitchBannerName { get { return GetBool("SwitchBannerName", true); } set { PutBool("SwitchBannerName", value); } }
        public static bool SwitchBannerAll { get { return GetBool("SwitchBannerAll", false); } set { PutBool("SwitchBannerAll", value); } }
        public static int SwitchBannerDuration
        {
            get { return Math.Max(500, Math.Min(5000, GetInt("SwitchBannerDuration", 1000))); }
            set { PutInt("SwitchBannerDuration", value); }
        }
        public static string SwitchBannerPosition
        {
            get { string v = Get("SwitchBannerPosition", "mc"); return Array.IndexOf(MessagePositions, v) >= 0 ? v : "mc"; }
            set { Put("SwitchBannerPosition", value); }
        }
        public static string SwitchBannerSize
        {
            get { string v = Get("SwitchBannerSize", "m"); return Array.IndexOf(MessageSizes, v) >= 0 ? v : "m"; }
            set { Put("SwitchBannerSize", value); }
        }

        // ---------- Darstellung und Farben (wie AV Tray Controller) ----------
        public static string ThemeMode
        {
            get { string v = Get("ThemeMode", Theme.ModeSystem); return v == Theme.ModeLight || v == Theme.ModeDark ? v : Theme.ModeSystem; }
            set { Put("ThemeMode", value); }
        }
        public const string LookWindows = "windows", LookColor = "color";
        public static string IconLook { get { return Get("IconLook", LookWindows) == LookColor ? LookColor : LookWindows; } set { Put("IconLook", value); } }
        public static bool IconColored { get { return IconLook == LookColor; } }
        public const string EffectFlat = "flat", EffectGloss = "gloss";
        public static string IconEffect { get { return Get("IconEffect", EffectGloss) == EffectFlat ? EffectFlat : EffectGloss; } set { Put("IconEffect", value); } }
        public const string ColorAccent = "accent";
        // "accent" = Windows-Akzentfarbe oder #RRGGBB
        public static string Color { get { return Get("Color", ColorAccent); } set { Put("Color", value); } }
        // zuletzt gewählte eigene Farbe, bleibt im Feld „Eigene Farbe“
        public static string ColorCustom { get { return Get("ColorCustom", null); } set { Put("ColorCustom", value); } }

        // Tray-Symbol zeigt die Nummer des aktuellen Desktops (Bildschirm mit Zahl)
        // Desktop-Nummer im Tray-Symbol: aus / Satz 1 „Bildschirm“ (Rahmen mit Strich) / Satz 2 „Flächen“ (mit Nachbarn)
        // offInv: App-Symbol invers ohne Nummer (Andi 26.12.)
        public const string NumberOff = "off", NumberOffInv = "offInv", NumberMonitor = "monitor", NumberMonitorInv = "monitorInv", NumberTiles = "tiles";
        public static readonly string[] TrayNumberStyles = { NumberOff, NumberOffInv, NumberMonitor, NumberMonitorInv, NumberTiles };
        public static string TrayNumberStyle
        {
            get
            {
                string v = Get("TrayNumberStyle", null);
                if (v == null) v = Get("TrayNumber", "0") == "1" ? NumberTiles : NumberOff;   // bis 0.5: Schalter = heutiger Satz 2
                return Array.IndexOf(TrayNumberStyles, v) >= 0 ? v : NumberOff;
            }
            set { Put("TrayNumberStyle", value); Put("TrayNumber", null); }
        }
        public static bool TrayNumber { get { string v = TrayNumberStyle; return v != NumberOff && v != NumberOffInv; } }

        public static bool FirstRunDone { get { return GetBool("FirstRunDone", false); } set { PutBool("FirstRunDone", value); } }

        public static bool Autostart
        {
            get
            {
                try { using (var k = Registry.CurrentUser.OpenSubKey(RunPath)) return k != null && k.GetValue(Program.Id) != null; }
                catch (Exception) { return false; }
            }
            set
            {
                try
                {
                    using (var k = Registry.CurrentUser.CreateSubKey(RunPath))
                    {
                        if (value) k.SetValue(Program.Id, "\"" + Application.ExecutablePath + "\"");
                        else k.DeleteValue(Program.Id, false);
                    }
                }
                catch (Exception) { }
            }
        }
    }

    // Tasten beim Ziehen: frei aufgenommene Kombination aus Zusatztasten und Maustasten (Bitmaske).
    // Zwei Kombinationen: „verschieben und mitwechseln“ und „verschieben, hier bleiben“.
    static class DragCombo
    {
        public const int Ctrl = 1, Alt = 2, Shift = 4, Win = 8, Right = 16, Middle = 32, X1 = 64, X2 = 128;
        public const int ModeNone = 0, ModeFollow = 1, ModeStay = 2;

        // gerade gedrückte Tasten (linke Maustaste zählt nicht – mit ihr wird gezogen)
        public static int Pressed()
        {
            int m = 0;
            if (Native.KeyDown(0x11)) m |= Ctrl;
            if (Native.KeyDown(0x12)) m |= Alt;
            if (Native.KeyDown(0x10)) m |= Shift;
            if (Native.KeyDown(0x5B) || Native.KeyDown(0x5C)) m |= Win;
            if (Native.KeyDown(SystemInformation.MouseButtonsSwapped ? 0x01 : 0x02)) m |= Right;
            if (Native.KeyDown(0x04)) m |= Middle;
            if (Native.KeyDown(0x05)) m |= X1;
            if (Native.KeyDown(0x06)) m |= X2;
            return m;
        }

        public static int Match(int mask)
        {
            if (mask == 0) return ModeNone;
            // einfacher Modus: eine Kombination, ob mitgewechselt wird, entscheidet der Schalter
            if (!Settings.DragExpert)
                return mask == Settings.DragFollow ? (Settings.FollowDrag ? ModeFollow : ModeStay) : ModeNone;
            if (mask == Settings.DragFollow) return ModeFollow;
            if (mask == Settings.DragStay) return ModeStay;
            return ModeNone;
        }

        // Kombination für eine Art (im einfachen Modus gibt es keine zweite – dann 0)
        public static int MaskOf(int mode) { if (!Settings.DragExpert) return 0; return mode == ModeStay ? Settings.DragStay : mode == ModeFollow ? Settings.DragFollow : 0; }

        public static string Text(int mask)
        {
            if (mask == 0) return L.T("key.none");
            var parts = new List<string>();
            if ((mask & Ctrl) != 0) parts.Add(L.T("key.ctrl"));
            if ((mask & Win) != 0) parts.Add(L.T("key.win"));
            if ((mask & Alt) != 0) parts.Add(L.T("key.alt"));
            if ((mask & Shift) != 0) parts.Add(L.T("key.shift"));
            if ((mask & Right) != 0) parts.Add(L.T("mouse.right"));
            if ((mask & Middle) != 0) parts.Add(L.T("mouse.middle"));
            if ((mask & X1) != 0) parts.Add(L.T("mouse.x1"));
            if ((mask & X2) != 0) parts.Add(L.T("mouse.x2"));
            return string.Join(" + ", parts.ToArray());
        }

        static bool FancyZonesRunning()
        {
            try { return System.Diagnostics.Process.GetProcessesByName("PowerToys.FancyZones").Length > 0; }
            catch (Exception) { return false; }
        }

        // Bekannte Konflikte als Hinweis (null = keine bekannt)
        public static string Conflict(int mask, int other)
        {
            if (mask == 0) return null;
            if (mask == other) return L.T("drag.conflict.same");
            var list = new List<string>();
            if ((mask & Shift) != 0) list.Add(L.T(FancyZonesRunning() ? "drag.conflict.fancyZones" : "drag.conflict.fancyZonesMaybe"));
            if (mask == (Alt | Shift) || mask == (Ctrl | Shift)) list.Add(L.T("drag.conflict.language"));
            if ((mask & Win) != 0) list.Add(L.T("drag.conflict.win"));
            return list.Count == 0 ? null : string.Join(" · ", list.ToArray());
        }
    }

    // Frei belegbare Tastenkürzel: je Aktion zwei Varianten (mitwechseln / hier bleiben),
    // in der Registry als "Tasten:Taste" (HK.<id>), leer = nicht belegt, fehlt = Standard
    sealed class HotkeyAction
    {
        public string Id, Name;   // Name = Textschlüssel, ggf. mit ":Zahl" als Platzhalter
        public int Code;          // WM_HOTKEY-Kennung
        public bool Stay;         // Variante „hier bleiben“
        public uint DefMods, DefVk;
        public string Label
        {
            get
            {
                int c = Name.IndexOf(':');
                return c < 0 ? L.T(Name) : L.T(Name.Substring(0, c), Name.Substring(c + 1));
            }
        }
    }

    static class Hotkeys
    {
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint mapType);

        public const uint Alt = 0x1, Ctrl = 0x2, Shift = 0x4, Win = 0x8;
        public const int CodeLeft = 1, CodeRight = 2, CodeDesktop1 = 11, StayOffset = 100;   // CodeDesktop1 … +8 = Desktop 1 … 9
        public static readonly List<HotkeyAction> Actions = new List<HotkeyAction>();

        static Hotkeys()
        {
            // Standard (Andi, 25.12.2026): nur links/rechts belegt – mitwechseln Strg + Umschalt, hier bleiben Strg + Alt + Umschalt;
            // Desktop 1–9 bleiben frei (wer sie nutzen will, legt sie selbst fest)
            AddPair("right", "hk.right", CodeRight, 0x27, Ctrl | Shift, Ctrl | Alt | Shift);
            AddPair("left", "hk.left", CodeLeft, 0x25, Ctrl | Shift, Ctrl | Alt | Shift);
            for (int i = 1; i <= 9; i++) AddPair("d" + i, "hk.desktop:" + i, CodeDesktop1 + i - 1, 0, 0, 0);
        }

        static void AddPair(string id, string name, int code, uint vk, uint followMods, uint stayMods)
        {
            Actions.Add(new HotkeyAction { Id = id, Name = name, Code = code, Stay = false, DefMods = followMods, DefVk = vk });
            Actions.Add(new HotkeyAction { Id = id + ".stay", Name = name, Code = code + StayOffset, Stay = true, DefMods = stayMods, DefVk = vk });
        }

        public static HotkeyAction ById(string id)
        {
            foreach (var a in Actions) if (a.Id == id) return a;
            return null;
        }

        public static HotkeyAction ByCode(int code)
        {
            foreach (var a in Actions) if (a.Code == code) return a;
            return null;
        }

        public static void Get(HotkeyAction a, out uint mods, out uint vk)
        {
            string v = Settings.Get("HK." + a.Id, null);
            if (v == null) { mods = a.DefMods; vk = a.DefVk; return; }
            var parts = v.Split(':');
            if (parts.Length != 2 || !uint.TryParse(parts[0], out mods) || !uint.TryParse(parts[1], out vk) || vk == 0) { mods = 0; vk = 0; }
        }

        public static void Set(HotkeyAction a, uint mods, uint vk) { Settings.Put("HK." + a.Id, vk == 0 ? "" : mods + ":" + vk); }

        // z. B. "Strg + Win + Alt + ←"
        public static string Text(uint mods, uint vk)
        {
            if (vk == 0) return L.T("key.none");
            var parts = new List<string>();
            if ((mods & Ctrl) != 0) parts.Add(L.T("key.ctrl"));
            if ((mods & Win) != 0) parts.Add(L.T("key.win"));
            if ((mods & Alt) != 0) parts.Add(L.T("key.alt"));
            if ((mods & Shift) != 0) parts.Add(L.T("key.shift"));
            parts.Add(KeyName(vk));
            return string.Join(" + ", parts.ToArray());
        }

        static string KeyName(uint vk)
        {
            var k = (Keys)vk;
            switch (k)
            {
                // Dreiecke statt dünner Pfeile – besser zu sehen, wie auf vielen Tastaturen (Andi 27.12.); U+25C4/25BA haben
                // keine Emoji-Darstellung und sind in Segoe UI enthalten
                case Keys.Left: return "\u25C4";
                case Keys.Right: return "\u25BA";
                case Keys.Up: return "↑";
                case Keys.Down: return "↓";
                case Keys.Space: return L.T("key.space");
                case Keys.PageUp: return L.T("key.pgup");
                case Keys.PageDown: return L.T("key.pgdn");
                case Keys.Home: return L.T("key.home");
                case Keys.End: return L.T("key.end");
                case Keys.Insert: return L.T("key.ins");
                case Keys.Delete: return L.T("key.del");
                case Keys.Return: return L.T("key.enter");
                case Keys.Tab: return "Tab";
            }
            if (k >= Keys.F1 && k <= Keys.F24) return k.ToString();
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return L.T("key.num", (char)('0' + (k - Keys.NumPad0)));
            uint c = MapVirtualKey(vk, 2 /* MAPVK_VK_TO_CHAR */) & 0x7FFF;
            if (c > 32) return char.ToUpper((char)c).ToString();
            return k.ToString();
        }
    }

    // =======================================================================
    // Virtuelle Desktops (interne Shell-Schnittstellen, roh über die vtable aufgerufen)
    // =======================================================================
    sealed class VDException : Exception
    {
        public VDException(string message) : base(message) { }
    }

    sealed class DesktopInfo
    {
        public Guid Id;
        public string Name;
    }

    sealed class VDSession : IDisposable
    {
        static readonly Guid CLSID_ImmersiveShell = new Guid("C2F03A33-21F5-47FA-B4BB-156362A2F239");
        static readonly Guid SID_VDManagerInternal = new Guid("C5E0CDCA-7B6E-41B2-9FC4-D93975CC467B");
        static readonly Guid IID_IServiceProvider = new Guid("6D5140C1-7436-11CE-8034-00AA006009FA");
        static readonly Guid IID_ViewCollection = new Guid("1841C6D7-4F9D-42C0-AF41-8747538F10E5");

        sealed class Variant
        {
            public readonly string Name;
            public readonly Guid Manager, Desktop;
            public readonly int CreateSlot, RemoveSlot;
            public Variant(string name, string manager, string desktop, int createSlot, int removeSlot)
            {
                Name = name; Manager = new Guid(manager); Desktop = new Guid(desktop); CreateSlot = createSlot; RemoveSlot = removeSlot;
            }
        }

        // IVirtualDesktopManagerInternal je Windows-Version. Die ersten Methoden haben überall dieselbe Lage:
        // 3 GetCount, 4 MoveViewToDesktop, 5 CanViewMoveDesktops, 6 GetCurrentDesktop, 7 GetDesktops,
        // 8 GetAdjacentDesktop, 9 SwitchDesktop. 24H2 schiebt SwitchDesktopAndMoveForegroundView (10) ein,
        // daher liegt CreateDesktop dort auf 11, sonst auf 10. Danach Windows 11: MoveDesktop, RemoveDesktop (+2);
        // Windows 10 hat kein MoveDesktop, RemoveDesktop folgt direkt (+1). IVirtualDesktop: 3 IsViewVisible, 4 GetId.
        static readonly Variant[] Variants =
        {
            new Variant("Windows 11 24H2+", "53F5CA0B-158F-4124-900C-057158060B27", "3F07F4BE-B107-441A-AF0F-39D82529072C", 11, 13),
            new Variant("Windows 11 23H2",           "A3175F2D-239C-4BD2-8AA0-EEBA8B0B138E", "3F07F4BE-B107-441A-AF0F-39D82529072C", 10, 12),
            new Variant("Windows 10",                "F31574D6-B682-4CDC-BD56-1827860ABEC6", "FF72FFDD-BE7E-43FC-9C03-AD81681E88E4", 10, 11),
        };

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnQueryService(IntPtr self, ref Guid service, ref Guid iid, out IntPtr ppv);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnOutInt(IntPtr self, out int value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnOutPtr(IntPtr self, out IntPtr value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnPtr(IntPtr self, IntPtr a);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnPtrPtr(IntPtr self, IntPtr a, IntPtr b);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnPtrOutPtr(IntPtr self, IntPtr a, out IntPtr value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnOutGuid(IntPtr self, out Guid value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnOutUInt(IntPtr self, out uint value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnGetAt(IntPtr self, uint index, ref Guid iid, out IntPtr value);

        IntPtr shell, manager, views;
        Variant variant;

        static Delegate Slot(IntPtr obj, int slot, Type type)
        {
            IntPtr vtable = Marshal.ReadIntPtr(obj);
            IntPtr fn = Marshal.ReadIntPtr(vtable, slot * IntPtr.Size);
            return Marshal.GetDelegateForFunctionPointer(fn, type);
        }

        static void Check(int hr, string what)
        {
            if (hr < 0) throw new VDException(L.T("vd.failed", L.T(what), hr.ToString("X8")));
        }

        static void Release(IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); }

        public static string WindowsBuild
        {
            get
            {
                try
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                    {
                        object b = k == null ? null : k.GetValue("CurrentBuild");
                        object u = k == null ? null : k.GetValue("UBR");
                        return (b ?? "?") + (u is int ? "." + u : "");
                    }
                }
                catch (Exception) { return "?"; }
            }
        }

        // Für jede Aktion eine neue Sitzung: übersteht so auch einen Neustart des Explorers
        public static VDSession Open()
        {
            var s = new VDSession();
            try { s.Init(); }
            catch { s.Dispose(); throw; }
            return s;
        }

        void Init()
        {
            Guid clsid = CLSID_ImmersiveShell, iid = IID_IServiceProvider;
            Check(Native.CoCreateInstance(ref clsid, IntPtr.Zero, 0x17, ref iid, out shell), "vd.connect");
            var qs = (FnQueryService)Slot(shell, 3, typeof(FnQueryService));

            Guid sid = IID_ViewCollection, vid = IID_ViewCollection;
            Check(qs(shell, ref sid, ref vid, out views), "vd.views");

            foreach (var v in Variants)
            {
                Guid msid = SID_VDManagerInternal, miid = v.Manager;
                IntPtr m;
                if (qs(shell, ref msid, ref miid, out m) >= 0 && m != IntPtr.Zero)
                {
                    manager = m;
                    variant = v;
                    return;
                }
            }
            throw new VDException(L.T("vd.unsupported", WindowsBuild));
        }

        public string VariantName { get { return variant == null ? "?" : variant.Name; } }

        public int DesktopCount() { return Count(); }

        int Count()
        {
            int n;
            Check(((FnOutInt)Slot(manager, 3, typeof(FnOutInt)))(manager, out n), "vd.count");
            return n;
        }

        // Alle Desktops in Anzeigereihenfolge (Aufrufer gibt die Zeiger frei)
        List<IntPtr> DesktopPointers()
        {
            IntPtr array;
            Check(((FnOutPtr)Slot(manager, 7, typeof(FnOutPtr)))(manager, out array), "vd.query");
            var list = new List<IntPtr>();
            try
            {
                uint n;
                Check(((FnOutUInt)Slot(array, 3, typeof(FnOutUInt)))(array, out n), "vd.query");
                var getAt = (FnGetAt)Slot(array, 4, typeof(FnGetAt));
                for (uint i = 0; i < n; i++)
                {
                    Guid iid = variant.Desktop;
                    IntPtr d;
                    int hr = getAt(array, i, ref iid, out d);
                    if (hr < 0)
                    {
                        ReleaseAll(list);
                        throw new VDException(L.T("vd.unsupported", WindowsBuild + ", 0x" + hr.ToString("X8")));
                    }
                    list.Add(d);
                }
            }
            finally { Release(array); }
            return list;
        }

        static void ReleaseAll(List<IntPtr> list)
        {
            foreach (var p in list) Release(p);
            list.Clear();
        }

        static Guid IdOf(IntPtr desktop)
        {
            Guid id;
            Check(((FnOutGuid)Slot(desktop, 4, typeof(FnOutGuid)))(desktop, out id), "vd.id");
            return id;
        }

        static string NameOf(Guid id, int index)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops\Desktops\" +
                                                               id.ToString("B").ToUpperInvariant()))
                {
                    string name = k == null ? null : k.GetValue("Name") as string;
                    if (!string.IsNullOrEmpty(name)) return name;
                }
            }
            catch (Exception) { }
            return L.T("desktop.name", index + 1);
        }

        // Kennung des aktuellen Desktops (für die Erkennung von Desktop-Wechseln)
        public Guid CurrentId()
        {
            IntPtr cur;
            Check(((FnOutPtr)Slot(manager, 6, typeof(FnOutPtr)))(manager, out cur), "vd.current");
            try { return IdOf(cur); }
            finally { Release(cur); }
        }

        public List<DesktopInfo> GetDesktops(out int current)
        {
            current = -1;
            var result = new List<DesktopInfo>();
            IntPtr cur;
            Check(((FnOutPtr)Slot(manager, 6, typeof(FnOutPtr)))(manager, out cur), "vd.current");
            Guid curId;
            try { curId = IdOf(cur); }
            finally { Release(cur); }

            var ptrs = DesktopPointers();
            try
            {
                for (int i = 0; i < ptrs.Count; i++)
                {
                    var d = new DesktopInfo();
                    d.Id = IdOf(ptrs[i]);
                    d.Name = NameOf(d.Id, i);
                    if (d.Id == curId) current = i;
                    result.Add(d);
                }
            }
            finally { ReleaseAll(ptrs); }
            return result;
        }

        IntPtr ViewOf(IntPtr hwnd)
        {
            var getView = (FnPtrOutPtr)Slot(views, 6, typeof(FnPtrOutPtr));   // IApplicationViewCollection::GetViewForHwnd
            IntPtr view;
            int hr = getView(views, hwnd, out view);
            if (hr < 0 || view == IntPtr.Zero)
            {
                IntPtr owner = Native.GetAncestor(hwnd, 3);   // GA_ROOTOWNER – z. B. bei Dialogen das Hauptfenster
                if (owner != IntPtr.Zero && owner != hwnd) hr = getView(views, owner, out view);
            }
            if (hr < 0 || view == IntPtr.Zero)
                throw new VDException(L.T("vd.cantMove"));
            return view;
        }

        public void MoveWindow(IntPtr hwnd, int index, bool follow)
        {
            var ptrs = DesktopPointers();
            try
            {
                if (index < 0 || index >= ptrs.Count) throw new VDException(L.T("vd.noDesktop", index + 1));
                IntPtr view = ViewOf(hwnd);
                try
                {
                    Check(((FnPtrPtr)Slot(manager, 4, typeof(FnPtrPtr)))(manager, view, ptrs[index]), "vd.move");
                    if (follow) Check(((FnPtr)Slot(manager, 9, typeof(FnPtr)))(manager, ptrs[index]), "vd.switch");
                }
                finally { Release(view); }
            }
            finally { ReleaseAll(ptrs); }
        }

        // Desktop eines Fensters (Index in list, -1 = unbekannt) – über die dokumentierte Schnittstelle IVirtualDesktopManager
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnHwndOutGuid(IntPtr self, IntPtr hwnd, out Guid id);
        public static int DesktopOfWindow(IntPtr hwnd, List<DesktopInfo> list)
        {
            Guid clsid = new Guid("AA509086-5CA9-4C25-8F95-589D3C07B48A"), iid = new Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B");
            IntPtr vdm;
            if (Native.CoCreateInstance(ref clsid, IntPtr.Zero, 0x17, ref iid, out vdm) < 0 || vdm == IntPtr.Zero) return -1;
            try
            {
                Guid id;
                if (((FnHwndOutGuid)Slot(vdm, 4, typeof(FnHwndOutGuid)))(vdm, hwnd, out id) < 0) return -1;   // GetWindowDesktopId
                for (int i = 0; i < list.Count; i++) if (list[i].Id == id) return i;
                return -1;
            }
            finally { Release(vdm); }
        }

        // Fenster an alle Desktops anheften / lösen (IVirtualDesktopPinnedApps, wie „Dieses Fenster auf allen Desktops
        // anzeigen“ in der Taskansicht). Für „verschieben und wechseln“: angeheftet bleibt das Fenster beim Wechsel sichtbar
        // (vorher verschwand es kurz, Andi 29.12.). Schnittstelle seit Windows 10 unverändert.
        static readonly Guid CLSID_PinnedApps = new Guid("B5A399E7-1C87-46B8-88E9-FC5747B171BD");
        static readonly Guid IID_PinnedApps = new Guid("4CE81583-1E4C-4632-A621-07A53543148F");
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int FnPtrOutBool(IntPtr self, IntPtr a, out int value);
        IntPtr pinned;

        IntPtr Pinned()
        {
            if (pinned != IntPtr.Zero) return pinned;
            var qs = (FnQueryService)Slot(shell, 3, typeof(FnQueryService));
            Guid sid = CLSID_PinnedApps, iid = IID_PinnedApps;
            Check(qs(shell, ref sid, ref iid, out pinned), "vd.connect");
            return pinned;
        }

        // true, wenn W2D das Fenster angeheftet hat (war es schon angeheftet, bleibt es so und es kommt false)
        public bool PinWindow(IntPtr hwnd)
        {
            var p = Pinned();
            IntPtr view = ViewOf(hwnd);
            try
            {
                int isPinned;
                if (((FnPtrOutBool)Slot(p, 6, typeof(FnPtrOutBool)))(p, view, out isPinned) >= 0 && isPinned != 0) return false;
                Check(((FnPtr)Slot(p, 7, typeof(FnPtr)))(p, view), "vd.move");
                return true;
            }
            finally { Release(view); }
        }

        public void UnpinWindow(IntPtr hwnd)
        {
            var p = Pinned();
            IntPtr view = ViewOf(hwnd);
            try { Check(((FnPtr)Slot(p, 8, typeof(FnPtr)))(p, view), "vd.move"); }
            finally { Release(view); }
        }

        // Wechselt auf Desktop index (0-basiert) – für das Desktop-Panel am Tray-Symbol
        public void SwitchTo(int index)
        {
            var ptrs = DesktopPointers();
            try
            {
                if (index < 0 || index >= ptrs.Count) throw new VDException(L.T("vd.noDesktop", index + 1));
                Check(((FnPtr)Slot(manager, 9, typeof(FnPtr)))(manager, ptrs[index]), "vd.switch");
            }
            finally { ReleaseAll(ptrs); }
        }

        // Schließt Desktop index; seine Fenster wandern auf den linken Nachbarn (beim ersten auf den rechten).
        // War er der aktuelle, wechselt Windows dorthin. Den letzten Desktop gibt es immer.
        public void RemoveDesktop(int index)
        {
            var ptrs = DesktopPointers();
            try
            {
                if (ptrs.Count < 2 || index < 0 || index >= ptrs.Count) throw new VDException(L.T("vd.noDesktop", index + 1));
                int fallback = index > 0 ? index - 1 : 1;
                Check(((FnPtrPtr)Slot(manager, variant.RemoveSlot, typeof(FnPtrPtr)))(manager, ptrs[index], ptrs[fallback]), "vd.remove");
            }
            finally { ReleaseAll(ptrs); }
        }

        // Legt einen Desktop am Ende an und liefert seine Nummer (0-basiert)
        public int CreateDesktop()
        {
            IntPtr d;
            Check(((FnOutPtr)Slot(manager, variant.CreateSlot, typeof(FnOutPtr)))(manager, out d), "vd.create");
            Release(d);
            return Count() - 1;
        }

        public void Dispose()
        {
            Release(pinned); pinned = IntPtr.Zero;
            Release(manager); manager = IntPtr.Zero;
            Release(views); views = IntPtr.Zero;
            Release(shell); shell = IntPtr.Zero;
        }
    }

    // =======================================================================
    // Farben und Darstellung (aus AV Tray Controller)
    // =======================================================================
    static class Theme
    {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static readonly Font MenuFont = new Font("Segoe UI", 9.75f);

        // Darstellung wie im AV Tray Controller: "system" (wie Windows), "light" oder "dark"
        public const string ModeSystem = "system", ModeLight = "light", ModeDark = "dark";

        public static bool IsDark
        {
            get
            {
                string mode = Settings.ThemeMode;
                if (mode == ModeLight) return false;
                if (mode == ModeDark) return true;
                return TaskbarDark;
            }
        }

        // Taskleiste hell oder dunkel (unabhängig von der App-Darstellung) – für das Tray-Symbol
        public static bool TaskbarDark
        {
            get
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                    {
                        object v = k == null ? null : k.GetValue("SystemUsesLightTheme");
                        return v is int && (int)v == 0;
                    }
                }
                catch (Exception) { return false; }
            }
        }

        public static readonly bool IsWin11 = GetBuild() >= 22000;

        static int GetBuild()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    int b;
                    return k != null && int.TryParse(k.GetValue("CurrentBuildNumber") as string, out b) ? b : 0;
                }
            }
            catch (Exception) { return 0; }
        }

        // Windows 11: echte abgerundete Ecken mit Rahmen und Schatten
        public static void RoundCorners(IntPtr hwnd)
        {
            if (!IsWin11) return;
            try
            {
                int round = 2;   // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33 /* DWMWA_WINDOW_CORNER_PREFERENCE */, ref round, sizeof(int));
            }
            catch (Exception) { }
        }

        public static void StyleDropDown(ToolStripDropDown dd)
        {
            dd.Font = MenuFont;
            dd.ImageScalingSize = new Size(Dpi.S(16), Dpi.S(16));   // Häkchen-Spalte mitskalieren
            // Luft über dem ersten und unter dem letzten Eintrag (Padding des Menüs selbst wird ignoriert)
            dd.Opening += (s, e) => ApplyEdgeMargins(dd);
            dd.HandleCreated += (s, e) => RoundCorners(dd.Handle);
            dd.Opened += (s, e) => SpaceFromParent(dd);
            dd.ItemAdded += (s, e) => StyleItem(e.Item);
            foreach (ToolStripItem i in dd.Items) StyleItem(i);
        }

        // Untermenüs: kleiner Abstand zum übergeordneten Menü, erster Eintrag auf Höhe des öffnenden Eintrags
        static void SpaceFromParent(ToolStripDropDown dd)
        {
            if (dd.OwnerItem == null || dd.OwnerItem.Owner == null) return;
            var parent = dd.OwnerItem.Owner;
            if (!(parent is ToolStripDropDown)) return;
            var pr = parent.RectangleToScreen(parent.ClientRectangle);
            int gap = Dpi.S(4);
            var area = Screen.FromRectangle(pr).WorkingArea;
            int x = dd.Left;
            if (dd.Left >= pr.Left + pr.Width / 2)
            {
                if (pr.Right + gap + dd.Width <= area.Right) x = pr.Right + gap;
            }
            else
            {
                if (pr.Left - gap - dd.Width >= area.Left) x = pr.Left - gap - dd.Width;
            }
            int y = dd.Top;
            ToolStripItem first = null;
            foreach (ToolStripItem i in dd.Items) if (i.Available) { first = i; break; }
            if (first != null)
            {
                int ownerTop = parent.PointToScreen(dd.OwnerItem.Bounds.Location).Y;
                y = ownerTop - first.Bounds.Top;
                if (y + dd.Height > area.Bottom) y = area.Bottom - dd.Height;
                if (y < area.Top) y = area.Top;
            }
            if (x != dd.Left || y != dd.Top) dd.Location = new Point(x, y);
        }

        static void ApplyEdgeMargins(ToolStripDropDown dd)
        {
            ToolStripItem first = null, last = null;
            foreach (ToolStripItem i in dd.Items)
            {
                if (!i.Available) continue;
                if (first == null) first = i;
                last = i;
                if (!(i is ToolStripSeparator)) i.Margin = Padding.Empty;
            }
            if (first == null) return;
            int m = Dpi.S(6);
            first.Margin = new Padding(0, m, 0, first == last ? m : 0);
            if (last != first) last.Margin = new Padding(0, 0, 0, m);
        }

        static void StyleItem(ToolStripItem item)
        {
            if (!(item is ToolStripSeparator)) item.Padding = new Padding(0, Dpi.S(5), 0, Dpi.S(5));
        }
    }

    static class Palette
    {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static bool Dark = Theme.IsDark;
        static Color accent = ReadAccent();
        static Color[] accentPalette = ReadAccentPalette();

        public static void Refresh()
        {
            Dark = Theme.IsDark;
            ModernRenderer.Dark = Dark;
            accent = ReadAccent();
            accentPalette = ReadAccentPalette();
        }

        // HKCU\...\Explorer\Accent\AccentPalette: 8 Farben à 4 Byte (R, G, B, A)
        static Color[] ReadAccentPalette()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent"))
                {
                    var b = k == null ? null : k.GetValue("AccentPalette") as byte[];
                    if (b == null || b.Length < 28) return null;
                    var cols = new Color[7];
                    for (int i = 0; i < 7; i++) cols[i] = Color.FromArgb(b[i * 4], b[i * 4 + 1], b[i * 4 + 2]);
                    return cols;
                }
            }
            catch (Exception) { return null; }
        }

        // Windows 11: Akzentflächen im dunklen Modus "Hell 2", im hellen Modus "Dunkel 1"
        static Color AccentShade(bool dark)
        {
            if (accentPalette != null) return dark ? accentPalette[1] : accentPalette[4];
            return dark ? Mix(accent, Color.White, 0.45f) : accent;
        }

        static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }

        public static Color Window { get { return Dark ? C(32, 32, 32) : C(243, 243, 243); } }
        public static Color Surface { get { return Dark ? C(45, 45, 45) : C(251, 251, 251); } }
        public static Color SurfaceHover { get { return Dark ? C(53, 53, 53) : C(246, 246, 246); } }
        public static Color SurfacePressed { get { return Dark ? C(40, 40, 40) : C(240, 240, 240); } }
        public static Color Border { get { return Dark ? C(62, 62, 62) : C(222, 222, 222); } }
        public static Color Fore { get { return Dark ? C(242, 242, 242) : C(27, 27, 27); } }
        public static Color ForeDim { get { return Dark ? C(170, 170, 170) : C(100, 100, 100); } }
        public static Color Disabled { get { return Dark ? C(100, 100, 100) : C(170, 170, 170); } }
        public static Color Accent { get { return AccentShade(Dark); } }
        public static Color AccentHover { get { return Dark ? Mix(Accent, Color.Black, 0.10f) : Mix(Accent, Color.White, 0.10f); } }
        public static Color AccentPressed { get { return Dark ? Mix(Accent, Color.Black, 0.20f) : Mix(Accent, Color.White, 0.20f); } }
        public static Color OnAccent { get { return Dark ? C(0, 0, 0) : C(255, 255, 255); } }
        // Statuskarten: Akzentfarbe wie in den Windows-Einstellungen gewählt, Hinweise orange (wie AV Tray Controller)
        public static Color AccentBase { get { return accent; } }
        public static Color AccentFor(bool dark) { return AccentShade(dark); }
        public static Color BorderStrong { get { return Dark ? C(150, 150, 150) : C(135, 135, 135); } }
        // Farbe der App (Einstellung „Farbe“): Windows-Akzentfarbe oder eigene Farbe – für Meldungen, Auswahl, farbiges Symbol
        public static Color AppColor
        {
            get
            {
                Color c = ColorSwatches.Parse(Settings.Color);
                return c == Color.Empty ? accent : c;
            }
        }
        // für Flächen in der Oberfläche (Kachel unter der Maus): Akzent in der Windows-Abstufung, eigene Farbe unverändert
        // dieselbe Farbe wie AppColor – überall exakt gleich (vorher hellere Windows-Abstufung für die Auswahl: wirkte wie zwei Farben)
        public static Color AppColorUi { get { return AppColor; } }
        public static readonly Color Orange = Color.FromArgb(230, 140, 20);
        public static readonly Color Green = Color.FromArgb(46, 160, 67);

        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        // Windows-Akzentfarbe (gespeichert als 0xAABBGGRR)
        static Color ReadAccent()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
                {
                    object v = k == null ? null : k.GetValue("AccentColor");
                    if (v is int)
                    {
                        int x = (int)v;
                        return Color.FromArgb(x & 0xFF, (x >> 8) & 0xFF, (x >> 16) & 0xFF);
                    }
                }
            }
            catch (Exception) { }
            return C(0, 103, 192);
        }

        public static void SetDarkTitleBar(IntPtr hwnd, bool dark)
        {
            try
            {
                int v = dark ? 1 : 0;
                DwmSetWindowAttribute(hwnd, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref v, sizeof(int));
            }
            catch (Exception) { }
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void PrepareBackground(Control c, Graphics g)
        {
            g.Clear(c.Parent != null ? c.Parent.BackColor : Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Koordinate n = Pixelkante: Rahmen auf x,5 werden scharfe 1-px-Linien
            g.PixelOffsetMode = PixelOffsetMode.Half;
        }

        // Symbolfarbe auf farbiger Fläche: weiß, bei hellen Farben dunkel
        public static Color GlyphOn(Color c)
        {
            if (c == Orange) return Color.White;
            Func<int, double> lin = v => { double x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); };
            double l = 0.2126 * lin(c.R) + 0.7152 * lin(c.G) + 0.0722 * lin(c.B);
            return l > 0.30 ? Color.FromArgb(20, 20, 20) : Color.White;
        }
    }

    // Menü im Windows-11-Stil (aus AV Tray Controller): Schalter rechts, Auswahl mit Akzentstrich, Überschriften
    class ModernRenderer : ToolStripProfessionalRenderer
    {
        public static bool Dark;

        public ModernRenderer() { RoundedEdges = false; }

        static Color Back { get { return Dark ? Color.FromArgb(44, 44, 44) : Color.FromArgb(249, 249, 249); } }
        static Color Fore { get { return Dark ? Color.FromArgb(242, 242, 242) : Color.FromArgb(28, 28, 28); } }
        static Color Disabled { get { return Dark ? Color.FromArgb(125, 125, 125) : Color.FromArgb(160, 160, 160); } }
        static Color Hover { get { return Dark ? Color.FromArgb(62, 62, 62) : Color.FromArgb(232, 232, 232); } }
        static Color Line { get { return Dark ? Color.FromArgb(68, 68, 68) : Color.FromArgb(222, 222, 222); } }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var b = new SolidBrush(Back)) e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (Theme.IsWin11) return;   // Windows 11 zeichnet Rahmen und Ecken selbst
            var r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using (var p = new Pen(Line)) e.Graphics.DrawRectangle(p, r);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { /* kein grauer Rand */ }

        public const string ChoiceTag = "choice";
        public const string HeaderTag = "header";

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var mi = e.Item as ToolStripMenuItem;
            bool chosen = mi != null && ChoiceTag.Equals(mi.Tag) && mi.Checked;
            bool hot = e.Item.Selected && e.Item.Enabled;
            if (!chosen && !hot) return;
            int u4 = Dpi.S(4);
            var r = new Rectangle(u4, 1, e.Item.Width - 2 * u4, e.Item.Height - 2);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = RoundRect(r, u4))
            using (var b = new SolidBrush(Hover))
                e.Graphics.FillPath(b, path);
            if (chosen)
            {
                float u = Dpi.F, h = Math.Min(16 * u, r.Height - 8 * u);
                using (var path = Palette.Round(new RectangleF(r.X + 5 * u, r.Y + (r.Height - h) / 2, 3 * u, h), 1.5f * u))
                using (var b = new SolidBrush(Palette.Accent))
                    e.Graphics.FillPath(b, path);
            }
        }

        // Menüeinträge mit Tag "switch" zeigen rechts einen Ein/Aus-Schalter (Zustand = Checked).
        // Der Platz dafür wird über ShortcutKeyDisplayString reserviert.
        public const string SwitchTag = "switch";
        public const string SwitchSpace = "\u2003\u2003\u2003\u2003";

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            var full = new Rectangle(e.TextRectangle.X, 0, e.TextRectangle.Width, e.Item.Height);
            var mi = e.Item as ToolStripMenuItem;
            if (mi != null && SwitchTag.Equals(mi.Tag) && e.Text == mi.ShortcutKeyDisplayString)
            {
                rightGap = e.Item.Width - full.Right;
                DrawSwitch(e.Graphics, full, mi.Checked, mi.Selected && mi.Enabled, mi.Enabled);
                return;
            }
            var flags = (e.TextFormat & ~(TextFormatFlags.Bottom | TextFormatFlags.VerticalCenter))
                        | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
            if (HeaderTag.Equals(e.Item.Tag) || e.Item is NoteMenuItem)
            {
                var hi = e.Item as HeaderMenuItem;
                var ni = e.Item as NoteMenuItem;
                bool bold = hi != null && hi.Bold;
                string note = hi != null ? hi.Note : ni != null ? ni.Note : null;
                using (var f = new Font(e.TextFont, bold ? FontStyle.Bold : FontStyle.Regular))
                {
                    full.Offset(0, TextNudge(f));
                    bool main = mi == null || e.Text == mi.Text;
                    // Info-Zeilen (nur Anzeige): eingerückt und gedämpft wie eine Legende (Andi 26.12.)
                    bool info = ni != null && ni.Info;
                    Color c = hi != null || e.Item.Enabled ? Fore : Disabled;
                    if (main)
                    {
                        var tr = info ? new Rectangle(full.X + Dpi.S(16), full.Y, full.Width - Dpi.S(16), full.Height) : full;
                        if (ArrowText.Has(e.Text)) ArrowText.Draw(e.Graphics, e.Text, f, tr.X, tr.Y + (tr.Height - FontMetrics.Height(f)) / 2, c, false);
                        else TextRenderer.DrawText(e.Graphics, e.Text, f, tr, c, flags);
                        return;
                    }
                    if (string.IsNullOrEmpty(note)) return;
                    int top = full.Y + (full.Height - FontMetrics.Height(f)) / 2 + FontMetrics.Ascent(f) - FontMetrics.Ascent(e.TextFont);
                    int right = full.Right - Dpi.S(2);
                    var r2 = new Rectangle(full.X - Dpi.S(200), top, right - (full.X - Dpi.S(200)), FontMetrics.Height(e.TextFont));
                    if (ArrowText.Has(note)) ArrowText.Draw(e.Graphics, note, e.TextFont, right, top, Disabled, true);
                    else TextRenderer.DrawText(e.Graphics, note, e.TextFont, r2, Disabled,
                        (flags & ~(TextFormatFlags.VerticalCenter | TextFormatFlags.Left)) | TextFormatFlags.Top | TextFormatFlags.Right | TextFormatFlags.NoPadding);
                }
                return;
            }
            full.Offset(0, TextNudge(e.TextFont));
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, full, e.Item.Enabled ? Fore : Disabled, flags);
        }

        // Versalien optisch mittig (Segoe UI hat mehr Unterlänge als Platz über den Versalien)
        static int TextNudge(Font f)
        {
            var ff = f.FontFamily;
            float em = ff.GetEmHeight(f.Style);
            float asc = ff.GetCellAscent(f.Style), desc = ff.GetCellDescent(f.Style);
            float px = f.SizeInPoints / 72f * 96f * Dpi.F;
            float capHalf = 0.35f * em;
            return (int)Math.Round(((asc - desc) / 2f - capHalf) * px / em);
        }

        // enabled = false: ausgegraut (Andi 26.12.: Schalter im Expertenmodus deaktivieren statt ausblenden)
        static void DrawSwitch(Graphics g, Rectangle area, bool on, bool hover, bool enabled)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = Dpi.F;
            var r = new RectangleF(area.Right - 38 * u, area.Top + (area.Height - 18 * u) / 2f, 36 * u, 18 * u);
            float knob = (hover ? 12 : 10) * u;
            using (var path = Palette.Round(r, 9 * u))
            {
                if (!enabled)
                {
                    using (var pen = new Pen(Disabled, 1.2f * u)) g.DrawPath(pen, path);
                    using (var b = new SolidBrush(Disabled))
                        g.FillEllipse(b, on ? r.Right - 4 * u - knob : r.Left + 4 * u, r.Top + (r.Height - knob) / 2, knob, knob);
                }
                else if (on)
                {
                    using (var b = new SolidBrush(Palette.Accent)) g.FillPath(b, path);
                    using (var b = new SolidBrush(Palette.OnAccent))
                        g.FillEllipse(b, r.Right - 4 * u - knob, r.Top + (r.Height - knob) / 2, knob, knob);
                }
                else
                {
                    using (var pen = new Pen(Palette.ForeDim, 1.2f * u)) g.DrawPath(pen, path);
                    using (var b = new SolidBrush(Palette.ForeDim))
                        g.FillEllipse(b, r.Left + 4 * u, r.Top + (r.Height - knob) / 2, knob, knob);
                }
            }
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (var p = new Pen(Line)) e.Graphics.DrawLine(p, Dpi.S(12), y, e.Item.Width - Dpi.S(12), y);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            if (SwitchTag.Equals(e.Item.Tag) || ChoiceTag.Equals(e.Item.Tag)) return;   // Schalter bzw. Akzentstrich statt Häkchen
            var r = e.ImageRectangle;
            float cx = r.Left + r.Width / 2f, cy = r.Top + r.Height / 2f, u = Dpi.F;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = new Pen(Fore, 1.7f * u))
                e.Graphics.DrawLines(p, new[]
                {
                    new PointF(cx - 4.5f * u, cy), new PointF(cx - 1.5f * u, cy + 3 * u), new PointF(cx + 4.5f * u, cy - 3.5f * u)
                });
        }

        int rightGap = -1;

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            float u = Dpi.F, cy = e.Item.Height / 2f;
            float cx = rightGap >= 0 ? e.Item.Width - rightGap - 2 * u - 2 * u : e.Item.Width - 20 * u;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = new Pen(e.Item.Enabled ? Fore : Disabled, 1.3f * u))
                e.Graphics.DrawLines(p, new[] { new PointF(cx - 2 * u, cy - 4 * u), new PointF(cx + 2 * u, cy), new PointF(cx - 2 * u, cy + 4 * u) });
        }

        static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // Text mit Pfeiltasten: die Zeichen ► / ◄ (aus Hotkeys.Text) werden als Fluent-Dreieck gezeichnet, der Rest als Text.
    // Segoe UI zeichnet ►◄ als langgezogene Zeiger (Andi 27.12.: „sieht ganz schlimm aus“).
    static class ArrowText
    {
        public const string Right = "\u25BA", Left = "\u25C4";
        const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.Top | TextFormatFlags.Left | TextFormatFlags.SingleLine;

        public static bool Has(string t) { return t != null && (t.IndexOf(Right[0]) >= 0 || t.IndexOf(Left[0]) >= 0); }

        // für reinen Text (Meldungen, Hinweise): wieder normale Pfeile
        public static string Plain(string t) { return t == null ? null : t.Replace(Right, "\u2192").Replace(Left, "\u2190"); }

        // Kasten nur so breit wie das Dreieck (sonst zu viel Luft nach „+ “), Höhe wie ein Großbuchstabe
        static int ArrowW(Font f) { return Math.Max(4, (int)Math.Round(FontMetrics.Height(f) * 0.36f)); }
        static int ArrowH(Font f) { return Math.Max(6, (int)Math.Round(FontMetrics.Height(f) * 0.6f)); }

        // Vorschub eines Textstücks inkl. Leerzeichen am Ende: mit angehängtem „x“ messen und dessen Breite abziehen
        // (genauer als Leerzeichenbreite schätzen – vorher stand das Dreieck zu weit vom „+“ weg)
        static int SegW(string seg, Font f)
        {
            if (seg.Length == 0) return 0;
            return TextRenderer.MeasureText(seg + "x", f, Size.Empty, Flags).Width - TextRenderer.MeasureText("x", f, Size.Empty, Flags).Width;
        }

        public static int Width(string t, Font f)
        {
            int w = 0;
            foreach (var part in Split(t)) w += part == Right || part == Left ? ArrowW(f) : SegW(part, f);
            return w;
        }

        static List<string> Split(string t)
        {
            var o = new List<string>();
            var sb = new StringBuilder();
            foreach (char ch in t)
            {
                if (ch == Right[0] || ch == Left[0]) { if (sb.Length > 0) { o.Add(sb.ToString()); sb.Length = 0; } o.Add(ch.ToString()); }
                else sb.Append(ch);
            }
            if (sb.Length > 0) o.Add(sb.ToString());
            return o;
        }

        // top: Oberkante der Textzeile; x: links bzw. (alignRight) rechte Kante
        public static void Draw(Graphics g, string t, Font f, int x, int top, Color c, bool alignRight)
        {
            if (alignRight) x -= Width(t, f);
            int aw = ArrowW(f);
            bool afterText = false;
            if (alignRight && t.EndsWith(Right) || alignRight && t.EndsWith(Left)) x += Dpi.S(1);   // rechte Kante bleibt bündig
            foreach (var part in Split(t))
            {
                if (part == Right || part == Left)
                {
                    if (afterText) x -= Dpi.S(1);   // nach Text 1 px näher heran (Andi 27.12.)
                    afterText = false;
                    // Zeichen auf Höhe der Großbuchstaben-Mitte (Grundlinie minus halbe Versalhöhe ≈ 0,35 em), Fluent „chevron“
                    float em = f.SizeInPoints * 96f / 72f * Dpi.F;
                    float ah = ArrowH(f), cy = top + FontMetrics.Ascent(f) - 0.35f * em;
                    FluentIcons.DrawFit(g, part == Right ? "chevron_right_filled" : "chevron_left_filled",
                        new RectangleF(x, (float)Math.Round(cy - ah / 2f), aw, ah), c, true);
                    x += aw;
                }
                else
                {
                    TextRenderer.DrawText(g, part, f, new Point(x, top), c, Flags);
                    x += SegW(part, f);
                    afterText = true;
                }
            }
        }
    }

    static class FontMetrics
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct TEXTMETRIC
        {
            public int tmHeight, tmAscent, tmDescent, tmInternalLeading, tmExternalLeading, tmAveCharWidth, tmMaxCharWidth,
                       tmWeight, tmOverhang, tmDigitizedAspectX, tmDigitizedAspectY;
            public char tmFirstChar, tmLastChar, tmDefaultChar, tmBreakChar;
            public byte tmItalic, tmUnderlined, tmStruckOut, tmPitchAndFamily, tmCharSet;
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern bool GetTextMetrics(IntPtr hdc, out TEXTMETRIC tm);

        static readonly Dictionary<string, int[]> cache = new Dictionary<string, int[]>();

        public static int Ascent(Font f) { return Get(f)[0]; }
        public static int Height(Font f) { return Get(f)[1]; }

        static int[] Get(Font f)
        {
            string key = f.Name + "|" + f.SizeInPoints + "|" + (int)f.Style;
            int[] v;
            if (cache.TryGetValue(key, out v)) return v;
            float px = f.SizeInPoints / 72f * 96f * Dpi.F, em = f.FontFamily.GetEmHeight(f.Style);
            v = new[] { (int)Math.Round(f.FontFamily.GetCellAscent(f.Style) * px / em), (int)Math.Ceiling(f.FontFamily.GetLineSpacing(f.Style) * px / em) };
            try
            {
                using (var g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    IntPtr hdc = g.GetHdc(), hfont = f.ToHfont();
                    try
                    {
                        IntPtr old = Native.SelectObject(hdc, hfont);
                        TEXTMETRIC tm;
                        if (GetTextMetrics(hdc, out tm)) v = new[] { tm.tmAscent, tm.tmHeight };
                        Native.SelectObject(hdc, old);
                    }
                    finally { Native.DeleteObject(hfont); g.ReleaseHdc(hdc); }
                }
            }
            catch (Exception) { }
            cache[key] = v;
            return v;
        }
    }

    // Menü-Überschrift (fett, nicht anklickbar)
    class HeaderMenuItem : ToolStripMenuItem
    {
        public string Note;
        public bool Bold = true;

        public HeaderMenuItem(string text, string note) : base(text)
        {
            Note = note;
            Enabled = false;
            Tag = ModernRenderer.HeaderTag;
        }
    }

    // Anklickbarer Menüeintrag mit grauem Zusatz rechts (z. B. „beißt sich mit FancyZones“)
    class NoteMenuItem : ToolStripMenuItem
    {
        public string Note;
        public NoteMenuItem(string text, string note) : base(text) { Note = note; }

        // reine Anzeige (z. B. Taste beim Ziehen): nicht anklickbar, keine Hinterlegung, eingerückt und gedämpft –
        // im Menü schaltet so alles, was reagiert, direkt um (Andi 26.12.)
        public bool Info
        {
            get { return info; }
            set { info = value; Enabled = !value; }
        }
        bool info;
    }

    // Basisfenster: Segoe UI, dunkle/helle Titelleiste, folgt Moduswechseln live
    class ModernForm : Form
    {
        public ModernForm()
        {
            Font = new Font("Segoe UI", 9.75f);
            AutoScaleMode = AutoScaleMode.None;   // Skalierung übernimmt OnLoad
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            DoubleBuffered = true;
            SystemEvents.UserPreferenceChanged += OnPreferenceChanged;
            FormClosed += (s, e) => SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
            Icon = TitleIcon;
        }

        static Icon titleIcon;
        static Icon TitleIcon
        {
            get
            {
                if (titleIcon == null)
                    try
                    {
                        using (var bmp = IconArt.Logo(Dpi.S(16)))
                            titleIcon = Icon.FromHandle(IconArt.CreateAlphaIcon(bmp));
                    }
                    catch (Exception) { }
                return titleIcon;
            }
        }

        void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General) return;
            if (InvokeRequired) { BeginInvoke((Action)(() => { Palette.Refresh(); ApplyTheme(); })); return; }
            Palette.Refresh();
            ApplyTheme();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Palette.Refresh();
            ApplyTheme();
        }

        bool scaled;

        protected override void OnLoad(EventArgs e)
        {
            if (!scaled && Math.Abs(Dpi.F - 1f) > 0.01f) Scale(new SizeF(Dpi.F, Dpi.F));
            scaled = true;
            if (StartPosition != FormStartPosition.Manual) CenterToScreen();
            base.OnLoad(e);
        }

        public void ApplyTheme()
        {
            Palette.SetDarkTitleBar(Handle, Palette.Dark);
            BackColor = Palette.Window;
            ApplyTo(Controls);
            Invalidate(true);
        }

        static void ApplyTo(Control.ControlCollection controls)
        {
            foreach (Control c in controls)
            {
                if (c is Label)
                {
                    ((Label)c).UseMnemonic = false;
                    c.ForeColor = "dim".Equals(c.Tag) ? Palette.ForeDim : "warn".Equals(c.Tag) ? Palette.Orange : Palette.Fore;
                    c.BackColor = Palette.Window;
                }
                else if (c is TextBox) { c.ForeColor = Palette.Fore; c.BackColor = Palette.Surface; }
                if (c.HasChildren) ApplyTo(c.Controls);
                c.Invalidate();
            }
        }
    }

    // Basis für selbst gezeichnete Bedienelemente
    class ModernControl : Control
    {
        protected bool hover;

        public ModernControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        // Popup wurde durch einen Klick auf dieses Element geschlossen: der folgende Klick darf es nicht gleich wieder öffnen
        int closedByClickAt;

        protected void NotePopupClosed(ToolStripDropDownClosedEventArgs e, Rectangle area)
        {
            closedByClickAt = e.CloseReason == ToolStripDropDownCloseReason.AppClicked && area.Contains(PointToClient(Cursor.Position))
                ? Environment.TickCount | 1 : 0;
        }

        protected bool PopupJustClosedByClick()
        {
            bool r = closedByClickAt != 0 && unchecked(Environment.TickCount - closedByClickAt) < 400;
            closedByClickAt = 0;
            return r;
        }
    }

    class ModernButton : ModernControl, IButtonControl
    {
        bool pressed;
        public bool Primary { get; set; }
        public DialogResult DialogResult { get; set; }

        public ModernButton() { Size = new Size(98, 32); }

        public void NotifyDefault(bool value) { }
        public void PerformClick() { if (Enabled) OnClick(EventArgs.Empty); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            var f = FindForm();
            if (f != null && DialogResult != DialogResult.None) f.DialogResult = DialogResult;
        }

        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Focus(); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Space) PerformClick(); base.OnKeyUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Palette.PrepareBackground(this, g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            Color fill, border, text;
            if (!Enabled) { fill = Palette.Surface; border = Palette.Border; text = Palette.Disabled; }
            else if (Primary)
            {
                fill = pressed ? Palette.AccentPressed : hover ? Palette.AccentHover : Palette.Accent;
                border = fill;
                text = Palette.OnAccent;
            }
            else
            {
                fill = pressed ? Palette.SurfacePressed : hover ? Palette.SurfaceHover : Palette.Surface;
                border = Palette.Border;
                text = Palette.Fore;
            }
            using (var p = Palette.Round(r, Dpi.S(5f)))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                using (var pen = new Pen(border)) g.DrawPath(pen, p);
            }
            if (Focused && ShowFocusCues)
                using (var p = Palette.Round(new RectangleF(Dpi.S(2.5f), Dpi.S(2.5f), Width - Dpi.S(5f), Height - Dpi.S(5f)), Dpi.S(3f)))
                using (var pen = new Pen(Color.FromArgb(150, text), 1f)) g.DrawPath(pen, p);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // Auswahlfeld, dessen Liste als modernes Menü aufklappt (aus AV Tray Controller)
    class ModernDropDown : ModernControl
    {
        readonly List<string> items = new List<string>();
        int selected = -1;
        public event EventHandler SelectedIndexChanged;
        public event EventHandler Reselected;   // derselbe Eintrag wurde erneut gewählt
        public bool DroppedDown { get; private set; }

        public ModernDropDown() { Size = new Size(328, 32); }

        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                if (value == selected || value < -1 || value >= items.Count) return;
                selected = value;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        // Einträge setzen, ohne SelectedIndexChanged auszulösen
        public void SetItems(IEnumerable<string> list, int index)
        {
            items.Clear();
            items.AddRange(list);
            selected = index;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { Focus(); if (!PopupJustClosedByClick()) ShowList(); }
            base.OnMouseDown(e);
        }

        protected override bool IsInputKey(Keys keyData) { return keyData == Keys.Up || keyData == Keys.Down || base.IsInputKey(keyData); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Down && e.Alt || e.KeyCode == Keys.F4 || e.KeyCode == Keys.Space) ShowList();
            else if (e.KeyCode == Keys.Down && selected < items.Count - 1) SelectedIndex = selected + 1;
            else if (e.KeyCode == Keys.Up && selected > 0) SelectedIndex = selected - 1;
            base.OnKeyDown(e);
        }

        void ShowList()
        {
            if (!Enabled || items.Count == 0 || DroppedDown) return;
            var list = new ChoiceList(items, selected, Width);
            var host = new ToolStripControlHost(list) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = list.Size };
            var popup = new ToolStripDropDown { Padding = Padding.Empty, DropShadowEnabled = true };
            popup.Items.Add(host);
            popup.HandleCreated += (s, e) => Theme.RoundCorners(popup.Handle);
            list.Chosen += i =>
            {
                popup.Close();
                if (i == selected) { if (Reselected != null) Reselected(this, EventArgs.Empty); }
                else SelectedIndex = i;
            };
            popup.Closed += (s, e) =>
            {
                NotePopupClosed(e, ClientRectangle);
                DroppedDown = false;
                Invalidate();
                BeginInvoke((Action)(() => popup.Dispose()));
            };
            DroppedDown = true;
            Invalidate();
            popup.Show(this, new Point(0, Height + Dpi.S(2)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Palette.PrepareBackground(this, g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            Color fill = !Enabled ? Palette.Surface : DroppedDown ? Palette.SurfacePressed : hover ? Palette.SurfaceHover : Palette.Surface;
            using (var p = Palette.Round(r, Dpi.S(5f)))
            {
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                using (var pen = new Pen(Focused || DroppedDown ? Palette.Accent : Palette.Border)) g.DrawPath(pen, p);
            }
            string text = selected >= 0 && selected < items.Count ? items[selected] : "";
            TextRenderer.DrawText(g, text, Font, new Rectangle(Dpi.S(11), 0, Width - Dpi.S(44), Height), Enabled ? Palette.Fore : Palette.Disabled,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            float u = Dpi.F, cx = Width - 18 * u, cy = Height / 2f;
            using (var pen = new Pen(Enabled ? Palette.ForeDim : Palette.Disabled, 1.4f * u))
                g.DrawLines(pen, new[] { new PointF(cx - 4.5f * u, cy - 2 * u), new PointF(cx, cy + 2.5f * u), new PointF(cx + 4.5f * u, cy - 2 * u) });
        }
    }

    // Selbst gezeichnete Auswahlliste für das Popup eines ModernDropDown
    class ChoiceList : Control
    {
        readonly List<string> items;
        int selected, hot = -1, offset;
        readonly int itemH, pad, visible;
        public event Action<int> Chosen;

        public ChoiceList(List<string> items, int selected, int width)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            this.items = new List<string>(items);
            this.selected = selected;
            itemH = Dpi.S(34);
            pad = Dpi.S(4);
            visible = Math.Min(items.Count, 10);
            Font = Theme.MenuFont;
            Size = new Size(width, visible * itemH + 2 * pad);
            if (selected >= visible) offset = Math.Min(selected - visible + 1, items.Count - visible);
        }

        int IndexAt(int y) { int i = (y - pad) / itemH + offset; return y >= pad && i >= 0 && i < items.Count ? i : -1; }

        protected override void OnMouseMove(MouseEventArgs e) { int i = IndexAt(e.Y); if (i != hot) { hot = i; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e) { int i = IndexAt(e.Y); if (i >= 0 && Chosen != null) Chosen(i); base.OnMouseClick(e); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            offset = Math.Max(0, Math.Min(items.Count - visible, offset - Math.Sign(e.Delta)));
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || k == Keys.Enter || base.IsInputKey(k); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int cur = hot >= 0 ? hot : selected;
            if (e.KeyCode == Keys.Down) hot = Math.Min(items.Count - 1, cur + 1);
            else if (e.KeyCode == Keys.Up) hot = Math.Max(0, cur - 1);
            else if (e.KeyCode == Keys.Enter && cur >= 0 && Chosen != null) { Chosen(cur); return; }
            if (hot >= 0)
            {
                if (hot < offset) offset = hot;
                if (hot >= offset + visible) offset = hot - visible + 1;
            }
            Invalidate();
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color back = Palette.Dark ? Color.FromArgb(44, 44, 44) : Color.FromArgb(249, 249, 249);
            Color hoverC = Palette.Dark ? Color.FromArgb(62, 62, 62) : Color.FromArgb(232, 232, 232);
            g.Clear(back);
            float u = Dpi.F;
            for (int v = 0; v < visible; v++)
            {
                int i = v + offset;
                var r = new Rectangle(pad, pad + v * itemH, Width - 2 * pad, itemH);
                if (i == selected || i == hot)
                    using (var path = Palette.Round(new RectangleF(r.X, r.Y + u, r.Width, r.Height - 2 * u), 4 * u))
                    using (var b = new SolidBrush(hoverC)) g.FillPath(b, path);
                if (i == selected)
                {
                    float h = 16 * u;
                    using (var path = Palette.Round(new RectangleF(r.X + 5 * u, r.Y + (r.Height - h) / 2, 3 * u, h), 1.5f * u))
                    using (var b = new SolidBrush(Palette.Accent)) g.FillPath(b, path);
                }
                TextRenderer.DrawText(g, items[i], Font, new Rectangle(Dpi.S(16), r.Y, Width - Dpi.S(28), r.Height),
                    Palette.Fore, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    class ToggleSwitch : ModernControl
    {
        bool isOn;
        public event EventHandler CheckedChanged;

        public ToggleSwitch() { Size = new Size(328, 24); Cursor = Cursors.Hand; }

        public bool Checked
        {
            get { return isOn; }
            set
            {
                if (value == isOn) return;
                isOn = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e) { Focus(); Checked = !Checked; base.OnClick(e); }
        protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Space) Checked = !Checked; base.OnKeyUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Palette.PrepareBackground(this, g);
            float u = Dpi.F;
            var r = new RectangleF(0.5f, (Height - 20 * u) / 2f + 0.5f, 40 * u, 19 * u);
            float knob = (hover && Enabled ? 14 : 12) * u;
            using (var p = Palette.Round(r, 9.5f * u))
            {
                if (!Enabled)
                {
                    using (var pen = new Pen(Palette.Disabled)) g.DrawPath(pen, p);
                    using (var b = new SolidBrush(Palette.Disabled))
                        g.FillEllipse(b, isOn ? r.Right - 5 * u - knob : r.Left + 5 * u, r.Top + (r.Height - knob) / 2, knob, knob);
                }
                else if (isOn)
                {
                    using (var b = new SolidBrush(hover ? Palette.AccentHover : Palette.Accent)) g.FillPath(b, p);
                    using (var b = new SolidBrush(Palette.OnAccent))
                        g.FillEllipse(b, r.Right - 5 * u - knob, r.Top + (r.Height - knob) / 2, knob, knob);
                }
                else
                {
                    using (var b = new SolidBrush(hover ? Palette.SurfaceHover : Palette.Surface)) g.FillPath(b, p);
                    using (var pen = new Pen(Palette.ForeDim)) g.DrawPath(pen, p);
                    using (var b = new SolidBrush(Palette.ForeDim))
                        g.FillEllipse(b, r.Left + 5 * u, r.Top + (r.Height - knob) / 2, knob, knob);
                }
            }
            if (Focused && ShowFocusCues)
                using (var p = Palette.Round(new RectangleF(r.X - 2 * u, r.Y - 2 * u, r.Width + 4 * u, r.Height + 4 * u), 11.5f * u))
                using (var pen = new Pen(Palette.Fore)) g.DrawPath(pen, p);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(Dpi.S(54), 0, Width - Dpi.S(54), Height), Enabled ? Palette.Fore : Palette.Disabled,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    class ModernRadio : ModernControl
    {
        bool isChecked;
        public event EventHandler CheckedChanged;

        public ModernRadio() { Size = new Size(328, 32); Cursor = Cursors.Hand; }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (value == isChecked) return;
                isChecked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e) { Focus(); Checked = true; base.OnClick(e); }
        protected override void OnKeyUp(KeyEventArgs e) { if (e.KeyCode == Keys.Space) Checked = true; base.OnKeyUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Palette.PrepareBackground(this, g);
            float u = Dpi.F, d = 20 * u;
            var r = new RectangleF(0.5f, (Height - d) / 2f, d - 1, d - 1);
            if (isChecked)
            {
                using (var b = new SolidBrush(hover ? Palette.AccentHover : Palette.Accent)) g.FillEllipse(b, r);
                float dot = (hover ? 10 : 8) * u;
                using (var b = new SolidBrush(Palette.OnAccent))
                    g.FillEllipse(b, r.X + (r.Width - dot) / 2f, r.Y + (r.Height - dot) / 2f, dot, dot);
            }
            else
            {
                using (var b = new SolidBrush(hover ? Palette.SurfaceHover : Palette.Surface)) g.FillEllipse(b, r);
                using (var pen = new Pen(Palette.ForeDim)) g.DrawEllipse(pen, r);
            }
            if (Focused && ShowFocusCues)
                using (var pen = new Pen(Palette.Fore)) g.DrawEllipse(pen, r.X - 2 * u, r.Y - 2 * u, r.Width + 4 * u, r.Height + 4 * u);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(Dpi.S(30), 0, Width - Dpi.S(30), Height), Enabled ? Palette.Fore : Palette.Disabled,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    class SeparatorLine : Control
    {
        public SeparatorLine()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            TabStop = false;
            Height = 1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Palette.Window);
            using (var b = new SolidBrush(Palette.Border)) e.Graphics.FillRectangle(b, 0, 0, Width, 1);
        }
    }

    // Farbauswahl (aus AV Tray Controller): „Windows-Akzentfarbe“ und „Eigene Farbe“ (öffnet das Farbraster)
    class ColorSwatches : ModernControl
    {
        const int AccentRow = 0, CustomRow = 1;
        string chosen = Settings.ColorAccent, custom;
        int hot = -1, focusRow;
        public event EventHandler ValueChanged;

        public ColorSwatches() { Size = new Size(256, 68); Cursor = Cursors.Hand; }

        public string Value
        {
            get { return chosen; }
            set
            {
                chosen = Parse(value) != Color.Empty ? value : Settings.ColorAccent;
                if (chosen != Settings.ColorAccent) custom = chosen;
                focusRow = SelectedRow;
                Invalidate();
            }
        }

        public string Custom { get { return custom; } set { custom = Parse(value) != Color.Empty ? value : null; Invalidate(); } }

        int SelectedRow { get { return chosen == Settings.ColorAccent ? AccentRow : CustomRow; } }

        public static Color Parse(string v)
        {
            if (v == null || v.Length != 7 || v[0] != '#') return Color.Empty;
            try { return ColorTranslator.FromHtml(v); } catch (Exception) { return Color.Empty; }
        }

        public static string Hex(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

        int Gap { get { return Dpi.S(4); } }
        int RowH { get { return (Height - Gap) / 2; } }
        int Tile { get { return Dpi.S(28); } }

        Rectangle RowRect(int i) { return new Rectangle(0, i * (RowH + Gap), Width, RowH); }
        Rectangle TileRect(int i) { var r = RowRect(i); return new Rectangle(0, r.Y + (r.Height - Tile) / 2, Tile, Tile); }
        int RowAt(Point p) { for (int i = 0; i < 2; i++) if (RowRect(i).Contains(p)) return i; return -1; }

        void SetValue(string v)
        {
            chosen = v;
            Invalidate();
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }

        void Choose(int row)
        {
            if (!Enabled || row < 0) return;
            focusRow = row;
            if (row == AccentRow) { if (chosen != Settings.ColorAccent) SetValue(Settings.ColorAccent); }
            else ShowPicker();
        }

        void ShowPicker()
        {
            var grid = new ColorGrid(Parse(custom));
            var host = new ToolStripControlHost(grid) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = grid.Size };
            var popup = new ToolStripDropDown { Padding = Padding.Empty, DropShadowEnabled = true };
            popup.Items.Add(host);
            popup.HandleCreated += (s, e) => Theme.RoundCorners(popup.Handle);
            grid.Chosen += c => { popup.Close(); custom = Hex(c); SetValue(custom); };
            grid.More += () =>
            {
                popup.Close();
                Color start = Parse(custom) != Color.Empty ? Parse(custom) : Palette.AppColor;
                using (var dlg = new ColorDialog { FullOpen = true, AnyColor = true, Color = start })
                    if (dlg.ShowDialog(FindForm()) == DialogResult.OK) { custom = Hex(dlg.Color); SetValue(custom); }
            };
            popup.Closed += (s, e) => { NotePopupClosed(e, RowRect(CustomRow)); BeginInvoke((Action)(() => popup.Dispose())); };
            popup.Show(this, new Point(0, RowRect(CustomRow).Bottom + Dpi.S(4)));
            grid.Focus();
        }

        protected override void OnMouseMove(MouseEventArgs e) { int i = RowAt(e.Location); if (i != hot) { hot = i; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }

        bool skipClick;
        protected override void OnMouseDown(MouseEventArgs e) { skipClick = PopupJustClosedByClick(); base.OnMouseDown(e); }
        protected override void OnMouseClick(MouseEventArgs e) { if (e.Button == MouseButtons.Left && !skipClick) { Focus(); Choose(RowAt(e.Location)); } base.OnMouseClick(e); }

        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up && focusRow > 0) { focusRow = 0; Invalidate(); }
            else if (e.KeyCode == Keys.Down && focusRow < 1) { focusRow = 1; Invalidate(); }
            else if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Choose(focusRow); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { focusRow = SelectedRow; base.OnGotFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Palette.PrepareBackground(this, g);
            float u = Dpi.F;
            int inset = Dpi.S(4), sel = SelectedRow;
            for (int i = 0; i < 2; i++)
            {
                var r = TileRect(i);
                var inner = new Rectangle(r.X + inset, r.Y + inset, r.Width - 2 * inset, r.Height - 2 * inset);
                Color c = i == AccentRow ? Palette.AccentBase : Parse(custom);
                if (i == sel || (i == hot && Enabled))
                {
                    float w = i == sel ? 2 * u : 1;
                    using (var p = Palette.Round(new RectangleF(r.X + w / 2, r.Y + w / 2, r.Width - w, r.Height - w), 6 * u))
                    using (var pen = new Pen(!Enabled ? Palette.Disabled : i == sel ? Palette.Fore : Palette.BorderStrong, w)) g.DrawPath(pen, p);
                }
                else if (Focused && ShowFocusCues && i == focusRow)
                    using (var p = Palette.Round(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), 6 * u))
                    using (var pen = new Pen(Palette.ForeDim) { DashStyle = DashStyle.Dot }) g.DrawPath(pen, p);
                var edge = new RectangleF(inner.X + 0.5f, inner.Y + 0.5f, inner.Width - 1, inner.Height - 1);
                if (c == Color.Empty)
                {
                    using (var p = Palette.Round(inner, 4 * u)) using (var b = new SolidBrush(Palette.Surface)) g.FillPath(b, p);
                    using (var p = Palette.Round(edge, 4 * u)) using (var pen = new Pen(Palette.Border)) g.DrawPath(pen, p);
                    float cx = inner.X + inner.Width / 2f, cy = inner.Y + inner.Height / 2f, l = 5 * u;
                    using (var pen = new Pen(Enabled ? Palette.ForeDim : Palette.Disabled, 1.4f * u))
                    {
                        g.DrawLine(pen, cx - l, cy, cx + l, cy);
                        g.DrawLine(pen, cx, cy - l, cx, cy + l);
                    }
                }
                else
                {
                    if (!Enabled) c = Palette.Mix(c, Palette.Window, 0.65f);
                    using (var p = Palette.Round(inner, 4 * u)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
                    using (var p = Palette.Round(edge, 4 * u))
                    using (var pen = new Pen(Color.FromArgb(Palette.Dark ? 40 : 30, Palette.Dark ? Color.White : Color.Black))) g.DrawPath(pen, p);
                }
                // Windows-Akzentfarbe: kleines 2×2-Raster als Zeichen „folgt Windows“
                if (i == AccentRow)
                {
                    bool light = c.R * 0.299 + c.G * 0.587 + c.B * 0.114 > 150;
                    Color mark = Color.FromArgb(Enabled ? 220 : 120, light ? Color.Black : Color.White);
                    int q = Math.Max(2, Dpi.S(3)), gp = Math.Max(1, Dpi.S(1));
                    int mx = inner.X + (inner.Width - 2 * q - gp) / 2, my = inner.Y + (inner.Height - 2 * q - gp) / 2;
                    var old = g.SmoothingMode;
                    g.SmoothingMode = SmoothingMode.None;
                    g.PixelOffsetMode = PixelOffsetMode.None;
                    using (var b = new SolidBrush(mark))
                        for (int k = 0; k < 4; k++) g.FillRectangle(b, mx + (k % 2) * (q + gp), my + (k / 2) * (q + gp), q, q);
                    g.SmoothingMode = old;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                }
                var row = RowRect(i);
                int tx = Tile + Dpi.S(10);
                TextRenderer.DrawText(g, i == AccentRow ? L.T("settings.color.accent") : L.T("settings.color.custom"), Font,
                    new Rectangle(tx, row.Y, Width - tx, row.Height), Enabled ? Palette.Fore : Palette.Disabled,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    // Farbraster im Popup des eigenen Farbfelds; unten „Weitere Farben …“ (Windows-Farbdialog)
    class ColorGrid : Control
    {
        const int Cols = 13, Rows = 6;
        static readonly float[] Hues = { 0, 20, 40, 55, 90, 140, 170, 195, 215, 245, 280, 320 };
        static readonly float[] Light = { 0.82f, 0.70f, 0.58f, 0.47f, 0.37f, 0.27f };
        readonly Color[] colors = new Color[Cols * Rows];
        readonly Color current;
        int hot = -1, focusIndex = -1;
        readonly int tile, gap, pad, moreH;
        public event Action<Color> Chosen;
        public event Action More;

        public ColorGrid(Color current)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            this.current = current;
            Font = Theme.MenuFont;
            Cursor = Cursors.Hand;
            tile = Dpi.S(22); gap = Dpi.S(4); pad = Dpi.S(8); moreH = Dpi.S(34);
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    colors[r * Cols + c] = c == Cols - 1 ? ColorMath.FromHsl(0, 0, 0.85f - r * 0.14f) : ColorMath.FromHsl(Hues[c], 0.75f, Light[r]);
            for (int i = 0; i < colors.Length; i++) if (colors[i].ToArgb() == current.ToArgb()) focusIndex = i;
            Size = new Size(2 * pad + Cols * tile + (Cols - 1) * gap, 2 * pad + Rows * tile + (Rows - 1) * gap + Dpi.S(4) + moreH);
        }

        Rectangle TileRect(int i) { return new Rectangle(pad + (i % Cols) * (tile + gap), pad + (i / Cols) * (tile + gap), tile, tile); }
        Rectangle MoreRect { get { return new Rectangle(Dpi.S(4), Height - moreH - Dpi.S(4), Width - Dpi.S(8), moreH); } }

        int IndexAt(Point p)
        {
            for (int i = 0; i < colors.Length; i++) if (TileRect(i).Contains(p)) return i;
            return MoreRect.Contains(p) ? colors.Length : -1;
        }

        void Choose(int i)
        {
            if (i >= 0 && i < colors.Length) { if (Chosen != null) Chosen(colors[i]); }
            else if (i == colors.Length && More != null) More();
        }

        protected override void OnMouseMove(MouseEventArgs e) { int i = IndexAt(e.Location); if (i != hot) { hot = i; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hot = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e) { if (e.Button == MouseButtons.Left) Choose(IndexAt(e.Location)); base.OnMouseClick(e); }

        protected override bool IsInputKey(Keys k)
        {
            return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || k == Keys.Enter || base.IsInputKey(k);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int n = colors.Length, f = focusIndex < 0 ? 0 : focusIndex;
            if (e.KeyCode == Keys.Left && f < n) f = Math.Max(0, f - 1);
            else if (e.KeyCode == Keys.Right && f < n) f = Math.Min(n - 1, f + 1);
            else if (e.KeyCode == Keys.Up) f = f == n ? n - Cols : Math.Max(f % Cols, f - Cols);
            else if (e.KeyCode == Keys.Down) f = f + Cols < n ? f + Cols : n;
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { Choose(f); return; }
            focusIndex = f;
            Invalidate();
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            Color back = Palette.Dark ? Color.FromArgb(44, 44, 44) : Color.FromArgb(249, 249, 249);
            Color hoverC = Palette.Dark ? Color.FromArgb(62, 62, 62) : Color.FromArgb(232, 232, 232);
            g.Clear(back);
            float u = Dpi.F;
            for (int i = 0; i < colors.Length; i++)
            {
                var r = TileRect(i);
                bool sel = colors[i].ToArgb() == current.ToArgb();
                using (var p = Palette.Round(r, 3 * u))
                using (var b = new SolidBrush(colors[i])) g.FillPath(b, p);
                if (sel || i == hot || i == focusIndex)
                {
                    float w = sel ? 2 * u : 1;
                    var rr = new RectangleF(r.X - 2 * u + w / 2, r.Y - 2 * u + w / 2, r.Width + 4 * u - w, r.Height + 4 * u - w);
                    using (var p = Palette.Round(rr, 4 * u))
                    using (var pen = new Pen(sel ? Palette.Fore : Palette.BorderStrong, w)) g.DrawPath(pen, p);
                }
            }
            var m = MoreRect;
            if (hot == colors.Length || focusIndex == colors.Length)
                using (var p = Palette.Round(new RectangleF(m.X, m.Y + u, m.Width, m.Height - 2 * u), 4 * u))
                using (var b = new SolidBrush(hoverC)) g.FillPath(b, p);
            TextRenderer.DrawText(g, L.T("settings.color.more"), Font, new Rectangle(m.X + Dpi.S(12), m.Y, m.Width - Dpi.S(24), m.Height),
                Palette.Fore, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // Position der Statusmeldung: kleiner Bildschirm mit 3×3 Feldern (aus AV Tray Controller)
    class PositionPicker : ModernControl
    {
        string value = "bc";
        int hot = -1, focusIndex;
        readonly ToolTip tip = new ToolTip();
        public event EventHandler ValueChanged;
        public event EventHandler Reselected;

        public PositionPicker() { Size = new Size(256, 102); Cursor = Cursors.Hand; }

        public string Value
        {
            get { return value; }
            set { int i = Array.IndexOf(Settings.MessagePositions, value); this.value = i >= 0 ? value : "bc"; focusIndex = Math.Max(0, i); Invalidate(); }
        }

        int Selected { get { return Array.IndexOf(Settings.MessagePositions, value); } }

        RectangleF Cell(int i)
        {
            float u = Dpi.F, pad = 8 * u, gap = 6 * u;
            float cw = (Width - 1 - 2 * pad - 2 * gap) / 3f, ch = (Height - 1 - 2 * pad - 2 * gap) / 3f;
            return new RectangleF((float)Math.Round(0.5f + pad + (i % 3) * (cw + gap)), (float)Math.Round(0.5f + pad + (i / 3) * (ch + gap)),
                                  (float)Math.Round(cw), (float)Math.Round(ch));
        }

        int IndexAt(Point p) { for (int i = 0; i < 9; i++) if (Cell(i).Contains(p)) return i; return -1; }

        void Choose(int i, bool click)
        {
            if (i < 0 || !Enabled) return;
            focusIndex = i;
            string v = Settings.MessagePositions[i];
            if (v == value) { if (click && Reselected != null) Reselected(this, EventArgs.Empty); return; }
            value = v;
            Invalidate();
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = IndexAt(e.Location);
            if (i != hot) { hot = i; tip.SetToolTip(this, i >= 0 ? Settings.MessagePositionName(i) : null); Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Focus(); Choose(IndexAt(e.Location), true); } base.OnMouseClick(e); }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int f = focusIndex;
            if (e.KeyCode == Keys.Left && f % 3 > 0) f--;
            else if (e.KeyCode == Keys.Right && f % 3 < 2) f++;
            else if (e.KeyCode == Keys.Up && f >= 3) f -= 3;
            else if (e.KeyCode == Keys.Down && f < 6) f += 3;
            if (f != focusIndex) Choose(f, false);
            base.OnKeyDown(e);
        }

        protected override void Dispose(bool disposing) { if (disposing) tip.Dispose(); base.Dispose(disposing); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Palette.PrepareBackground(this, g);
            float u = Dpi.F;
            using (var p = Palette.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 6 * u))
            {
                using (var b = new SolidBrush(Palette.Surface)) g.FillPath(b, p);
                using (var pen = new Pen(Focused && ShowFocusCues ? Palette.Accent : Palette.Border)) g.DrawPath(pen, p);
            }
            int sel = Selected;
            for (int i = 0; i < 9; i++)
            {
                var r = Cell(i);
                bool isSel = i == sel, isHot = i == hot && Enabled;
                // ausgeschaltet (Andi 26.12.: war zu deutlich): gewählte Stelle nur leicht getönt, Rahmen blass
                Color fill = isSel ? (Enabled ? (isHot ? Palette.AccentHover : Palette.Accent) : Palette.Mix(Palette.Window, Palette.Disabled, 0.35f))
                                   : isHot ? Palette.SurfaceHover : Palette.Window;
                Color edge = !Enabled ? Palette.Mix(Palette.Window, Palette.Border, 0.5f) : isHot ? Palette.BorderStrong : Palette.Border;
                using (var p = Palette.Round(r, 4 * u))
                {
                    using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                    if (!isSel)
                        using (var p2 = Palette.Round(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), 4 * u))
                        using (var pen = new Pen(edge)) g.DrawPath(pen, p2);
                }
            }
        }
    }

    // Feld zum Aufnehmen einer Tastenkombination (aus AV Tray Controller, erweitert um Win, „löschen“ und Status):
    // anklicken, Kombination drücken (mit Strg, Alt oder Win); Entf/Rücktaste löscht, Esc bricht ab.
    // Rechts im Feld: oranges „!“ = von einem anderen Programm belegt, grüner Haken = gerade gedrückt und angekommen.
    class HotkeyBox : ModernControl
    {
        uint mods, vk;
        bool recording, taken;
        readonly WinTimer flashTimer = new WinTimer { Interval = 1500 };
        bool flashing;
        readonly ToolTip tip = new ToolTip();
        public event EventHandler Changed;
        // während der Aufnahme meldet die App ihre eigenen Tastenkürzel ab (sonst kämen sie nicht hier an)
        public static event Action<bool> RecordingChanged;

        public HotkeyBox()
        {
            Size = new Size(256, 32);
            Cursor = Cursors.Hand;
            flashTimer.Tick += (s, e) => { flashTimer.Stop(); flashing = false; Invalidate(); };
        }

        public uint Mods { get { return mods; } }
        public uint Vk { get { return vk; } }
        public void SetKeys(uint m, uint k) { mods = m; vk = k; Invalidate(); }

        public bool Taken
        {
            get { return taken; }
            set
            {
                if (taken == value) return;
                taken = value;
                tip.SetToolTip(this, taken ? L.T("settings.keys.takenTip") : null);
                Invalidate();
            }
        }

        // Tastenkürzel ist angekommen (Test in den Einstellungen)
        public void Flash()
        {
            flashing = true;
            flashTimer.Stop();
            flashTimer.Start();
            Invalidate();
        }

        void SetRecording(bool on)
        {
            if (recording == on) return;
            recording = on;
            Invalidate();
            if (RecordingChanged != null) RecordingChanged(on);
        }

        void Commit(uint m, uint k)
        {
            mods = m; vk = k;
            SetRecording(false);
            Invalidate();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        bool xHover;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                // ✕ rechts im Feld: Belegung löschen
                if (vk != 0 && !recording && ClearX.Rect(this).Contains(e.Location)) Commit(0, 0);
                else { Focus(); SetRecording(true); }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool h = vk != 0 && !recording && ClearX.Rect(this).Contains(e.Location);
            if (h != xHover) { xHover = h; Cursor = h ? Cursors.Default : Cursors.Hand; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { xHover = false; base.OnMouseLeave(e); }
        protected override void OnLostFocus(EventArgs e) { SetRecording(false); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { if (!Enabled) SetRecording(false); base.OnEnabledChanged(e); }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { flashTimer.Dispose(); tip.Dispose(); }
            base.Dispose(disposing);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var key = keyData & Keys.KeyCode;
            if (!recording)
            {
                if (keyData == Keys.Enter || keyData == Keys.Space) { SetRecording(true); return true; }
                if (keyData == Keys.Delete || keyData == Keys.Back) { if (vk != 0) Commit(0, 0); return true; }
                return base.ProcessCmdKey(ref msg, keyData);
            }
            if (key == Keys.Escape) { SetRecording(false); return true; }
            if (key == Keys.ControlKey || key == Keys.Menu || key == Keys.ShiftKey || key == Keys.LWin || key == Keys.RWin) return true;
            uint m = 0;
            if ((keyData & Keys.Control) != 0) m |= Hotkeys.Ctrl;
            if ((keyData & Keys.Alt) != 0) m |= Hotkeys.Alt;
            if ((keyData & Keys.Shift) != 0) m |= Hotkeys.Shift;
            if (Native.KeyDown(0x5B) || Native.KeyDown(0x5C)) m |= Hotkeys.Win;
            if ((m & (Hotkeys.Ctrl | Hotkeys.Alt | Hotkeys.Win)) == 0)
            {
                if (keyData == Keys.Delete || keyData == Keys.Back) Commit(0, 0);   // ohne Zusatztaste: löschen
                return true;                                                         // sonst weiter warten
            }
            Commit(m, (uint)key);
            return true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Palette.PrepareBackground(this, g);
            float u = Dpi.F;
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            bool warn = taken && !recording && Enabled && vk != 0;
            using (var p = Palette.Round(r, 5 * u))
            {
                using (var b = new SolidBrush(!Enabled ? Palette.Surface : hover ? Palette.SurfaceHover : Palette.Surface)) g.FillPath(b, p);
                Color line = recording ? Palette.Accent : warn ? Palette.Orange : flashing ? Palette.Green : Palette.Border;
                using (var pen = new Pen(line, recording || warn || flashing ? 1.5f * u : 1f)) g.DrawPath(pen, p);
            }
            int right = Dpi.S(8);
            if (vk != 0 && !recording && Enabled) { ClearX.Draw(g, ClearX.Rect(this), xHover); right = ClearX.Rect(this).Width; }
            int mark = (warn || flashing) && !recording ? Dpi.S(22) : 0;
            if (mark > 0) StatusMark.Draw(g, new RectangleF(Width - right - Dpi.S(18), (Height - Dpi.S(16)) / 2f, Dpi.S(16), Dpi.S(16)), flashing);
            string text = recording ? L.T("key.press") : Hotkeys.Text(mods, vk);
            Color tc = !Enabled ? Palette.Disabled : recording || vk == 0 ? Palette.ForeDim : Palette.Fore;
            if (ArrowText.Has(text)) ArrowText.Draw(g, text, Font, Dpi.S(11), (Height - FontMetrics.Height(Font)) / 2, tc, false);
            else TextRenderer.DrawText(g, text, Font, new Rectangle(Dpi.S(11), 0, Width - Dpi.S(11) - right - mark, Height), tc,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // ✕ rechts in einem Aufnahme-Feld: Belegung löschen (beim Überfahren hinterlegt)
    static class ClearX
    {
        public static Rectangle Rect(Control c) { int w = Dpi.S(30); return new Rectangle(c.Width - w, 0, w, c.Height); }

        public static void Draw(Graphics g, Rectangle r, bool hover)
        {
            float u = Dpi.F, cx = r.X + r.Width / 2f - 2 * u, cy = r.Y + r.Height / 2f, d = 4f * u;
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (hover)
                using (var p = Palette.Round(new RectangleF(cx - 11 * u, cy - 11 * u, 22 * u, 22 * u), 4 * u))
                using (var b = new SolidBrush(Palette.Dark ? Color.FromArgb(70, 70, 70) : Color.FromArgb(225, 225, 225))) g.FillPath(b, p);
            using (var pen = new Pen(hover ? Palette.Fore : Palette.ForeDim, 1.3f * u) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(pen, cx - d, cy - d, cx + d, cy + d);
                g.DrawLine(pen, cx + d, cy - d, cx - d, cy + d);
            }
            g.SmoothingMode = old;
        }
    }

    // kleines rundes Zeichen: grüner Haken (ok) oder oranges Ausrufezeichen (Konflikt)
    static class StatusMark
    {
        public static void Draw(Graphics g, RectangleF r, bool ok)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(ok ? Palette.Green : Palette.Orange)) g.FillEllipse(b, r);
            float k = r.Width / 16f;
            using (var pen = new Pen(Color.White, 1.6f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (ok)
                    g.DrawLines(pen, new[] { new PointF(r.X + 4.5f * k, r.Y + 8.3f * k), new PointF(r.X + 7f * k, r.Y + 10.8f * k), new PointF(r.X + 11.5f * k, r.Y + 5.5f * k) });
                else
                {
                    g.DrawLine(pen, r.X + 8 * k, r.Y + 4 * k, r.X + 8 * k, r.Y + 9 * k);
                    using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, r.X + 7 * k, r.Y + 10.8f * k, 2 * k, 2 * k);
                }
            }
            g.SmoothingMode = old;
        }
    }

    // Feld zum Aufnehmen der Taste(n) beim Ziehen: anklicken, Zusatztaste(n) und/oder Maustaste drücken und loslassen.
    // Aufgenommen wird alles, was zusammen gedrückt war. Entf/Rücktaste = nicht belegt, Esc bricht ab.
    class DragKeyBox : ModernControl
    {
        int mask, union;
        bool recording, warn;
        readonly WinTimer poll = new WinTimer { Interval = 15 };
        public event EventHandler Changed;

        public DragKeyBox()
        {
            Size = new Size(256, 32);
            Cursor = Cursors.Hand;
            poll.Tick += Poll;
        }

        public int Mask { get { return mask; } }
        public void SetMask(int m) { mask = m; Invalidate(); }
        public bool Warn { get { return warn; } set { if (warn != value) { warn = value; Invalidate(); } } }

        void Start()
        {
            recording = true;
            union = 0;
            poll.Start();
            Invalidate();
        }

        void Stop()
        {
            recording = false;
            poll.Stop();
            Invalidate();
        }

        void Poll(object sender, EventArgs e)
        {
            if (Native.KeyDown(0x1B)) { Stop(); return; }
            int m = DragCombo.Pressed();
            if (m != 0) { if ((union | m) != union) { union |= m; Invalidate(); } }
            else if (union != 0)
            {
                mask = union;
                Stop();
                if (Changed != null) Changed(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && !recording)
            {
                // ✕ rechts im Feld: Belegung löschen
                if (mask != 0 && ClearX.Rect(this).Contains(e.Location))
                {
                    mask = 0;
                    Invalidate();
                    if (Changed != null) Changed(this, EventArgs.Empty);
                }
                else { Focus(); Start(); }
            }
            base.OnMouseDown(e);
        }

        bool xHover;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool h = mask != 0 && !recording && ClearX.Rect(this).Contains(e.Location);
            if (h != xHover) { xHover = h; Cursor = h ? Cursors.Default : Cursors.Hand; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { xHover = false; base.OnMouseLeave(e); }

        protected override void OnLostFocus(EventArgs e) { if (recording) Stop(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { if (!Enabled && recording) Stop(); base.OnEnabledChanged(e); }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (recording)
            {
                var key = keyData & Keys.KeyCode;
                if ((key == Keys.Delete || key == Keys.Back) && union == 0)
                {
                    mask = 0;
                    Stop();
                    if (Changed != null) Changed(this, EventArgs.Empty);
                }
                return true;   // Tasten nicht weitergeben (Alt würde sonst das Fenstermenü vorbereiten)
            }
            if (keyData == Keys.Enter || keyData == Keys.Space) { Start(); return true; }
            if ((keyData == Keys.Delete || keyData == Keys.Back) && mask != 0)
            {
                mask = 0;
                Invalidate();
                if (Changed != null) Changed(this, EventArgs.Empty);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) poll.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Palette.PrepareBackground(this, g);
            float u = Dpi.F;
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            bool showWarn = warn && !recording && Enabled && mask != 0;
            using (var p = Palette.Round(r, 5 * u))
            {
                using (var b = new SolidBrush(!Enabled ? Palette.Surface : hover ? Palette.SurfaceHover : Palette.Surface)) g.FillPath(b, p);
                using (var pen = new Pen(recording ? Palette.Accent : showWarn ? Palette.Orange : Palette.Border, recording || showWarn ? 1.5f * u : 1f)) g.DrawPath(pen, p);
            }
            int right = Dpi.S(8);
            if (mask != 0 && !recording && Enabled) { ClearX.Draw(g, ClearX.Rect(this), xHover); right = ClearX.Rect(this).Width; }
            int markW = showWarn ? Dpi.S(22) : 0;
            if (showWarn) StatusMark.Draw(g, new RectangleF(Width - right - Dpi.S(18), (Height - Dpi.S(16)) / 2f, Dpi.S(16), Dpi.S(16)), false);
            string text = recording ? (union == 0 ? L.T("drag.press") : DragCombo.Text(union)) : DragCombo.Text(mask);
            TextRenderer.DrawText(g, text, Font, new Rectangle(Dpi.S(11), 0, Width - Dpi.S(11) - right - markW, Height),
                !Enabled ? Palette.Disabled : recording || mask == 0 ? Palette.ForeDim : Palette.Fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // Zeigt, wofür die gewählte Farbe gilt: Desktop-Auswahl, Meldungen, Desktop-Wechsel – alle in exakt derselben Farbe
    class ColorUsagePreview : Control
    {
        public ColorUsagePreview()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TabStop = false;
            Size = new Size(256, 92);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Palette.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            float u = Dpi.F;
            int colW = Width / 3, box = Dpi.S(40);   // Beschriftung bis zu zwei Zeilen (Zeilenumbruch in der Sprachdatei)
            Color app = Palette.AppColor, on = Palette.GlyphOn(app);
            string[] captions = { L.T("settings.color.use.picker"), L.T("settings.color.use.messages"), L.T("settings.color.use.switch") };
            using (var bold = new Font("Segoe UI Semibold", 11f))
            using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                for (int i = 0; i < 3; i++)
                {
                    float cx = i * colW + colW / 2f;
                    var r = new RectangleF((float)Math.Round(cx - box / 2f) + 0.5f, 0.5f, box - 1, box - 1);
                    if (i == 0)   // Kachel unter dem Mauszeiger
                    {
                        // so hoch wie die beiden anderen Felder, dafür breiter (Kachel ist querformatig)
                        var t = new RectangleF(r.X - 8 * u, r.Y, r.Width + 16 * u, r.Height);
                        using (var p = Palette.Round(t, 7 * u)) using (var b = new SolidBrush(app)) g.FillPath(b, p);
                        using (var b = new SolidBrush(on)) g.DrawString("2", bold, b, t, center);
                    }
                    else if (i == 1)   // Feld der Statusmeldung
                    {
                        using (var p = Palette.Round(r, 7 * u)) using (var b = new SolidBrush(app)) g.FillPath(b, p);
                        float gs = 24 * u;
                        Glyphs.Draw(g, Glyph.Desktops, new RectangleF(cx - gs / 2f, r.Y + (r.Height - gs) / 2f, gs, gs), on);
                    }
                    else   // Anzeige beim Desktop-Wechsel
                    {
                        using (var p = Palette.Round(r, 8 * u)) using (var b = new SolidBrush(app)) g.FillPath(b, p);
                        using (var b = new SolidBrush(on)) g.DrawString("3", bold, b, r, center);
                    }
                    TextRenderer.DrawText(g, captions[i], Font, new Rectangle(i * colW, box + Dpi.S(6), colW, Height - box - Dpi.S(6)), Palette.Fore,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                }
        }
    }

    // Tray-Symbol in Originalgröße auf einem Stück dunkler und heller Taskleiste (je nach Stil schlicht oder farbig)
    class TrayStripPreview : Control
    {
        public TrayStripPreview()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TabStop = false;
            Size = new Size(256, 64);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Palette.Window);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = Dpi.F;
            int size = SystemInformation.SmallIconSize.Width, gap = Dpi.S(12), stripH = Dpi.S(40);
            int stripW = (Width - gap) / 2;
            string[] captions = { L.T("settings.tray.dark"), L.T("settings.tray.light") };
            for (int i = 0; i < 2; i++)
            {
                bool dark = i == 0;
                var r = new RectangleF(i * (stripW + gap) + 0.5f, 0.5f, stripW - 1, stripH - 1);
                using (var p = Palette.Round(r, 6 * u))
                {
                    using (var b = new SolidBrush(dark ? Color.FromArgb(28, 28, 28) : Color.FromArgb(238, 238, 238))) g.FillPath(b, p);
                    using (var pen = new Pen(Palette.Border)) g.DrawPath(pen, p);
                }
                using (var bmp = IconArt.TrayBitmap(dark, size, Settings.TrayNumber ? 2 : 0, true, true))
                    g.DrawImageUnscaled(bmp, (int)Math.Round(r.X + (r.Width - size) / 2f), (int)Math.Round(r.Y + (r.Height - size) / 2f));
                TextRenderer.DrawText(g, captions[i], Font, new Rectangle(i * (stripW + gap), stripH + Dpi.S(4), stripW, Dpi.S(20)), Palette.ForeDim,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    // =======================================================================
    // Symbole: Fluent UI System Icons (eingebetteter Auszug, MIT – wie AV Tray Controller)
    // =======================================================================
    static class FluentIcons
    {
        [DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr font, uint length, IntPtr pdv, out uint fonts);

        // Name:Größe=Codepunkt (aus FluentSystemIcons-Regular.json bzw. -Filled.json für "_filled")
        static readonly string[] Table = {
            "checkmark:12=F293,16=E305,20=F294,24=F295,28=F296,32=F8D4,48=E306",
            // zwei Desktops mit Pfeil: Andi wählte zuerst Nr. 3 (arrow_flow_square_multiple), dann Nr. 5 (slide_multiple_arrow_right,
            // nur 20/24 px vorhanden) – Nr. 3 bleibt zum Vergleichen im Auszug. Verwendet über DesktopGlyph.
            "arrow_flow_square_multiple:16=F0BA8,20=F0BA9,24=F0BAA,28=F0BAB,32=F0BAC,48=F0BAD",
            "slide_multiple_arrow_right:20=EB1E,24=EB1F",
            // Kandidat aus Andis Zeichentabelle (Segoe „Pfeil in Fenster“): Fluent-UI-Gegenstück, auch in 16 px
            "panel_right_contract:16=E8C1,20=E8C2,24=E8C3,28=F0A32",
            // gespiegelt: Statusmeldung „nach links verschoben“ (Andi 27.12.)
            "panel_left_contract:16=E8B4,20=E8B5,24=E8B6,28=E8B7",
            // Rahmen für die Desktop-Nummer im Tray (mittig ganz, Nachbarn angeschnitten)
            "square:12=EB73,16=EB74,20=EB75,24=EB76,28=EB77,32=EB78,48=EB79",
            "important_filled:12=F4A4,16=F4A5,20=F4A6,24=F4A7,28=F0AF9,32=F0457",
            // gefüllter Rahmen für den aktuellen Desktop im Tray (Zahl wird ausgestanzt)
            "square_filled:12=EB7C,16=EB7D,20=EB7E,24=EB7F,28=EB80,32=EB81,48=EB82",
            // Desktop schließen im Panel am Tray-Symbol
            "dismiss:12=F367,16=F368,20=F369,24=F36A,28=F36B,32=F3F3,48=F400",
            // Zahnrad im Desktop-Panel (zu den Einstellungen)
            "settings:16=F6A8,20=F6A9,24=F6AA,28=F6AB,32=EA94,48=EA95",
            // Pfeiltasten als > < (Text-Zeichen ► ◄ sahen in Segoe UI schlimm aus, dann Dreieck, dann Chevron – Andi 27.12.)
            "chevron_right_filled:12=F2AE,16=F2AF,20=F2B0,24=F2B1,28=F2B2,32=F0335,48=F2B3",
            "chevron_left_filled:12=F2A8,16=F2A9,20=F2AA,24=F2AB,28=F2AC,32=F0334,48=F2AD"
        };

        static bool? loaded;
        static PrivateFontCollection pfc;
        static Dictionary<string, SortedDictionary<int, int>> map;

        public static bool Available { get { Load(); return loaded == true; } }
        static FontFamily Family { get { Load(); return loaded == true ? pfc.Families[0] : null; } }

        // für GDI (Tray-Symbol): Schriftname, Zeichen in der Variante für die Pixelgröße, Abstand Oberkante → Raster
        public const string Face = "FluentSystemIcons-Regular";
        // Symbol „zwei Desktops mit Pfeil“ (Meldungen, Desktop-Auswahl, Programmsymbol, Tray)
        public const string DesktopGlyph = "panel_right_contract";   // Andi: B („Pfeil in Fenster“), 26.12.2026
        const float EmUnits = 500f, WinAscent = 545f;   // Raster 500 Einheiten, Windows-Oberlänge 545
        public static float TopOffset(float em) { return (WinAscent - EmUnits) / EmUnits * em; }
        public static string Char(string name, float px) { Load(); string ch; VariantSize(name, px, out ch); return ch; }

        static void Load()
        {
            if (loaded != null) return;
            loaded = false;
            try
            {
                map = new Dictionary<string, SortedDictionary<int, int>>();
                foreach (var row in Table)
                {
                    var parts = row.Split(':');
                    var sizes = new SortedDictionary<int, int>();
                    foreach (var e in parts[1].Split(','))
                    {
                        var kv = e.Split('=');
                        sizes[int.Parse(kv[0])] = int.Parse(kv[1], NumberStyles.HexNumber);
                    }
                    map[parts[0]] = sizes;
                }
                using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("FluentIcons.ttf"))
                {
                    if (st == null) return;
                    var data = new byte[st.Length];
                    st.Read(data, 0, data.Length);
                    IntPtr mem = Marshal.AllocCoTaskMem(data.Length);   // bleibt bis Programmende reserviert
                    Marshal.Copy(data, 0, mem, data.Length);
                    uint count;
                    IntPtr gdi = AddFontMemResourceEx(mem, (uint)data.Length, IntPtr.Zero, out count);
                    pfc = new PrivateFontCollection();
                    pfc.AddMemoryFont(mem, data.Length);
                    loaded = gdi != IntPtr.Zero && pfc.Families.Length > 0;
                }
            }
            catch (Exception) { loaded = false; }
        }

        static int VariantSize(string name, float px, out string ch)
        {
            ch = null;
            SortedDictionary<int, int> sizes;
            if (map == null || !map.TryGetValue(BaseName(name), out sizes)) return 0;
            int best = -1, code = 0;
            foreach (var kv in sizes) { if (kv.Key <= px + 0.5f || best < 0) { best = kv.Key; code = kv.Value; } }
            ch = char.ConvertFromUtf32(code);
            return best;
        }

        // Symbol als gefüllte Form, optisch mittig im Quadrat r
        // Symbol nach seinen tatsächlichen Umrissen in das Rechteck r einpassen (Seitenverhältnis bleibt, mittig).
        // Die Glyphen füllen ihr Schrift-Raster nur zu gut 80 % – für Tray und Logo soll das Symbol die Fläche nutzen.
        // snap: Lage auf ganze Pixel (kleine Größen wirken sonst zusätzlich weich).
        // Hauptsymbol „Pfeil in Fenster“: Pfeil mittig ins linke Feld, im Zweifel nach links (Andi 26.12.: saß zu weit
        // rechts). Der Pfeil ist die kleinste Teilform der Glyphe; Maße vor dem Skalieren = Raster-px.
        // Inversvariante des Hauptsymbols (Andi 26.12.): Name mit diesem Zusatz – ganze Fläche gefüllt, Pfeil und Trennstrich
        // ausgespart. Aus den Umrissen der Glyphe selbst gebaut (Fluents eigene „filled“-Variante füllt nur das rechte Feld).
        public const string DesktopGlyphInv = DesktopGlyph + "|inv";
        static string BaseName(string name) { int i = name.IndexOf('|'); return i < 0 ? name : name.Substring(0, i); }

        static void Adjust(string name, GraphicsPath path)
        {
            if (BaseName(name) != DesktopGlyph) return;
            bool inv = name == DesktopGlyphInv;
            var figs = new List<GraphicsPath>();
            using (var it = new GraphicsPathIterator(path))
            {
                bool closed;
                var sub = new GraphicsPath();
                while (it.NextSubpath(sub, out closed) > 0) { figs.Add((GraphicsPath)sub.Clone()); sub.Reset(); }
                sub.Dispose();
            }
            if (figs.Count < 2) { foreach (var f in figs) f.Dispose(); return; }
            int arrow = 0;
            float min = float.MaxValue;
            for (int i = 0; i < figs.Count; i++)
            {
                var b = figs[i].GetBounds();
                if (b.Width * b.Height < min) { min = b.Width * b.Height; arrow = i; }
            }
            // größte Teilform = Außenkontur, die übrigen (ohne Pfeil) = linkes/rechtes Feld
            int outer = 0;
            float max = 0;
            for (int i = 0; i < figs.Count; i++) { var b = figs[i].GetBounds(); if (b.Width * b.Height > max) { max = b.Width * b.Height; outer = i; } }
            var holes = new List<RectangleF>();
            for (int i = 0; i < figs.Count; i++) if (i != outer && i != arrow) holes.Add(figs[i].GetBounds());
            holes.Sort((p1, p2) => p1.X.CompareTo(p2.X));
            // Verschiebung je Variante: Pfeil mittig ins linke Feld, im Zweifel ganzer Rasterpixel nach links
            // (Variante 20: Pfeil 0,7 px rechts der Mitte → 1 px nach links; Variante 16 sitzt schon mittig → bleibt)
            if (holes.Count > 0)
            {
                var ab = figs[arrow].GetBounds();
                float d = (holes[0].Left + holes[0].Width / 2f) - (ab.Left + ab.Width / 2f);
                float shift = d < -0.25f ? (float)Math.Floor(d) : (float)Math.Round(d);
                if (shift != 0) using (var m = new Matrix()) { m.Translate(shift, 0f); figs[arrow].Transform(m); }
            }
            path.Reset();
            if (inv && holes.Count >= 2)
            {
                // Trennstrich zwischen den Feldern
                var l = holes[0]; var r = holes[holes.Count - 1];
                path.FillMode = FillMode.Alternate;
                path.AddPath(figs[outer], false);
                path.AddPath(figs[arrow], false);   // innerhalb der Außenkontur → ausgespart
                path.AddRectangle(new RectangleF(l.Right, Math.Min(l.Top, r.Top), r.Left - l.Right, Math.Max(l.Bottom, r.Bottom) - Math.Min(l.Top, r.Top)));
                foreach (var f in figs) f.Dispose();
                return;
            }
            foreach (var f in figs) { path.AddPath(f, false); f.Dispose(); }
        }

        public static bool DrawFit(Graphics g, string name, RectangleF r, Color c, bool snap)
        {
            if (!Available) return false;
            if (snap && DrawNative(g, name, r, c)) return true;
            string ch;
            int vs = VariantSize(name, Math.Min(r.Width, r.Height), out ch);
            if (ch == null) return false;
            using (var path = new GraphicsPath())
            using (var b = new SolidBrush(c))
            {
                AddGlyph(path, ch, vs > 0 ? vs : 24);
                Adjust(name, path);
                var bounds = path.GetBounds();
                if (bounds.Width <= 0 || bounds.Height <= 0) return false;
                float k = Math.Min(r.Width / bounds.Width, r.Height / bounds.Height);
                float w = bounds.Width * k, h = bounds.Height * k;
                float dx = r.X + (r.Width - w) / 2f, dy = r.Y + (r.Height - h) / 2f;
                if (snap) { dx = (float)Math.Round(dx); dy = (float)Math.Round(dy); }
                using (var m = new Matrix())
                {
                    m.Translate(dx, dy);
                    m.Scale(k, k);
                    m.Translate(-bounds.X, -bounds.Y);
                    path.Transform(m);
                }
                var mode = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(b, path);
                g.SmoothingMode = mode;
            }
            return true;
        }

        // Hauptsymbol im Tray auf jeder Skalierung in voller Breite wie bei 100 % (Andi 26.12.: bei 250 % zu klein, weil nur
        // ganze Faktoren passten): Variante 20 beliebig skaliert, aber wie eine Schrift „gehintet“ – Außenkanten, Rahmen
        // und Trennstrich liegen auf ganzen Pixeln, alle 1-px-Linien werden gleich dick (gerundeter Faktor), der Rest
        // (Felder, Pfeil) teilt sich die übrigen Pixel. Stützstellen aus den Umrissen der Glyphe (Außenkontur, Felder).
        static bool DrawHinted(Graphics g, string name, int code, RectangleF r, Color c)
        {
            var xs = new List<float>(); var ys = new List<float>();
            using (var raw = new GraphicsPath())
            {
                AddGlyph(raw, char.ConvertFromUtf32(code), 20);
                using (var it = new GraphicsPathIterator(raw))
                using (var sub = new GraphicsPath())
                {
                    bool closed;
                    var figs = new List<RectangleF>();
                    while (it.NextSubpath(sub, out closed) > 0) { figs.Add(sub.GetBounds()); sub.Reset(); }
                    if (figs.Count < 4) return false;
                    // kleinste Teilform = Pfeil (keine Stützstelle), alle übrigen liefern Kanten
                    int arrow = 0;
                    for (int i = 1; i < figs.Count; i++) if (figs[i].Width * figs[i].Height < figs[arrow].Width * figs[arrow].Height) arrow = i;
                    for (int i = 0; i < figs.Count; i++)
                    {
                        if (i == arrow) continue;
                        xs.Add((float)Math.Round(figs[i].Left, 1)); xs.Add((float)Math.Round(figs[i].Right, 1));
                        ys.Add((float)Math.Round(figs[i].Top, 1)); ys.Add((float)Math.Round(figs[i].Bottom, 1));
                    }
                }
            }
            xs = Distinct(xs); ys = Distinct(ys);
            float bw = xs[xs.Count - 1] - xs[0], bh = ys[ys.Count - 1] - ys[0];
            float k = Math.Min(r.Width / bw, r.Height / bh);
            // ganzzahliger Faktor (100 %, 200 %): unverändert im Raster der Variante zeichnen (DrawNative) – das Hinting
            // brachte dort nichts, verschob aber offenbar Innenteile um Bruchteile (Andi 27.12.: oben runder als unten)
            if (k < 0.98f || Math.Abs(k - (float)Math.Round(k)) < 0.03f) return false;
            int stroke = Math.Max(1, (int)Math.Round(k));
            int W = (int)Math.Round(bw * k), H = (int)Math.Round(bh * k);
            float tx = (float)Math.Round(r.X + (r.Width - W) / 2f), ty = (float)Math.Round(r.Y + (r.Height - H) / 2f);
            float[] px = Fit(xs, W, stroke, tx), py = Fit(ys, H, stroke, ty);
            using (var path = new GraphicsPath())
            using (var brush = new SolidBrush(c))
            {
                AddGlyph(path, char.ConvertFromUtf32(code), 20);
                Adjust(name, path);
                var pts = path.PathPoints;
                var types = path.PathTypes;
                for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(MapAxis(pts[i].X, xs, px, k), MapAxis(pts[i].Y, ys, py, k));
                using (var fitted = new GraphicsPath(pts, types, path.FillMode))
                {
                    var mode = g.SmoothingMode;
                    var offset = g.PixelOffsetMode;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.FillPath(brush, fitted);
                    g.SmoothingMode = mode;
                    g.PixelOffsetMode = offset;
                }
            }
            return true;
        }

        static List<float> Distinct(List<float> v)
        {
            v.Sort();
            var o = new List<float>();
            foreach (var x in v) if (o.Count == 0 || x - o[o.Count - 1] > 0.3f) o.Add(x);
            return o;
        }

        // Pixellage der Stützstellen: Abstände von ~1 Raster-px (Linien) = stroke, die übrigen teilen sich den Rest
        static float[] Fit(List<float> knots, int total, int stroke, float start)
        {
            int n = knots.Count;
            var res = new float[n];
            int strokes = 0; float interior = 0;
            for (int i = 1; i < n; i++) { float d = knots[i] - knots[i - 1]; if (Math.Abs(d - 1f) < 0.1f) strokes++; else interior += d; }
            int rest = Math.Max(0, total - strokes * stroke);
            float acc = 0; int placed = 0;
            res[0] = start;
            float pos = start;
            for (int i = 1; i < n; i++)
            {
                float d = knots[i] - knots[i - 1];
                if (Math.Abs(d - 1f) < 0.1f) pos += stroke;
                else
                {
                    acc += d;
                    int upTo = interior > 0 ? (int)Math.Round(rest * acc / interior) : 0;
                    pos += upTo - placed; placed = upTo;
                }
                res[i] = pos;
            }
            return res;
        }

        // Punkt zwischen zwei Stützstellen linear, außerhalb mit dem Faktor k
        static float MapAxis(float v, List<float> knots, float[] px, float k)
        {
            int n = knots.Count;
            if (v <= knots[0]) return px[0] - (knots[0] - v) * k;
            if (v >= knots[n - 1]) return px[n - 1] + (v - knots[n - 1]) * k;
            for (int i = 1; i < n; i++)
                if (v <= knots[i])
                {
                    float t = (v - knots[i - 1]) / (knots[i] - knots[i - 1]);
                    return px[i - 1] + t * (px[i] - px[i - 1]);
                }
            return px[n - 1];
        }

        // Tray (alle Skalierungen): nicht krumm strecken – das legt die Linien zwischen die Pixel (100 %: grauer
        // Halbstrich rechts; 200/250 %: Linien links 3 px, rechts 1–2 px, weich). Stattdessen eine Variante mit
        // ganzzahligem 1-px-Raster (Fluent 16 und 20 px; 24/28 haben 1,5-px-Linien) um einen GANZEN Faktor vergrößert
        // und auf ganze Pixel gelegt: 16 px → Variante 20 ×1 (16 px breit), 32 px → 20 ×2, 40 px → 20 ×2, 48 px → 20 ×3.
        // Gewählt wird die größte Breite, die in r passt; füllt sie r zu weniger als 60 %, wie bisher einpassen.
        // Glyphe als Umriss: 16-fach groß holen und verkleinern. Bei kleiner Größe rundet Windows die Umrisspunkte auf ganze
        // Pixel (mit dem senkrechten Schrift-Versatz) – Ecken wurden dadurch oben runder als unten (Andi 27.12.)
        static void AddGlyph(GraphicsPath p, string ch, float em)
        {
            using (var t = new GraphicsPath())
            {
                t.AddString(ch, Family, (int)FontStyle.Regular, em * 16f, new PointF(0, 0), StringFormat.GenericTypographic);
                using (var m = new Matrix()) { m.Scale(1f / 16f, 1f / 16f); t.Transform(m); }
                p.AddPath(t, false);
            }
        }

        // senkrechter Versatz des Glyphen-Rasters bei AddString (Zellen-Oberlänge minus Em, in Pixeln bei Größe em)
        // gemessen statt aus den Metriken berechnet: Oberkante des Symbols „square“ liegt im Entwurf auf einer Rasterlinie
        static float GridOffsetY(int em)
        {
            SortedDictionary<int, int> sq;
            if (Family == null || em <= 0 || map == null || !map.TryGetValue("square", out sq) || !sq.ContainsKey(em)) return 0;
            using (var p = new GraphicsPath())
            {
                AddGlyph(p, char.ConvertFromUtf32(sq[em]), em);
                float y = p.GetBounds().Y;
                return y - (float)Math.Round(y);   // -0,5 … 0,5 (Entwurfsrundung von ±0,02 fällt kaum ins Gewicht)
            }
        }

        static bool DrawNative(Graphics g, string name, RectangleF r, Color c)
        {
            SortedDictionary<int, int> sizes;
            if (map == null || !map.TryGetValue(BaseName(name), out sizes)) return false;
            if (BaseName(name) == DesktopGlyph && sizes.ContainsKey(20) && DrawHinted(g, name, sizes[20], r, c)) return true;
            GraphicsPath best = null;
            RectangleF bb = RectangleF.Empty;
            int bestK = 0, bestSizeEm = 0;
            bool bestPreferred = false;
            foreach (var kv in sizes)
            {
                if (kv.Key != 16 && kv.Key != 20 && kv.Key != 12) continue;
                var path = new GraphicsPath();
                AddGlyph(path, char.ConvertFromUtf32(kv.Value), kv.Key);
                Adjust(name, path);
                var b = path.GetBounds();
                int k = b.Width > 0 && b.Height > 0 ? (int)Math.Floor(Math.Min((r.Width + 0.1f) / b.Width, (r.Height + 0.1f) / b.Height)) : 0;
                // Vorrang für Variante 20 (Seitenverhältnis wie bei 100 %), solange sie r zu mindestens 75 % füllt –
                // sonst wirkte das Symbol je nach Skalierung mal breiter (20: 4:3), mal schmaler (16: 6:5) (Andi 26.12.)
                bool better = best == null || b.Width * k > bb.Width * bestK;
                bool prefer20 = kv.Key == 20 && b.Width * k >= 0.75f * r.Width;
                bool keep20 = best != null && bestPreferred;
                if (k >= 1 && (prefer20 || (better && !keep20)))
                {
                    if (best != null) best.Dispose();
                    best = path; bb = b; bestK = k; bestPreferred = prefer20; bestSizeEm = kv.Key;
                }
                else path.Dispose();
            }
            if (best == null) return false;
            using (best)
            using (var brush = new SolidBrush(c))
            {
                float w = bb.Width * bestK, h = bb.Height * bestK;
                if (Math.Max(w / r.Width, h / r.Height) < 0.6f) return false;
                // Raster der Variante auf ganze Pixel legen, nicht die Umriss-Kante – bei Symbolen mit Rundungen (Zahnrad:
                // Umriss beginnt bei 2,25) lag sonst alles ¼ px daneben. Senkrecht liegt das Raster bei GDI+ um den Überhang
                // der Schrift-Oberlänge versetzt (Windows-Ascent 545 statt 500 Einheiten) – diesen Bruchteil mit ausgleichen.
                float oy = GridOffsetY(bestSizeEm);
                float tx = (float)Math.Round(r.X + (r.Width - w) / 2f - bb.X * bestK);
                float ty = (float)Math.Round(r.Y + (r.Height - h) / 2f - (bb.Y - oy) * bestK) - oy * bestK;
                using (var m = new Matrix())
                {
                    m.Translate(tx, ty);
                    m.Scale(bestK, bestK);
                    best.Transform(m);
                }
                // Pixel als Fläche von x bis x+1 (Half) – sonst liegt die Pixelmitte auf der ganzen Zahl und jede
                // 1-px-Linie wird zu zwei halbgrauen Pixeln (Andis Screenshot 26.12.)
                var mode = g.SmoothingMode;
                var offset = g.PixelOffsetMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.FillPath(brush, best);
                g.SmoothingMode = mode;
                g.PixelOffsetMode = offset;
            }
            return true;
        }

        // wie DrawFit, aber auf genau das Rechteck r gestreckt (Breite und Höhe getrennt) – für die Desktop-Nummer im Tray,
        // die die volle Symbolhöhe nutzen soll
        public static bool DrawStretch(Graphics g, string name, RectangleF r, Color c)
        {
            if (!Available) return false;
            string ch;
            int vs = VariantSize(name, Math.Min(r.Width, r.Height), out ch);
            if (ch == null) return false;
            using (var path = new GraphicsPath())
            using (var b = new SolidBrush(c))
            {
                AddGlyph(path, ch, vs > 0 ? vs : 24);
                var bounds = path.GetBounds();
                if (bounds.Width <= 0 || bounds.Height <= 0) return false;
                using (var m = new Matrix())
                {
                    m.Translate(r.X, r.Y);
                    m.Scale(r.Width / bounds.Width, r.Height / bounds.Height);
                    m.Translate(-bounds.X, -bounds.Y);
                    path.Transform(m);
                }
                var mode = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(b, path);
                g.SmoothingMode = mode;
            }
            return true;
        }

        public static bool Draw(Graphics g, string name, RectangleF r, Color c)
        {
            if (!Available) return false;
            string ch;
            int vs = VariantSize(name, r.Width, out ch);
            if (ch == null) return false;
            float em = r.Width;
            if (vs > 0 && vs >= 0.8f * r.Width) em = vs;
            using (var path = new GraphicsPath())
            using (var b = new SolidBrush(c))
            {
                AddGlyph(path, ch, em);
                var bounds = path.GetBounds();
                if (bounds.Width > 0 && bounds.Height > 0)
                    using (var m = new Matrix())
                    {
                        float dx = r.X + r.Width / 2f - (bounds.X + bounds.Width / 2f), dy = r.Y + r.Height / 2f - (bounds.Y + bounds.Height / 2f);
                        if (em < 20) { dx = (float)Math.Round(dx); dy = (float)Math.Round(dy); }
                        m.Translate(dx, dy);
                        path.Transform(m);
                    }
                var mode = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillPath(b, path);
                g.SmoothingMode = mode;
            }
            return true;
        }
    }

    // MoveRight/MoveLeft: Statusmeldung nach dem Verschieben – [→|] nach rechts, [|←] nach links (Andi 27.12.)
    enum Glyph { Desktops, Warning, Check, MoveRight, MoveLeft }

    static class Glyphs
    {
        public static void Draw(Graphics g, Glyph kind, RectangleF r, Color c)
        {
            string fluent = kind == Glyph.Desktops || kind == Glyph.MoveRight ? FluentIcons.DesktopGlyph
                          : kind == Glyph.MoveLeft ? "panel_left_contract" : kind == Glyph.Warning ? "important_filled" : "checkmark";
            bool fit = kind == Glyph.Desktops || kind == Glyph.MoveRight || kind == Glyph.MoveLeft;
            // App-Symbol nach seinen Umrissen einpassen (wie im Über-Fenster) – nach Schrift-Raster wirkte es im Farbfeld zu klein
            if (fit ? FluentIcons.DrawFit(g, fluent, r, c, r.Width < 20) : FluentIcons.Draw(g, fluent, r, c)) return;
            // Ersatz, falls die Schrift nicht lädt
            float k = r.Width / 20f, x = r.X, y = r.Y;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(c, 1.7f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (fit)
                {
                    using (var p = Palette.Round(new RectangleF(x + 2 * k, y + 2 * k, 13 * k, 10 * k), 2 * k)) g.DrawPath(pen, p);
                    using (var p = Palette.Round(new RectangleF(x + 5 * k, y + 8 * k, 13 * k, 10 * k), 2 * k)) g.DrawPath(pen, p);
                }
                else if (kind == Glyph.Warning)
                {
                    g.DrawLine(pen, x + 10 * k, y + 3 * k, x + 10 * k, y + 12 * k);
                    using (var b = new SolidBrush(c)) g.FillEllipse(b, x + 8.8f * k, y + 15 * k, 2.4f * k, 2.4f * k);
                }
                else g.DrawLines(pen, new[] { new PointF(x + 3 * k, y + 10.5f * k), new PointF(x + 8 * k, y + 15 * k), new PointF(x + 17 * k, y + 5 * k) });
            }
        }
    }

    // =======================================================================
    // Tray-Symbol und Programmsymbol
    // =======================================================================
    static class IconArt
    {
        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public int biSize, biWidth, biHeight;
            public short biPlanes, biBitCount;
            public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct ICONINFO { public bool fIcon; public int xHotspot, yHotspot; public IntPtr hbmMask, hbmColor; }
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr CreateBitmap(int width, int height, uint planes, uint bitCount, byte[] bits);
        [DllImport("user32.dll")] static extern IntPtr CreateIconIndirect(ref ICONINFO info);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateFont(int h, int w, int esc, int orient, int weight, uint italic, uint underline, uint strike,
                                        uint charset, uint outPrec, uint clipPrec, uint quality, uint pitch, string face);
        [DllImport("gdi32.dll")] static extern int SetBkMode(IntPtr hdc, int mode);
        [DllImport("gdi32.dll")] static extern uint SetTextColor(IntPtr hdc, int color);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern bool TextOut(IntPtr hdc, int x, int y, string text, int length);

        // Eigenes HICON aus unveränderten BGRA-Pixeln (Bitmap.GetHicon() macht halbtransparente Kanten fransig)
        public static IntPtr CreateAlphaIcon(Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            var bmi = new BITMAPINFOHEADER { biSize = 40, biWidth = w, biHeight = -h, biPlanes = 1, biBitCount = 32 };
            IntPtr bits;
            IntPtr color = CreateDIBSection(IntPtr.Zero, ref bmi, 0, out bits, IntPtr.Zero, 0);
            if (color == IntPtr.Zero) return bmp.GetHicon();
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var row = new byte[w * 4];
            for (int y = 0; y < h; y++)
            {
                Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride), row, 0, row.Length);
                Marshal.Copy(row, 0, new IntPtr(bits.ToInt64() + (long)y * w * 4), row.Length);
            }
            bmp.UnlockBits(data);
            IntPtr mask = CreateBitmap(w, h, 1, 1, new byte[((w + 15) / 16) * 2 * h]);
            var info = new ICONINFO { fIcon = true, hbmMask = mask, hbmColor = color };
            IntPtr icon = CreateIconIndirect(ref info);
            Native.DeleteObject(color);
            Native.DeleteObject(mask);
            return icon != IntPtr.Zero ? icon : bmp.GetHicon();
        }

        // Windows-Symbolschrift (dieselbe wie bei WLAN, Lautstärke und OneDrive im Infobereich)
        static string iconFont;
        static string IconFont
        {
            get
            {
                if (iconFont == null)
                {
                    iconFont = "";
                    foreach (var name in new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" })
                        using (var f = new Font(name, 12f))
                            if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) { iconFont = name; break; }
                }
                return iconFont;
            }
        }

        // Glyphe per GDI (mit Font-Hinting wie die Windows-Symbole) als Deckkraft-Maske in Vordergrundfarbe; null = ging nicht
        static Bitmap GlyphBitmap(string glyph, string face, float em, float oy, int size, Color fg)
        {
            const uint ANTIALIASED_QUALITY = 4, DEFAULT_CHARSET = 1;
            IntPtr hfont = CreateFont(-(int)Math.Round(em), 0, 0, 0, 400, 0, 0, 0, DEFAULT_CHARSET, 0, 0, ANTIALIASED_QUALITY, 0, face);
            if (hfont == IntPtr.Zero) return null;
            try
            {
                using (var mask = new Bitmap(size, size, PixelFormat.Format32bppRgb))
                {
                    using (var g = Graphics.FromImage(mask))
                    {
                        g.Clear(Color.Black);
                        IntPtr hdc = g.GetHdc();
                        try
                        {
                            IntPtr old = Native.SelectObject(hdc, hfont);
                            SetBkMode(hdc, 1);
                            SetTextColor(hdc, 0xFFFFFF);
                            TextOut(hdc, 0, (int)Math.Round(oy), glyph, glyph.Length);
                            Native.SelectObject(hdc, old);
                        }
                        finally { g.ReleaseHdc(hdc); }
                    }
                    var rect = new Rectangle(0, 0, size, size);
                    var src = mask.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    var buf = new byte[src.Stride * size];
                    Marshal.Copy(src.Scan0, buf, 0, buf.Length);
                    mask.UnlockBits(src);
                    bool any = false;
                    double gamma = fg.GetBrightness() > 0.5f ? 1.0 : 1.25;   // dunkle Symbole leicht schlanker
                    for (int i = 0; i < buf.Length; i += 4)
                    {
                        int c = Math.Max(buf[i], Math.Max(buf[i + 1], buf[i + 2]));
                        int a = c == 0 ? 0 : (int)Math.Round(255 * Math.Pow(c / 255.0, gamma));
                        if (a > 0) any = true;
                        buf[i] = fg.B; buf[i + 1] = fg.G; buf[i + 2] = fg.R; buf[i + 3] = (byte)a;
                    }
                    if (!any) return null;
                    var result = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                    var dst = result.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                    Marshal.Copy(buf, 0, dst.Scan0, Math.Min(buf.Length, dst.Stride * size));
                    result.UnlockBits(dst);
                    return result;
                }
            }
            catch (Exception) { return null; }
            finally { Native.DeleteObject(hfont); }
        }

        // Tray: Symbol „zwei Desktops mit Pfeil“ (Fluent), schlicht wie die Windows-Symbole oder farbig
        // Symbol als Bild: schlicht (weiß/dunkel) oder farbig (Farbe der App, einfarbig oder mit Glanz)
        public static Bitmap TrayBitmap(bool dark, int size) { return TrayBitmap(dark, size, 0, false, false); }

        // number > 0: Nummer des aktuellen Desktops im Rahmen; left/right: gibt es links/rechts noch einen Desktop?
        // Dann ragt dort der Rand eines weiteren Rahmens ins Bild – „[ 1 ] [“, „] [ 2 ] [“, „] [ 3 ]“ (Andi, 26.12.2026)
        // Eigene Kantenglättung: 8-fach groß zeichnen, dann je 8 × 8 Pixel exakt mitteln. Die Glättung von GDI+ tastet
        // Rundungen nur grob ab – bei 16 px wirkten die Ecken des Symbols oben runder als unten (Andi 27.12.).
        // draw zeichnet in Ziel-Koordinaten (0 … size); Rückgabe null, wenn draw nichts zeichnen konnte.
        static Bitmap Supersampled(int size, Color fg, Func<Graphics, bool> draw)
        {
            const int F = 8;
            using (var big = new Bitmap(size * F, size * F, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(big))
                {
                    g.Clear(Color.Transparent);
                    g.ScaleTransform(F, F);
                    if (!draw(g)) return null;
                }
                var src = big.LockBits(new Rectangle(0, 0, big.Width, big.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var a = new byte[src.Stride * big.Height];
                Marshal.Copy(src.Scan0, a, 0, a.Length);
                big.UnlockBits(src);
                var outBmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                var dst = outBmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                var o = new byte[dst.Stride * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int sum = 0;
                        for (int sy = 0; sy < F; sy++)
                        {
                            int row = (y * F + sy) * src.Stride + x * F * 4 + 3;
                            for (int sx = 0; sx < F; sx++) sum += a[row + sx * 4];
                        }
                        int i = y * dst.Stride + x * 4;
                        o[i] = fg.B; o[i + 1] = fg.G; o[i + 2] = fg.R; o[i + 3] = (byte)((sum + F * F / 2) / (F * F));
                    }
                Marshal.Copy(o, 0, dst.Scan0, o.Length);
                outBmp.UnlockBits(dst);
                return outBmp;
            }
        }

        public static Bitmap TrayBitmap(bool dark, int size, int number, bool left, bool right)
        {
            Color fg = dark ? Color.White : Color.FromArgb(27, 27, 27);
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            Bitmap digits = null, stamp = null;
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                string ns = Settings.TrayNumberStyle;
                if (number > 0 && ns == Settings.NumberMonitor) stamp = DrawMonitorIcon(g, number, size, fg, false);
                else if (number > 0 && ns == Settings.NumberMonitorInv) digits = DrawMonitorIcon(g, number, size, fg, true);   // invers: Zahl ausgestanzt
                else if (number > 0) digits = DrawNumberIcon(g, number, left, right, size, fg);
            }
            if (stamp != null)
            {
                using (stamp) Stamp(bmp, stamp, fg);   // Zahl in den Rahmen (ausgefüllt)
                if (Settings.IconColored) ColorMath.Tint(bmp, dark);
                return bmp;
            }
            if (digits != null)
            {
                using (digits) KnockOut(bmp, digits);   // Zahl aus der gefüllten Fläche ausstanzen (Taskleiste scheint durch)
                if (Settings.IconColored) ColorMath.Tint(bmp, dark);
                return bmp;
            }
            using (var g = Graphics.FromImage(bmp))
            {
                // Hauptsymbol (Fluent) nach seinen Umrissen auf die volle Symbolfläche, auf ganze Pixel.
                // Ersatz: Windows-Symbol „Aktive Anwendungen“
                string glyphName = Settings.TrayNumberStyle == Settings.NumberOffInv ? FluentIcons.DesktopGlyphInv : FluentIcons.DesktopGlyph;
                Bitmap smooth = Supersampled(size, fg, gg => FluentIcons.DrawFit(gg, glyphName, new RectangleF(0, 0, size, size), fg, true));
                if (smooth != null) using (smooth) g.DrawImageUnscaled(smooth, 0, 0);
                else
                {
                    Bitmap seg = IconFont.Length > 0 ? GlyphBitmap("\uE7C4", IconFont, size, 0, size, fg) : null;
                    if (seg != null) using (seg) g.DrawImageUnscaled(seg, 0, 0);
                    else Glyphs.Draw(g, Glyph.Desktops, new RectangleF(0, 0, size, size), fg);
                }
            }
            if (Settings.IconColored) ColorMath.Tint(bmp, dark);
            return bmp;
        }

        // Desktop-Nummer nach Andis Pixel-Entwurf (26.12.2026, 16 × 16): aktueller Desktop als gefüllte Fläche mit
        // ausgestanzter Zahl, Nachbar-Desktops als angeschnittener Rand links/rechts. Kanten auf ganzen Pixeln, kleine
        // Eckenrundung, Zahl mit Rasterausrichtung der Schrift – gestreckte Fluent-Form und ungehintete Kontur wirkten
        // bei 100 % unscharf. Höhe ~78 % wie das AV-Tray-Symbol; Platz für die Ränder bleibt immer reserviert.
        // Rückgabe: Maske der Zahl zum Ausstanzen (Deckkraft = ausstanzen)
        static Bitmap DrawNumberIcon(Graphics g, int number, bool left, bool right, int size, Color fg)
        {
            int sliver = size >= 20 ? 3 : 2, gap = 1;
            // Andi 26.12.: Fläche höher (16 px: 14 statt 12), Zahl gleich groß wie vorher → mehr Luft über und unter ihr
            int oldTop = (int)Math.Round(size * 0.11), oldH = size - 2 * oldTop;
            int top = Math.Max(1, (int)Math.Round(size * 0.05)), h = size - 2 * top;
            int w = size - 2 * (sliver + gap);
            float radius = Math.Max(1.2f, size * 0.08f);
            var oldSmooth = g.SmoothingMode;
            var oldOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;   // ganze Koordinaten = Pixelkanten → gerade Kanten scharf
            using (var b = new SolidBrush(fg))
            {
                using (var p = Palette.Round(new RectangleF(sliver + gap, top, w, h), radius)) g.FillPath(b, p);
                if (left)
                {
                    g.SetClip(new Rectangle(0, top, sliver, h));
                    using (var p = Palette.Round(new RectangleF(sliver - w, top, w, h), radius)) g.FillPath(b, p);
                    g.ResetClip();
                }
                if (right)
                {
                    g.SetClip(new Rectangle(size - sliver, top, sliver, h));
                    using (var p = Palette.Round(new RectangleF(size - sliver, top, w, h), radius)) g.FillPath(b, p);
                    g.ResetClip();
                }
            }
            g.SmoothingMode = oldSmooth;
            g.PixelOffsetMode = oldOffset;
            return DigitMask(number, new Rectangle(sliver + gap, top, w, h), size, false, false, 0.92f * oldH / h);
        }

        // Satz 1 „Bildschirm“ (Andi, 26.12.2026): Rahmen wie der Umriss des App-Symbols mit kleinem Querstrich darunter –
        // im Aussehen von Fluent „tv“, aber auf die Symbolgröße abgestimmt (die Glyphe lässt bei 16 px innen nur 6 px Höhe),
        // Kanten auf ganzen Pixeln wie Satz 2. Rückgabe: Maske der Zahl zum Einfügen (ausgefüllt)
        // filled (Andi 26.12.: Inversvariante): Bildschirm ausgefüllt, Zahl wird ausgestanzt (Taskleiste scheint durch)
        static Bitmap DrawMonitorIcon(Graphics g, int number, int size, Color fg, bool filled)
        {
            // Maße nach Andis Photoshop-Entwurf (16 px): Rahmen über die volle Breite 16 × 14, 1 px Abstand, Querstrich 10 px
            int stroke = size >= 24 ? 2 : 1, lineH = size >= 24 ? 2 : 1, gap = 1;
            int inset = 0, top = 0;
            int w = size;
            int frameH = size - gap - lineH;
            float radius = Math.Max(1.4f, size * 0.1f);
            var outer = new RectangleF(inset, top, w, frameH);
            var inner = new RectangleF(inset + stroke, top + stroke, w - 2 * stroke, frameH - 2 * stroke);
            var oldSmooth = g.SmoothingMode;
            var oldOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;   // ganze Koordinaten = Pixelkanten → gerade Kanten scharf
            using (var b = new SolidBrush(fg))
            using (var ring = new GraphicsPath(FillMode.Alternate))
            {
                using (var o = Palette.Round(outer, radius)) ring.AddPath(o, false);
                if (!filled)
                    using (var i = Palette.Round(inner, Math.Max(0.6f, radius - stroke))) ring.AddPath(i, false);
                g.FillPath(b, ring);
                int lineW = (int)Math.Round(w * 0.625f);
                if ((w - lineW) % 2 != 0) lineW++;   // mittig auf ganzen Pixeln
                g.FillRectangle(b, inset + (w - lineW) / 2, top + frameH + gap, lineW, lineH);
            }
            g.SmoothingMode = oldSmooth;
            g.PixelOffsetMode = oldOffset;
            var area = new Rectangle(inset + stroke, top + stroke, w - 2 * stroke, frameH - 2 * stroke);
            // Ziffer wie in Andis Entwurf: Segoe UI 10 px bei 16 px (innen 12 px hoch → 0,83 × Höhe), kräftig geglättet –
            // unter 24 px Semibold (Regular wird in Windows bei 10 px nur ein halb deckender 1-px-Strich)
            return DigitMask(number, area, size, false, size < 24, 0.83f);
        }

        // Maske in Vordergrundfarbe ins Bild setzen (Deckkraft = Maximum aus Bild und Maske)
        static void Stamp(Bitmap bmp, Bitmap mask, Color fg)
        {
            int w = bmp.Width, h = bmp.Height;
            var rect = new Rectangle(0, 0, w, h);
            var dst = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            var src = mask.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var a = new byte[dst.Stride * h];
            var m = new byte[src.Stride * h];
            Marshal.Copy(dst.Scan0, a, 0, a.Length);
            Marshal.Copy(src.Scan0, m, 0, m.Length);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = y * dst.Stride + x * 4, mo = y * src.Stride + x * 4;
                    byte ma = m[mo + 3];
                    if (ma == 0) continue;
                    a[o] = fg.B; a[o + 1] = fg.G; a[o + 2] = fg.R;
                    a[o + 3] = Math.Max(a[o + 3], ma);
                }
            Marshal.Copy(a, 0, dst.Scan0, a.Length);
            mask.UnlockBits(src);
            bmp.UnlockBits(dst);
        }

        // Zahl als Maske: mit Rasterausrichtung der Schrift gezeichnet (scharfe Striche), nach dem sichtbaren Umriss
        // auf ganze Pixel mittig in area gesetzt
        // pixelSharp: ohne Kantenglättung (jeder Pixel ganz an oder aus); semibold: kräftigerer Schnitt;
        // heightFactor: Schriftgröße einstellig = Faktor × Flächenhöhe
        static Bitmap DigitMask(int number, Rectangle area, int size, bool pixelSharp, bool semibold, float heightFactor)
        {
            string text = number.ToString(CultureInfo.InvariantCulture);
            // Größe nach Andis Entwurf (26.12.2026): Segoe UI Regular 11 pt in Photoshop (72 ppi = 11 px) bei 16 px, Fläche
            // 12 px hoch → Schrift = 0,92 × Höhe (1,22 × war zu groß: die „1“ stieß oben an den Rand). Zweistellig so groß,
            // wie die Breite zulässt (Ziffernbreite ≈ 0,55 em). Vorher ~7,5 px – bei 100 %/200 % unlesbar
            float px = text.Length == 1 ? Math.Min(area.Height * heightFactor, area.Width / 0.6f) : Math.Min(area.Height * (heightFactor - 0.07f), area.Width / 1.15f);
            var mask = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var tmp = new Bitmap(size * 3, size * 3, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(tmp))
                using (var f = new Font(semibold ? "Segoe UI Semibold" : "Segoe UI", px, GraphicsUnit.Pixel))
                using (var b = new SolidBrush(Color.White))
                {
                    g.Clear(Color.Transparent);
                    g.TextRenderingHint = pixelSharp ? TextRenderingHint.SingleBitPerPixelGridFit
                                        : semibold ? TextRenderingHint.AntiAlias : TextRenderingHint.AntiAliasGridFit;
                    g.DrawString(text, f, b, size, size, StringFormat.GenericTypographic);
                }
                // sichtbaren Umriss suchen
                int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
                var data = tmp.LockBits(new Rectangle(0, 0, tmp.Width, tmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var buf = new byte[data.Stride * tmp.Height];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                tmp.UnlockBits(data);
                for (int y = 0; y < tmp.Height; y++)
                    for (int x = 0; x < tmp.Width; x++)
                        if (buf[y * data.Stride + x * 4 + 3] > 24)
                        {
                            if (x < minX) minX = x; if (x > maxX) maxX = x;
                            if (y < minY) minY = y; if (y > maxY) maxY = y;
                        }
                if (maxX < 0) return mask;
                int bw = maxX - minX + 1, bh = maxY - minY + 1;
                int dx = area.X + (area.Width - bw) / 2, dy = area.Y + (area.Height - bh) / 2;
                using (var g = Graphics.FromImage(mask))
                {
                    g.Clear(Color.Transparent);
                    g.DrawImage(tmp, new Rectangle(dx, dy, bw, bh), new Rectangle(minX, minY, bw, bh), GraphicsUnit.Pixel);
                }
            }
            return mask;
        }

        // Maske aus dem Bild ausstanzen: Deckkraft dort auf 0 (geglättete Kanten anteilig) – dahinter scheint die Taskleiste durch
        static void KnockOut(Bitmap bmp, Bitmap mask)
        {
            int w = bmp.Width, h = bmp.Height;
            var rect = new Rectangle(0, 0, w, h);
            var dst = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            var src = mask.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var a = new byte[dst.Stride * h];
            var m = new byte[src.Stride * h];
            Marshal.Copy(dst.Scan0, a, 0, a.Length);
            Marshal.Copy(src.Scan0, m, 0, m.Length);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = y * dst.Stride + x * 4, mo = y * src.Stride + x * 4;
                    a[o + 3] = (byte)(a[o + 3] * (255 - m[mo + 3]) / 255);
                }
            Marshal.Copy(a, 0, dst.Scan0, a.Length);
            mask.UnlockBits(src);
            bmp.UnlockBits(dst);
        }

        public static Icon Tray() { return Tray(0, false, false); }

        public static Icon Tray(int number, bool left, bool right)
        {
            int size = SystemInformation.SmallIconSize.Width;
            using (var bmp = TrayBitmap(Theme.TaskbarDark, size, number, left, right))
            {
                IntPtr h = CreateAlphaIcon(bmp);
                Icon icon;
                using (var tmp = Icon.FromHandle(h)) icon = (Icon)tmp.Clone();
                DestroyIcon(h);
                return icon;
            }
        }

        // .ico mit PNG-Bildern in mehreren Größen (wie app.ico beim AV Tray Controller)
        public static void WriteIco(string path, int[] sizes)
        {
            var pngs = new List<byte[]>();
            foreach (int sz in sizes)
                using (var bmp = Logo(sz))
                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    pngs.Add(ms.ToArray());
                }
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    w.Write((byte)0); w.Write((byte)0); w.Write((ushort)1); w.Write((ushort)32);
                    w.Write(pngs[i].Length); w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (var p in pngs) w.Write(p);
            }
        }

        // Programmsymbol: silberne Kachel wie beim AV Tray Controller, darauf zwei gestaffelte Desktops
        public static Bitmap Logo(int size)
        {
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                var r = new RectangleF(0.5f, 0.5f, size - 1, size - 1);
                using (var p = Palette.Round(r, size * 0.22f))
                {
                    using (var b = new LinearGradientBrush(r, Color.FromArgb(246, 246, 246), Color.FromArgb(196, 198, 202), 90f)) g.FillPath(b, p);
                    using (var pen = new Pen(Color.FromArgb(140, 120, 120, 120), Math.Max(1f, size / 64f))) g.DrawPath(pen, p);
                }
                // Symbol nach Umrissen auf ~2/3 der Kachel (wie die AV-Ligatur), sonst wirkte es klein im Kasten
                float gs = size * 0.66f;
                var gr = new RectangleF((size - gs) / 2f, (size - gs) / 2f, gs, gs);
                if (!FluentIcons.DrawFit(g, FluentIcons.DesktopGlyph, gr, Color.FromArgb(24, 24, 24), false))
                    Glyphs.Draw(g, Glyph.Desktops, gr, Color.FromArgb(24, 24, 24));
            }
            return bmp;
        }
    }

    // Farbumrechnung (aus AV Tray Controller: HSL, Lesbarkeit auf der Taskleiste, Glanz-Verlauf)
    static class ColorMath
    {
        public static float Lum(Color c) { return (0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B) / 255f; }

        public static void ToHsl(Color c, out float h, out float s, out float l)
        {
            float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
            float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            l = (max + min) / 2f;
            if (max == min) { h = 0; s = 0; return; }
            float d = max - min;
            s = l > 0.5f ? d / (2f - max - min) : d / (max + min);
            if (max == r) h = (g - b) / d + (g < b ? 6 : 0);
            else if (max == g) h = (b - r) / d + 2;
            else h = (r - g) / d + 4;
            h *= 60f;
        }

        public static Color FromHsl(float h, float s, float l)
        {
            float c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60f % 2 - 1)), m = l - c / 2;
            float r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; } else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
            return Color.FromArgb(Clamp((r + m) * 255), Clamp((g + m) * 255), Clamp((b + m) * 255));
        }

        static int Clamp(float v) { return Math.Max(0, Math.Min(255, (int)Math.Round(v))); }

        // Farbe für die Taskleiste lesbar machen: dunkel → zu dunkle Farben aufhellen (Sättigung bleibt), hell → abdunkeln
        public static Color Adapt(Color c, bool dark)
        {
            if (Settings.Color == Settings.ColorAccent) return Palette.AccentFor(dark);
            float lum = Lum(c);
            if (dark && lum < 0.30f)
            {
                float h, sat, l;
                ToHsl(c, out h, out sat, out l);
                float lo = l, hi = 1f;
                for (int i = 0; i < 16; i++)
                {
                    float mid = (lo + hi) / 2f;
                    if (Lum(FromHsl(h, sat, mid)) < 0.30f) lo = mid; else hi = mid;
                }
                return FromHsl(h, sat, hi);
            }
            if (!dark && lum > 0.25f) return Palette.Mix(c, Color.Black, 1f - 0.25f / lum);
            return c;
        }

        // Farbe je Zeile (t = 0 oben … 1 unten): einfarbig oder Glanz (Glanz nur auf dunkler Taskleiste, hell = ruhiger Verlauf)
        public static Color GlossAt(bool dark, float t)
        {
            Color b = Adapt(Palette.AppColor, dark);
            if (Settings.IconEffect == Settings.EffectFlat) return b;
            if (!dark) return Palette.Mix(Palette.Mix(b, Color.White, 0.10f), Palette.Mix(b, Color.Black, 0.30f), t);
            Color a0 = Palette.Mix(b, Color.White, 0.42f), a1 = Palette.Mix(b, Color.White, 0.20f), b1 = Palette.Mix(b, Color.Black, 0.12f);
            if (t < 0.42f) return Palette.Mix(a0, a1, t / 0.42f);
            if (t < 0.52f) return Palette.Mix(a1, b, (t - 0.42f) / 0.10f);
            return Palette.Mix(b, b1, (t - 0.52f) / 0.48f);
        }

        // Deckende Pixel eines Symbols zeilenweise einfärben (Deckkraft bleibt)
        public static void Tint(Bitmap bmp, bool dark)
        {
            var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            var buf = new byte[data.Stride * bmp.Height];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);
            for (int y = 0; y < bmp.Height; y++)
            {
                Color c = GlossAt(dark, bmp.Height > 1 ? y / (float)(bmp.Height - 1) : 0f);
                for (int x = 0; x < bmp.Width; x++)
                {
                    int o = y * data.Stride + x * 4;
                    if (buf[o + 3] == 0) continue;
                    buf[o] = c.B; buf[o + 1] = c.G; buf[o + 2] = c.R;
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);
        }
    }

    // =======================================================================
    // Einblendungen: Statuskarte (wie AV Tray Controller) und große Anzeige beim Desktop-Wechsel
    // =======================================================================
    // Layered Window mit Ein-/Ausblenden; Unterklassen liefern das fertige Bild
    class LayeredCard : Form
    {
        readonly WinTimer anim;
        Bitmap frame;
        int posX, posY;
        DateTime start;
        bool shown;
        protected int FadeIn = 150, Hold = 2000, FadeOut = 350;
        // klickbare Karte (Leiste beim Desktop-Wechsel): Maus darüber hält sie sichtbar
        protected bool PauseWhileHovered;

        protected static int ShadowSize { get { return Dpi.S(12); } }

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")] static extern int GetExStyle(IntPtr hwnd, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLong")] static extern int SetExStyle(IntPtr hwnd, int index, int value);

        // durchklickbar (Standard) oder anklickbar – WS_EX_TRANSPARENT zur Laufzeit an/aus
        protected void SetClickThrough(bool through)
        {
            int ex = GetExStyle(Handle, -20);
            int nx = through ? ex | 0x20 : ex & ~0x20;
            if (nx != ex) SetExStyle(Handle, -20, nx);
        }

        // Fensterrechteck der aktuellen Karte (Bildschirmkoordinaten)
        protected Rectangle CardBounds { get { return frame == null ? Rectangle.Empty : new Rectangle(posX, posY, frame.Width, frame.Height); } }

        public LayeredCard()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            anim = new WinTimer { Interval = 16 };
            anim.Tick += Animate;
            CreateHandle();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x00080000 | 0x08000000 | 0x80 | 0x8 | 0x20;   // LAYERED | NOACTIVATE | TOOLWINDOW | TOPMOST | TRANSPARENT
                return cp;
            }
        }

        // Karte mit dezentem, weichem Schatten (Maße wie in der AV-Statusmeldung); r = Kartenfläche ohne Schatten.
        // Fläche voll deckend, damit die Schrift mit ClearType gezeichnet werden kann (auf durchsichtigem Grund nur Graustufen)
        // Einzeiler-Karte (Statusmeldung; Meldung beim Desktop-Wechsel in XS/S): Farbfeld mit Symbol oder Zahl, Text,
        // optional gedämpfte zweite Zeile. minTextW: Mindestbreite des Textes (gleich große Karte über alle Desktops)
        // reserveSub: Karte so hoch wie mit zweiter Zeile, Text aber mittig (gleich große Karte über alle Desktops)
        protected static Bitmap RenderLine(string text, string sub, Color accent, Glyph glyph, string number, float scale, float minTextW,
                                           Rectangle wa, out int w, out int h, bool reserveSub = false)
        {
            Func<float, int> Z = v => (int)Math.Round(v * Dpi.F * scale);
            Bitmap bmp;
            using (var font = new Font("Segoe UI Semibold", 14f * scale))
            using (var detailFont = new Font("Segoe UI", 11.5f * scale))
            using (var numFont = new Font("Segoe UI Semibold", 18f * scale))
            {
                SizeF ts, ss = SizeF.Empty;
                float reserveH = 0;
                int maxTextW = Math.Min(Z(440), wa.Width / 2);
                using (var tmp = new Bitmap(1, 1))
                using (var g = Graphics.FromImage(tmp))
                {
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    ts = g.MeasureString(text, font, maxTextW);
                    if (sub != null) ss = g.MeasureString(sub, detailFont, maxTextW);
                    else if (reserveSub) reserveH = g.MeasureString("Ag", detailFont).Height;
                }
                float textW = Math.Max(minTextW, Math.Max(ts.Width, ss.Width));
                int radius = Z(14), circle = Z(44), inset = Z(15);
                float subGap = -Z(4);
                float textBlockH = ts.Height + (sub != null ? subGap + ss.Height : 0);
                float sizeBlockH = reserveH > 0 ? textBlockH + subGap + reserveH : textBlockH;
                int cardH = Math.Max(circle + 2 * inset, (int)Math.Ceiling(sizeBlockH) + 2 * Z(14));
                int cardW = inset + circle + Z(14) + (int)Math.Ceiling(textW) + Z(13);
                int sh = ShadowSize;
                w = cardW + sh * 2; h = cardH + sh * 2;
                bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp))
                using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    g.Clear(Color.Transparent);
                    DrawCard(g, new RectangleF(sh, sh, cardW, cardH), radius);
                    float textTop = sh + (cardH - textBlockH) / 2f;
                    var sq = new RectangleF(sh + inset, sh + (cardH - circle) / 2f, circle, circle);
                    using (var b = new SolidBrush(accent))
                    using (var p = Palette.Round(sq, Z(8)))
                        g.FillPath(b, p);
                    if (number != null)
                        using (var b = new SolidBrush(Palette.GlyphOn(accent)))
                            g.DrawString(number, numFont, b, new RectangleF(sq.X, sq.Y + Z(1), sq.Width, sq.Height), center);
                    else
                    {
                        float gsz = 28 * Dpi.F * scale;
                        Glyphs.Draw(g, glyph, new RectangleF(sq.X + (circle - gsz) / 2, sq.Y + (circle - gsz) / 2, gsz, gsz), Palette.GlyphOn(accent));
                    }
                    float tx = sq.Right + Z(14);
                    using (var b = new SolidBrush(CardFore))
                        g.DrawString(text, font, b, new RectangleF(tx, textTop, (float)Math.Ceiling(ts.Width) + 1, (float)Math.Ceiling(ts.Height) + 1));
                    if (sub != null)
                        using (var b = new SolidBrush(CardDim))
                            g.DrawString(sub, detailFont, b, new RectangleF(tx, textTop + ts.Height + subGap, (float)Math.Ceiling(ss.Width) + 1, (float)Math.Ceiling(ss.Height) + 1));
                }
            }
            return bmp;
        }

        protected static void DrawCard(Graphics g, RectangleF r, float radius)
        {
            bool dark = Palette.Dark;
            int sh = ShadowSize;
            // Ringabstand mit der Skalierung – sonst bei 250 % 2,5-mal so viele Ringe = viel zu dunkler Schatten (Andi 26.12.)
            float step = 2f * Dpi.F;
            using (var sb = new SolidBrush(Color.FromArgb(dark ? 10 : 6, 0, 0, 0)))
                for (float i = sh; i > 0; i -= step)
                    using (var p = Palette.Round(new RectangleF(r.X - i, r.Y - i + 2 * Dpi.F, r.Width + i * 2, r.Height + i * 2), radius + i))
                        g.FillPath(sb, p);
            using (var p = Palette.Round(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), radius))
            {
                using (var b = new SolidBrush(dark ? Color.FromArgb(255, 38, 38, 38) : Color.FromArgb(255, 255, 255, 255))) g.FillPath(b, p);
                using (var pen = new Pen(dark ? Color.FromArgb(70, 255, 255, 255) : Color.FromArgb(30, 0, 0, 0), 1f)) g.DrawPath(pen, p);
            }
        }

        // Position wie AV Tray Controller: 3×3, Abstand 24 px, unten 60 px über der Taskleiste
        protected static Point Place(string at, int w, int h, Rectangle wa)
        {
            int margin = Dpi.S(24);
            int x = at[1] == 'l' ? wa.Left + margin : at[1] == 'r' ? wa.Right - w - margin : wa.Left + (wa.Width - w) / 2;
            int y = at[0] == 't' ? wa.Top + margin : at[0] == 'm' ? wa.Top + (wa.Height - h) / 2 : wa.Bottom - h - Dpi.S(60);
            return new Point(x, y);
        }

        protected static Color CardFore { get { return Palette.Dark ? Color.FromArgb(245, 245, 245) : Color.FromArgb(24, 24, 24); } }
        protected static Color CardDim { get { return Palette.Dark ? Color.FromArgb(200, 200, 200) : Color.FromArgb(80, 80, 80); } }

        // Bild übernehmen und zeigen; ist die Karte schon sichtbar, ohne erneutes Einblenden (kein Flackern)
        protected void Present(Bitmap bmp, int x, int y)
        {
            if (frame != null) frame.Dispose();
            frame = bmp;
            posX = x; posY = y;
            // schon sichtbar: beim Ausblenden aus der aktuellen Deckkraft wieder einblenden statt auf voll zu springen
            byte now = shown ? CurrentAlpha() : (byte)0;
            start = DateTime.Now.AddMilliseconds(-FadeIn * now / 255.0);
            Native.PushLayered(Handle, frame, posX, posY, now);
            if (!shown) { Native.ShowWindow(Handle, 4); shown = true; }
            Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            anim.Start();
        }

        byte CurrentAlpha()
        {
            double t = (DateTime.Now - start).TotalMilliseconds;
            if (t < FadeIn) return (byte)(255 * Math.Max(0, t) / FadeIn);
            if (t < FadeIn + Hold) return 255;
            if (t < FadeIn + Hold + FadeOut) return (byte)(255 * (1 - (t - FadeIn - Hold) / FadeOut));
            return 0;
        }

        void Animate(object sender, EventArgs e)
        {
            double t = (DateTime.Now - start).TotalMilliseconds;
            // Maus über einer klickbaren Karte: voll sichtbar stehen lassen (Ausblenden beginnt erst danach)
            if (PauseWhileHovered && t >= FadeIn && CardBounds.Contains(Cursor.Position))
            {
                start = DateTime.Now.AddMilliseconds(-FadeIn);
                t = FadeIn;
            }
            byte alpha;
            if (t < FadeIn) alpha = (byte)(255 * t / FadeIn);
            else if (t < FadeIn + Hold) alpha = 255;
            else if (t < FadeIn + Hold + FadeOut) alpha = (byte)(255 * (1 - (t - FadeIn - Hold) / FadeOut));
            else
            {
                anim.Stop();
                Native.ShowWindow(Handle, 0);
                shown = false;
                return;
            }
            if (frame != null) Native.PushLayered(Handle, frame, posX, posY, alpha);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { anim.Dispose(); if (frame != null) frame.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // Statuskarte: farbiges Feld mit Symbol, fetter Text, optional zweite Zeile; Position/Größe/Dauer aus den Einstellungen
    sealed class StatusCard : LayeredCard
    {
        public void ShowMessage(string text, string sub, Color accent, Glyph glyph)
        {
            Hold = Math.Max(300, Settings.MessageDuration - 500);
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int w, h;
            Bitmap bmp = RenderLine(text, sub, accent, glyph, null, Settings.MessageScale, 0, wa, out w, out h);
            Point pos = Place(Settings.MessagePosition, w, h, wa);
            Present(bmp, pos.X, pos.Y);
        }
    }

    // Meldung beim Desktop-Wechsel (Andi 27.12.): in allen vier Größen oben das Symbol, darunter die Beschriftung.
    // Symbol = Desktop-Fläche wie in der Desktop-Auswahl (aktueller Desktop): App-Farbe, Zahl, kleiner Strich unten.
    // Darunter der Name; hat der Desktop einen eigenen Namen, gedämpft „Desktop 2“ darunter. Maße mit denselben
    // Faktoren wie die Statusmeldung (XS 0,8 / S 1 / M 1,3 / L 1,6). Größe für alle Desktops gleich (längster Name,
    // zweite Zeile, sobald irgendein Desktop einen eigenen Namen hat) – sonst hüpft die Karte beim schnellen Wechseln.
    // Position, Größe und Dauer wie bei der Statusmeldung einstellbar.
    sealed class SwitchBanner : LayeredCard
    {
        public SwitchBanner() { FadeIn = 120; FadeOut = 280; }

        // Andi 29.12.2026: in der Leiste sind die Desktops anklickbar (wechseln) – Maus darüber hält die Leiste offen,
        // die Fläche unter der Maus wird hervorgehoben wie in der Desktop-Auswahl
        public event Action<int> DesktopClicked;
        readonly List<KeyValuePair<int, Rectangle>> hits = new List<KeyValuePair<int, Rectangle>>();
        int lastIndex = -1, hoverTile = -1;
        List<DesktopInfo> lastList;

        int TileAt(Point screen)
        {
            var b = CardBounds;
            var p = new Point(screen.X - b.X, screen.Y - b.Y);
            foreach (var kv in hits) if (kv.Value.Contains(p)) return kv.Key;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int h = TileAt(Cursor.Position);
            if (h == lastIndex) h = -1;
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            if (h != hoverTile) { hoverTile = h; Render(lastIndex, lastList); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverTile != -1) { hoverTile = -1; Render(lastIndex, lastList); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int h = TileAt(Cursor.Position);
            if (h >= 0 && h != lastIndex && DesktopClicked != null) { hoverTile = -1; DesktopClicked(h); }
        }

        public void ShowDesktop(int index, List<DesktopInfo> list)
        {
            hoverTile = -1;
            Render(index, list);
        }

        void Render(int index, List<DesktopInfo> list)
        {
            lastIndex = index; lastList = list;
            hits.Clear();
            Hold = Math.Max(200, Settings.SwitchBannerDuration - FadeIn - FadeOut + 200);
            float scale = Settings.ScaleOf(Settings.SwitchBannerSize);
            Func<float, int> Z = v => (int)Math.Round(v * Dpi.F * scale);
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            bool dark = Palette.Dark;
            Color color = Palette.AppColor, on = Palette.GlyphOn(color);
            Color bg = dark ? Color.FromArgb(38, 38, 38) : Color.White;
            int n = list == null ? 0 : list.Count;
            string plain = L.T("desktop.name", index + 1);
            string name = index >= 0 && index < n ? list[index].Name : plain;
            // Optionen (Andi 27.12.): Name zeigen; alle Desktops als Leiste statt nur des Ziels (dann ohne Punkte)
            bool showName = Settings.SwitchBannerName, all = Settings.SwitchBannerAll && n > 1;
            Bitmap bmp;
            int w, h;
            // Schrift kleiner im Verhältnis zur Desktop-Fläche (Andi 27.12.)
            using (var fNum = new Font("Segoe UI Semibold", 28f * scale))
            using (var fSmallNum = new Font("Segoe UI Semibold", 19f * scale))
            using (var fName = new Font("Segoe UI Semibold", 11.5f * scale))
            {
                float nameW = 0, nameH = 0;
                using (var tmp = new Bitmap(1, 1))
                using (var g = Graphics.FromImage(tmp))
                {
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    int maxW = Math.Min(Z(440), wa.Width / 2);
                    if (showName)
                    {
                        nameH = g.MeasureString("Ag", fName).Height;
                        for (int i = 0; i < n; i++) nameW = Math.Max(nameW, g.MeasureString(list[i].Name, fName, maxW).Width);
                        nameW = Math.Max(nameW, g.MeasureString(name, fName, maxW).Width);
                    }
                }
                // eine große Desktop-Fläche (Seitenverhältnis der Kacheln der Desktop-Auswahl) bzw. alle als kleine Flächen
                int tileW = Z(92), tileH = Z(58), pad = Z(16), gap = Z(8);
                if (Settings.SwitchBannerSize == "xs") gap += Dpi.S(2);   // „Sehr klein“: Name 2 px tiefer (Andi)
                int sW = Z(60), sH = Z(38), sGap = Z(6);   // Leiste: Flächen etwas größer (Andi 27.12.)
                int topW = all ? n * sW + (n - 1) * sGap : tileW, topH = all ? sH : tileH;
                int dot = Z(6), dotGap = Z(6), pill = Z(16);
                bool dots = !all && n > 1;
                int dotsW = dots ? (n - 1) * (dot + dotGap) + pill : 0;
                // nur der Name – „Desktop 2“ darunter entfällt, die Nummer steht ja in der Fläche (Andi 27.12.)
                int textH = showName ? (int)Math.Ceiling(nameH) : 0;
                int cardW = Math.Max(Z(showName ? 120 : 0), Math.Max(Math.Max(topW, dotsW), (int)Math.Ceiling(nameW)) + 2 * pad);
                // unten etwas weniger Rand nach Text (die Zeilenhöhe der Schrift bringt schon Luft mit)
                int cardH = pad + topH + (showName ? gap + textH : 0) + (dots ? Z(8) + dot : 0) + (showName && !dots ? pad - Z(5) : pad);
                int sh = ShadowSize;
                w = cardW + 2 * sh; h = cardH + 2 * sh;
                bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp))
                using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    g.Clear(Color.Transparent);
                    DrawCard(g, new RectangleF(sh, sh, cardW, cardH), Z(14));
                    float cx = sh + cardW / 2f, y = sh + pad;
                    if (!all) DrawTile(g, new RectangleF((float)Math.Round(cx - tileW / 2f), y, tileW, tileH), index, true, fNum, color, on, bg, Z, center, 1f, true);
                    else
                    {
                        float x = (float)Math.Round(cx - topW / 2f);
                        for (int i = 0; i < n; i++)
                        {
                            // unter der Maus: voll in der App-Farbe wie in der Desktop-Auswahl (ohne Strich – der zeigt „aktuell“)
                            DrawTile(g, new RectangleF(x, y, sW, sH), i, i == index || i == hoverTile, fSmallNum, color, on, bg, Z, center, 0.65f, i == index);
                            hits.Add(new KeyValuePair<int, Rectangle>(i, new Rectangle((int)x, (int)y, sW, sH)));
                            x += sW + sGap;
                        }
                    }
                    y += topH;
                    if (showName)
                    {
                        y += gap;
                        using (var b = new SolidBrush(CardFore))
                            g.DrawString(name, fName, b, new RectangleF(sh + pad, y, cardW - 2 * pad, nameH), center);
                        y += textH;
                    }
                    if (dots)
                    {
                        // Punkte für alle Desktops, aktueller als längliche Marke in App-Farbe
                        y += Z(8);
                        float x = cx - dotsW / 2f;
                        for (int i = 0; i < n; i++)
                        {
                            bool cur = i == index;
                            float dw = cur ? pill : dot;
                            using (var b = new SolidBrush(cur ? color : Color.FromArgb(dark ? 90 : 70, CardFore)))
                            using (var p = Palette.Round(new RectangleF(x, y, dw, dot), dot / 2f))
                                g.FillPath(b, p);
                            x += dw + dotGap;
                        }
                    }
                }
            }
            // Leiste: anklickbar und bleibt unter der Maus stehen; sonst durchklickbar wie jede Meldung
            PauseWhileHovered = all;
            SetClickThrough(!all);
            Point pos = Place(Settings.SwitchBannerPosition, w, h, wa);
            Present(bmp, pos.X, pos.Y);
        }

        // Desktop-Fläche wie in der Desktop-Auswahl: aktueller voll in App-Farbe mit Strich, andere mit Rahmen und leichter
        // Füllung in App-Farbe. k: Maße des Strichs relativ zur großen Fläche (Leiste = 0,5)
        static void DrawTile(Graphics g, RectangleF r, int i, bool cur, Font f, Color color, Color on, Color bg,
                             Func<float, int> Z, StringFormat center, float k, bool bar)
        {
            bool dark = Palette.Dark;
            using (var p = Palette.Round(r, Z(k < 1 ? 6 : 9)))
            {
                using (var b = new SolidBrush(cur ? color : Palette.Mix(bg, color, dark ? 0.13f : 0.08f))) g.FillPath(b, p);
                if (!cur)
                    using (var pen = new Pen(dark ? color : Palette.Mix(bg, color, 0.9f), 1f))
                        g.DrawPath(pen, p);
            }
            using (var b = new SolidBrush(cur ? on : CardFore))
                g.DrawString((i + 1).ToString(), f, b, new RectangleF(r.X, r.Y - Z(3 * k), r.Width, r.Height), center);
            if (bar)
            {
                float bw = Z(20 * k), bh = Math.Max(2f, Z(35 * k) / 10f);   // 3,5 px × k × Skalierung
                using (var b = new SolidBrush(on))
                using (var p = Palette.Round(new RectangleF(r.X + (r.Width - bw) / 2f, r.Bottom - bh - Z(8 * k), bw, bh), bh / 2))
                    g.FillPath(b, p);
            }
        }
    }

    // =======================================================================
    // Desktop-Auswahl beim Ziehen (Layered Window, Karte im Stil der Statusmeldung, Kacheln wie im AV-Panel)
    // =======================================================================
    sealed class PickerOverlay : NativeWindow, IDisposable
    {
        public const int None = -1, NewDesktop = -2;

        List<DesktopInfo> desktops = new List<DesktopInfo>();
        int current = -1, hover = None;
        bool withNew, shown;
        Rectangle bounds;                        // Bildschirmpixel (inkl. Schatten)
        Rectangle[] tiles = new Rectangle[0];    // relativ zu bounds
        float s = 1f;
        int mode = DragCombo.ModeFollow;

        // Maße in logischen Einheiten (96 dpi); je nach Größe „Sehr klein (Leiste)“ oder normal (ShowAt setzt sie)
        int TileW = 132, TileH = 88, Gap = 8, Pad = 16, HeadH = 60, FootH = 38, MaxCols = 6, MinCardW = 460;
        bool compact;
        const int Shadow = 12;

        public PickerOverlay()
        {
            var cp = new CreateParams();
            cp.Caption = Program.Name;
            cp.Style = unchecked((int)0x80000000);                          // WS_POPUP
            cp.ExStyle = 0x80000 | 0x20 | 0x80 | 0x8000000 | 0x8;           // LAYERED | TRANSPARENT | TOOLWINDOW | NOACTIVATE | TOPMOST
            CreateHandle(cp);
        }

        public bool IsShown { get { return shown; } }
        public int Hover { get { return hover; } }

        int S(float v) { return (int)Math.Round(v * s); }
        // Schriftgröße in Punkt (wie in den Fenstern) → Pixel auf diesem Monitor
        float Px(float pt) { return pt * 96f / 72f * s; }

        // Aufruf im Pro-Monitor-DPI-Kontext (Dpi.EnterPerMonitor)
        public void ShowAt(Native.POINT cursor, List<DesktopInfo> list, int currentIndex, bool showNew, int dragMode)
        {
            desktops = list;
            current = currentIndex;
            withNew = showNew;
            mode = dragMode;
            hover = None;
            Palette.Refresh();

            IntPtr mon = Native.MonitorFromPoint(cursor, 2);   // MONITOR_DEFAULTTONEAREST
            var mi = new Native.MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(Native.MONITORINFO));
            Native.GetMonitorInfo(mon, ref mi);
            s = Dpi.ScaleOf(mon) * Settings.PickerScale;   // Größe der Auswahl (Einstellung) wirkt auf alle Maße und Schriften
            // „Sehr klein (Leiste)“: schmale Leiste ohne Überschrift, Kacheln unbeschriftet, eine Textzeile darunter (Andi, 26.12.2026)
            compact = Settings.PickerSize == "xs";
            // Leiste: Kacheln deutlich größer als zuerst und mehr Rand (Andi), Schrift wie „klein“ (s = Faktor 0,8)
            if (compact) { TileW = 88; TileH = 56; Gap = 8; Pad = 20; HeadH = 20; FootH = 38; MaxCols = 12; MinCardW = 340; }
            else { TileW = 132; TileH = 88; Gap = 8; Pad = 16; HeadH = 60; FootH = 38; MaxCols = 6; MinCardW = 460; }
            int workW = mi.rcWork.Right - mi.rcWork.Left, workH = mi.rcWork.Bottom - mi.rcWork.Top;

            int n = desktops.Count + (withNew ? 1 : 0);
            int fit = (int)((workW * 0.9 / s - 2 * Pad - 2 * Shadow + Gap) / (TileW + Gap));
            int cols = Math.Max(1, Math.Min(n, Math.Min(MaxCols, fit)));
            int rows = (n + cols - 1) / cols;
            int cardW = Math.Max(2 * Pad + cols * TileW + (cols - 1) * Gap, MinCardW);
            int cardH = HeadH + rows * TileH + (rows - 1) * Gap + FootH;

            int w = S(cardW + 2 * Shadow), h = S(cardH + 2 * Shadow);
            // Position (Einstellung): am Mauszeiger (mit Abstand darunter, sonst darüber) oder eine der neun Stellen
            // wie bei den Meldungen; Rand 24 px (Schatten zählt nicht), Mitte optisch etwas über der Mitte
            int x, y;
            if (Settings.PickerAtMouse)
            {
                int dist = S(Settings.PickerDistancePixels);
                x = cursor.X - w / 2;
                y = cursor.Y + dist - S(Shadow);
                if (y + h > mi.rcWork.Bottom) y = cursor.Y - dist - h + S(Shadow);
            }
            else
            {
                string at = Settings.PickerPosition;
                int margin = S(24) - S(Shadow);
                x = at[1] == 'l' ? mi.rcWork.Left + margin : at[1] == 'r' ? mi.rcWork.Right - w - margin : mi.rcWork.Left + (workW - w) / 2;
                y = at[0] == 't' ? mi.rcWork.Top + margin : at[0] == 'b' ? mi.rcWork.Bottom - h - margin : mi.rcWork.Top + (int)((workH - h) * 0.42);
            }
            x = Math.Max(mi.rcWork.Left, Math.Min(x, mi.rcWork.Right - w));
            y = Math.Max(mi.rcWork.Top, Math.Min(y, mi.rcWork.Bottom - h));
            bounds = new Rectangle(x, y, w, h);

            tiles = new Rectangle[n];
            for (int i = 0; i < n; i++)
            {
                int row = i / cols, col = i % cols;
                int inRow = Math.Min(cols, n - row * cols);                 // letzte Zeile mittig
                int rowW = inRow * TileW + (inRow - 1) * Gap;
                int left = Shadow + (cardW - rowW) / 2;
                tiles[i] = new Rectangle(S(left + col * (TileW + Gap)), S(Shadow + HeadH + row * (TileH + Gap)), S(TileW), S(TileH));
            }

            Render();
            Native.ShowWindow(Handle, 4);   // SW_SHOWNOACTIVATE
            shown = true;
            BringToFront(IntPtr.Zero);
        }

        // ganz nach vorn (auch vor FancyZones-Zonen und andere „immer oben“-Fenster), ohne Fokus zu nehmen;
        // below = Fenster, unter das die Auswahl gelegt wird (verkleinertes Fenster bleibt darüber)
        public void BringToFront(IntPtr below)
        {
            if (!shown) return;
            Native.SetWindowPos(Handle, below != IntPtr.Zero ? below : new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        }

        // Art wechseln (mitwechseln / hier bleiben), während die Auswahl offen ist
        public void SetMode(int m)
        {
            if (!shown || m == mode) return;
            mode = m;
            Render();
        }

        // Mauszeiger über der Karte (ohne Schatten)?
        public bool CardContains(Native.POINT p)
        {
            if (!shown) return false;
            int sh = S(Shadow);
            return p.X >= bounds.X + sh && p.X < bounds.Right - sh && p.Y >= bounds.Y + sh && p.Y < bounds.Bottom - sh;
        }

        public void HideOverlay()
        {
            if (!shown) return;
            Native.ShowWindow(Handle, 0);
            shown = false;
            hover = None;
        }

        // Kachel unter dem Mauszeiger: Desktop-Nummer, NewDesktop oder None
        public int HitTest(Native.POINT p)
        {
            if (!shown) return None;
            int rx = p.X - bounds.X, ry = p.Y - bounds.Y;
            int grow = S(Gap / 2f);
            for (int i = 0; i < tiles.Length; i++)
            {
                var r = tiles[i];
                r.Inflate(grow, grow);
                if (!r.Contains(rx, ry)) continue;
                // aktueller Desktop ist kein Ziel: Loslassen darüber = normales Ablegen (Andi, 26.12.2026)
                if (i == current) return None;
                return i < desktops.Count ? i : NewDesktop;
            }
            return None;
        }

        public void SetHover(int value)
        {
            if (!shown || value == hover) return;
            hover = value;
            Render();
        }

        void Render()
        {
            int w = bounds.Width, h = bounds.Height;
            if (w <= 0 || h <= 0) return;
            bool dark = Palette.Dark;
            // Farben wie Statuskarte (Fläche) und Kacheln im AV-Panel
            Color bg = dark ? Color.FromArgb(255, 38, 38, 38) : Color.FromArgb(255, 255, 255, 255);
            Color line = dark ? Color.FromArgb(70, 255, 255, 255) : Color.FromArgb(30, 0, 0, 0);
            Color fore = Palette.Fore, dim = Palette.ForeDim;
            int shadowAlpha = dark ? 10 : 6;
            int sh = S(Shadow);
            var card = new RectangleF(sh, sh, w - 2 * sh, h - 2 * sh);

            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                using (var fHead = new Font("Segoe UI Semibold", Px(14f), GraphicsUnit.Pixel))
                using (var fSub = new Font("Segoe UI", Px(9.75f), GraphicsUnit.Pixel))
                using (var fNum = new Font("Segoe UI Semibold", Px(20f), GraphicsUnit.Pixel))
                using (var fName = new Font("Segoe UI", Px(9.75f), GraphicsUnit.Pixel))
                using (var center = new StringFormat())
                using (var left = new StringFormat())
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    g.Clear(Color.Transparent);
                    center.Alignment = StringAlignment.Center;
                    center.LineAlignment = StringAlignment.Center;
                    center.Trimming = StringTrimming.EllipsisCharacter;
                    center.FormatFlags = StringFormatFlags.NoWrap;
                    left.LineAlignment = StringAlignment.Center;
                    left.Trimming = StringTrimming.EllipsisCharacter;
                    left.FormatFlags = StringFormatFlags.NoWrap;

                    // dezenter, weicher Schatten + Karte
                    int radius = S(14);
                    using (var sb = new SolidBrush(Color.FromArgb(shadowAlpha, 0, 0, 0)))
                        for (float i = sh; i > 0; i -= 2f * Math.Max(1f, s))   // Ringabstand mit der Skalierung (gleich dunkel auf jeder)
                            using (var p = Palette.Round(new RectangleF(card.X - i, card.Y - i + 2 * s, card.Width + i * 2, card.Height + i * 2), radius + i))
                                g.FillPath(sb, p);
                    using (var p = Palette.Round(new RectangleF(card.X + 0.5f, card.Y + 0.5f, card.Width - 1, card.Height - 1), radius))
                    {
                        using (var b = new SolidBrush(bg)) g.FillPath(b, p);
                        using (var pen = new Pen(line, 1f)) g.DrawPath(pen, p);
                    }

                    string title = L.T(mode == DragCombo.ModeStay ? "picker.title.stay" : "picker.title.follow");
                    // Kopf: Akzentfeld mit Symbol + Überschrift (wie Statuskarte, kleiner) – in der Leiste ohne Kopf
                    if (!compact)
                    {
                    float sq = S(32);
                    var head = new RectangleF(card.X + S(Pad), card.Y + (S(HeadH) - sq) / 2f, sq, sq);
                    using (var b = new SolidBrush(Palette.AppColor))
                    using (var p = Palette.Round(head, S(6)))
                        g.FillPath(b, p);
                    float gsz = S(20);
                    Glyphs.Draw(g, Glyph.Desktops, new RectangleF(head.X + (sq - gsz) / 2, head.Y + (sq - gsz) / 2, gsz, gsz), Palette.GlyphOn(Palette.AppColor));
                    float tx = head.Right + S(12);
                    using (var b = new SolidBrush(fore))
                    {
                        // Überschrift = gewählte Art (mitwechseln / auf diesem Desktop bleiben)
                        g.DrawString(title, fHead, b, new RectangleF(tx, card.Y, card.Right - tx - S(Pad), S(HeadH)), left);
                    }
                    }

                    // Kacheln: Fläche/Rahmen wie AV-Kachel, Mauszeiger darüber = Akzentfläche („an“)
                    for (int i = 0; i < tiles.Length; i++)
                    {
                        bool isNew = i >= desktops.Count;
                        bool hov = hover == (isNew ? NewDesktop : i);
                        bool cur = !isNew && i == current;
                        var r = new RectangleF(tiles[i].X + 0.5f, tiles[i].Y + 0.5f, tiles[i].Width - 1, tiles[i].Height - 1);
                        Color ui = Palette.AppColorUi, onUi = Palette.GlyphOn(ui);
                        // Andi 26.12. (Vorschlag A): Ziel-Kacheln „aktiv“ = Rahmen 1 px in der App-Farbe, Fläche mit wenig
                        // App-Farbe (hell 8 %, dunkel 13 %, sonst kaum sichtbar); unter der Maus voll in der App-Farbe.
                        // Aktueller Desktop (kein Ziel, nie unter der Maus): voll in der App-Farbe, Strich in der Schriftfarbe darauf.
                        // „Neuer Desktop“ ist auch ein Ziel und sieht genauso aus (Andi 26.12.).
                        bool target = !hov && !cur;
                        // Andi 26.12. (später): aktueller Desktop voll in der App-Farbe wie die Kachel unter der Maus
                        Color fill = hov || cur ? ui : target ? Palette.Mix(bg, ui, dark ? 0.13f : 0.08f) : Palette.Surface;
                        Color tf = hov || cur ? onUi : fore;
                        Color td = hov || cur ? Color.FromArgb(200, onUi) : dim;
                        using (var p = Palette.Round(r, S(6)))
                        {
                            using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                            if (!hov && !cur)
                                using (var pen = new Pen(target ? (dark ? ui : Palette.Mix(bg, ui, 0.9f)) : Palette.Border, 1f))
                                    g.DrawPath(pen, p);
                        }
                        // Textfelder auf ganzen Pixeln (die Kachel selbst liegt für scharfe Rahmen auf x,5) – sonst wird die Schrift weich
                        var ti = tiles[i];
                        // Name näher an der Zahl (Andi 26.12.): Zahl etwas tiefer, Name beginnt bei 50 % statt 56 %
                        var numRect = new Rectangle(ti.X, ti.Y + S(6), ti.Width, (int)Math.Round(ti.Height * 0.5f));
                        var nameRect = new Rectangle(ti.X + S(8), ti.Y + (int)Math.Round(ti.Height * 0.5f), ti.Width - S(16), (int)Math.Round(ti.Height * 0.3f));
                        using (var bt = new SolidBrush(tf))
                        using (var bd = new SolidBrush(td))
                        {
                            if (compact)
                            {
                                // Leiste: Desktop-Nummer mittig (Andi: wieder rein), etwas über der Mitte wegen des Strichs; Name nur unten im Hinweis
                                g.DrawString(isNew ? "+" : (i + 1).ToString(), fNum, bt, new Rectangle(ti.X, ti.Y - S(2), ti.Width, ti.Height), center);
                            }
                            else if (Settings.PickerSize == "s")
                            {
                                // „Klein“: nur die Zahl, ohne Namen darunter (Andi) – etwas größer und über der Mitte (Strich darunter)
                                using (var fBig = new Font("Segoe UI Semibold", Px(25f), GraphicsUnit.Pixel))
                                    g.DrawString(isNew ? "+" : (i + 1).ToString(), fBig, bt, new Rectangle(ti.X, ti.Y - S(4), ti.Width, ti.Height), center);
                            }
                            else
                            {
                                g.DrawString(isNew ? "+" : (i + 1).ToString(), fNum, bt, numRect, center);
                                g.DrawString(isNew ? L.T("picker.new") : desktops[i].Name, fName, bd, nameRect, center);
                            }
                        }
                        // aktueller Desktop: Strich unten in der App-Farbe wie in der Taskleiste (hell und dunkel; Andi: etwas höher)
                        if (cur)
                        {
                            float bw = S(compact ? 14 : 18), bh = Math.Max(compact ? 2.5f : 3f, (compact ? 2.5f : 3f) * s);
                            using (var p = Palette.Round(new RectangleF(r.X + (r.Width - bw) / 2, r.Bottom - bh - S(compact ? 6 : 8), bw, bh), bh / 2))
                            using (var b = new SolidBrush(onUi))
                                g.FillPath(b, p);
                        }
                    }

                    // Hinweis unten
                    // Leiste: ohne Ziel steht hier die Art (statt der Überschrift)
                    string foot = hover == None
                        ? (compact ? title : L.T(Settings.PickerTrigger == Settings.TriggerHold ? "picker.hint" : "picker.hint.esc"))
                        : hover == NewDesktop ? L.T("picker.dropNew")
                                              : L.T("picker.dropOn", desktops[hover].Name);
                    using (var b = new SolidBrush(dim))
                        g.DrawString(foot, fSub, b, new RectangleF(card.X + S(Pad), card.Bottom - S(FootH), card.Width - 2 * S(Pad), S(FootH)), left);
                }
                Native.PushLayered(Handle, bmp, bounds.X, bounds.Y, 255);
            }
        }

        public void Dispose() { DestroyHandle(); }
    }

    // =======================================================================
    // Sprachen (aus AV Tray Controller): lang\*.lang, de und en eingebaut; Dateien im Ordner "lang"
    // neben der EXE ergänzen oder überschreiben sie. Fehlt ein Text, gilt Englisch.
    // =======================================================================
    static class L
    {
        public const string Auto = "auto";
        static Dictionary<string, string> current = new Dictionary<string, string>();
        static Dictionary<string, string> fallback = new Dictionary<string, string>();
        public static string Code { get; private set; }

        public static string Setting
        {
            get { return Settings.Get("Language", Auto); }
            set { Settings.Put("Language", value); }
        }

        public static void Init() { Load(Setting); }

        public static void Load(string setting)
        {
            string code = setting == Auto || string.IsNullOrEmpty(setting)
                ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant()
                : setting;
            fallback = Read("en");
            current = Read(code);
            if (current.Count == 0) { code = "en"; current = fallback; }
            Code = code;
        }

        public static string T(string key)
        {
            string v;
            if (current.TryGetValue(key, out v)) return v;
            if (fallback.TryGetValue(key, out v)) return v;
            return key;
        }

        public static string T(string key, params object[] args)
        {
            try { return string.Format(T(key), args); }
            catch (FormatException) { return T(key); }
        }

        // Verfügbare Sprachen: Code → Anzeigename
        public static List<KeyValuePair<string, string>> Available()
        {
            var codes = new List<string>();
            foreach (var r in Assembly.GetExecutingAssembly().GetManifestResourceNames())
                if (r.StartsWith("lang.") && r.EndsWith(".lang")) AddCode(codes, r.Substring(5, r.Length - 10));
            try
            {
                if (Directory.Exists(LangDir))
                    foreach (var f in Directory.GetFiles(LangDir, "*.lang"))
                        AddCode(codes, Path.GetFileNameWithoutExtension(f));
            }
            catch (Exception) { }
            var list = codes.ConvertAll(c =>
            {
                string name;
                if (!Read(c).TryGetValue("language.name", out name)) name = c;
                return new KeyValuePair<string, string>(c, name);
            });
            list.Sort((a, b) => string.Compare(a.Value, b.Value, StringComparison.CurrentCultureIgnoreCase));
            return list;
        }

        static void AddCode(List<string> codes, string code)
        {
            code = code.ToLowerInvariant();
            if (!codes.Contains(code)) codes.Add(code);
        }

        static string LangDir { get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "lang"); } }

        static Dictionary<string, string> Read(string code)
        {
            var d = new Dictionary<string, string>();
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("lang." + code + ".lang"))
                    if (s != null)
                        using (var reader = new StreamReader(s, Encoding.UTF8)) Parse(reader.ReadToEnd(), d);
            }
            catch (Exception) { }
            try
            {
                string file = Path.Combine(LangDir, code + ".lang");
                if (File.Exists(file)) Parse(File.ReadAllText(file, Encoding.UTF8), d);
            }
            catch (Exception) { }
            return d;
        }

        static void Parse(string text, Dictionary<string, string> d)
        {
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int i = line.IndexOf('=');
                if (i <= 0) continue;
                d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim().Replace("\\n", "\n");
            }
        }
    }

    // Einfacher Hinweis-Dialog (aus AV Tray Controller): Text oben, Button rechts unten
    static class Dialogs
    {
        const int Width = 380, TextWidth = 344;

        public static void Info(IWin32Window owner, string title, string text)
        {
            using (var f = new ModernForm
            {
                Text = title,
                FormBorderStyle = FormBorderStyle.FixedSingle,
                MinimizeBox = false,
                MaximizeBox = false,
                StartPosition = FormStartPosition.CenterScreen
            })
            {
                var px = TextRenderer.MeasureText(text, f.Font, new Size(Dpi.S(TextWidth), 0), TextFormatFlags.WordBreak);
                int height = Dpi.Logical(px.Height) + 4;
                f.Controls.Add(new Label { Text = text, Location = new Point(18, 18), AutoSize = false, Size = new Size(TextWidth, height) });
                int y = 18 + height + 14;
                var ok = new ModernButton { Text = L.T("common.ok"), Primary = true, DialogResult = DialogResult.OK };
                ok.Width = Math.Max(98, Dpi.Logical(TextRenderer.MeasureText(ok.Text, f.Font).Width) + 28);
                ok.Location = new Point(Width - 16 - ok.Width, y);
                f.Controls.Add(ok);
                f.ClientSize = new Size(Width, y + 32 + 16);
                f.AcceptButton = ok;
                f.CancelButton = ok;
                f.ShowDialog(owner);
            }
        }
    }

    // =======================================================================
    // Desktop-Panel am Tray-Symbol (Linksklick, Andi 26.12.2026): Kacheln wie die Leiste „sehr klein“ der Desktop-Auswahl –
    // Klick wechselt den Desktop, „+“ legt einen neuen an, Rechtsklick schließt einen Desktop; Esc, Klick daneben
    // oder aufs Symbol schließt das Panel.
    // Farben wie in der Desktop-Auswahl: aktueller Desktop voll in der App-Farbe, Ziele mit Rahmen und leichter Füllung,
    // unter der Maus voll in der App-Farbe.
    // =======================================================================
    sealed class DesktopPanel : Form
    {
        // Andi 26.12.: Kacheln größer (✕ hatte zu wenig Platz), Abstände zählen zur nächsten Kachel (kein Flackern unten)
        // Andi 26.12.: exakt wie die Desktop-Auswahl „Sehr klein (Leiste)“ – gleiche Maße (PickerOverlay compact),
        // gleicher Faktor 0,8, gleiche Schriften, Farben und Strich
        const int TileW = 88, TileH = 56, Gap = 8, GapX = 8, Pad = 20, TopPad = 20, FootH = 38, MinW = 340, MaxCols = 12;
        static readonly float sc = Dpi.F * 0.8f;
        static int Z(float v) { return (int)Math.Round(v * sc); }
        static float Px(float pt) { return pt * 96f / 72f * sc; }
        List<DesktopInfo> desktops;
        int current;
        readonly Action<int> choose, remove;
        readonly Action openSettings, add;
        bool hoverGear;   // Maus über dem Zahnrad rechts unten
        Rectangle[] tiles;
        int hover = -2;   // -2 keine, -1 „+“, sonst Index
        readonly Font fNum = new Font("Segoe UI Semibold", Px(20f), GraphicsUnit.Pixel);
        readonly Font fFoot = new Font("Segoe UI", Px(9.75f), GraphicsUnit.Pixel);
        readonly ToolTip tip = new ToolTip();   // eigener Desktop-Name (falls vergeben) beim Überfahren

        public DesktopPanel(List<DesktopInfo> list, int current, Action<int> choose, Action<int> remove, Action add, Action openSettings)
        {
            this.choose = choose; this.remove = remove; this.add = add; this.openSettings = openSettings;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Bg;
            SetDesktops(list, current);
        }

        void SetDesktops(List<DesktopInfo> list, int cur)
        {
            desktops = list; current = cur;
            int n = list.Count + 1;
            int cols = Math.Min(n, MaxCols), rows = (n + cols - 1) / cols;
            // Mindestbreite für die Zeile unten; Kacheln dann mittig
            int rowW = cols * TileW + (cols - 1) * GapX, w = Math.Max(2 * Pad + rowW, MinW), left = (w - rowW) / 2;
            tiles = new Rectangle[n];
            for (int i = 0; i < n; i++)
                tiles[i] = new Rectangle(Z(left + (i % cols) * (TileW + GapX)), Z(TopPad + (i / cols) * (TileH + Gap)), Z(TileW), Z(TileH));
            ClientSize = new Size(Z(w), Z(TopPad + rows * TileH + (rows - 1) * Gap + FootH));
        }

        // nach dem Schließen eines Desktops: neue Liste, Panel bleibt offen (waagerecht mittig, unten bündig)
        public void Reload(List<DesktopInfo> list, int cur)
        {
            int cx = Left + Width / 2, bottom = Bottom;
            SetDesktops(list, cur);
            var area = Screen.FromPoint(new Point(cx, bottom - 1)).WorkingArea;
            int gap = Dpi.S(12);
            Location = new Point(Math.Max(area.Left + gap, Math.Min(cx - Width / 2, area.Right - Width - gap)), Math.Max(area.Top + gap, bottom - Height));
            var p = PointToClient(Cursor.Position);
            hover = -2;
            Track(p);
            Invalidate();
        }

        // Schließen per Rechtsklick (Andi 26.12.: ohne ✕ – ruhiger); den letzten Desktop gibt es immer
        bool CanClose { get { return desktops.Count > 1; } }

        // Zahnrad rechts in der Zeile unten (Andi 27.12.): öffnet die Einstellungen
        Rectangle GearRect
        {
            get
            {
                int z = Dpi.S(28);
                return new Rectangle(ClientSize.Width - Z(Pad) - z + Dpi.S(6), ClientSize.Height - Z(FootH) + (Z(FootH) - z) / 2, z, z);
            }
        }

        void Track(Point p)
        {
            bool gear = GearRect.Contains(p);
            hoverGear = gear;
            int h = gear ? -2 : HitTest(p);
            var cur = gear || (h != -2 && h != current) ? Cursors.Hand : Cursors.Default;
            if (Cursor != cur) Cursor = cur;
            if (h != hover)
            {
                hover = h;
                // Namen nur als Tooltip und nur, wenn er vom Standard („Desktop 2“) abweicht – die Zeile unten bleibt fest
                string name = h >= 0 && desktops[h].Name != L.T("desktop.name", h + 1) ? desktops[h].Name : null;
                tip.SetToolTip(this, name);
                Invalidate();
            }
        }

        static Color Bg { get { return Palette.Dark ? Color.FromArgb(38, 38, 38) : Color.White; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80;   // WS_EX_TOOLWINDOW – nicht in Alt+Tab
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return false; } }

        // am Symbol öffnen: 12 px Abstand innerhalb des Arbeitsbereichs (wie das Menü), waagerecht mittig an der Maus
        public void ShowNear(Point at)
        {
            var area = Screen.FromPoint(at).WorkingArea;
            int gap = Dpi.S(12);
            int x = Math.Max(area.Left + gap, Math.Min(at.X - Width / 2, area.Right - Width - gap));
            int y = Math.Max(area.Top + gap, Math.Min(at.Y - Height / 2, area.Bottom - Height - gap));
            Location = new Point(x, y);
            Show();
            Activate();
            Native.SetForegroundWindow(Handle);
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.RoundCorners(Handle); }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (!IsDisposed) Close(); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); base.OnKeyDown(e); }

        // Treffer inkl. halbem Abstand rundum – zwischen zwei Kacheln gilt die nähere, so springt die Zeile unten nicht
        int HitTest(Point p)
        {
            int halfX = Z(GapX) / 2 + 1, halfY = Z(Gap) / 2 + 1;
            for (int i = 0; i < tiles.Length; i++)
            {
                var r = tiles[i];
                r.Inflate(halfX, halfY);
                if (r.Contains(p)) return i < desktops.Count ? i : -1;
            }
            return -2;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Track(e.Location);
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { if (hover != -2 || hoverGear) { hover = -2; hoverGear = false; Invalidate(); } base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Track(e.Location);
            if (hoverGear && e.Button == MouseButtons.Left) { Close(); openSettings(); return; }
            int h = hover;
            if (h == -2) return;
            // Rechtsklick auf eine Kachel schließt den Desktop ebenso wie das ✕ (Panel bleibt offen)
            if (e.Button == MouseButtons.Right) { if (h >= 0 && CanClose) remove(h); return; }
            if (e.Button != MouseButtons.Left) return;
            // „+“: neuen Desktop anlegen, aber hier bleiben – Panel bleibt offen (wie „Neuer Desktop“ in der Taskansicht;
            // Andi 27.12.: man will meist gleich ein Fenster hinüberschieben)
            if (h == -1) { add(); return; }
            Close();
            if (h != current) choose(h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            bool dark = Palette.Dark;
            Color bg = Bg, ui = Palette.AppColorUi, onUi = Palette.GlyphOn(ui);
            Color fore = Palette.Fore, dim = Palette.ForeDim;   // wie die Desktop-Auswahl
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(bg);
            using (var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < tiles.Length; i++)
                {
                    bool isNew = i >= desktops.Count, cur = !isNew && i == current;
                    bool hov = hover == (isNew ? -1 : i) && !cur;
                    var t = tiles[i];
                    var r = new RectangleF(t.X + 0.5f, t.Y + 0.5f, t.Width - 1, t.Height - 1);
                    Color fill = hov || cur ? ui : Palette.Mix(bg, ui, dark ? 0.13f : 0.08f);
                    using (var p = Palette.Round(r, Z(6)))
                    {
                        using (var b = new SolidBrush(fill)) g.FillPath(b, p);
                        if (!hov && !cur)
                            using (var pen = new Pen(dark ? ui : Palette.Mix(bg, ui, 0.9f), 1f)) g.DrawPath(pen, p);
                    }
                    using (var b = new SolidBrush(hov || cur ? onUi : fore))
                        g.DrawString(isNew ? "+" : (i + 1).ToString(), fNum, b, new Rectangle(t.X, t.Y - Z(2), t.Width, t.Height), center);
                    if (cur)
                    {
                        float bw = Z(14), bh = Math.Max(2.5f, 2.5f * sc);
                        using (var p = Palette.Round(new RectangleF(r.X + (r.Width - bw) / 2, r.Bottom - bh - Z(6), bw, bh), bh / 2))
                        using (var b = new SolidBrush(onUi))
                            g.FillPath(b, p);
                    }
                }
            }
            // Zeile unten: Bedienhinweis dauerhaft (Andi 26.12.)
            string foot = L.T("panel.hint");
            using (var left = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var b = new SolidBrush(dim))
                g.DrawString(foot, fFoot, b, new RectangleF(Z(Pad), ClientSize.Height - Z(FootH), GearRect.Left - Z(Pad) - Dpi.S(4), Z(FootH)), left);
            // Zahnrad: gedämpft wie der Hinweis, ohne Hover-Effekt (Andi 27.12.); Fluent-Symbol
            var gr = GearRect;
            int gs = Dpi.S(16);
            FluentIcons.DrawFit(g, "settings", new RectangleF(gr.X + (gr.Width - gs) / 2, gr.Y + (gr.Height - gs) / 2, gs, gs), dim, true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { fNum.Dispose(); fFoot.Dispose(); tip.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // Link in Akzentfarbe, beim Überfahren unterstrichen; öffnet im Standardbrowser (aus AV Tray Controller)
    class LinkText : Control
    {
        public string Url;
        bool hover;

        public LinkText()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            try { System.Diagnostics.Process.Start(Url); }
            catch (Exception) { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Palette.PrepareBackground(this, e.Graphics);
            using (var f = new Font(Font, hover ? FontStyle.Underline : FontStyle.Regular))
                TextRenderer.DrawText(e.Graphics, Text, f, ClientRectangle, Palette.Accent,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // =======================================================================
    // Über (Aufbau wie AboutForm im AV Tray Controller)
    // =======================================================================
    class AboutForm : ModernForm
    {
        const int W = 480, Pad = 24, IconSize = 64;   // breiter für den langen Namen
        public const string ProjectUrl = "https://github.com/xandi2072/w2d-tray-controller";
        readonly Font titleFont, smallFont;
        readonly Bitmap logo;
        readonly string version, desc, copyright, license, iface;
        int descY, descH, copyY;

        public AboutForm(string variant)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Text = L.T("about.title");
            titleFont = new Font("Segoe UI Semibold", 14f);
            smallFont = new Font("Segoe UI", 9f);
            logo = IconArt.Logo(Dpi.S(IconSize));
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            version = L.T("about.version", v.Major + "." + v.Minor + "." + v.Build);
            desc = L.T("about.desc");
            copyright = "© 2026 Andreas Stegmann";
            license = L.T("about.license");
            iface = L.T("about.interface", variant, VDSession.WindowsBuild);

            int textW = W - 2 * Pad;
            descY = Pad + IconSize + 18;
            descH = Dpi.Logical(TextRenderer.MeasureText(desc, Font, new Size(Dpi.S(textW), 0), TextFormatFlags.WordBreak).Height);
            copyY = descY + descH + 14;
            // wie AV Tray Controller: Projektseite als dritte Zeile unter Copyright und Lizenz (neue Versionen, Quellcode,
            // Fehler melden); darunter zusätzlich die erkannte Desktop-Schnittstelle (hilft bei Fehlermeldungen)
            var link = new LinkText { Text = ProjectUrl.Replace("https://", ""), Url = ProjectUrl, Font = smallFont, Location = new Point(Pad, copyY + 40) };
            link.Size = new Size(Dpi.Logical(TextRenderer.MeasureText(link.Text, smallFont).Width) + 4, 20);
            Controls.Add(link);
            int y = copyY + 4 * 20 + 22;

            var ok = new ModernButton { Text = L.T("common.ok"), Primary = true, DialogResult = DialogResult.OK };
            var lic = new ModernButton { Text = L.T("about.showLicense") };
            foreach (var b in new[] { ok, lic })
                b.Width = Math.Max(98, Dpi.Logical(TextRenderer.MeasureText(b.Text, Font).Width) + 32);
            ok.Location = new Point(W - Pad - ok.Width, y);
            lic.Location = new Point(Pad, y);
            lic.Click += (s, e) => Dialogs.Info(this, L.T("about.licenseTitle"), LicenseText());
            ok.Click += (s, e) => Close();
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Controls.Add(lic);
            Controls.Add(ok);
            AcceptButton = ok;
            CancelButton = ok;
            ClientSize = new Size(W, y + 32 + Pad);
            Shown += (s, e) => ok.Focus();
            MouseDown += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0xA1 /* WM_NCLBUTTONDOWN */, (IntPtr)2 /* HTCAPTION */, IntPtr.Zero);
            };
        }

        static string ResourceText(string name)
        {
            try
            {
                using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                    if (st != null)
                        using (var r = new StreamReader(st, Encoding.UTF8))
                        {
                            // Zeilenumbrüche innerhalb von Absätzen entfernen, damit der Text sauber umbricht
                            string t = r.ReadToEnd().Replace("\r\n", "\n");
                            var parts = t.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
                            for (int i = 0; i < parts.Length; i++) parts[i] = parts[i].Replace("\n", " ").Trim();
                            return string.Join("\n\n", parts);
                        }
            }
            catch (Exception) { }
            return name == "LICENSE" ? "MIT License – Copyright (c) 2026 Andreas Stegmann" : null;
        }

        static string LicenseText()
        {
            string own = ResourceText("LICENSE"), third = ResourceText("THIRD-PARTY-NOTICES.txt");
            return third == null ? own : own + "\n\n" + third;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.RoundCorners(Handle);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { titleFont.Dispose(); smallFont.Dispose(); if (logo != null) logo.Dispose(); }
            base.Dispose(disposing);
        }

        static Rectangle R(int x, int y, int w, int h) { return new Rectangle(Dpi.S(x), Dpi.S(y), Dpi.S(w), Dpi.S(h)); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (!Theme.IsWin11)
                using (var pen = new Pen(Palette.Border)) g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            var single = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            if (logo != null) g.DrawImage(logo, Dpi.S(Pad), Dpi.S(Pad), Dpi.S(IconSize), Dpi.S(IconSize));
            int tx = Pad + IconSize + 16;
            TextRenderer.DrawText(g, Program.Name, titleFont, R(tx, Pad + 6, W - tx - Pad, 30), Palette.Fore, single);
            TextRenderer.DrawText(g, version, Font, R(tx, Pad + 38, W - tx - Pad, 22), Palette.ForeDim, single);
            TextRenderer.DrawText(g, desc, Font, R(Pad, descY, W - 2 * Pad, descH + 4), Palette.Fore, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            using (var pen = new Pen(Palette.Border)) g.DrawLine(pen, Dpi.S(Pad), Dpi.S(copyY - 7), Dpi.S(W - Pad), Dpi.S(copyY - 7));
            TextRenderer.DrawText(g, copyright, smallFont, R(Pad, copyY, W - 2 * Pad, 20), Palette.ForeDim, single);
            TextRenderer.DrawText(g, license, smallFont, R(Pad, copyY + 20, W - 2 * Pad, 20), Palette.ForeDim, single);
            TextRenderer.DrawText(g, iface, smallFont, R(Pad, copyY + 60, W - 2 * Pad, 20), Palette.ForeDim, single);
        }
    }

    // =======================================================================
    // Einstellungen (Aufbau wie SettingsForm im AV Tray Controller: Reiter oben, Seiten, „Über“ und „Schließen“ unten)
    // =======================================================================
    class SettingsForm : ModernForm
    {
        const int W = 620, Col = (W - 48) / 2, Col2 = 16 + Col + 16;
        // Spalten für „mitwechseln“ / „hier bleiben“ – auf den Seiten Ziehen und Tastenkürzel an derselben Stelle
        const int BoxX1 = 168, BoxW = (W - 16 - BoxX1 - 8) / 2, BoxX2 = BoxX1 + BoxW + 8;
        // Oberkante der Tabelle (Spaltenköpfe) – auf beiden Seiten gleich, darüber Platz für Einleitung bzw. Schalter
        const int TableTop = 122;
        readonly TrayApp app;
        readonly Panel[] pages = new Panel[4];
        readonly ModernButton[] tabs = new ModernButton[4];
        readonly Font bold;
        readonly Dictionary<string, HotkeyBox> boxes = new Dictionary<string, HotkeyBox>();
        DragKeyBox dragFollow, dragStay;
        Label dragFollowNote, dragStayNote;
        public int Page { get; private set; }
        ModernButton resetButton;
        static readonly string[] ResetKeys = { "settings.reset.general", "settings.reset.drag", "settings.reset.keys", "settings.reset.messages" };

        public SettingsForm(TrayApp app, int page)
        {
            this.app = app;
            Text = L.T("settings.title");
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            bold = new Font(Font.FontFamily, 10.5f, FontStyle.Bold);

            // Seitenumschalter: Allgemein · Ziehen · Tastenkürzel · Meldungen
            string[] names = { L.T("settings.tab.general"), L.T("settings.tab.drag"), L.T("settings.tab.keys"), L.T("settings.tab.messages") };
            const int TabW = (W - 32 - 3 * 8) / 4;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                tabs[i] = new ModernButton { Text = names[i], Location = new Point(16 + i * (TabW + 8), 16), Width = TabW };
                tabs[i].Click += (s, e) => ShowPage(idx);
                Controls.Add(tabs[i]);
                pages[i] = new Panel { Location = new Point(0, 64), Width = W };
                Controls.Add(pages[i]);
            }
            BuildGeneral(pages[0]);
            BuildDrag(pages[1]);
            BuildKeys(pages[2]);
            BuildMessages(pages[3]);
            int pagesH = 0;
            foreach (var p in pages) pagesH = Math.Max(pagesH, p.Height);
            foreach (var p in pages) p.Height = pagesH;

            int bottom = 64 + pagesH;
            var close = new ModernButton { Text = L.T("common.close"), Primary = true, Location = new Point(W - 16 - 98, bottom + 8) };
            close.Click += (s, e) => Close();
            Controls.Add(close);
            // „… zurücksetzen“ für den offenen Reiter, links neben „Schließen“ (Breite nach dem längsten Text)
            resetButton = new ModernButton { Location = new Point(0, bottom + 8) };
            int rw = 98;
            foreach (var k in ResetKeys) rw = Math.Max(rw, Dpi.Logical(TextRenderer.MeasureText(L.T(k), Font).Width) + 32);
            resetButton.Width = rw;
            resetButton.Left = close.Left - 8 - rw;
            resetButton.Click += (s, e) => { int pg = Page; BeginInvoke((Action)(() => app.ResetPage(pg))); };   // Fenster wird neu aufgebaut: erst nach dem Klick
            Controls.Add(resetButton);
            var about = new ModernButton { Text = L.T("settings.about"), Location = new Point(16, bottom + 8) };
            about.Width = Math.Max(98, Dpi.Logical(TextRenderer.MeasureText(about.Text, Font).Width) + 32);
            about.Click += (s, e) => app.ShowAbout(this);
            Controls.Add(about);
            AcceptButton = close;
            CancelButton = close;
            ClientSize = new Size(W, bottom + 8 + 32 + 16);
            ShowPage(page);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) bold.Dispose();
            base.Dispose(disposing);
        }

        // ---------- Seite „Allgemein“: Sprache, Darstellung, Symbolstil, Farbe (mit „wofür“), Start ----------
        void BuildGeneral(Panel p)
        {
            p.Controls.Add(Header(L.T("settings.language"), 16, 8));
            var languages = L.Available();
            languages.Insert(0, new KeyValuePair<string, string>(L.Auto, L.T("settings.language.auto")));
            var language = new ModernDropDown { Location = new Point(16, 36), Width = Col };
            string setting = L.Setting;
            language.SetItems(languages.ConvertAll(x => x.Value), Math.Max(0, languages.FindIndex(x => x.Key == setting)));
            p.Controls.Add(language);

            p.Controls.Add(Header(L.T("settings.theme"), Col2, 8));
            var modes = new[] { Theme.ModeSystem, Theme.ModeLight, Theme.ModeDark };
            var theme = new ModernDropDown { Location = new Point(Col2, 36), Width = Col };
            theme.SetItems(new[] { L.T("settings.theme.system"), L.T("settings.theme.light"), L.T("settings.theme.dark") },
                Math.Max(0, Array.IndexOf(modes, Settings.ThemeMode)));
            p.Controls.Add(theme);

            int y = 96;   // Auswahlen bis 68, dann 18 px bis zur Linie, Überschrift 10 px darunter
            Separator(p, y - 10);
            // Abschnitt „Farbe“: links die Wahl, rechts wofür (alle Vorschauen in exakt derselben Farbe)
            p.Controls.Add(Header(L.T("settings.color"), 16, y));
            var color = new ColorSwatches { Location = new Point(16, y + 30), Custom = Settings.ColorCustom, Value = Settings.Color };
            p.Controls.Add(color);
            p.Controls.Add(SubLabel(L.T("settings.color.usedFor"), Col2, y + 2));
            var usage = new ColorUsagePreview { Location = new Point(Col2, y + 30), Size = new Size(Col, 92) };
            p.Controls.Add(usage);

            // Abschnitt „Tray-Symbol“: Stil + Vorschau auf dunkler und heller Taskleiste (Linie 18 px unter Farbfeldern/Vorschau)
            y += 140;   // Vorschau 30 + 92, dann 18 px bis zur Linie
            Separator(p, y - 10);
            p.Controls.Add(Header(L.T("settings.iconStyle"), 16, y));
            p.Controls.Add(SubLabel(L.T("settings.iconStyle.label"), 16, y + 30));
            var style = new ModernDropDown { Location = new Point(16, y + 52), Width = Col };
            style.SetItems(new[] { L.T("settings.iconStyle.windows"), L.T("settings.iconStyle.flat"), L.T("settings.iconStyle.gloss") },
                !Settings.IconColored ? 0 : Settings.IconEffect == Settings.EffectFlat ? 1 : 2);
            p.Controls.Add(style);
            var tray = new TrayStripPreview { Location = new Point(Col2, y + 52), Size = new Size(Col, 64) };
            p.Controls.Add(tray);
            // Desktop-Nummer im Symbol: aus / Satz 1 (Bildschirm) / Satz 2 (Flächen mit Nachbarn)
            p.Controls.Add(SubLabel(L.T("settings.tray.number"), 16, y + 94));
            var trayNumber = new ModernDropDown { Location = new Point(16, y + 116), Width = Col };
            trayNumber.SetItems(new[] { L.T("settings.tray.number.off"), L.T("settings.tray.number.offInv"), L.T("settings.tray.number.monitor"), L.T("settings.tray.number.monitorInv"), L.T("settings.tray.number.tiles") },
                Math.Max(0, Array.IndexOf(Settings.TrayNumberStyles, Settings.TrayNumberStyle)));
            p.Controls.Add(trayNumber);
            trayNumber.SelectedIndexChanged += (s, e) =>
            {
                Settings.TrayNumberStyle = Settings.TrayNumberStyles[trayNumber.SelectedIndex];
                app.RefreshTrayIcon();
                tray.Invalidate();
            };
            y += 176;   // Auswahl bis +148, dann 18 px bis zur Linie, Überschrift 10 px darunter (wie überall)
            Action usageInvalidate = () => { usage.Invalidate(); tray.Invalidate(); };
            Separator(p, y - 10);
            p.Controls.Add(Header(L.T("settings.startup"), 16, y));
            var auto = new ToggleSwitch { Text = L.T("menu.autostart"), Checked = Settings.Autostart, Location = new Point(16, y + 30), Width = W - 32 };
            p.Controls.Add(auto);
            // Desktop-Wechsel mit Animation (Andi 29.12.2026)
            y += 70;
            Separator(p, y - 10);
            p.Controls.Add(Header(L.T("settings.switching"), 16, y));
            var anim = new ToggleSwitch { Text = L.T("settings.switching.animated"), Checked = Settings.AnimatedSwitch, Location = new Point(16, y + 30), Width = W - 32 };
            p.Controls.Add(anim);
            anim.CheckedChanged += (s, e) => Settings.AnimatedSwitch = anim.Checked;
            p.Height = y + 70;

            language.SelectedIndexChanged += (s, e) =>
            {
                L.Setting = languages[language.SelectedIndex].Key;
                BeginInvoke((Action)(() => app.LanguageChanged()));
            };
            theme.SelectedIndexChanged += (s, e) =>
            {
                Settings.ThemeMode = modes[theme.SelectedIndex];
                Palette.Refresh();
                foreach (Form f in Application.OpenForms)
                {
                    var mf = f as ModernForm;
                    if (mf != null) mf.ApplyTheme();
                }
                app.RefreshTrayIcon();
            };
            auto.CheckedChanged += (s, e) => Settings.Autostart = auto.Checked;
            style.SelectedIndexChanged += (s, e) =>
            {
                int i = style.SelectedIndex;
                Settings.IconLook = i == 0 ? Settings.LookWindows : Settings.LookColor;
                if (i > 0) Settings.IconEffect = i == 1 ? Settings.EffectFlat : Settings.EffectGloss;
                app.RefreshTrayIcon();
                usageInvalidate();
            };
            color.ValueChanged += (s, e) =>
            {
                Settings.Color = color.Value;
                if (color.Custom != null) Settings.ColorCustom = color.Custom;
                app.RefreshTrayIcon();
                usageInvalidate();
                app.PreviewMessage();
            };
        }

        // Spaltenköpfe: einfacher Modus eine Spalte („Tastenkombination“), fortgeschritten zwei
        // („Verschieben und mitwechseln“ / „Verschieben, hier bleiben“) – auf Ziehen und Tastenkürzel an derselben Stelle
        Label[] ColumnHeads(Panel p, string first, int y)
        {
            var heads = new[]
            {
                new Label { Text = first, Location = new Point(16, y), AutoSize = true, Font = bold, UseMnemonic = false },
                new Label { Location = new Point(BoxX1, y), AutoSize = true, Font = bold, UseMnemonic = false },
                new Label { Text = L.T("settings.col.stay"), Location = new Point(BoxX2, y), AutoSize = true, Font = bold, UseMnemonic = false }
            };
            p.Controls.AddRange(heads);
            return heads;
        }

        static void SetExpertHeads(Label[] heads, bool expert)
        {
            heads[1].Text = L.T(expert ? "settings.col.follow" : "settings.col.combo");
            heads[2].Visible = expert;
        }

        // Kopf beider Seiten: „Expertenmodus“, darunter „mitwechseln“ (nur einfacher Modus) bzw. Erklärung; y0 = Zeile des Expertenmodus
        ToggleSwitch[] ModeRows(Panel p, int y0, string expertText, bool expert, bool follow, Action<bool> setExpert, Action<bool> setFollow, Action changed)
        {
            var exp = new ToggleSwitch { Text = expertText, Checked = expert, Location = new Point(16, y0), Width = W - 32 };
            var fol = new ToggleSwitch { Text = L.T("settings.followTarget"), Checked = follow, Location = new Point(16, y0 + 32), Width = W - 32 };
            var expHint = new Label { Text = L.T("settings.expert.hint"), Tag = "dim", AutoSize = false, UseMnemonic = false,
                                      TextAlign = ContentAlignment.MiddleLeft, Location = new Point(16, y0 + 28), Size = new Size(W - 32, 32) };
            p.Controls.AddRange(new Control[] { exp, fol, expHint });
            Action apply = () => { fol.Visible = !exp.Checked; expHint.Visible = exp.Checked; };
            apply();
            exp.CheckedChanged += (s, e) => { setExpert(exp.Checked); apply(); changed(); };
            fol.CheckedChanged += (s, e) => setFollow(fol.Checked);
            return new[] { exp, fol };
        }

        // ---------- Seite „Ziehen“ in drei Blöcken: 1. Desktop-Auswahl, 2. Tasten beim Ziehen, 3. Fenster beim Ziehen ----------
        // Jeder Block: Überschrift, Unterbeschriftungen nebeneinander (Spalte 1 / Spalte 2), Erklärung einzeilig darunter.
        // Linien nur zwischen den Blöcken: 18 px unter dem Inhalt, Überschrift 10 px unter der Linie.
        readonly ToolTip dragTip = new ToolTip { AutoPopDelay = 20000, InitialDelay = 400 };

        void BuildDrag(Panel p)
        {
            // ===== 1. Desktop-Auswahl: wann sie erscheint, wie groß sie ist, wo sie steht =====
            int y = 8;
            p.Controls.Add(Header(L.T("settings.picker"), 16, y));
            p.Controls.Add(SubLabel(L.T("settings.picker.trigger"), 16, y + 30));
            var trigger = new ModernDropDown { Location = new Point(16, y + 52), Width = Col };
            trigger.SetItems(new[] { L.T("settings.picker.trigger.hold"), L.T("settings.picker.trigger.toggle"), L.T("settings.picker.trigger.auto") },
                Math.Max(0, Array.IndexOf(Settings.PickerTriggers, Settings.PickerTrigger)));
            p.Controls.Add(trigger);
            p.Controls.Add(SubLabel(L.T("settings.picker.size"), Col2, y + 30));
            var psize = new ModernDropDown { Location = new Point(Col2, y + 52), Width = Col };
            psize.SetItems(new[] { L.T("settings.picker.size.xs"), L.T("settings.messages.size.s"), L.T("settings.messages.size.m"), L.T("settings.messages.size.l") },
                Math.Max(0, Array.IndexOf(Settings.PickerSizes, Settings.PickerSize)));
            p.Controls.Add(psize);
            AddHint(p, L.T("settings.picker.trigger.hint." + Settings.PickerTrigger), y + 90);
            var triggerHint = (Label)p.Controls[p.Controls.Count - 1];
            // Erklärung wechselt mit der Auswahl: Höhe nach dem längsten der drei Texte (normal eine Zeile), damit nichts springt
            int hintH = 0;
            foreach (var t in Settings.PickerTriggers)
                hintH = Math.Max(hintH, Dpi.Logical(TextRenderer.MeasureText(L.T("settings.picker.trigger.hint." + t), Font, new Size(Dpi.S(W - 32), 0), TextFormatFlags.WordBreak).Height) + 4);
            triggerHint.Height = hintH;
            y = y + 90 + hintH + 4;
            // Position links als 3 × 3 wie bei den Meldungen, rechts „Am Mauszeiger“ mit Abstand (Andi 26.12.)
            var posLabel = SubLabel(L.T("settings.pickerPos"), 16, y);
            p.Controls.Add(posLabel);
            var ppos = new PositionPicker { Location = new Point(16, y + 22), Size = new Size(Col, 102), Value = Settings.PickerPosition };
            var atMouse = new ToggleSwitch { Text = L.T("settings.pickerPos.mouse"), Checked = Settings.PickerAtMouse, Location = new Point(Col2, y + 26), Width = Col };
            var distLabel = SubLabel(L.T("settings.pickerPos.distance"), Col2, y + 70);
            p.Controls.Add(distLabel);
            var dist = new ModernDropDown { Location = new Point(Col2, y + 92), Width = Col };
            dist.SetItems(new[] { L.T("settings.pickerPos.distance.s"), L.T("settings.pickerPos.distance.m"), L.T("settings.pickerPos.distance.l"), L.T("settings.pickerPos.distance.xl") },
                Math.Max(0, Array.IndexOf(Settings.PickerDistances, Settings.PickerDistance)));
            p.Controls.AddRange(new Control[] { ppos, atMouse, dist });
            // ausgeschaltete Seite: Feld und Beschriftung gedämpft
            Action posEnable = () =>
            {
                ppos.Enabled = !atMouse.Checked; dist.Enabled = atMouse.Checked;
                posLabel.Tag = atMouse.Checked ? "dim" : null; posLabel.ForeColor = atMouse.Checked ? Palette.ForeDim : Palette.Fore;
                distLabel.Tag = atMouse.Checked ? null : "dim"; distLabel.ForeColor = atMouse.Checked ? Palette.Fore : Palette.ForeDim;
            };
            posEnable();
            ppos.ValueChanged += (s, e) => { Settings.PickerPosition = ppos.Value; app.PreviewPicker(); };
            ppos.Reselected += (s, e) => app.PreviewPicker();
            atMouse.CheckedChanged += (s, e) => { Settings.PickerAtMouse = atMouse.Checked; posEnable(); app.PreviewPicker(); };
            dist.SelectedIndexChanged += (s, e) => { Settings.PickerDistance = Settings.PickerDistances[dist.SelectedIndex]; app.PreviewPicker(); };
            dist.Reselected += (s, e) => app.PreviewPicker();
            trigger.SelectedIndexChanged += (s, e) =>
            {
                Settings.PickerTrigger = Settings.PickerTriggers[trigger.SelectedIndex];
                triggerHint.Text = L.T("settings.picker.trigger.hint." + Settings.PickerTrigger);
                UpdateDragNotes();   // „immer beim Ziehen“: Taste für „wechseln“ nicht nötig → ausgegraut
            };
            psize.SelectedIndexChanged += (s, e) => { Settings.PickerSize = Settings.PickerSizes[psize.SelectedIndex]; app.PreviewPicker(); };
            psize.Reselected += (s, e) => app.PreviewPicker();

            // ===== 2. Tasten beim Ziehen: Expertenmodus, „mitwechseln“, Tabelle mit Konflikt-Hinweisen =====
            y += 152;   // Positionsfeld bis +124, dann 18 px bis zur Linie, Überschrift 10 px darunter
            Separator(p, y - 10);
            p.Controls.Add(Header(L.T("settings.drag.section"), 16, y));
            Label[] heads = null;
            ModeRows(p, y + 30, L.T("settings.expert.drag"), Settings.DragExpert, Settings.FollowDrag, v => Settings.DragExpert = v, v => Settings.FollowDrag = v,
                     () => { SetExpertHeads(heads, Settings.DragExpert); dragStay.Visible = dragStayNote.Visible = Settings.DragExpert; UpdateDragNotes(); });
            y += 108;
            heads = ColumnHeads(p, L.T("settings.drag.keys"), y);
            y += 30;
            p.Controls.Add(new Label { Text = L.T("settings.drag.combo"), AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft,
                                       Location = new Point(16, y), Size = new Size(BoxX1 - 24, 32) });
            dragFollow = new DragKeyBox { Location = new Point(BoxX1, y), Width = BoxW };
            dragStay = new DragKeyBox { Location = new Point(BoxX2, y), Width = BoxW };
            dragFollow.SetMask(Settings.DragFollow);
            dragStay.SetMask(Settings.DragStay);
            // Bedienhilfe als Tooltip an den Feldern statt als langer Text
            dragTip.SetToolTip(dragFollow, L.T("settings.drag.hint"));
            dragTip.SetToolTip(dragStay, L.T("settings.drag.hint"));
            dragFollowNote = new Label { Tag = "dim", AutoSize = false, UseMnemonic = false, Location = new Point(BoxX1, y + 36), Size = new Size(BoxW, 36) };
            dragStayNote = new Label { Tag = "dim", AutoSize = false, UseMnemonic = false, Location = new Point(BoxX2, y + 36), Size = new Size(BoxW, 36) };
            p.Controls.AddRange(new Control[] { dragFollow, dragStay, dragFollowNote, dragStayNote });
            SetExpertHeads(heads, Settings.DragExpert);
            dragStay.Visible = dragStayNote.Visible = Settings.DragExpert;
            UpdateDragNotes();

            // ===== 3. Fenster beim Ziehen: Verkleinern + Größe, Erklärung, Kachel „Neuer Desktop“ =====
            y += 90;   // Feld + Hinweise (bis +72), dann 18 px bis zur Linie
            Separator(p, y - 10);
            p.Controls.Add(Header(L.T("settings.window"), 16, y));
            p.Controls.Add(SubLabel(L.T("settings.shrink.label"), 16, y + 30));
            var shrink = new ModernDropDown { Location = new Point(16, y + 52), Width = Col };
            shrink.SetItems(new[] { L.T("settings.shrink.off"), L.T("settings.shrink.picker"), L.T("settings.shrink.tile") },
                Math.Max(0, Array.IndexOf(Settings.ShrinkModes, Settings.ShrinkMode)));
            p.Controls.Add(shrink);
            p.Controls.Add(SubLabel(L.T("settings.picker.size"), Col2, y + 30));
            var shrinkSize = new ModernDropDown { Location = new Point(Col2, y + 52), Width = Col };
            shrinkSize.SetItems(new[] { L.T("settings.shrink.size.xs"), L.T("settings.shrink.size.s"), L.T("settings.shrink.size.m") },
                Math.Max(0, Array.IndexOf(Settings.ShrinkSizes, Settings.ShrinkSize)));
            shrinkSize.Enabled = Settings.ShrinkMode != Settings.ShrinkOff;
            p.Controls.Add(shrinkSize);
            y = AddHint(p, L.T("settings.shrink.hint"), y + 90);
            shrink.SelectedIndexChanged += (s, e) =>
            {
                Settings.ShrinkMode = Settings.ShrinkModes[shrink.SelectedIndex];
                shrinkSize.Enabled = Settings.ShrinkMode != Settings.ShrinkOff;
            };
            shrinkSize.SelectedIndexChanged += (s, e) => Settings.ShrinkSize = Settings.ShrinkSizes[shrinkSize.SelectedIndex];

            var newTile = new ToggleSwitch { Text = L.T("settings.newTile"), Checked = Settings.ShowNewTile, Location = new Point(16, y + 10), Width = W - 32 };
            p.Controls.Add(newTile);
            p.Height = y + 50;

            dragFollow.Changed += (s, e) => { Settings.DragFollow = dragFollow.Mask; UpdateDragNotes(); };
            dragStay.Changed += (s, e) => { Settings.DragStay = dragStay.Mask; UpdateDragNotes(); };
            newTile.CheckedChanged += (s, e) => Settings.ShowNewTile = newTile.Checked;
        }

        // Hinweise unter den Zieh-Tasten: bekannte Konflikte orange, sonst gedämpft „keine Konflikte bekannt“
        void UpdateDragNotes()
        {
            bool expert = Settings.DragExpert;
            SetDragNote(dragFollow, dragFollowNote, Settings.DragFollow, expert ? Settings.DragStay : 0);
            SetDragNote(dragStay, dragStayNote, Settings.DragStay, Settings.DragFollow);
            // „Immer beim Ziehen“: die Auswahl erscheint ohne Taste – die erste Kombination ist dann ohne Sinn (ausgegraut);
            // „hier bleiben“ (Expertenmodus) bleibt aktiv, damit wechselt man beim Ziehen die Art
            bool auto = Settings.PickerTrigger == Settings.TriggerAuto;
            dragFollow.Enabled = !auto;
            if (auto)
            {
                dragFollow.Warn = false;
                dragFollowNote.Text = L.T("settings.drag.autoNoKey");
                dragFollowNote.Tag = "dim";
                dragFollowNote.ForeColor = Palette.ForeDim;
            }
        }

        void SetDragNote(DragKeyBox box, Label note, int mask, int other)
        {
            string c = DragCombo.Conflict(mask, other);
            box.Warn = c != null;
            note.Text = mask == 0 ? L.T("settings.drag.off") : c ?? L.T("settings.drag.ok");
            note.Tag = c != null ? "warn" : "dim";
            note.ForeColor = c != null ? Palette.Orange : Palette.ForeDim;
        }

        // ---------- Seite „Tastenkürzel“: alle frei belegbar; einfach eine Spalte, fortgeschritten zwei ----------
        void BuildKeys(Panel p)
        {
            var on = new ToggleSwitch { Text = L.T("settings.keys.use"), Checked = Settings.HotkeysEnabled, Location = new Point(16, 12), Width = W - 32 };
            p.Controls.Add(on);
            Label[] heads = null;
            var stayBoxes = new List<HotkeyBox>();
            ModeRows(p, 44, L.T("settings.expert.keys"), Settings.KeysExpert, Settings.FollowKeys, v => Settings.KeysExpert = v, v => Settings.FollowKeys = v,
                     () =>
                     {
                         SetExpertHeads(heads, Settings.KeysExpert);
                         foreach (var b in stayBoxes) b.Visible = Settings.KeysExpert;
                         app.ApplyHotkeys(false);
                         UpdateTaken();
                     });
            heads = ColumnHeads(p, L.T("settings.keys.header"), TableTop);
            SetExpertHeads(heads, Settings.KeysExpert);
            int y = TableTop + 30;
            foreach (var a in Hotkeys.Actions)
            {
                if (a.Stay) continue;
                var stay = Hotkeys.ById(a.Id + ".stay");
                p.Controls.Add(new Label { Text = a.Label, AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft,
                                           Location = new Point(16, y), Size = new Size(BoxX1 - 24, 32) });
                AddHotkeyBox(p, a, BoxX1, y, on.Checked);
                var sb = AddHotkeyBox(p, stay, BoxX2, y, on.Checked);
                sb.Visible = Settings.KeysExpert;
                stayBoxes.Add(sb);
                y += 36;
            }
            // Fokus nach „hier bleiben“ (Andi 27.12.)
            var keep = new ToggleSwitch { Text = L.T("settings.keys.keepFocus"), Checked = Settings.KeysKeepFocus, Location = new Point(16, y + 6), Width = W - 32 };
            p.Controls.Add(keep);
            keep.CheckedChanged += (s, e) => Settings.KeysKeepFocus = keep.Checked;
            y = AddHint(p, L.T("settings.keys.keepFocus.hint"), y + 34);
            y = AddHint(p, L.T("settings.keys.hint"), y + 8);
            p.Height = y + 12;
            UpdateTaken();

            on.CheckedChanged += (s, e) =>
            {
                Settings.HotkeysEnabled = on.Checked;
                foreach (var b in boxes.Values) b.Enabled = on.Checked;
                app.ApplyHotkeys(false);
                UpdateTaken();
            };
        }

        HotkeyBox AddHotkeyBox(Panel p, HotkeyAction action, int x, int y, bool enabled)
        {
            var box = new HotkeyBox { Location = new Point(x, y), Width = BoxW, Enabled = enabled };
            uint m, k;
            Hotkeys.Get(action, out m, out k);
            box.SetKeys(m, k);
            p.Controls.Add(box);
            boxes[action.Id] = box;
            box.Changed += (s, e) =>
            {
                // dieselbe Kombination bei einer anderen Aktion: dort entfernen
                if (box.Vk != 0)
                    foreach (var kv in boxes)
                        if (kv.Key != action.Id && kv.Value.Vk == box.Vk && kv.Value.Mods == box.Mods)
                        {
                            kv.Value.SetKeys(0, 0);
                            Hotkeys.Set(Hotkeys.ById(kv.Key), 0, 0);
                        }
                Hotkeys.Set(action, box.Mods, box.Vk);
                app.ApplyHotkeys(false);   // meldet gleich an – Windows sagt sofort, ob die Kombination frei ist
                UpdateTaken();
            };
            return box;
        }

        void UpdateTaken()
        {
            foreach (var kv in boxes) kv.Value.Taken = Settings.HotkeysEnabled && HotkeyWindow.Taken.Contains(kv.Key);
        }

        // Test: Tastenkürzel wurde gedrückt, während die Einstellungen vorne sind → Feld bestätigt es
        public void HotkeyPressed(int code)
        {
            var a = Hotkeys.ByCode(code);
            HotkeyBox box;
            if (a == null || !boxes.TryGetValue(a.Id, out box)) return;
            if (Page != 2) ShowPage(2);
            box.Flash();
        }

        // ---------- Seite „Meldungen“: Statusmeldungen und Anzeige beim Desktop-Wechsel – gleicher Aufbau ----------
        void BuildMessages(Panel p)
        {
            var msg = new ToggleSwitch { Text = L.T("settings.messages.moved"), Checked = Settings.Messages, Width = W - 32 };
            int y = MessageBlock(p, 8, L.T("settings.messages"), msg,
                () => Settings.MessagePosition, v => Settings.MessagePosition = v,
                () => Settings.MessageSize, v => Settings.MessageSize = v,
                () => Settings.MessageDuration, v => Settings.MessageDuration = v, 20,
                app.PreviewMessage);
            msg.CheckedChanged += (s, e) => { Settings.Messages = msg.Checked; if (msg.Checked) app.PreviewMessage(); };

            // Abschnittswechsel wie überall: Linie 18 px unter dem Positionsfeld, Überschrift 10 px darunter
            y += 22;
            Separator(p, y - 10);
            var banner = new ToggleSwitch { Text = L.T("settings.switch.show"), Checked = Settings.SwitchBanner, Width = W - 32 };
            y = MessageBlock(p, y, L.T("settings.switch"), banner,
                () => Settings.SwitchBannerPosition, v => Settings.SwitchBannerPosition = v,
                () => Settings.SwitchBannerSize, v => Settings.SwitchBannerSize = v,
                () => Settings.SwitchBannerDuration, v => Settings.SwitchBannerDuration = v, 10,
                app.PreviewBanner);
            // Darstellung der Meldung: Name ja/nein, alle Desktops als Leiste (Andi 27.12.)
            var showName = new ToggleSwitch { Text = L.T("settings.switch.name"), Checked = Settings.SwitchBannerName, Location = new Point(16, y + 4), Width = W - 32 };
            var showAll = new ToggleSwitch { Text = L.T("settings.switch.all"), Checked = Settings.SwitchBannerAll, Location = new Point(16, y + 36), Width = W - 32 };
            p.Controls.AddRange(new Control[] { showName, showAll });
            Action bannerEnable = () => { showName.Enabled = showAll.Enabled = banner.Checked; };
            bannerEnable();
            banner.CheckedChanged += (s, e) => { Settings.SwitchBanner = banner.Checked; bannerEnable(); if (banner.Checked) app.PreviewBanner(); };
            showName.CheckedChanged += (s, e) => { Settings.SwitchBannerName = showName.Checked; app.PreviewBanner(); };
            showAll.CheckedChanged += (s, e) => { Settings.SwitchBannerAll = showAll.Checked; app.PreviewBanner(); };
            y = AddHint(p, L.T("settings.switch.hint"), y + 72);
            p.Height = y + 12;
        }

        // Überschrift, Schalter, darunter Position (3×3) links, Größe und Dauer rechts; Rückgabe: y darunter
        int MessageBlock(Panel p, int y, string title, ToggleSwitch toggle,
                         Func<string> getPos, Action<string> setPos, Func<string> getSize, Action<string> setSize,
                         Func<int> getDuration, Action<int> setDuration, int durationSteps, Action preview)
        {
            p.Controls.Add(Header(title, 16, y));
            toggle.Location = new Point(16, y + 30);
            p.Controls.Add(toggle);
            y += 66;
            p.Controls.Add(SubLabel(L.T("settings.messages.position"), 16, y));
            var position = new PositionPicker { Location = new Point(16, y + 22), Size = new Size(Col, 102), Value = getPos() };
            p.Controls.Add(SubLabel(L.T("settings.messages.size"), Col2, y));
            var size = new ModernDropDown { Location = new Point(Col2, y + 22), Width = Col };
            size.SetItems(new[] { L.T("settings.messages.size.xs"), L.T("settings.messages.size.s"), L.T("settings.messages.size.m"), L.T("settings.messages.size.l") },
                Math.Max(0, Array.IndexOf(Settings.MessageSizes, getSize())));
            p.Controls.Add(SubLabel(L.T("settings.messages.duration"), Col2, y + 70));
            var durations = new List<string>();
            for (int i = 1; i <= durationSteps; i++) durations.Add(Seconds(i * 500));
            var duration = new ModernDropDown { Location = new Point(Col2, y + 92), Width = Col };
            duration.SetItems(durations, Math.Max(0, Math.Min(durationSteps - 1, getDuration() / 500 - 1)));
            p.Controls.AddRange(new Control[] { position, size, duration });

            // wie AV Tray Controller: jede Änderung zeigt die Vorschau, erneuter Klick auf die gewählte Option zeigt sie nochmal
            position.ValueChanged += (s, e) => { setPos(position.Value); preview(); };
            position.Reselected += (s, e) => preview();
            size.SelectedIndexChanged += (s, e) => { setSize(Settings.MessageSizes[size.SelectedIndex]); preview(); };
            size.Reselected += (s, e) => preview();
            duration.SelectedIndexChanged += (s, e) => { setDuration((duration.SelectedIndex + 1) * 500); preview(); };
            duration.Reselected += (s, e) => preview();
            Action enable = () =>
            {
                foreach (Control c in new Control[] { position, size, duration }) c.Enabled = toggle.Checked;
            };
            toggle.CheckedChanged += (s, e) => enable();
            enable();
            return y + 130;
        }

        static string Seconds(int ms) { return L.T("settings.seconds", (ms / 1000.0).ToString("0.0", CultureInfo.CurrentCulture)); }

        public void ShowPage(int i)
        {
            Page = Math.Max(0, Math.Min(3, i));
            if (resetButton != null) { resetButton.Text = L.T(ResetKeys[Page]); resetButton.Invalidate(); }
            for (int k = 0; k < 4; k++)
            {
                pages[k].Visible = k == Page;
                tabs[k].Primary = k == Page;
                tabs[k].Invalidate();
            }
            if (Page == 1) UpdateDragNotes();
            if (Page == 2) UpdateTaken();
        }

        void Separator(Control parent, int y) { parent.Controls.Add(new SeparatorLine { Location = new Point(16, y), Width = W - 32 }); }

        Label Header(string text, int x, int y) { return new Label { Text = text, Location = new Point(x, y), AutoSize = true, Font = bold }; }

        static Label SubLabel(string text, int x, int y) { return new Label { Text = text, Location = new Point(x, y), AutoSize = true, UseMnemonic = false }; }

        // Erklärtext neben einer Auswahl (Höhe nach Text); Rückgabe: y unter dem Text
        int AddHintAt(Control parent, string text, int x, int y, int width)
        {
            int h = Dpi.Logical(TextRenderer.MeasureText(text, Font, new Size(Dpi.S(width), 0), TextFormatFlags.WordBreak).Height);
            parent.Controls.Add(new Label { Text = text, Tag = "dim", AutoSize = false, UseMnemonic = false, Location = new Point(x, y), Size = new Size(width, h + 4) });
            return y + h + 4;
        }

        // Erklärtext in gedämpfter Farbe über die volle Breite; Rückgabe: y unter dem Text
        int AddHint(Control parent, string text, int y) { return AddHintAt(parent, text, 16, y, W - 32); }
    }

    // Standbild eines Fensters als oberste Ebene an seiner Stelle – während des animierten Desktop-Wechsels beim
    // „verschieben und wechseln“, damit das Fenster stehen zu bleiben scheint, während die Desktops darunter gleiten
    // (Windows animiert auch angeheftete Fenster mit, Andi 29.12.)
    sealed class StillFrame : NativeWindow, IDisposable
    {
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out Native.RECT r, int size);

        public StillFrame()
        {
            var cp = new CreateParams();
            cp.Caption = Program.Name;
            cp.Style = unchecked((int)0x80000000);
            cp.ExStyle = 0x80000 | 0x20 | 0x80 | 0x8000000 | 0x8;   // LAYERED | TRANSPARENT | TOOLWINDOW | NOACTIVATE | TOPMOST
            CreateHandle(cp);
        }

        public bool ShowFor(IntPtr hwnd)
        {
            Native.RECT wr, fr;
            if (!Native.GetWindowRect(hwnd, out wr)) return false;
            if (DwmGetWindowAttribute(hwnd, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out fr, Marshal.SizeOf(typeof(Native.RECT))) != 0) fr = wr;
            int ww = wr.Right - wr.Left, wh = wr.Bottom - wr.Top, fw = fr.Right - fr.Left, fh = fr.Bottom - fr.Top;
            if (ww <= 0 || wh <= 0 || fw <= 0 || fh <= 0 || fw * (long)fh > 40000000L) return false;
            try
            {
                using (var full = new Bitmap(ww, wh, PixelFormat.Format32bppArgb))
                using (var shot = new Bitmap(fw, fh, PixelFormat.Format32bppArgb))
                {
                    bool ok;
                    using (var g = Graphics.FromImage(full))
                    {
                        IntPtr hdc = g.GetHdc();
                        try { ok = PrintWindow(hwnd, hdc, 2 /* PW_RENDERFULLCONTENT */); }
                        finally { g.ReleaseHdc(hdc); }
                    }
                    if (!ok) return false;
                    using (var g = Graphics.FromImage(shot))
                    {
                        g.Clear(Color.Transparent);
                        // Windows 11 rundet die Fensterecken – Standbild ebenso (sonst schwarze Ecken)
                        float rad = Theme.IsWin11 ? 8 * Dpi.F : 0;
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using (var tb = new TextureBrush(full, new Rectangle(fr.Left - wr.Left, fr.Top - wr.Top, fw, fh)))
                        using (var p = rad > 0 ? Palette.Round(new RectangleF(0, 0, fw, fh), rad) : null)
                        {
                            if (p != null) g.FillPath(tb, p); else g.FillRectangle(tb, 0, 0, fw, fh);
                        }
                    }
                    Native.PushLayered(Handle, shot, fr.Left, fr.Top, 255);
                }
                Native.ShowWindow(Handle, 4);
                return true;
            }
            catch (Exception) { return false; }
        }

        public void HideFrame() { Native.ShowWindow(Handle, 0); }

        public void Dispose() { DestroyHandle(); }
    }

    // =======================================================================
    // Verkleinern-Effekt beim Ziehen: Standbild des Fensters schrumpft und hängt am Mauszeiger,
    // das echte Fenster ist solange unsichtbar (Deckkraft 0). Die echte Größe lässt sich während des
    // Windows-Ziehens nicht ändern (das Ziehen setzt sie bei jeder Mausbewegung zurück).
    // Alle Aufrufe im Pro-Monitor-DPI-Kontext (echte Pixel).
    // =======================================================================
    sealed class DragGhost : NativeWindow, IDisposable
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hwnd, int index, int value);
        [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr hwnd, out uint key, out byte alpha, out uint flags);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint key, byte alpha, uint flags);
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Native.RECT r);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out Native.RECT r, int size);

        const int GWL_EXSTYLE = -20, WS_EX_LAYERED = 0x80000;
        const uint LWA_ALPHA = 0x2;

        IntPtr target;
        Bitmap snapshot;          // sichtbarer Fensterinhalt (ohne unsichtbare Ränder)
        float grabX, grabY;       // Griffpunkt relativ zur Fenstergröße (0…1)
        bool hidden, wasLayered, shown;
        uint oldKey, oldFlags;
        byte oldAlpha;
        float scale = 1f, targetScale = 1f, fromScale = 1f;
        DateTime animStart;
        Bitmap frame;
        float frameScale = -1f;
        const double AnimMs = 160;

        public DragGhost()
        {
            var cp = new CreateParams();
            cp.Caption = Program.Name;
            cp.Style = unchecked((int)0x80000000);
            cp.ExStyle = 0x80000 | 0x20 | 0x80 | 0x8000000 | 0x8;   // LAYERED | TRANSPARENT | TOOLWINDOW | NOACTIVATE | TOPMOST
            CreateHandle(cp);
        }

        public bool HasSnapshot { get { return snapshot != null; } }
        public bool Shown { get { return shown; } }

        // Standbild aufnehmen, solange das Fenster noch sichtbar ist
        public bool Capture(IntPtr hwnd)
        {
            Reset();
            target = hwnd;
            Native.RECT wr, fr;
            if (!GetWindowRect(hwnd, out wr)) return false;
            if (DwmGetWindowAttribute(hwnd, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out fr, Marshal.SizeOf(typeof(Native.RECT))) != 0) fr = wr;
            int ww = wr.Right - wr.Left, wh = wr.Bottom - wr.Top, fw = fr.Right - fr.Left, fh = fr.Bottom - fr.Top;
            if (ww <= 0 || wh <= 0 || fw <= 0 || fh <= 0 || fw * (long)fh > 40000000L) return false;
            try
            {
                using (var full = new Bitmap(ww, wh, PixelFormat.Format32bppArgb))
                {
                    bool ok;
                    using (var g = Graphics.FromImage(full))
                    {
                        IntPtr hdc = g.GetHdc();
                        try { ok = PrintWindow(hwnd, hdc, 2 /* PW_RENDERFULLCONTENT */); }
                        finally { g.ReleaseHdc(hdc); }
                    }
                    snapshot = new Bitmap(fw, fh, PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(snapshot))
                    {
                        if (ok) g.DrawImage(full, new Rectangle(0, 0, fw, fh), new Rectangle(fr.Left - wr.Left, fr.Top - wr.Top, fw, fh), GraphicsUnit.Pixel);
                        else g.CopyFromScreen(fr.Left, fr.Top, 0, 0, new Size(fw, fh));   // Ersatz: vom Bildschirm abgreifen
                    }
                }
            }
            catch (Exception) { Reset(); return false; }
            Native.POINT c;
            Native.GetCursorPos(out c);
            grabX = Math.Max(0f, Math.Min(1f, (c.X - fr.Left) / (float)fw));
            grabY = Math.Max(0f, Math.Min(1f, (c.Y - fr.Top) / (float)fh));
            return true;
        }

        // Verkleinern einblenden (echtes Fenster unsichtbar)
        public void Shrink()
        {
            if (snapshot == null || shown) return;
            if (!HideTarget()) return;
            IntPtr mon = Native.MonitorFromPoint(Cursor(), 2);
            float s = Dpi.ScaleOf(mon);
            float max = Settings.ShrinkPixels * s;
            float fit = Math.Min(1f, max / Math.Max(snapshot.Width, snapshot.Height));
            // einmal hochwertig auf das 1,4-Fache der Zielgröße verkleinern: die Animation rechnet dann nur noch mit
            // kleinen Bildern (vorher Bilder in voller Fenstergröße je Schritt – ruckelte und flackerte)
            if (fit < 0.7f)
            {
                float k = Math.Min(1f, fit * 1.4f);
                var small = new Bitmap(Math.Max(1, (int)Math.Round(snapshot.Width * k)), Math.Max(1, (int)Math.Round(snapshot.Height * k)), PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(snapshot, new Rectangle(0, 0, small.Width, small.Height));
                }
                snapshot.Dispose();
                snapshot = small;
                fit = Math.Min(1f, max / Math.Max(snapshot.Width, snapshot.Height));
            }
            targetScale = fit;
            fromScale = Math.Min(1f, fit * 1.4f);   // kurz von etwas größer auf Zielgröße, dazu einblenden
            scale = fromScale;
            animStart = DateTime.Now;
            shown = true;
            Update(false);
            Native.ShowWindow(Handle, 4);
            BringToFront();
        }

        // zurück zur normalen Größe (echtes Fenster wieder sichtbar)
        public void Unshrink()
        {
            if (!shown) return;
            Native.ShowWindow(Handle, 0);
            shown = false;
            ShowTarget();
        }

        public void BringToFront()
        {
            if (shown) Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0040);
        }

        static Native.POINT Cursor() { Native.POINT p; Native.GetCursorPos(out p); return p; }

        // jeden Takt: Animation fortschreiben und an den Mauszeiger hängen
        // overCard: über der Desktop-Auswahl halbdurchsichtig, damit die Kacheln darunter sichtbar bleiben
        public void Update(bool overCard)
        {
            if (!shown || snapshot == null) return;
            double t = Math.Min(1.0, (DateTime.Now - animStart).TotalMilliseconds / AnimMs);
            double ease = 1 - Math.Pow(1 - t, 3);
            scale = (float)(fromScale + (targetScale - fromScale) * ease);
            int w = Math.Max(1, (int)Math.Round(snapshot.Width * scale)), h = Math.Max(1, (int)Math.Round(snapshot.Height * scale));
            if (Math.Abs(frameScale - scale) > 0.001f || frame == null) Render(w, h);
            var c = Cursor();
            int pad = frame.Width - w;   // Schattenrand (rundum gleich)
            int x = c.X - (int)Math.Round(grabX * w) - pad / 2, y = c.Y - (int)Math.Round(grabY * h) - pad / 2;
            byte alpha = (byte)Math.Round((overCard ? 170 : 255) * Math.Min(1.0, t * 1.5));
            Native.PushLayered(Handle, frame, x, y, alpha);
        }

        void Render(int w, int h)
        {
            if (frame != null) frame.Dispose();
            frameScale = scale;
            int sh = (int)Math.Round(10 * Math.Max(0.4f, 1 - scale) * 1.5f);   // Schatten wächst beim Schrumpfen
            frame = new Bitmap(w + 2 * sh, h + 2 * sh, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(frame))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = scale < 0.6f ? InterpolationMode.HighQualityBicubic : InterpolationMode.Bilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float radius = Math.Max(4f, 8f * (1 - scale) + 4f);
                using (var b = new SolidBrush(Color.FromArgb(12, 0, 0, 0)))
                    for (int i = sh; i > 0; i -= 2)
                        using (var p = Palette.Round(new RectangleF(sh - i, sh - i + 2, w + 2 * i, h + 2 * i), radius + i))
                            g.FillPath(b, p);
                using (var p = Palette.Round(new RectangleF(sh, sh, w, h), radius))
                {
                    g.SetClip(p);
                    g.DrawImage(snapshot, new Rectangle(sh, sh, w, h));
                    g.ResetClip();
                    using (var pen = new Pen(Color.FromArgb(60, 128, 128, 128), 1f)) g.DrawPath(pen, p);
                }
            }
        }

        bool HideTarget()
        {
            if (hidden) return true;
            if (target == IntPtr.Zero || !Native.IsWindow(target)) return false;
            int ex = GetWindowLong(target, GWL_EXSTYLE);
            wasLayered = (ex & WS_EX_LAYERED) != 0;
            if (wasLayered)
            {
                // Fenster mit eigener Per-Pixel-Transparenz (UpdateLayeredWindow) nicht anfassen
                if (!GetLayeredWindowAttributes(target, out oldKey, out oldAlpha, out oldFlags) || oldFlags == 0) return false;
            }
            else if (SetWindowLong(target, GWL_EXSTYLE, ex | WS_EX_LAYERED) == 0 && (GetWindowLong(target, GWL_EXSTYLE) & WS_EX_LAYERED) == 0)
                return false;   // z. B. Programm mit Administratorrechten
            if (!SetLayeredWindowAttributes(target, 0, 0, LWA_ALPHA)) { ShowTarget(); return false; }
            hidden = true;
            return true;
        }

        void ShowTarget()
        {
            if (!hidden && target == IntPtr.Zero) return;
            if (target != IntPtr.Zero && Native.IsWindow(target))
            {
                if (wasLayered) SetLayeredWindowAttributes(target, oldKey, oldAlpha, oldFlags);
                else
                {
                    SetLayeredWindowAttributes(target, 0, 255, LWA_ALPHA);
                    SetWindowLong(target, GWL_EXSTYLE, GetWindowLong(target, GWL_EXSTYLE) & ~WS_EX_LAYERED);
                }
            }
            hidden = false;
        }

        // Ende: Effekt weg, echtes Fenster wieder sichtbar
        public void Reset()
        {
            if (shown) { Native.ShowWindow(Handle, 0); shown = false; }
            if (hidden) ShowTarget();
            target = IntPtr.Zero;
            if (snapshot != null) { snapshot.Dispose(); snapshot = null; }
            if (frame != null) { frame.Dispose(); frame = null; }
            frameScale = -1f;
        }

        // Effekt sofort weg, das echte Fenster bleibt aber unsichtbar – es wird erst nach dem Verschieben
        // wieder eingeblendet (RevealLater), damit es nicht kurz am alten Platz aufblitzt
        public IntPtr DetachHidden()
        {
            if (shown) { Native.ShowWindow(Handle, 0); shown = false; }
            IntPtr t = hidden ? target : IntPtr.Zero;
            if (snapshot != null) { snapshot.Dispose(); snapshot = null; }
            if (frame != null) { frame.Dispose(); frame = null; }
            frameScale = -1f;
            return t;
        }

        // nach DetachHidden: Fenster wieder einblenden
        public void Reveal()
        {
            if (hidden) ShowTarget();
            target = IntPtr.Zero;
        }

        public void Dispose()
        {
            Reset();
            DestroyHandle();
        }
    }

    // =======================================================================
    // Globale Tastenkürzel (Nachrichtenfenster)
    // =======================================================================
    sealed class HotkeyWindow : NativeWindow, IDisposable
    {
        readonly Action<int> onHotkey;
        readonly List<int> registered = new List<int>();
        const uint MOD_NOREPEAT = 0x4000;
        // Aktionen, deren Kürzel Windows abgelehnt hat (schon von einem anderen Programm belegt)
        public static readonly HashSet<string> Taken = new HashSet<string>();

        public HotkeyWindow(Action<int> callback)
        {
            onHotkey = callback;
            var cp = new CreateParams();
            cp.Parent = new IntPtr(-3);   // HWND_MESSAGE
            CreateHandle(cp);
        }

        // Liefert die Namen der Aktionen, deren Kürzel sich nicht anmelden ließen
        public List<string> Apply(bool enabled)
        {
            foreach (int id in registered) Native.UnregisterHotKey(Handle, id);
            registered.Clear();
            Taken.Clear();
            var failed = new List<string>();
            if (!enabled) return failed;
            foreach (var a in Hotkeys.Actions)
            {
                if (a.Stay && !Settings.KeysExpert) continue;   // einfacher Modus: nur eine Spalte
                uint mods, vk;
                Hotkeys.Get(a, out mods, out vk);
                if (vk == 0) continue;
                // Hotkeys.Win/Alt/Ctrl/Shift entsprechen MOD_WIN/ALT/CONTROL/SHIFT
                if (Native.RegisterHotKey(Handle, a.Code, mods | MOD_NOREPEAT, vk)) registered.Add(a.Code);
                else { Taken.Add(a.Id); failed.Add(ArrowText.Plain(Hotkeys.Text(mods, vk))); }
            }
            return failed;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312) onHotkey(m.WParam.ToInt32());   // WM_HOTKEY
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            foreach (int id in registered) Native.UnregisterHotKey(Handle, id);
            registered.Clear();
            DestroyHandle();
        }
    }

    // =======================================================================
    // Tray-Anwendung: Ziehen beobachten, Auswahl zeigen, Fenster werfen, Desktop-Wechsel anzeigen
    // =======================================================================
    sealed class TrayApp : ApplicationContext
    {
        const uint EVENT_SYSTEM_MOVESIZESTART = 0x000A, EVENT_SYSTEM_MOVESIZEEND = 0x000B;

        readonly NotifyIcon tray;
        ContextMenuStrip menu;
        readonly PickerOverlay overlay;
        readonly DragGhost ghost;
        readonly StatusCard card = new StatusCard();
        readonly SwitchBanner banner = new SwitchBanner();
        StillFrame still;
        readonly HotkeyWindow hotkeys;
        readonly Native.WinEventProc hookProc;   // Feld, damit der GC den Delegaten nicht einsammelt
        readonly IntPtr hook;
        readonly WinTimer poll, watch, previewTimer;
        SettingsForm settings;
        AboutForm about;

        // Zustand während des Ziehens
        IntPtr dragHwnd;
        Native.WINDOWPLACEMENT dragPlacement;
        bool havePlacement, cancelled;
        int mouseUpTicks, mode, zTicks;
        bool escSuppress;      // nach Esc erst wieder nach Loslassen aller Tasten
        bool autoSuppress;     // „immer beim Ziehen“: nach Esc für diesen Zug keine Auswahl mehr
        // „umschalten“: Griff vom ersten Drücken bis alles losgelassen ist (Strg → Strg + Alt wechselt die Art)
        bool chordActive, chordChanged, chordStartShown;
        int chordUnion;
        // „immer beim Ziehen“: wird das Fenster bewegt (1) oder in der Größe geändert (2)? 0 = noch unklar
        int moveKind;
        Native.RECT dragStartRect;
        Native.POINT dragStartCursor;
        int releasedAt;        // seit wann keine passende Kombination mehr gedrückt ist (0 = gedrückt)

        // Desktop-Wechsel erkennen (eigene, dauerhafte Sitzung; bei Fehlern neu verbinden)
        VDSession watchSession;
        Guid lastDesktop = Guid.Empty;
        int watchRetryAt;

        ToolStripMenuItem miHotkeys, miMessages, miBanner, miFollowDrag, miFollowKeys;
        NoteMenuItem miDragFollow, miDragStay, miKeyRight, miKeyLeft, miKeyRightStay, miKeyLeftStay;
        HeaderMenuItem miDragHead, miKeysHead;   // rechts „Expertenmodus“, falls aktiv
        NoteMenuItem[] miTrigger;
        DesktopPanel panel;
        DateTime panelClosed = DateTime.MinValue;

        public TrayApp()
        {
            Settings.Migrate();
            L.Init();
            Palette.Refresh();
            ToolStripManager.Renderer = new ModernRenderer();

            IntPtr old = Dpi.EnterPerMonitor();
            try { overlay = new PickerOverlay(); ghost = new DragGhost(); still = new StillFrame(); }
            finally { Dpi.Leave(old); }

            menu = BuildMenu();
            tray = new NotifyIcon();
            tray.Text = Program.ShortName;
            tray.Icon = IconArt.Tray();
            tray.ContextMenuStrip = menu;
            tray.MouseClick += OnTrayClick;
            tray.Visible = true;

            hookProc = OnWinEvent;
            hook = Native.SetWinEventHook(EVENT_SYSTEM_MOVESIZESTART, EVENT_SYSTEM_MOVESIZEEND, IntPtr.Zero, hookProc, 0, 0, 0x0002);   // OUTOFCONTEXT | SKIPOWNPROCESS

            poll = new WinTimer { Interval = 15 };
            poll.Tick += OnPoll;
            watch = new WinTimer { Interval = 120 };
            watch.Tick += OnWatch;
            watch.Start();
            previewTimer = new WinTimer { Interval = 2500 };
            previewTimer.Tick += (s, e) => { previewTimer.Stop(); if (dragHwnd == IntPtr.Zero) overlay.HideOverlay(); };

            // Leiste beim Desktop-Wechsel: Klick auf einen Desktop wechselt dorthin (Andi 29.12.2026)
            banner.DesktopClicked += SwitchFromPanel;

            hotkeys = new HotkeyWindow(OnHotkey);
            ApplyHotkeys(true);
            // während ein Tastenkürzel-Feld aufnimmt, eigene Kürzel abmelden – sonst kämen sie dort nicht an
            HotkeyBox.RecordingChanged += OnRecordingChanged;

            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            if (!Settings.FirstRunDone)
            {
                Settings.FirstRunDone = true;
                // Voreinstellung: mit Windows starten (Andi, 25.12.2026) – außer der Installer hat schon entschieden
                // (Option „Mit Windows starten“, Merker AutostartByInstaller; Andi 28.12.2026, wie beim AV Tray Controller)
                if (Settings.Get("AutostartByInstaller", null) == null) Settings.Autostart = true;
                card.ShowMessage(L.T("msg.running"), L.T("msg.running.sub", DragCombo.Text(Settings.DragFollow)), Palette.AppColor, Glyph.Desktops);
            }
        }

        // ---------- Schnellmenü (Aufbau wie das kompakte Menü im AV Tray Controller) ----------

        // Andi 26.12.: nur echte Schnelleinstellungen – Art der Desktop-Auswahl (wie in den Einstellungen benannt),
        // „danach zum Ziel-Desktop wechseln“, Tastenkürzel an/aus mit → / ←, Meldungen. Alles andere über die Einstellungen.
        ContextMenuStrip BuildMenu()
        {
            var m = new ContextMenuStrip();
            miTrigger = new NoteMenuItem[Settings.PickerTriggers.Length];
            for (int i = 0; i < miTrigger.Length; i++)
            {
                string t = Settings.PickerTriggers[i];
                // „Immer beim Ziehen“ im Menü ohne „(ohne Taste)“ – das steht rechts in der Tasten-Spalte (Andi 26.12.)
                string label = t == Settings.TriggerAuto ? L.T("menu.trigger.auto") : L.T("settings.picker.trigger." + t);
                miTrigger[i] = new NoteMenuItem(label, "") { Tag = ModernRenderer.ChoiceTag };
                miTrigger[i].Click += (s, e) => { Settings.PickerTrigger = t; RefreshMenu(); if (menu != null) menu.Invalidate(true); };
            }
            // Expertenmodus: beide Kombinationen als Hinweis (nur Anzeige)
            // ohne Pfeil: hier ist es keine Richtung, die Einrückung zeigt die Legende
            miDragFollow = new NoteMenuItem(L.T("menu.info.switch"), "") { Info = true };
            miDragStay = new NoteMenuItem(L.T("menu.info.stay"), "") { Info = true };
            miFollowDrag = MakeSwitch(L.T("menu.followDrag"), () => { Settings.FollowDrag = !Settings.FollowDrag; });
            miHotkeys = MakeSwitch(L.T("menu.hotkeys"), () => { Settings.HotkeysEnabled = !Settings.HotkeysEnabled; ApplyHotkeys(true); });
            miKeyRight = new NoteMenuItem(Hotkeys.ById("right").Label, "");
            miKeyLeft = new NoteMenuItem(Hotkeys.ById("left").Label, "");
            miKeyRightStay = new NoteMenuItem(Hotkeys.ById("right").Label, "");
            miKeyLeftStay = new NoteMenuItem(Hotkeys.ById("left").Label, "");
            foreach (var k in new[] { miKeyRight, miKeyLeft, miKeyRightStay, miKeyLeftStay }) k.Info = true;   // nur Anzeige
            // Expertenmodus nur als Hinweis rechts in der Überschrift – umschalten nur in den Einstellungen (Andi 27.12.)
            miDragHead = new HeaderMenuItem(L.T("menu.drag"), null);
            miKeysHead = new HeaderMenuItem(L.T("menu.keys"), null);
            miFollowKeys = MakeSwitch(L.T("menu.followKeys"), () => { Settings.FollowKeys = !Settings.FollowKeys; });
            miMessages = MakeSwitch(L.T("menu.messages"), () => { Settings.Messages = !Settings.Messages; });
            miBanner = MakeSwitch(L.T("menu.banner"), () => { Settings.SwitchBanner = !Settings.SwitchBanner; });
            var settingsItem = new ToolStripMenuItem(L.T("menu.settings"), null, (s, e) => ShowSettings(0));
            var quitItem = new ToolStripMenuItem(L.T("menu.quit"), null, (s, e) => Quit());

            m.Items.Add(miDragHead);
            m.Items.AddRange(miTrigger);
            m.Items.AddRange(new ToolStripItem[]
            {
                // einfacher Modus: Schalter „danach wechseln“; Expertenmodus: stattdessen die Tasten als Legende
                miFollowDrag, miDragFollow, miDragStay, new ToolStripSeparator(),
                miKeysHead,
                miHotkeys, miKeyRight, miKeyLeft, miKeyRightStay, miKeyLeftStay, miFollowKeys,
                new ToolStripSeparator(),
                new HeaderMenuItem(L.T("menu.messagesHeader"), null),
                miMessages, miBanner, new ToolStripSeparator(),
                settingsItem, quitItem
            });
            Theme.StyleDropDown(m);

            // wie im AV Tray Controller: mit 12 px Abstand innerhalb des Arbeitsbereichs öffnen – über bzw. neben der
            // Taskleiste und weg vom Bildschirmrand; waagerecht bleibt das Menü an der Maus (Andi, 25.12.2026)
            // Ändert ein Klick die Zeilenzahl (Expertenmodus, Art), bleibt das Menü an der Taskleiste: die Kante zur
            // Taskleiste hin bleibt stehen, nur die andere wandert (Andi 26.12.: schwebte sonst im Nirgendwo)
            int anchorY = 0;
            bool anchorBottom = true;
            m.Opened += (s, e) =>
            {
                var area = Screen.FromPoint(Cursor.Position).WorkingArea;
                int gap = Dpi.S(12);
                int x = Math.Max(area.Left + gap, Math.Min(m.Left, area.Right - m.Width - gap));
                int y = Math.Max(area.Top + gap, Math.Min(m.Top, area.Bottom - m.Height - gap));
                // Taskleiste unten bzw. oben: fest 12 px daneben. Windows legt die Lage beim ersten Öffnen noch mit der
                // alten Höhe fest (vor dem Ausblenden von Zeilen) – sonst schwebte das Menü dann zu hoch (Andi 26.12.)
                var cur = Cursor.Position;
                if (cur.Y >= area.Bottom) y = area.Bottom - m.Height - gap;
                else if (cur.Y < area.Top) y = area.Top + gap;
                if (x != m.Left || y != m.Top) m.Location = new Point(x, y);
                anchorBottom = cur.Y > area.Top + area.Height / 2;
                anchorY = anchorBottom ? m.Bottom : m.Top;
            };
            m.SizeChanged += (s, e) =>
            {
                if (!m.Visible || anchorY == 0) return;
                int y = anchorBottom ? anchorY - m.Height : anchorY;
                if (y != m.Top) m.Location = new Point(m.Left, y);
            };
            m.Closed += (s, e) => anchorY = 0;
            // Klick auf einen Schalter: Menü bleibt offen, erst ein Klick woanders schließt es
            bool keepOpen = false;
            m.ItemClicked += (s, e) => keepOpen = ModernRenderer.SwitchTag.Equals(e.ClickedItem.Tag) || ModernRenderer.ChoiceTag.Equals(e.ClickedItem.Tag);
            m.Closing += (s, e) =>
            {
                if (keepOpen && e.CloseReason == ToolStripDropDownCloseReason.ItemClicked) e.Cancel = true;
                keepOpen = false;
            };
            m.Opening += (s, e) => { Palette.Refresh(); RefreshMenu(); };
            return m;
        }

        ToolStripMenuItem MakeSwitch(string text, Action toggle)
        {
            return new ToolStripMenuItem(text, null, (s, e) =>
            {
                toggle();
                RefreshMenu();
                if (menu != null) menu.Invalidate(true);
            })
            {
                Tag = ModernRenderer.SwitchTag,
                ShortcutKeyDisplayString = ModernRenderer.SwitchSpace,
                ShowShortcutKeys = true
            };
        }

        // grauer Zusatz rechts (Tastenname); Platz über Geviert-Leerzeichen in der Tastenkürzel-Spalte reservieren
        static void SetNote(ToolStripMenuItem item, string note)
        {
            var ni = item as NoteMenuItem;
            var hi = item as HeaderMenuItem;
            if (ni != null) ni.Note = note;
            if (hi != null) hi.Note = note;
            int em = Math.Max(1, TextRenderer.MeasureText(" ", Theme.MenuFont).Width);
            int n = Math.Max(4, (ArrowText.Has(note) ? ArrowText.Width(note, Theme.MenuFont) : TextRenderer.MeasureText(note, Theme.MenuFont).Width) / em + 2);
            item.ShortcutKeyDisplayString = new string(' ', n);
            item.ShowShortcutKeys = true;
        }

        void RefreshMenu()
        {
            bool dragExpert = Settings.DragExpert, auto = Settings.PickerTrigger == Settings.TriggerAuto;
            // Taste, mit der die Auswahl erscheint – nur im einfachen Modus an den Arten; fortgeschritten stehen beide
            // Kombinationen darunter mit ihrer Bedeutung („zum Ziel-Desktop wechseln“ / „hier bleiben“)
            string keys = dragExpert ? "" : DragCombo.Text(Settings.DragFollow);
            for (int i = 0; i < miTrigger.Length; i++)
            {
                string t = Settings.PickerTriggers[i];
                miTrigger[i].Checked = t == Settings.PickerTrigger;
                SetNote(miTrigger[i], t == Settings.TriggerAuto ? L.T("menu.noKey") : keys);
            }
            SetNote(miDragHead, dragExpert ? L.T("menu.expert") : "");
            // einfacher Modus: Schalter; fortgeschritten: die beiden Arten mit ihrer Taste
            // (bei „immer beim Ziehen“ ist „wechseln“ ohne Taste – nur „hier bleiben“ hat eine)
            miFollowDrag.Available = !dragExpert;
            miFollowDrag.Checked = Settings.FollowDrag;
            SetNote(miDragFollow, DragCombo.Text(Settings.DragFollow));
            SetNote(miDragStay, DragCombo.Text(Settings.DragStay));
            miDragFollow.Available = dragExpert;
            // „immer beim Ziehen“: Wechseln ist die Grundart ohne Taste
            if (auto) SetNote(miDragFollow, L.T("menu.noKey"));
            miDragStay.Available = dragExpert;
            // Tastenkürzel: nur → und ← (mit der Kombination für „wechseln“ bzw. die einfache), nur wenn an
            bool hk = Settings.HotkeysEnabled;
            miHotkeys.Checked = hk;
            bool keysExpert = Settings.KeysExpert;
            SetNote(miKeyRight, KeyNote("right"));
            SetNote(miKeyLeft, KeyNote("left"));
            SetNote(miKeyRightStay, KeyNote("right.stay"));
            SetNote(miKeyLeftStay, KeyNote("left.stay"));
            miKeyRight.Available = miKeyLeft.Available = hk;
            miKeyRightStay.Available = miKeyLeftStay.Available = hk && keysExpert;
            // Bedeutung in der Zeile selbst: einfach „→ Nach rechts“, Expertenmodus „→ wechseln“ / „→ hier bleiben“
            const string R = "\u25BA ", Lft = "\u25C4 ";
            miKeyRight.Text = R + (keysExpert ? L.T("menu.info.switch") : Hotkeys.ById("right").Label);
            miKeyLeft.Text = Lft + (keysExpert ? L.T("menu.info.switch") : Hotkeys.ById("left").Label);
            miKeyRightStay.Text = R + L.T("menu.info.stay");
            miKeyLeftStay.Text = Lft + L.T("menu.info.stay");
            SetNote(miKeysHead, keysExpert ? L.T("menu.expert") : "");
            miFollowKeys.Available = hk && !keysExpert;
            miFollowKeys.Checked = Settings.FollowKeys;
            miMessages.Checked = Settings.Messages;
            miBanner.Checked = Settings.SwitchBanner;
        }

        static string KeyNote(string id)
        {
            uint m, k;
            Hotkeys.Get(Hotkeys.ById(id), out m, out k);
            return k == 0 ? L.T("settings.drag.off") : Hotkeys.Text(m, k);
        }

        void OnTrayClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            // Linksklick: Desktop-Panel (Andi 26.12.); Rechtsklick: Menü. Klick aufs Symbol bei offenem Panel schließt es
            // (das Panel schließt sich beim Klick schon selbst – kurz danach nicht gleich wieder öffnen)
            if ((DateTime.Now - panelClosed).TotalMilliseconds < 400) return;
            if (panel != null && !panel.IsDisposed) { panel.Close(); return; }
            List<DesktopInfo> list;
            int current;
            try { using (var s = VDSession.Open()) list = s.GetDesktops(out current); }
            catch (Exception ex) { Warn(L.T("msg.moveFailed"), ex.Message); return; }
            panel = new DesktopPanel(list, current, SwitchFromPanel, RemoveFromPanel, AddFromPanel, () => ShowSettings(0));
            panel.FormClosed += (s2, e2) => { panelClosed = DateTime.Now; var p = panel; panel = null; if (p != null) p.Dispose(); };
            panel.ShowNear(Cursor.Position);
        }

        // Panel: Kachel angeklickt (index) bzw. „+“ (-1 = neuen Desktop anlegen und hinwechseln)
        void SwitchFromPanel(int index)
        {
            try
            {
                int current;
                using (var s = VDSession.Open())
                {
                    if (index < 0) index = s.CreateDesktop();
                    s.GetDesktops(out current);
                    if (!Settings.AnimatedSwitch || current < 0) s.SwitchTo(index);
                }
                if (Settings.AnimatedSwitch && current >= 0) SwitchAnimated(current, index, null);
            }
            catch (Exception ex) { Warn(L.T("vd.switch"), ex.Message); }
        }

        // ---------- Desktop-Wechsel mit Animation ----------
        // Windows gleitet nur beim eigenen Tastenkürzel Strg + Win + Pfeil. Das wird hier nachgespielt: Strg und Win halten,
        // Pfeil so oft wie Desktops dazwischen (Pause je Schritt für die Animation), dann loslassen. Startet sofort; nur wenn
        // Umschalt oder Alt gehalten werden, bis 0,6 s warten – sonst ergäbe z. B. Umschalt + Win + Pfeil einen anderen
        // Windows-Befehl (Fenster auf anderen Bildschirm); hält er länger, sofort ohne Animation wechseln.
        // after: danach (z. B. Fenster nach vorn holen)
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        WinTimer switchTimer;

        static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

        // Tastatur-Mitleser nur während des animierten Wechsels: merkt, ob der Benutzer die als losgelassen gemeldeten
        // Umschalt-/Alt-Tasten wirklich loslässt. Hält er sie danach noch, werden sie Windows wieder als gedrückt gemeldet –
        // sonst erkannte Windows bei weiter gehaltenem Strg + Umschalt das nächste → nicht (Andi 29.12.)
        [StructLayout(LayoutKind.Sequential)] struct KBDLL { public uint vk, scan, flags, time; public IntPtr extra; }
        delegate IntPtr LLProc(int code, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, LLProc proc, IntPtr hMod, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string name);
        IntPtr kbHook;
        LLProc kbProc;
        readonly HashSet<uint> physHeld = new HashSet<uint>();   // vom Benutzer weiter gehaltene, von W2D „losgelassene“ Tasten

        void WatchPhysical(IEnumerable<uint> keys)
        {
            physHeld.Clear();
            foreach (var k in keys) physHeld.Add(k);
            if (physHeld.Count == 0 || kbHook != IntPtr.Zero) return;
            kbProc = (code, wParam, lParam) =>
            {
                if (code >= 0)
                {
                    var k = (KBDLL)Marshal.PtrToStructure(lParam, typeof(KBDLL));
                    bool injected = (k.flags & 0x10) != 0, up = (k.flags & 0x80) != 0;
                    if (!injected && up) physHeld.Remove(k.vk);
                }
                return CallNextHookEx(kbHook, code, wParam, lParam);
            };
            kbHook = SetWindowsHookEx(13 /* WH_KEYBOARD_LL */, kbProc, GetModuleHandle(null), 0);
        }

        void EndWatchPhysical()
        {
            if (kbHook != IntPtr.Zero) { UnhookWindowsHookEx(kbHook); kbHook = IntPtr.Zero; }
            foreach (var vk in physHeld) keybd_event((byte)vk, 0, vk == 0xA5 ? 0x1u : 0u, UIntPtr.Zero);   // wieder gedrückt melden
            physHeld.Clear();
        }

        // stören beim Nachspielen: Umschalt und Alt (Strg und Win gehören selbst zum Kürzel Strg + Win + Pfeil)
        static bool BlockingModifierDown() { return Down(0x10) || Down(0x12); }

        // „Verschieben und wechseln“ ohne Flackern: Fenster für den Wechsel an alle Desktops anheften (bleibt sichtbar, mit
        // Animation gleiten die Desktops dahinter durch), danach lösen und auf dem Ziel-Desktop ablegen, nach vorn holen.
        // Klappt das Anheften nicht, wie bisher: erst verschieben, dann wechseln.
        void FollowMove(IntPtr hwnd, int from, int to)
        {
            bool anim = Settings.AnimatedSwitch && from >= 0;
            bool pinnedByUs = false;
            try { using (var s = VDSession.Open()) pinnedByUs = s.PinWindow(hwnd); }
            catch (Exception) { pinnedByUs = false; }
            Action finish = () =>
            {
                try
                {
                    using (var s = VDSession.Open())
                    {
                        if (pinnedByUs) s.UnpinWindow(hwnd);
                        s.MoveWindow(hwnd, to, false);   // jetzt der aktuelle Desktop – Fenster bleibt sichtbar
                    }
                }
                catch (Exception ex) { Warn(L.T("msg.moveFailed"), ex.Message); }
                if (still != null) still.HideFrame();
                if (anim) FocusAfterSwitch(hwnd); else Native.SetForegroundWindow(hwnd);
            };
            if (!pinnedByUs)
            {
                // Ausweichweg (z. B. schon angeheftet oder Schnittstelle fehlt): verschieben, dann wechseln
                try { using (var s = VDSession.Open()) s.MoveWindow(hwnd, to, !anim); }
                catch (Exception ex) { Warn(L.T("msg.moveFailed"), ex.Message); return; }
                if (anim) SwitchAnimated(from, to, () => FocusAfterSwitch(hwnd));
                else Native.SetForegroundWindow(hwnd);
                return;
            }
            if (anim)
            {
                // Standbild des Fensters obenauf, solange die Desktops gleiten
                IntPtr old = Dpi.EnterPerMonitor();
                try { if (still != null) still.ShowFor(hwnd); }
                finally { Dpi.Leave(old); }
                SwitchAnimated(from, to, finish);
            }
            else
            {
                try { using (var s = VDSession.Open()) s.SwitchTo(to); }
                catch (Exception ex) { Warn(L.T("vd.switch"), ex.Message); }
                finish();
            }
        }

        // nach dem animierten Wechsel: Fenster nach vorn – bis zu dreimal (Windows aktiviert nach dem Gleiten selbst noch ein
        // Fenster, und das Loslassen der Kürzel kann den ersten Versuch zunichtemachen)
        void FocusAfterSwitch(IntPtr hwnd)
        {
            int tries = 0;
            var t = new WinTimer { Interval = 150 };
            t.Tick += (s, e) =>
            {
                tries++;
                if (ForceForeground(hwnd) && tries >= 2 || tries >= 4) { t.Stop(); t.Dispose(); }
            };
            ForceForeground(hwnd);
            t.Start();
        }

        void SwitchAnimated(int from, int to, Action after)
        {
            if (switchTimer != null) { switchTimer.Stop(); switchTimer.Dispose(); switchTimer = null; }
            int steps = Math.Abs(to - from);
            if (steps == 0) { if (after != null) after(); return; }
            byte arrow = (byte)(to > from ? 0x27 : 0x25);
            const uint EXT = 0x1, UP = 0x2;
            int waited = 0, done = 0;
            bool started = false, ctrlOurs = false, winOurs = false;
            var t = new WinTimer { Interval = 15 };
            switchTimer = t;
            // Strg und Win sicher gedrückt halten: was der Benutzer nicht (mehr) hält, drückt W2D selbst – sonst würde aus einem
            // späteren Schritt z. B. Win + Pfeil (Fenster andocken), wenn er Strg mittendrin loslässt
            Action ensureHeld = () =>
            {
                if (!ctrlOurs && !Down(0x11)) { keybd_event(0xA2, 0, 0, UIntPtr.Zero); ctrlOurs = true; }
                if (!winOurs && !Down(0x5B) && !Down(0x5C)) { keybd_event(0x5B, 0, EXT, UIntPtr.Zero); winOurs = true; }
            };
            t.Tick += (s, e) =>
            {
                if (!started)
                {
                    // Ein Schritt (Tastenkürzel ← / →, Andi 29.12.: „onkeydown“): gehaltenes Umschalt/Alt gegenüber Windows als
                    // losgelassen melden und sofort gleiten. Sicher, weil der Schritt nach ~50 ms fertig ist – lange bevor die
                    // gehaltene Pfeiltaste von selbst wiederholt (ab ~250 ms); Umschalt/Alt selbst wiederholen nicht (nur die
                    // zuletzt gedrückte Taste wiederholt)
                    if (BlockingModifierDown() && steps == 1)
                    {
                        var held = new List<uint>();
                        foreach (uint vk in new uint[] { 0xA0, 0xA1, 0xA4, 0xA5 }) if (Down((int)vk)) held.Add(vk);
                        WatchPhysical(held);
                        foreach (var vk in held) keybd_event((byte)vk, 0, (vk == 0xA5 ? EXT : 0) | UP, UIntPtr.Zero);
                    }
                    if (BlockingModifierDown())
                    {
                        waited += t.Interval;
                        if (waited < 600) return;
                        // Umschalt/Alt bleiben gehalten – ohne Animation sofort wechseln (Andi 29.12.: sonst ging der Wechsel verloren)
                        t.Stop(); t.Dispose();
                        if (switchTimer == t) switchTimer = null;
                        try { using (var vd = VDSession.Open()) vd.SwitchTo(to); }
                        catch (Exception ex) { Warn(L.T("vd.switch"), ex.Message); }
                        if (after != null) after();   // immer – z. B. löst es ein angeheftetes Fenster wieder
                        return;
                    }
                    // sofort los (Andi 29.12.: wie ohne Animation) – gehaltenes Strg/Win wird mitbenutzt
                    hotkeys.Apply(false);                         // eigene Kürzel kurz abmelden (falls auf Strg + Win + Pfeil gelegt)
                    started = true;
                }
                if (done < steps)
                {
                    ensureHeld();
                    keybd_event(arrow, 0, EXT, UIntPtr.Zero);
                    keybd_event(arrow, 0, EXT | UP, UIntPtr.Zero);
                    done++;
                    t.Interval = done < steps ? 260 : 60;          // Zeit für die Animation zwischen den Schritten
                    return;
                }
                // nur loslassen, was W2D selbst gedrückt hat; noch gehaltenes Umschalt/Alt wieder als gedrückt melden
                if (winOurs) keybd_event(0x5B, 0, EXT | UP, UIntPtr.Zero);
                if (ctrlOurs) keybd_event(0xA2, 0, UP, UIntPtr.Zero);
                EndWatchPhysical();
                ApplyHotkeys(false);
                t.Stop(); t.Dispose();
                if (switchTimer == t) switchTimer = null;
                if (after != null)
                {
                    // nach der letzten Animation nach vorn holen
                    var a = new WinTimer { Interval = 320 };
                    a.Tick += (s2, e2) => { a.Stop(); a.Dispose(); after(); };
                    a.Start();
                }
            };
            t.Start();
        }

        // Panel: „+“ – neuen Desktop anlegen, auf dem aktuellen bleiben, Panel mit der neuen Liste offen lassen
        void AddFromPanel()
        {
            try
            {
                List<DesktopInfo> list;
                int current;
                using (var s = VDSession.Open())
                {
                    s.CreateDesktop();
                    list = s.GetDesktops(out current);
                }
                if (panel != null && !panel.IsDisposed) panel.Reload(list, current);
            }
            catch (Exception ex) { Warn(L.T("vd.create"), ex.Message); }
        }

        // Panel: Rechtsklick auf eine Kachel – Desktop schließen, Panel mit der neuen Liste offen lassen
        void RemoveFromPanel(int index)
        {
            try
            {
                List<DesktopInfo> list;
                int current;
                using (var s = VDSession.Open())
                {
                    s.RemoveDesktop(index);
                    list = s.GetDesktops(out current);
                }
                if (panel != null && !panel.IsDisposed) panel.Reload(list, current);
            }
            catch (Exception ex) { Warn(L.T("vd.remove"), ex.Message); }
        }

        // ---------- Fenster ----------

        public void ShowSettings(int page)
        {
            if (settings != null && !settings.IsDisposed) { settings.ShowPage(page); settings.Activate(); return; }
            settings = new SettingsForm(this, page);
            settings.FormClosed += (s, e) => { var f = settings; settings = null; if (f != null) f.Dispose(); };
            settings.Show();
            settings.Activate();
        }

        public void ShowAbout(IWin32Window owner)
        {
            if (about != null && !about.IsDisposed) { about.Activate(); return; }
            if (owner != null)
            {
                // aus den Einstellungen: als Dialog über dem Fenster
                using (var f = new AboutForm(DetectVariant())) f.ShowDialog(owner);
                return;
            }
            about = new AboutForm(DetectVariant());
            about.FormClosed += (s, e) => { var f = about; about = null; if (f != null) f.Dispose(); };
            about.Show();
            about.Activate();
        }

        static string DetectVariant()
        {
            try { using (var s = VDSession.Open()) return s.VariantName; }
            catch (Exception) { return L.T("about.notDetected"); }
        }

        // Sprache gewechselt: Menü neu aufbauen, Einstellungen auf derselben Seite neu öffnen
        public void LanguageChanged()
        {
            L.Load(L.Setting);
            var oldMenu = menu;
            menu = BuildMenu();
            tray.ContextMenuStrip = menu;
            if (oldMenu != null) oldMenu.Dispose();
            ReopenSettings();
        }

        // Einstellungen an derselben Stelle und auf derselben Seite neu aufbauen (zeigt neue Werte überall an)
        void ReopenSettings()
        {
            if (settings == null || settings.IsDisposed) return;
            int page = settings.Page;
            var pos = settings.Location;
            settings.Close();
            ShowSettings(page);
            if (settings != null) settings.Location = pos;
        }

        // Werte eines Reiters auf die Voreinstellung zurück (gespeicherte Werte entfernen). Sprache und Autostart bleiben.
        public void ResetPage(int page)
        {
            string[] names;
            switch (page)
            {
                case 0: names = new[] { "ThemeMode", "IconLook", "IconEffect", "Color", "ColorCustom", "TrayNumber", "TrayNumberStyle", "AnimatedSwitch" }; break;   // eigene Farbe wieder neutral („+“)
                case 1: names = new[] { "DragFollow", "DragStay", "DragExpert", "FollowDrag", "PickerTrigger", "PickerSize", "PickerPosition", "PickerAtMouse", "PickerDistance", "ShrinkMode", "ShrinkSize", "ShowNewTile" }; break;
                case 2:
                    var list = new List<string> { "Hotkeys", "KeysExpert", "FollowKeys", "KeysKeepFocus" };
                    foreach (var a in Hotkeys.Actions) list.Add("HK." + a.Id);
                    names = list.ToArray();
                    break;
                default: names = new[] { "Messages", "MessagePosition", "MessageSize", "MessageSize2", "MessageDuration",
                                         "SwitchBanner", "SwitchBannerPosition", "SwitchBannerSize", "SwitchBannerDuration", "SwitchBannerName", "SwitchBannerAll" }; break;
            }
            foreach (var n in names) Settings.Put(n, null);
            Palette.Refresh();
            foreach (Form f in Application.OpenForms)
            {
                var mf = f as ModernForm;
                if (mf != null) mf.ApplyTheme();
            }
            RefreshTrayIcon();
            ApplyHotkeys(false);
            ReopenSettings();
        }

        // aktueller Desktop (0-basiert, -1 = unbekannt) – für die Nummer im Tray-Symbol und den Tooltip
        int currentDesktop = -1, desktopCount, countTicks;
        bool countChanged;
        string currentDesktopName;

        public void RefreshTrayIcon()
        {
            var oldIcon = tray.Icon;
            bool showNumber = Settings.TrayNumber && currentDesktop >= 0;
            tray.Icon = IconArt.Tray(showNumber ? currentDesktop + 1 : 0, showNumber && currentDesktop > 0, showNumber && currentDesktop < desktopCount - 1);
            string tip = currentDesktopName == null ? Program.ShortName : Program.ShortName + " – " + currentDesktopName;
            tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
            if (oldIcon != null) oldIcon.Dispose();
        }

        public List<string> ApplyHotkeys(bool report)
        {
            var failed = hotkeys.Apply(Settings.HotkeysEnabled);
            if (report && failed.Count > 0) Warn(L.T("msg.hotkeysTaken"), string.Join(", ", failed.ToArray()));
            return failed;
        }

        void OnRecordingChanged(bool recording)
        {
            if (recording) hotkeys.Apply(false);
            else ApplyHotkeys(false);
        }

        // ---------- Vorschau aus den Einstellungen ----------

        public void PreviewMessage()
        {
            card.ShowMessage(L.T("msg.moved", 2), null, Palette.AppColor, Glyph.Desktops);
        }

        public void PreviewBanner()
        {
            try
            {
                int current;
                List<DesktopInfo> list;
                using (var s = VDSession.Open()) list = s.GetDesktops(out current);
                banner.ShowDesktop(Math.Max(0, current), list);
            }
            catch (Exception)
            {
                banner.ShowDesktop(0, null);
            }
        }

        public void PreviewPicker()
        {
            if (dragHwnd != IntPtr.Zero) return;
            List<DesktopInfo> list;
            int current;
            try { using (var s = VDSession.Open()) list = s.GetDesktops(out current); }
            catch (Exception ex) { Warn(L.T("msg.noDesktops"), ex.Message); return; }
            IntPtr old = Dpi.EnterPerMonitor();
            try
            {
                Native.POINT p;
                Native.GetCursorPos(out p);
                overlay.ShowAt(p, list, current, Settings.ShowNewTile, DragCombo.ModeFollow);
                overlay.BringToFront(IntPtr.Zero);
            }
            finally { Dpi.Leave(old); }
            previewTimer.Stop();
            previewTimer.Start();
        }

        // ---------- Meldungen ----------

        // Hinweise immer zeigen, Erfolgsmeldungen nur, wenn eingeschaltet
        void Warn(string text, string sub) { card.ShowMessage(text, sub, Palette.Orange, Glyph.Warning); }

        // from: Desktop, auf dem das Fenster vorher war (bestimmt das Symbol: nach rechts / nach links)
        void Moved(int index, List<DesktopInfo> list, int from)
        {
            if (!Settings.Messages) return;
            string plain = L.T("desktop.name", index + 1);
            string name = list != null && index >= 0 && index < list.Count ? list[index].Name : plain;
            // eigener Name: „Auf Hallo Test verschoben“ statt Nummer + Name als zweite Zeile (Andi 27.12.)
            string text = name == plain ? L.T("msg.moved", index + 1) : L.T("msg.movedTo", name);
            card.ShowMessage(text, null, Palette.AppColor, index < from ? Glyph.MoveLeft : Glyph.MoveRight);
        }

        void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            Palette.Refresh();
            RefreshTrayIcon();   // Taskleiste hell/dunkel oder Akzentfarbe gewechselt
        }

        // ---------- Desktop-Wechsel erkennen ----------

        void OnWatch(object sender, EventArgs e)
        {
            // läuft, solange die Wechsel-Anzeige oder die Desktop-Nummer im Tray gebraucht wird
            if (!Settings.SwitchBanner && !Settings.TrayNumber) { CloseWatch(); return; }
            if (watchSession == null)
            {
                if (watchRetryAt != 0 && unchecked(Environment.TickCount - watchRetryAt) < 0) return;
                try { watchSession = VDSession.Open(); watchRetryAt = 0; }
                catch (Exception) { watchRetryAt = Environment.TickCount + 3000; return; }
            }
            try
            {
                Guid id = watchSession.CurrentId();
                // Desktop angelegt/geschlossen, ohne zu wechseln: Ränder im Tray-Symbol etwa einmal pro Sekunde nachführen
                if (id == lastDesktop && Settings.TrayNumber && ++countTicks >= 8)
                {
                    countTicks = 0;
                    if (watchSession.DesktopCount() != desktopCount) countChanged = true;
                }
                if (id == lastDesktop && !countChanged) return;
                // erster Durchlauf oder nur die Anzahl hat sich geändert: kein Wechsel, also keine Wechsel-Anzeige
                bool first = lastDesktop == Guid.Empty || id == lastDesktop;
                countChanged = false;
                lastDesktop = id;
                int current;
                var list = watchSession.GetDesktops(out current);
                if (current >= 0)
                {
                    currentDesktop = current;
                    desktopCount = list.Count;
                    currentDesktopName = list[current].Name;
                    RefreshTrayIcon();
                    if (!first && Settings.SwitchBanner) banner.ShowDesktop(current, list);
                }
            }
            catch (Exception) { CloseWatch(); watchRetryAt = Environment.TickCount + 1000; }
        }

        void CloseWatch()
        {
            if (watchSession != null) { watchSession.Dispose(); watchSession = null; }
            lastDesktop = Guid.Empty;
        }

        // ---------- Ziehen ----------

        void OnWinEvent(IntPtr hWinEventHook, uint evt, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            if (idObject != 0 || hwnd == IntPtr.Zero) return;   // nur OBJID_WINDOW
            if (evt == EVENT_SYSTEM_MOVESIZESTART) StartDrag(hwnd);
            else if (evt == EVENT_SYSTEM_MOVESIZEEND && hwnd == dragHwnd) EndDrag();
        }

        void StartDrag(IntPtr hwnd)
        {
            previewTimer.Stop();
            overlay.HideOverlay();
            ResetGhost();
            dragHwnd = hwnd;
            cancelled = false;
            escSuppress = false;
            autoSuppress = false;
            chordActive = false;
            releasedAt = 0;
            mouseUpTicks = 0;
            moveKind = 0;
            mode = DragCombo.ModeNone;
            // Lage vor dem Ziehen merken (auch maximiert), damit das Fenster auf dem Ziel-Desktop dort wieder auftaucht
            IntPtr old = Dpi.EnterPerMonitor();
            try
            {
                dragPlacement = new Native.WINDOWPLACEMENT();
                dragPlacement.length = Marshal.SizeOf(typeof(Native.WINDOWPLACEMENT));
                havePlacement = Native.GetWindowPlacement(hwnd, ref dragPlacement);
                Native.GetWindowRect(hwnd, out dragStartRect);
                Native.GetCursorPos(out dragStartCursor);
            }
            finally { Dpi.Leave(old); }
            poll.Start();
        }

        void OnPoll(object sender, EventArgs e)
        {
            if (dragHwnd == IntPtr.Zero) { poll.Stop(); return; }

            // Wann erscheint die Auswahl? (Einstellung „Desktop-Auswahl erscheint“)
            string trigger = Settings.PickerTrigger;
            if (trigger == Settings.TriggerToggle) PollToggle();
            else if (trigger == Settings.TriggerAuto) PollAuto();
            else PollHold();

            if (overlay.IsShown)
            {
                // Esc: abbrechen – „halten“: erst nach Loslassen der Tasten wieder; „immer“: für diesen Zug nicht mehr
                if (Native.KeyDown(0x1B)) { overlay.HideOverlay(); ResetGhost(); cancelled = true; escSuppress = true; autoSuppress = true; }
                else
                {
                    IntPtr old = Dpi.EnterPerMonitor();
                    try
                    {
                        Native.POINT p;
                        Native.GetCursorPos(out p);
                        int hit = overlay.HitTest(p);
                        overlay.SetHover(hit);
                        bool overCard = overlay.CardContains(p);
                        // Verkleinern erst über einer Kachel: über einer Kachel schrumpfen, erst außerhalb der Auswahl
                        // wieder groß (sonst flackert es zwischen den Kacheln)
                        if (Settings.ShrinkMode == Settings.ShrinkTile && ghost.HasSnapshot)
                        {
                            if (hit != PickerOverlay.None) { if (!ghost.Shown) { ghost.Shrink(); KeepOrder(); } }
                            else if (!overCard) ghost.Unshrink();
                        }
                        ghost.Update(overCard);
                        // Reihenfolge nur gelegentlich auffrischen (vor FancyZones-Zonen bleiben) – jedes Mal führte zu Flackern
                        if (++zTicks >= 20) { zTicks = 0; KeepOrder(); }
                    }
                    finally { Dpi.Leave(old); }
                }
            }

            // Sicherheitsnetz, falls das Ende-Ereignis ausbleibt: Maustaste ~1 s nicht gedrückt → abbrechen
            if (!Native.KeyDown(SystemInformation.MouseButtonsSwapped ? 0x02 : 0x01))
            {
                if (++mouseUpTicks > 70) AbortDrag();
            }
            else mouseUpTicks = 0;
        }

        // „Taste gedrückt halten“: Auswahl nur, solange eine Kombination gedrückt ist (Andi, 25.12.2026).
        // Es zählt die gerade gedrückte Kombination – Strg → Strg + Alt → Strg wechselt die Art hin und zurück.
        void PollHold()
        {
            int m = DragCombo.Match(DragCombo.Pressed());
            if (m == DragCombo.ModeNone)
            {
                if (releasedAt == 0) releasedAt = Environment.TickCount | 1;
                if (DragCombo.Pressed() == 0) escSuppress = false;
                // kurz warten, falls Taste und Maus fast gleichzeitig losgelassen werden (dann zählt das Ablegen)
                if (overlay.IsShown && unchecked(Environment.TickCount - releasedAt) > 150)
                {
                    overlay.HideOverlay();
                    ResetGhost();
                }
            }
            else
            {
                releasedAt = 0;
                if (!escSuppress)
                {
                    if (!overlay.IsShown) { mode = m; cancelled = false; ShowPicker(); }
                    else if (m != mode) { mode = m; overlay.SetMode(m); }
                }
            }
        }

        // „Taste antippen (umschalten)“: einmal drücken = Auswahl bleibt offen, nochmal dieselbe Kombination = weg;
        // die andere Kombination (Fortgeschritten) wechselt die Art. Entscheidend ist alles, was im Griff gedrückt war.
        void PollToggle()
        {
            int pressed = DragCombo.Pressed();
            // nach Esc erst wieder, wenn alle Tasten losgelassen wurden
            if (escSuppress) { if (pressed == 0) { escSuppress = false; chordActive = false; } return; }
            if (pressed == 0)
            {
                if (!chordActive) return;
                chordActive = false;
                if (chordStartShown && !chordChanged && overlay.IsShown && DragCombo.Match(chordUnion) == mode)
                {
                    overlay.HideOverlay();
                    ResetGhost();
                }
                return;
            }
            if (!chordActive)
            {
                chordActive = true;
                chordUnion = 0;
                chordChanged = false;
                chordStartShown = overlay.IsShown;
            }
            chordUnion |= pressed;
            int m = DragCombo.Match(chordUnion);
            if (m == DragCombo.ModeNone) return;
            if (!overlay.IsShown)
            {
                if (chordStartShown) return;   // gerade per Esc geschlossen: erst nach Loslassen neu
                mode = m; chordChanged = true; cancelled = false; ShowPicker();
            }
            else if (m != mode) { mode = m; chordChanged = true; overlay.SetMode(m); }
        }

        // „Immer beim Ziehen“: Auswahl ohne Taste, sobald das Fenster wirklich bewegt wird (nicht beim bloßen Antippen
        // der Titelleiste, nicht beim Ändern der Größe). Fortgeschritten: gedrückte „hier bleiben“-Kombination wechselt die Art.
        void PollAuto()
        {
            int m = DragCombo.Match(DragCombo.Pressed());
            int baseMode = Settings.DragExpert ? DragCombo.ModeFollow : (Settings.FollowDrag ? DragCombo.ModeFollow : DragCombo.ModeStay);
            int want = Settings.DragExpert && m != DragCombo.ModeNone ? m : baseMode;
            if (overlay.IsShown)
            {
                if (want != mode) { mode = want; overlay.SetMode(want); }
                return;
            }
            if (autoSuppress || moveKind == 2) return;
            IntPtr old = Dpi.EnterPerMonitor();
            try
            {
                Native.RECT r;
                Native.POINT c;
                if (!Native.GetWindowRect(dragHwnd, out r)) return;
                Native.GetCursorPos(out c);
                if (moveKind == 0)
                {
                    bool sizeChanged = (r.Right - r.Left) != (dragStartRect.Right - dragStartRect.Left) ||
                                       (r.Bottom - r.Top) != (dragStartRect.Bottom - dragStartRect.Top);
                    bool posChanged = r.Left != dragStartRect.Left || r.Top != dragStartRect.Top;
                    bool wasMaximized = havePlacement && dragPlacement.showCmd == 3;   // maximiert: beim Ziehen wird es kleiner
                    if (sizeChanged && !wasMaximized) { moveKind = 2; return; }
                    if (posChanged || (sizeChanged && wasMaximized)) moveKind = 1;
                    else return;
                }
                // erst nach einem Stück Mausweg zeigen (kein Aufploppen bei jedem kleinen Zupfen)
                int dx = c.X - dragStartCursor.X, dy = c.Y - dragStartCursor.Y;
                float need = 24 * Dpi.ScaleOf(Native.MonitorFromPoint(c, 2));
                if (dx * dx + dy * dy < need * need) return;
            }
            finally { Dpi.Leave(old); }
            mode = want;
            cancelled = false;
            ShowPicker();
        }

        // Verkleinertes Fenster ganz oben, Desktop-Auswahl direkt darunter
        void KeepOrder()
        {
            if (ghost.Shown)
            {
                ghost.BringToFront();
                overlay.BringToFront(ghost.Handle);
            }
            else overlay.BringToFront(IntPtr.Zero);
        }

        void ShowPicker()
        {
            List<DesktopInfo> list;
            int current;
            try
            {
                using (var s = VDSession.Open()) list = s.GetDesktops(out current);
            }
            catch (Exception ex)
            {
                Warn(L.T("msg.noDesktops"), ex.Message);
                return;
            }
            IntPtr old = Dpi.EnterPerMonitor();
            try
            {
                // Standbild für den Verkleinern-Effekt, solange das Fenster noch voll sichtbar ist
                bool captured = Settings.ShrinkMode != Settings.ShrinkOff && ghost.Capture(dragHwnd);
                Native.POINT p;
                Native.GetCursorPos(out p);
                overlay.ShowAt(p, list, current, Settings.ShowNewTile, mode);
                overlay.SetHover(overlay.HitTest(p));
                if (captured && Settings.ShrinkMode == Settings.ShrinkPicker) ghost.Shrink();
                zTicks = 0;
                KeepOrder();
            }
            finally { Dpi.Leave(old); }
        }

        void ResetGhost()
        {
            IntPtr old = Dpi.EnterPerMonitor();
            try { ghost.Reset(); }
            finally { Dpi.Leave(old); }
        }

        void AbortDrag()
        {
            poll.Stop();
            dragHwnd = IntPtr.Zero;
            overlay.HideOverlay();
            ResetGhost();
        }

        void EndDrag()
        {
            poll.Stop();
            IntPtr hwnd = dragHwnd;
            dragHwnd = IntPtr.Zero;
            if (!overlay.IsShown) { ResetGhost(); return; }

            int target = overlay.Hover;
            bool follow = mode == DragCombo.ModeFollow;
            overlay.HideOverlay();
            if (cancelled || target == PickerOverlay.None) { ResetGhost(); return; }

            // Effekt weg, Fenster aber unsichtbar lassen, bis es auf dem Ziel-Desktop ist (kein Aufblitzen am alten Platz)
            IntPtr old = Dpi.EnterPerMonitor();
            try { ghost.DetachHidden(); }
            finally { Dpi.Leave(old); }

            Native.WINDOWPLACEMENT? placement = havePlacement ? (Native.WINDOWPLACEMENT?)dragPlacement : null;
            // kurz warten, bis Windows (Snap) bzw. FancyZones mit dem Ablegen fertig sind
            var t = new WinTimer { Interval = 80 };
            t.Tick += (s, e) =>
            {
                t.Stop();
                t.Dispose();
                Drop(hwnd, target, placement, follow);
            };
            t.Start();
        }

        void Drop(IntPtr hwnd, int target, Native.WINDOWPLACEMENT? placement, bool follow)
        {
            try
            {
                if (!Native.IsWindow(hwnd)) return;
                if (placement.HasValue)
                {
                    var wp = placement.Value;
                    if (wp.showCmd == 1 || wp.showCmd == 5) wp.showCmd = 4;   // normal → SW_SHOWNOACTIVATE
                    IntPtr old = Dpi.EnterPerMonitor();
                    try { Native.SetWindowPlacement(hwnd, ref wp); }
                    finally { Dpi.Leave(old); }
                }
                int index, current;
                List<DesktopInfo> list;
                using (var s = VDSession.Open())
                {
                    index = target == PickerOverlay.NewDesktop ? s.CreateDesktop() : target;
                    // mitwechseln: verschieben und wechseln übernimmt FollowMove (ohne Flackern)
                    if (!follow) s.MoveWindow(hwnd, index, false);
                    list = s.GetDesktops(out current);
                }
                RevealGhostTarget();
                if (follow) FollowMove(hwnd, current, index);
                else { FocusCurrentDesktop(hwnd); Moved(index, list, current); }   // ohne Mitwechseln ist „current“ noch der Ausgangs-Desktop
            }
            catch (Exception ex) { Warn(L.T("msg.moveFailed"), ex.Message); }
            finally { RevealGhostTarget(); }
        }

        void RevealGhostTarget()
        {
            IntPtr old = Dpi.EnterPerMonitor();
            try { ghost.Reveal(); }
            finally { Dpi.Leave(old); }
        }

        // ---------- Tastenkürzel ----------

        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll", EntryPoint = "GetWindowLong")] static extern int GetWindowLongW(IntPtr hwnd, int index);
        [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool attach);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] static extern int DwmGetInt(IntPtr hwnd, int attr, out int value, int size);

        // Nach dem Verschieben ohne Wechsel: Windows lässt das verschobene Fenster im Vordergrund, obwohl es jetzt auf
        // einem anderen Desktop liegt – ein zweites Tastenkürzel schob es dann weiter (Andi 27.12.). Deshalb den Fokus an
        // das oberste sichtbare Fenster dieses Desktops geben (Fenster anderer Desktops sind „cloaked“), sonst an den Desktop.
        static void FocusCurrentDesktop(IntPtr moved)
        {
            IntPtr target = IntPtr.Zero;
            for (IntPtr w = GetWindow(moved, 0 /* GW_HWNDFIRST */); w != IntPtr.Zero; w = GetWindow(w, 2 /* GW_HWNDNEXT */))
            {
                if (w == moved || !IsWindowVisible(w) || IsIconic(w) || GetWindowTextLength(w) == 0) continue;
                int ex = GetWindowLongW(w, -20 /* GWL_EXSTYLE */);
                if ((ex & 0x80 /* WS_EX_TOOLWINDOW */) != 0 || (ex & 0x08000000 /* WS_EX_NOACTIVATE */) != 0) continue;
                int cloaked;
                if (DwmGetInt(w, 14 /* DWMWA_CLOAKED */, out cloaked, sizeof(int)) == 0 && cloaked != 0) continue;
                if (IsShellWindow(w)) continue;
                uint pid;
                Native.GetWindowThreadProcessId(w, out pid);
                if (pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id) continue;
                target = w;
                break;
            }
            if (target == IntPtr.Zero) target = GetShellWindow();
            if (target == IntPtr.Zero) return;
            if (Native.SetForegroundWindow(target)) return;
            // Vordergrund-Sperre (z. B. nach dem Ziehen mit der Maus): kurz an den Eingabe-Thread des Vordergrunds hängen
            uint dummy;
            uint fgThread = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out dummy), me = GetCurrentThreadId();
            if (fgThread != 0 && fgThread != me && AttachThreadInput(me, fgThread, true))
            {
                Native.SetForegroundWindow(target);
                AttachThreadInput(me, fgThread, false);
            }
        }

        // Fenster sicher nach vorn holen: Windows verweigert SetForegroundWindow, wenn die letzte Eingabe nicht von W2D kam
        // (z. B. das Loslassen der Tastenkürzel nach dem animierten Wechsel) – dann kurz an den Eingabe-Thread des Vordergrunds
        // hängen und erneut versuchen
        static bool ForceForeground(IntPtr hwnd)
        {
            if (Native.GetForegroundWindow() == hwnd) return true;
            if (Native.SetForegroundWindow(hwnd) && Native.GetForegroundWindow() == hwnd) return true;
            uint dummy;
            uint fgThread = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out dummy), me = GetCurrentThreadId();
            if (fgThread != 0 && fgThread != me && AttachThreadInput(me, fgThread, true))
            {
                Native.SetForegroundWindow(hwnd);
                AttachThreadInput(me, fgThread, false);
            }
            return Native.GetForegroundWindow() == hwnd;
        }

        static bool IsShellWindow(IntPtr hwnd)
        {
            string c = Native.ClassOf(hwnd);
            return c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd";
        }

        void OnHotkey(int code)
        {
            IntPtr fg = Native.GetForegroundWindow();
            if (fg == IntPtr.Zero) return;
            IntPtr hwnd = Native.GetAncestor(fg, 2);   // GA_ROOT
            if (hwnd == IntPtr.Zero) hwnd = fg;
            uint pid;
            Native.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id)
            {
                // Einstellungen vorne: Tastenkürzel nur bestätigen (Test), nichts verschieben
                if (settings != null && !settings.IsDisposed) settings.HotkeyPressed(code);
                return;
            }
            if (IsShellWindow(hwnd)) return;

            bool stayCode = code >= Hotkeys.StayOffset;
            int baseCode = stayCode ? code - Hotkeys.StayOffset : code;
            bool follow = Settings.KeysExpert ? !stayCode : Settings.FollowKeys;
            try
            {
                int target, current, here = -1;
                List<DesktopInfo> list;
                using (var s = VDSession.Open())
                {
                    list = s.GetDesktops(out current);
                    here = current;
                    // Ausgangspunkt ist der Desktop des Fensters – nach „hier bleiben“ mit behaltenem Fokus liegt es woanders
                    // und lässt sich so weiter schieben oder zurückholen (Andi 27.12.)
                    int from = VDSession.DesktopOfWindow(hwnd, list);
                    if (from < 0) from = current;
                    if (baseCode == Hotkeys.CodeLeft) target = from - 1;
                    else if (baseCode == Hotkeys.CodeRight) target = from + 1;
                    else target = baseCode - Hotkeys.CodeDesktop1;
                    if (target < 0 || target >= list.Count || target == from)
                    {
                        System.Media.SystemSounds.Beep.Play();
                        return;
                    }
                    if (!follow) s.MoveWindow(hwnd, target, false);
                    current = from;   // für das Richtungs-Symbol der Meldung
                }
                if (follow) FollowMove(hwnd, here, target);
                else if (Settings.KeysKeepFocus)
                {
                    // Fokus bleibt (macht Windows selbst). Nur wenn es zurück auf diesem Desktop ist, sichtbar nach vorn holen –
                    // ein Fenster auf einem anderen Desktop zu aktivieren, ließe Windows dorthin wechseln
                    if (target == here) Native.SetForegroundWindow(hwnd);
                    Moved(target, list, current);
                }
                else { FocusCurrentDesktop(hwnd); Moved(target, list, current); }
            }
            catch (Exception ex) { Warn(L.T("msg.moveFailed"), ex.Message); }
        }

        // ---------- Ende ----------

        void Quit()
        {
            poll.Stop();
            watch.Stop();
            previewTimer.Stop();
            CloseWatch();
            if (hook != IntPtr.Zero) Native.UnhookWinEvent(hook);
            HotkeyBox.RecordingChanged -= OnRecordingChanged;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            if (settings != null && !settings.IsDisposed) settings.Close();
            if (about != null && !about.IsDisposed) about.Close();
            if (panel != null && !panel.IsDisposed) panel.Close();
            hotkeys.Dispose();
            ResetGhost();
            ghost.Dispose();
            if (still != null) still.Dispose();
            overlay.Dispose();
            card.Dispose();
            banner.Dispose();
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            ExitThread();
        }
    }
}
