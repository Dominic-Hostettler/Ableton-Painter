using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows.Automation;
using System.Windows.Forms;
using UiaPoint = System.Windows.Point;
using UiaRect = System.Windows.Rect;

namespace AbletonPainterPrototype
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool testMode = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "/testmode", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(args[i], "-testmode", StringComparison.OrdinalIgnoreCase))
                {
                    testMode = true;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                DiagnosticLog.AppendError("ui-thread", e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                DiagnosticLog.AppendError("app-domain", e.ExceptionObject as Exception);
            };
            Application.Run(new MainForm(testMode));
        }
    }

    internal static class DiagnosticLog
    {
        public static string GetFilePath()
        {
            string directory = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AbletonPainter");
            Directory.CreateDirectory(directory);
            return System.IO.Path.Combine(directory, "ableton-painter-probe.jsonl");
        }

        public static void AppendError(string source, Exception exception)
        {
            try
            {
                Dictionary<string, object> record = new Dictionary<string, object>();
                record["type"] = "error";
                record["timestamp"] = DateTimeOffset.UtcNow.ToString("o");
                record["source"] = source;
                record["errorType"] = exception == null ? "unknown" : exception.GetType().FullName;
                record["message"] = exception == null ? "Unknown error" : exception.Message;

                JavaScriptSerializer serializer = new JavaScriptSerializer();
                File.AppendAllText(GetFilePath(), serializer.Serialize(record) + Environment.NewLine);
            }
            catch
            {
            }
        }
    }

    internal static class NativeMethods
    {
        public const int WhMouseLl = 14;
        public const int WmRButtonDown = 0x0204;
        public const int VkMenu = 0x12;
        public const int VkControl = 0x11;
        public const int VkShift = 0x10;
        public const uint GaRoot = 2;
        public const int WsExLayered = 0x00080000;
        public const int WsExTransparent = 0x00000020;
        public const int WsExToolWindow = 0x00000080;
        public const int WsExNoActivate = 0x08000000;

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT pt);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }
    }

    internal sealed class MouseHook : IDisposable
    {
        private readonly MainForm _form;
        private NativeMethods.LowLevelMouseProc _proc;
        private IntPtr _hookId = IntPtr.Zero;

        public MouseHook(MainForm form)
        {
            _form = form;
        }

        public void Start()
        {
            if (_hookId != IntPtr.Zero)
            {
                return;
            }

            _proc = HookCallback;
            _hookId = NativeMethods.SetWindowsHookEx(
                NativeMethods.WhMouseLl,
                _proc,
                NativeMethods.GetModuleHandle(null),
                0);

            if (_hookId == IntPtr.Zero)
            {
                throw new InvalidOperationException("Der globale Maus-Hook konnte nicht installiert werden.");
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0 && wParam.ToInt32() == NativeMethods.WmRButtonDown && _form.IsActivationChordPressed())
                {
                    NativeMethods.MSLLHOOKSTRUCT data = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));
                    if (_form.AcceptsPaintClickAt(data.pt.x, data.pt.y))
                    {
                        int x = data.pt.x;
                        int y = data.pt.y;
                        _form.BeginInvoke(new MethodInvoker(delegate { _form.HandlePaintHotkey(x, y); }));
                        return new IntPtr(1);
                    }
                }
            }
            catch (Exception ex)
            {
                _form.LogError("mouse-hook", ex);
            }

            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_hookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }
    }

    internal static class LiveWindowUtil
    {
        private static readonly Dictionary<uint, bool> ProcessCache = new Dictionary<uint, bool>();

        public static bool IsLiveWindowAt(int x, int y)
        {
            NativeMethods.POINT point;
            point.x = x;
            point.y = y;
            IntPtr hwnd = NativeMethods.WindowFromPoint(point);
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }

            IntPtr root = NativeMethods.GetAncestor(hwnd, NativeMethods.GaRoot);
            if (root != IntPtr.Zero)
            {
                hwnd = root;
            }

            uint processId;
            NativeMethods.GetWindowThreadProcessId(hwnd, out processId);
            return IsLiveProcess(processId);
        }

        public static bool IsLiveOrSelfInForeground()
        {
            IntPtr hwnd = NativeMethods.GetForegroundWindow();
            if (hwnd == IntPtr.Zero)
            {
                return false;
            }

            IntPtr root = NativeMethods.GetAncestor(hwnd, NativeMethods.GaRoot);
            if (root != IntPtr.Zero)
            {
                hwnd = root;
            }

            uint processId;
            NativeMethods.GetWindowThreadProcessId(hwnd, out processId);
            if (processId == Process.GetCurrentProcess().Id)
            {
                return true;
            }

            return IsLiveProcess(processId);
        }

        private static bool IsLiveProcess(uint processId)
        {
            if (processId == 0)
            {
                return false;
            }

            bool cached;
            if (ProcessCache.TryGetValue(processId, out cached))
            {
                return cached;
            }

            bool result = false;
            try
            {
                using (Process process = Process.GetProcessById((int)processId))
                {
                    string name = process.ProcessName ?? string.Empty;
                    result = name.IndexOf("live", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             name.IndexOf("ableton", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch
            {
                result = false;
            }

            ProcessCache[processId] = result;
            return result;
        }
    }

    internal sealed class PaintTarget
    {
        public AutomationElement Element;
        public string Name = string.Empty;
        public string AutomationId = string.Empty;
        public string ControlType = string.Empty;
        public string ClassName = string.Empty;
        public string ProcessName = string.Empty;
        public int ProcessId;
        public UiaRect InitialRectangle;
        public string[] Ancestry = new string[0];

        public string DisplayName
        {
            get
            {
                string name = string.IsNullOrWhiteSpace(Name) ? "<unbenannt>" : Name;
                return ControlType + " · " + name;
            }
        }
    }

    internal static class UiaResolver
    {
        public static PaintTarget Resolve(int x, int y)
        {
            try
            {
                AutomationElement element = AutomationElement.FromPoint(new UiaPoint(x, y));
                if (element == null)
                {
                    return null;
                }

                AutomationElement.AutomationElementInformation info = element.Current;
                PaintTarget target = new PaintTarget();
                target.Element = element;
                target.Name = info.Name ?? string.Empty;
                target.AutomationId = info.AutomationId ?? string.Empty;
                target.ControlType = info.ControlType.ProgrammaticName ?? string.Empty;
                target.ClassName = info.ClassName ?? string.Empty;
                target.ProcessId = info.ProcessId;
                target.InitialRectangle = info.BoundingRectangle;
                target.Ancestry = GetAncestry(element);

                try
                {
                    using (Process process = Process.GetProcessById(info.ProcessId))
                    {
                        target.ProcessName = process.ProcessName;
                    }
                }
                catch
                {
                    target.ProcessName = "<unbekannt>";
                }

                return target;
            }
            catch
            {
                return null;
            }
        }

        private static string[] GetAncestry(AutomationElement element)
        {
            List<string> parts = new List<string>();
            try
            {
                TreeWalker walker = TreeWalker.ControlViewWalker;
                AutomationElement current = walker.GetParent(element);
                int depth = 0;
                while (current != null && depth < 5)
                {
                    AutomationElement.AutomationElementInformation info = current.Current;
                    string name = string.IsNullOrWhiteSpace(info.Name) ? "<unbenannt>" : info.Name;
                    parts.Add(info.ControlType.ProgrammaticName + ":" + name);
                    current = walker.GetParent(current);
                    depth++;
                }
            }
            catch
            {
            }

            return parts.ToArray();
        }
    }

    internal sealed class PaintAssignment
    {
        public PaintTarget Target;
        public Color Color;
        public int Alpha;
        public PatchForm Patch;
        public bool Missing;
    }

    internal sealed class PatchForm : Form
    {
        public PatchForm(Color color, int alpha)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = color;
            Opacity = Math.Max(0.08, Math.Min(1.0, alpha / 255.0));
            Width = 1;
            Height = 1;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                parameters.ExStyle |= NativeMethods.WsExLayered |
                                      NativeMethods.WsExTransparent |
                                      NativeMethods.WsExToolWindow |
                                      NativeMethods.WsExNoActivate;
                return parameters;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        public void SetPatchBounds(UiaRect rectangle)
        {
            Bounds = new Rectangle(
                (int)Math.Round(rectangle.X),
                (int)Math.Round(rectangle.Y),
                Math.Max(1, (int)Math.Round(rectangle.Width)),
                Math.Max(1, (int)Math.Round(rectangle.Height)));
        }
    }

    internal sealed class ColorPickerForm : Form
    {
        private readonly TextBox _hexBox;
        private readonly TrackBar _alphaTrack;
        private readonly Label _alphaLabel;
        private readonly Label _errorLabel;
        private Color _selectedColor = Color.LimeGreen;

        public Color SelectedColor { get; private set; }
        public int SelectedAlpha { get; private set; }

        public ColorPickerForm(string targetName, Point location)
        {
            SelectedColor = _selectedColor;
            SelectedAlpha = 90;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = ClampToScreen(location);
            Size = new Size(286, 226);
            BackColor = Color.FromArgb(24, 29, 39);
            ForeColor = Color.White;
            TopMost = true;
            KeyPreview = true;
            ShowInTaskbar = false;

            Label title = new Label();
            title.Text = "Farbe für: " + targetName;
            title.AutoSize = false;
            title.SetBounds(12, 10, 262, 34);
            title.ForeColor = Color.White;
            Controls.Add(title);

            Color[] palette = new Color[]
            {
                Color.FromArgb(34, 197, 94), Color.FromArgb(14, 165, 233), Color.FromArgb(168, 85, 247), Color.FromArgb(236, 72, 153),
                Color.FromArgb(239, 68, 68), Color.FromArgb(249, 115, 22), Color.FromArgb(250, 204, 21), Color.FromArgb(20, 184, 166),
                Color.FromArgb(248, 250, 252), Color.FromArgb(148, 163, 184), Color.FromArgb(71, 85, 105), Color.FromArgb(15, 23, 42)
            };

            for (int i = 0; i < palette.Length; i++)
            {
                Button swatch = new Button();
                swatch.Tag = palette[i];
                swatch.BackColor = palette[i];
                swatch.FlatStyle = FlatStyle.Flat;
                swatch.FlatAppearance.BorderColor = Color.FromArgb(80, 90, 110);
                swatch.SetBounds(12 + (i % 6) * 43, 50 + (i / 6) * 38, 36, 30);
                swatch.Click += SwatchClick;
                Controls.Add(swatch);
            }

            Label hexLabel = new Label();
            hexLabel.Text = "Hex";
            hexLabel.SetBounds(12, 132, 34, 22);
            hexLabel.ForeColor = Color.LightGray;
            Controls.Add(hexLabel);

            _hexBox = new TextBox();
            _hexBox.Text = "#22c55e";
            _hexBox.SetBounds(50, 129, 86, 24);
            _hexBox.BackColor = Color.FromArgb(12, 16, 24);
            _hexBox.ForeColor = Color.White;
            _hexBox.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(_hexBox);

            Label alphaCaption = new Label();
            alphaCaption.Text = "Alpha";
            alphaCaption.SetBounds(145, 132, 42, 22);
            alphaCaption.ForeColor = Color.LightGray;
            Controls.Add(alphaCaption);

            _alphaTrack = new TrackBar();
            _alphaTrack.Minimum = 35;
            _alphaTrack.Maximum = 255;
            _alphaTrack.Value = 90;
            _alphaTrack.TickFrequency = 20;
            _alphaTrack.SetBounds(188, 126, 78, 34);
            _alphaTrack.ValueChanged += delegate { UpdateAlphaLabel(); };
            Controls.Add(_alphaTrack);

            _alphaLabel = new Label();
            _alphaLabel.SetBounds(230, 154, 42, 20);
            _alphaLabel.ForeColor = Color.LightGray;
            Controls.Add(_alphaLabel);
            UpdateAlphaLabel();

            _errorLabel = new Label();
            _errorLabel.SetBounds(12, 160, 150, 20);
            _errorLabel.ForeColor = Color.Salmon;
            Controls.Add(_errorLabel);

            Button cancel = new Button();
            cancel.Text = "Abbrechen";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(12, 184, 112, 30);
            StyleButton(cancel, Color.FromArgb(55, 65, 81));
            Controls.Add(cancel);

            Button apply = new Button();
            apply.Text = "Anwenden";
            apply.SetBounds(162, 184, 112, 30);
            StyleButton(apply, Color.FromArgb(34, 197, 94));
            apply.Click += ApplyClick;
            Controls.Add(apply);

            AcceptButton = apply;
            CancelButton = cancel;
        }

        private static void StyleButton(Button button, Color color)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = color;
            button.ForeColor = Color.White;
        }

        private void UpdateAlphaLabel()
        {
            _alphaLabel.Text = _alphaTrack.Value.ToString();
        }

        private void SwatchClick(object sender, EventArgs e)
        {
            Color color = (Color)((Button)sender).Tag;
            _selectedColor = color;
            _hexBox.Text = ColorToHex(color);
            _errorLabel.Text = string.Empty;
        }

        private void ApplyClick(object sender, EventArgs e)
        {
            Color color;
            if (!TryParseHexColor(_hexBox.Text, out color))
            {
                _errorLabel.Text = "Hex z. B. #22c55e";
                DialogResult = DialogResult.None;
                return;
            }

            SelectedColor = color;
            SelectedAlpha = _alphaTrack.Value;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Color.FromArgb(95, 110, 135)))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        private static Point ClampToScreen(Point location)
        {
            Rectangle area = Screen.FromPoint(location).WorkingArea;
            int x = Math.Min(Math.Max(location.X + 12, area.Left), area.Right - 292);
            int y = Math.Min(Math.Max(location.Y + 12, area.Top), area.Bottom - 232);
            return new Point(Math.Max(area.Left, x), Math.Max(area.Top, y));
        }

        public static string ColorToHex(Color color)
        {
            return "#" + color.R.ToString("x2") + color.G.ToString("x2") + color.B.ToString("x2");
        }

        public static bool TryParseHexColor(string text, out Color color)
        {
            color = Color.Empty;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string value = text.Trim();
            if (value.StartsWith("#"))
            {
                value = value.Substring(1);
            }

            if (value.Length != 6)
            {
                return false;
            }

            try
            {
                int r = Convert.ToInt32(value.Substring(0, 2), 16);
                int g = Convert.ToInt32(value.Substring(2, 2), 16);
                int b = Convert.ToInt32(value.Substring(4, 2), 16);
                color = Color.FromArgb(r, g, b);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly bool _testMode;
        private readonly List<PaintAssignment> _assignments = new List<PaintAssignment>();
        private readonly Timer _trackingTimer = new Timer();
        private readonly Label _statusLabel = new Label();
        private readonly Label _targetLabel = new Label();
        private readonly Label _countLabel = new Label();
        private readonly ComboBox _chordBox = new ComboBox();
        private MouseHook _mouseHook;
        private readonly string _diagnosticPath;

        public MainForm(bool testMode)
        {
            _testMode = testMode;
            _diagnosticPath = DiagnosticLog.GetFilePath();
            InitializeUi();
            _trackingTimer.Interval = 100;
            _trackingTimer.Tick += delegate { UpdatePatches(); };
        }

        public bool IsActivationChordPressed()
        {
            bool alt = IsKeyPressed(NativeMethods.VkMenu);
            bool ctrl = IsKeyPressed(NativeMethods.VkControl);
            bool shift = IsKeyPressed(NativeMethods.VkShift);

            if (_chordBox.SelectedIndex == 1)
            {
                return ctrl && shift;
            }

            if (_chordBox.SelectedIndex == 2)
            {
                return ctrl && alt;
            }

            return alt;
        }

        public void LogError(string source, Exception exception)
        {
            DiagnosticLog.AppendError(source, exception);
        }

        public bool AcceptsPaintClickAt(int x, int y)
        {
            return _testMode || LiveWindowUtil.IsLiveWindowAt(x, y) || IsPointInsideVisiblePatch(x, y);
        }

        public void HandlePaintHotkey(int x, int y)
        {
            HideVisiblePatches();
            PaintTarget target = UiaResolver.Resolve(x, y);
            if (target == null)
            {
                SetStatus("Kein UI-Automation-Element gefunden.");
                return;
            }

            if (!_testMode && target.ProcessName.IndexOf("live", StringComparison.OrdinalIgnoreCase) < 0 &&
                target.ProcessName.IndexOf("ableton", StringComparison.OrdinalIgnoreCase) < 0)
            {
                SetStatus("Das Ziel gehört nicht zu Ableton Live.");
                return;
            }

            AppendDiagnostic(target, x, y);
            ShowTarget(target);

            using (ColorPickerForm picker = new ColorPickerForm(target.DisplayName, new Point(x, y)))
            {
                if (picker.ShowDialog(this) == DialogResult.OK)
                {
                    AddOrUpdateAssignment(target, picker.SelectedColor, picker.SelectedAlpha);
                    SetStatus("Farbe angewendet: " + ColorPickerForm.ColorToHex(picker.SelectedColor));
                }
                else
                {
                    SetStatus("Farbwahl abgebrochen.");
                }
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            try
            {
                _mouseHook = new MouseHook(this);
                _mouseHook.Start();
                _trackingTimer.Start();
                SetStatus(_testMode ? "Testmodus bereit: Alt + Rechtsklick über beliebigem Fenster." : "Bereit: Alt + Rechtsklick in Ableton Live 12.");
            }
            catch (Exception ex)
            {
                LogError("startup", ex);
                SetStatus(ex.Message);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _trackingTimer.Stop();
            ClearAssignments();
            if (_mouseHook != null)
            {
                _mouseHook.Dispose();
                _mouseHook = null;
            }

            base.OnFormClosing(e);
        }

        private static bool IsKeyPressed(int virtualKey)
        {
            return (NativeMethods.GetAsyncKeyState(virtualKey) & 0x8000) != 0;
        }

        private void InitializeUi()
        {
            Text = "Ableton Painter Prototype";
            Width = 520;
            Height = 310;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(15, 23, 42);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            Label heading = new Label();
            heading.Text = "Ableton Painter – Test-Prototyp";
            heading.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            heading.AutoSize = true;
            heading.SetBounds(18, 15, 420, 28);
            Controls.Add(heading);

            Label instructions = new Label();
            instructions.Text = "In Ableton Live 12 die Maus über ein Element bewegen, dann Alt + Rechtsklick. Der Klick wird nur bei dieser Tastenkombination für das Farbmenü verwendet.";
            instructions.AutoSize = false;
            instructions.SetBounds(18, 49, 460, 44);
            instructions.ForeColor = Color.FromArgb(203, 213, 225);
            Controls.Add(instructions);

            Label chordCaption = new Label();
            chordCaption.Text = "Shortcut:";
            chordCaption.SetBounds(18, 104, 70, 24);
            chordCaption.ForeColor = Color.FromArgb(148, 163, 184);
            Controls.Add(chordCaption);

            _chordBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _chordBox.Items.Add("Alt + Rechtsklick");
            _chordBox.Items.Add("Ctrl + Shift + Rechtsklick");
            _chordBox.Items.Add("Ctrl + Alt + Rechtsklick");
            _chordBox.SelectedIndex = 0;
            _chordBox.SetBounds(92, 100, 210, 26);
            Controls.Add(_chordBox);

            _statusLabel.AutoSize = false;
            _statusLabel.SetBounds(18, 139, 460, 24);
            _statusLabel.ForeColor = Color.FromArgb(74, 222, 128);
            Controls.Add(_statusLabel);

            _targetLabel.AutoSize = false;
            _targetLabel.SetBounds(18, 166, 460, 46);
            _targetLabel.ForeColor = Color.FromArgb(148, 163, 184);
            Controls.Add(_targetLabel);

            _countLabel.AutoSize = false;
            _countLabel.SetBounds(18, 216, 140, 24);
            _countLabel.ForeColor = Color.White;
            Controls.Add(_countLabel);

            Button diagnosticsButton = new Button();
            diagnosticsButton.Text = "Diagnose öffnen";
            diagnosticsButton.SetBounds(166, 212, 132, 32);
            StyleSecondaryButton(diagnosticsButton);
            diagnosticsButton.Click += delegate { OpenDiagnostics(); };
            Controls.Add(diagnosticsButton);

            Button clearButton = new Button();
            clearButton.Text = "Alle entfernen";
            clearButton.SetBounds(306, 212, 116, 32);
            StyleSecondaryButton(clearButton);
            clearButton.Click += delegate { ClearAssignments(); UpdateCount(); SetStatus("Alle Farbpatches entfernt."); };
            Controls.Add(clearButton);

            Button closeButton = new Button();
            closeButton.Text = "Beenden";
            closeButton.SetBounds(430, 212, 68, 32);
            StyleSecondaryButton(closeButton);
            closeButton.Click += delegate { Close(); };
            Controls.Add(closeButton);

            if (_testMode)
            {
                Text += " [TESTMODE]";
            }

            UpdateCount();
        }

        private static void StyleSecondaryButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Color.FromArgb(71, 85, 105);
            button.BackColor = Color.FromArgb(30, 41, 59);
            button.ForeColor = Color.White;
        }

        private void SetStatus(string text)
        {
            _statusLabel.Text = text;
        }

        private void ShowTarget(PaintTarget target)
        {
            UiaRect r = target.InitialRectangle;
            _targetLabel.Text = "Ziel: " + target.DisplayName + Environment.NewLine +
                                "AutomationId: " + target.AutomationId + " · Rect: " +
                                (int)r.X + "," + (int)r.Y + " " + (int)r.Width + "×" + (int)r.Height;
        }

        private void AddOrUpdateAssignment(PaintTarget target, Color color, int alpha)
        {
            PaintAssignment existing = null;
            for (int i = 0; i < _assignments.Count; i++)
            {
                if (object.ReferenceEquals(_assignments[i].Target.Element, target.Element) ||
                    _assignments[i].Target.Element.Equals(target.Element))
                {
                    existing = _assignments[i];
                    break;
                }
            }

            if (existing != null)
            {
                existing.Patch.BackColor = color;
                existing.Patch.Opacity = Math.Max(0.08, Math.Min(1.0, alpha / 255.0));
                existing.Color = color;
                existing.Alpha = alpha;
                existing.Target = target;
                existing.Missing = false;
            }
            else
            {
                PaintAssignment assignment = new PaintAssignment();
                assignment.Target = target;
                assignment.Color = color;
                assignment.Alpha = alpha;
                assignment.Patch = new PatchForm(color, alpha);
                _assignments.Add(assignment);
            }

            UpdateCount();
            UpdatePatches();
        }

        private bool IsPointInsideVisiblePatch(int x, int y)
        {
            for (int i = 0; i < _assignments.Count; i++)
            {
                PatchForm patch = _assignments[i].Patch;
                if (patch != null && patch.Visible && patch.Bounds.Contains(x, y))
                {
                    return true;
                }
            }

            return false;
        }

        private void HideVisiblePatches()
        {
            for (int i = 0; i < _assignments.Count; i++)
            {
                if (_assignments[i].Patch != null && _assignments[i].Patch.Visible)
                {
                    _assignments[i].Patch.Hide();
                }
            }
        }

        private void UpdateCount()
        {
            _countLabel.Text = "Patches: " + _assignments.Count;
        }

        private void UpdatePatches()
        {
            bool shouldShow = _testMode || LiveWindowUtil.IsLiveOrSelfInForeground();
            for (int i = 0; i < _assignments.Count; i++)
            {
                PaintAssignment assignment = _assignments[i];
                bool visible = false;
                UiaRect rectangle = new UiaRect();

                try
                {
                    rectangle = assignment.Target.Element.Current.BoundingRectangle;
                    visible = shouldShow && !rectangle.IsEmpty && rectangle.Width > 1 && rectangle.Height > 1;
                    assignment.Missing = false;
                }
                catch
                {
                    assignment.Missing = true;
                }

                if (visible)
                {
                    assignment.Patch.SetPatchBounds(rectangle);
                    if (!assignment.Patch.Visible)
                    {
                        assignment.Patch.Show();
                    }
                }
                else if (assignment.Patch.Visible)
                {
                    assignment.Patch.Hide();
                }
            }
        }

        private void ClearAssignments()
        {
            for (int i = 0; i < _assignments.Count; i++)
            {
                if (_assignments[i].Patch != null)
                {
                    _assignments[i].Patch.Close();
                    _assignments[i].Patch.Dispose();
                }
            }

            _assignments.Clear();
        }

        private void AppendDiagnostic(PaintTarget target, int x, int y)
        {
            try
            {
                UiaRect r = target.InitialRectangle;
                Dictionary<string, object> rectangle = new Dictionary<string, object>();
                rectangle["x"] = r.X;
                rectangle["y"] = r.Y;
                rectangle["width"] = r.Width;
                rectangle["height"] = r.Height;

                Dictionary<string, object> record = new Dictionary<string, object>();
                record["timestamp"] = DateTimeOffset.UtcNow.ToString("o");
                record["x"] = x;
                record["y"] = y;
                record["processName"] = target.ProcessName;
                record["processId"] = target.ProcessId;
                record["name"] = target.Name;
                record["automationId"] = target.AutomationId;
                record["controlType"] = target.ControlType;
                record["className"] = target.ClassName;
                record["boundingRectangle"] = rectangle;
                record["ancestry"] = target.Ancestry;

                JavaScriptSerializer serializer = new JavaScriptSerializer();
                File.AppendAllText(_diagnosticPath, serializer.Serialize(record) + Environment.NewLine);
            }
            catch
            {
            }
        }

        private void OpenDiagnostics()
        {
            try
            {
                if (!File.Exists(_diagnosticPath))
                {
                    File.WriteAllText(_diagnosticPath, string.Empty);
                }

                Process.Start("explorer.exe", "/select,\"" + _diagnosticPath + "\"");
                SetStatus("Diagnose-Datei: ableton-painter-probe.jsonl");
            }
            catch (Exception ex)
            {
                LogError("open-diagnostics", ex);
                SetStatus("Diagnose konnte nicht geöffnet werden: " + ex.Message);
            }
        }
    }
}
