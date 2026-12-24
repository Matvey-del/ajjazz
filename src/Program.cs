using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.IO;

namespace AjazzControl
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private TabControl tabs;
        private ComboBox fromKey, toKey;
        private Label status;
        private TextBox macroText;
        private KeyboardRemapper remapper;
        private string configPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AJAZZ_CONTROL", "settings.ini");

        public MainForm()
        {
            Text = "AJAZZ CONTROL";
            Width = 900; Height = 620;
            MinimumSize = new Size(760, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(18, 20, 24);
            ForeColor = Color.Gainsboro;
            Font = new Font("Segoe UI", 9F);
            BuildUi();
            LoadConfig();
            remapper = new KeyboardRemapper();
            remapper.MappingChanged += delegate(string msg) { SetStatus(msg); };
            FormClosing += delegate { remapper.Dispose(); SaveConfig(); };
        }

        private void BuildUi()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Top; header.Height = 82;
            header.BackColor = Color.FromArgb(25, 28, 34);
            Controls.Add(header);

            Label logo = new Label();
            logo.Text = "AJAZZ  /  CONTROL";
            logo.Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold);
            logo.ForeColor = Color.White;
            logo.Location = new Point(24, 15); logo.AutoSize = true;
            header.Controls.Add(logo);

            Label model = new Label();
            model.Text = "AK820  •  WHITE BACKLIGHT  •  WINDOWS 7";
            model.ForeColor = Color.FromArgb(150, 160, 174);
            model.Location = new Point(27, 52); model.AutoSize = true;
            header.Controls.Add(model);

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Padding = new Point(18, 7);
            tabs.Font = new Font("Segoe UI", 9F);
            Controls.Add(tabs);
            tabs.BringToFront();

            tabs.TabPages.Add(CreateHome());
            tabs.TabPages.Add(CreateLighting());
            tabs.TabPages.Add(CreateRemap());
            tabs.TabPages.Add(CreateMacros());

            status = new Label();
            status.Dock = DockStyle.Bottom; status.Height = 28;
            status.Padding = new Padding(12, 6, 0, 0);
            status.BackColor = Color.FromArgb(25, 28, 34);
            status.ForeColor = Color.FromArgb(160, 170, 185);
            status.Text = "Готово. Изменения профиля сохраняются локально.";
            Controls.Add(status);
        }

        private TabPage Page(string title)
        {
            TabPage p = new TabPage(title);
            p.BackColor = Color.FromArgb(18, 20, 24);
            p.ForeColor = Color.Gainsboro;
            return p;
        }

        private Label Heading(string text, int x, int y, int width)
        {
            return new Label { Text = text, Location = new Point(x,y), Width = width,
                Height = 32, Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold),
                ForeColor = Color.White };
        }

        private Label Body(string text, int x, int y, int width, int height)
        {
            return new Label { Text = text, Location = new Point(x,y), Width = width,
                Height = height, ForeColor = Color.FromArgb(180,190,202) };
        }

        private Button MakeButton(string text, int x, int y, int w, int h, Action click)
        {
            Button b = new Button();
            b.Text = text; b.Location = new Point(x,y); b.Size = new Size(w,h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(65,75,88);
            b.BackColor = Color.FromArgb(37,42,50);
            b.ForeColor = Color.White;
            b.Click += delegate { click(); };
            return b;
        }

        private TabPage CreateHome()
        {
            TabPage p = Page("Обзор");
            p.Controls.Add(Heading("Панель управления", 28, 25, 500));
            p.Controls.Add(Body("Профиль для AJAZZ AK820 с одноцветной подсветкой.", 30, 66, 650, 28));

            Panel card = new Panel { Location = new Point(30,112), Size = new Size(390,150),
                BackColor = Color.FromArgb(27,31,38) };
            p.Controls.Add(card);
            card.Controls.Add(new Label { Text="AK820", Location=new Point(20,18),
                Font=new Font("Segoe UI Semibold",22F,FontStyle.Bold), ForeColor=Color.White, AutoSize=true });
            card.Controls.Add(new Label { Text="Проводное подключение • 82 клавиши",
                Location=new Point(22,62), AutoSize=true, ForeColor=Color.Silver });
            card.Controls.Add(new Label { Text="Подсветка: белая / одноцветная",
                Location=new Point(22,88), AutoSize=true, ForeColor=Color.Silver });
            card.Controls.Add(new Label { Text="Windows 7 x64",
                Location=new Point(22,114), AutoSize=true, ForeColor=Color.FromArgb(110,190,150) });

            p.Controls.Add(Heading("Быстрые действия", 30, 290, 300));
            p.Controls.Add(MakeButton("Инструкция подсветки", 30, 335, 205, 42,
                delegate { tabs.SelectedIndex = 1; }));
            p.Controls.Add(MakeButton("Переназначение клавиш", 250, 335, 220, 42,
                delegate { tabs.SelectedIndex = 2; }));
            p.Controls.Add(Body("Примечание: программа не прошивает клавиатуру и не изменяет её микропрограмму.",
                30, 405, 700, 42));
            return p;
        }

        private TabPage CreateLighting()
        {
            TabPage p = Page("Подсветка");
            p.Controls.Add(Heading("Белая подсветка", 28, 25, 500));
            p.Controls.Add(Body("Управление выполняется штатными сочетаниями Fn на самой клавиатуре.",
                30, 66, 720, 30));

            string[,] rows = {
                {"Fn + \\","Переключение режимов подсветки (до 20)"},
                {"Fn + ↑","Увеличить яркость (5 уровней)"},
                {"Fn + ↓","Уменьшить яркость (5 уровней)"},
                {"Fn + ← / →","Изменение направления эффекта"},
                {"Fn + - / +","Изменение скорости (если поддерживается ревизией)"},
                {"Fn + X","Включить / выключить подсветку"},
                {"Fn + Space (удерживать 3–5 сек)","Сброс настроек клавиатуры"}
            };
            int y = 120;
            for (int i=0;i<rows.GetLength(0);i++)
            {
                Panel row = new Panel { Location=new Point(30,y), Size=new Size(770,48),
                    BackColor = i%2==0 ? Color.FromArgb(27,31,38) : Color.FromArgb(22,25,31) };
                p.Controls.Add(row);
                row.Controls.Add(new Label { Text=rows[i,0], Location=new Point(14,13),
                    Width=240, ForeColor=Color.White, Font=new Font("Segoe UI Semibold",9F,FontStyle.Bold) });
                row.Controls.Add(new Label { Text=rows[i,1], Location=new Point(260,13),
                    Width=490, ForeColor=Color.FromArgb(180,190,202) });
                y += 54;
            }
            p.Controls.Add(Body("Важно: сочетания могут немного отличаться в зависимости от аппаратной ревизии. Перед сбросом проверь руководство именно своей версии.",
                30, 510, 770, 42));
            return p;
        }

        private TabPage CreateRemap()
        {
            TabPage p = Page("Клавиши");
            p.Controls.Add(Heading("Переназначение клавиш", 28, 25, 500));
            p.Controls.Add(Body("Перехват работает на уровне Windows, пока AJAZZ CONTROL запущен.",
                30, 66, 700, 30));

            p.Controls.Add(new Label { Text="Исходная клавиша", Location=new Point(32,130),
                ForeColor=Color.Silver, AutoSize=true });
            fromKey = new ComboBox { Location=new Point(32,158), Width=220, DropDownStyle=ComboBoxStyle.DropDownList };
            p.Controls.Add(fromKey);
            p.Controls.Add(new Label { Text="Заменить на", Location=new Point(290,130),
                ForeColor=Color.Silver, AutoSize=true });
            toKey = new ComboBox { Location=new Point(290,158), Width=220, DropDownStyle=ComboBoxStyle.DropDownList };
            p.Controls.Add(toKey);

            string[] keys = { "A","B","C","D","E","F","G","H","I","J","K","L","M","N","O","P","Q","R","S","T","U","V","W","X","Y","Z",
                "F1","F2","F3","F4","F5","F6","F7","F8","F9","F10","F11","F12",
                "Space","Enter","Escape","Tab","Backspace","Delete","Insert","Home","End","PageUp","PageDown",
                "Up","Down","Left","Right","LControlKey","RControlKey","LShiftKey","RShiftKey","LMenu","RMenu" };
            fromKey.Items.AddRange(keys); toKey.Items.AddRange(keys);
            fromKey.SelectedIndex = 0; toKey.SelectedIndex = 1;

            p.Controls.Add(MakeButton("Применить", 32, 215, 150, 40, delegate {
                try {
                    remapper.SetMapping(fromKey.SelectedItem.ToString(), toKey.SelectedItem.ToString());
                    SetStatus("Переназначение применено.");
                    SaveConfig();
                } catch(Exception ex) { MessageBox.Show(ex.Message, "AJAZZ CONTROL"); }
            }));
            p.Controls.Add(MakeButton("Отключить переназначение", 195, 215, 220, 40, delegate {
                remapper.ClearMapping(); SetStatus("Переназначение отключено."); SaveConfig();
            }));
            p.Controls.Add(Body("Внимание: не переназначай системные клавиши, если не уверен в результате. Для возврата используй кнопку отключения.",
                32, 285, 700, 55));
            return p;
        }

        private TabPage CreateMacros()
        {
            TabPage p = Page("Макросы");
            p.Controls.Add(Heading("Простой макрос", 28, 25, 500));
            p.Controls.Add(Body("Введи последовательность клавиш через пробел, например: H E L L O. Это демонстрационный ввод последовательности.",
                30, 66, 760, 45));
            macroText = new TextBox { Location=new Point(32,125), Width=550, Height=28,
                BackColor=Color.FromArgb(31,35,42), ForeColor=Color.White, BorderStyle=BorderStyle.FixedSingle };
            p.Controls.Add(macroText);
            p.Controls.Add(MakeButton("Воспроизвести", 32, 175, 150, 40, delegate {
                string s = macroText.Text.Trim();
                if (s.Length == 0) return;
                try {
                    string[] parts = s.Split(new char[]{' '}, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string part in parts) {
                        Keys k;
                        if (!Enum.TryParse<Keys>(part, true, out k)) {
                            MessageBox.Show("Неизвестная клавиша: " + part); return;
                        }
                        KeyboardRemapper.SendKey(k);
                    }
                    SetStatus("Последовательность отправлена активному окну.");
                } catch(Exception ex) { MessageBox.Show(ex.Message); }
            }));
            p.Controls.Add(Body("Макрос отправляет обычные нажатия в активное окно. Не используйте его в приложениях, где автоматизация запрещена.",
                32, 235, 700, 55));
            return p;
        }

        private void SetStatus(string s)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(SetStatus), s); return; }
            status.Text = s;
        }

        private void SaveConfig()
        {
            try {
                string dir = Path.GetDirectoryName(configPath);
                Directory.CreateDirectory(dir);
                string from = fromKey != null && fromKey.SelectedItem != null ? fromKey.SelectedItem.ToString() : "";
                string to = toKey != null && toKey.SelectedItem != null ? toKey.SelectedItem.ToString() : "";
                File.WriteAllText(configPath, "from=" + from + Environment.NewLine + "to=" + to,
                    Encoding.UTF8);
            } catch { }
        }

        private void LoadConfig()
        {
            try {
                if (!File.Exists(configPath)) return;
                string[] lines = File.ReadAllLines(configPath);
                foreach(string line in lines) {
                    if (line.StartsWith("from=") && fromKey != null) fromKey.SelectedItem = line.Substring(5);
                    if (line.StartsWith("to=") && toKey != null) toKey.SelectedItem = line.Substring(3);
                }
            } catch { }
        }
    }

    public class KeyboardRemapper : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100, WM_SYSKEYDOWN = 0x0104, WM_KEYUP = 0x0101, WM_SYSKEYUP = 0x0105;
        private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);
        private HookProc callback;
        private IntPtr hook = IntPtr.Zero;
        private Keys from = Keys.None, to = Keys.None;
        public event Action<string> MappingChanged;

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT { public uint vkCode, scanCode, flags, time; public IntPtr dwExtraInfo; }

        [DllImport("user32.dll", SetLastError=true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", SetLastError=true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetModuleHandle(string lpModuleName);
        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
        private const uint KEYEVENTF_KEYUP = 0x0002;

        public KeyboardRemapper()
        {
            callback = HookCallback;
            hook = SetWindowsHookEx(WH_KEYBOARD_LL, callback, GetModuleHandle(null), 0);
        }

        public void SetMapping(string a, string b)
        {
            Keys x, y;
            if (!Enum.TryParse<Keys>(a, true, out x) || !Enum.TryParse<Keys>(b, true, out y))
                throw new InvalidOperationException("Не удалось распознать клавишу.");
            from=x; to=y;
            if (MappingChanged != null) MappingChanged("Переназначение: " + a + " → " + b);
        }

        public void ClearMapping() { from=Keys.None; to=Keys.None; }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && from != Keys.None)
            {
                int message = wParam.ToInt32();
                bool isDown = (message == WM_KEYDOWN || message == WM_SYSKEYDOWN);
                bool isUp = (message == WM_KEYUP || message == WM_SYSKEYUP);
                if (isDown || isUp)
                {
                    KBDLLHOOKSTRUCT k = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                    if ((Keys)k.vkCode == from)
                    {
                        keybd_event((byte)to, 0, isUp ? KEYEVENTF_KEYUP : 0, UIntPtr.Zero);
                        return new IntPtr(1);
                    }
                }
            }
            return CallNextHookEx(hook, nCode, wParam, lParam);
        }

        public static void SendKey(Keys k)
        {
            keybd_event((byte)k, 0, 0, UIntPtr.Zero);
            keybd_event((byte)k, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public void Dispose()
        {
            if (hook != IntPtr.Zero) { UnhookWindowsHookEx(hook); hook=IntPtr.Zero; }
        }
    }
}
