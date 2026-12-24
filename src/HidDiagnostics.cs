using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AjazzControl {
    internal sealed class HidDeviceInfo {
        public string Path, Name, Manufacturer, Product, Serial, HardwareId;
        public ushort VendorId, ProductId, Version, UsagePage, Usage;
        public ushort InputLength, OutputLength, FeatureLength;
        public override string ToString() {
            return (Name.Length == 0 ? "HID устройство" : Name) +
                "  [" + VendorId.ToString("X4") + ":" + ProductId.ToString("X4") + "]";
        }
        public string FullText() {
            StringBuilder b = new StringBuilder();
            b.AppendLine("УСТРОЙСТВО HID");
            b.AppendLine("Название: " + Name);
            b.AppendLine("Производитель: " + Manufacturer);
            b.AppendLine("Продукт: " + Product);
            b.AppendLine("Серийный номер: " + Serial);
            b.AppendLine("VID: 0x" + VendorId.ToString("X4"));
            b.AppendLine("PID: 0x" + ProductId.ToString("X4"));
            b.AppendLine("Версия устройства: 0x" + Version.ToString("X4"));
            b.AppendLine("Usage Page: 0x" + UsagePage.ToString("X4"));
            b.AppendLine("Usage: 0x" + Usage.ToString("X4"));
            b.AppendLine("Input report: " + InputLength + " bytes");
            b.AppendLine("Output report: " + OutputLength + " bytes");
            b.AppendLine("Feature report: " + FeatureLength + " bytes");
            b.AppendLine("Hardware ID: " + HardwareId);
            b.AppendLine("HID path: " + Path);
            b.AppendLine();
            b.AppendLine("Режим: только чтение. Команды управления подсветкой не отправлялись.");
            return b.ToString();
        }
    }

    internal static class HidEnumerator {
        const uint DIGCF_PRESENT = 0x00000002, DIGCF_DEVICEINTERFACE = 0x00000010;
        const uint OPEN_EXISTING = 3, FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2;
        static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        struct SP_DEVICE_INTERFACE_DATA {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct HIDD_ATTRIBUTES {
            public int Size;
            public ushort VendorID, ProductID, VersionNumber;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct HIDP_CAPS {
            public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes, NumberInputButtonCaps, NumberInputValueCaps, NumberInputDataIndices;
            public ushort NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps, NumberFeatureValueCaps, NumberFeatureDataIndices;
        }

        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_GetAttributes(IntPtr device, ref HIDD_ATTRIBUTES attributes);
        [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_GetPreparsedData(IntPtr device, out IntPtr data);
        [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data, out HIDP_CAPS caps);
        [DllImport("hid.dll", CharSet = CharSet.Unicode)] static extern bool HidD_GetManufacturerString(IntPtr device, StringBuilder buffer, int length);
        [DllImport("hid.dll", CharSet = CharSet.Unicode)] static extern bool HidD_GetProductString(IntPtr device, StringBuilder buffer, int length);
        [DllImport("hid.dll", CharSet = CharSet.Unicode)] static extern bool HidD_GetSerialNumberString(IntPtr device, StringBuilder buffer, int length);
        [DllImport("setupapi.dll", SetLastError = true)] static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerator, IntPtr hwnd, uint flags);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr info, IntPtr devInfo, ref Guid guid, uint index, ref SP_DEVICE_INTERFACE_DATA data);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr info, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, uint detailSize, out uint required, IntPtr devInfo);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiDestroyDeviceInfoList(IntPtr info);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr handle);

        static string ReadString(IntPtr h, int which) {
            StringBuilder b = new StringBuilder(256);
            bool ok = which == 0 ? HidD_GetManufacturerString(h, b, b.Capacity * 2) :
                which == 1 ? HidD_GetProductString(h, b, b.Capacity * 2) :
                HidD_GetSerialNumberString(h, b, b.Capacity * 2);
            return ok ? b.ToString() : "";
        }

        public static List<HidDeviceInfo> Scan() {
            List<HidDeviceInfo> found = new List<HidDeviceInfo>();
            Guid guid; HidD_GetHidGuid(out guid);
            IntPtr set = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
            if (set == INVALID_HANDLE_VALUE) return found;
            try {
                uint i = 0;
                while (true) {
                    SP_DEVICE_INTERFACE_DATA data = new SP_DEVICE_INTERFACE_DATA();
                    data.cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA));
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, i++, ref data)) break;
                    uint required;
                    SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out required, IntPtr.Zero);
                    if (required == 0) continue;
                    IntPtr detail = Marshal.AllocHGlobal((int)required);
                    try {
                        Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                        if (!SetupDiGetDeviceInterfaceDetail(set, ref data, detail, required, out required, IntPtr.Zero)) continue;
                        string path = Marshal.PtrToStringUni(IntPtr.Add(detail, IntPtr.Size == 8 ? 8 : 4));
                        if (String.IsNullOrEmpty(path)) continue;
                        IntPtr h = CreateFile(path, 0, FILE_SHARE_READ | FILE_SHARE_WRITE, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
                        if (h == INVALID_HANDLE_VALUE) continue;
                        try {
                            HIDD_ATTRIBUTES a = new HIDD_ATTRIBUTES(); a.Size = Marshal.SizeOf(typeof(HIDD_ATTRIBUTES));
                            if (!HidD_GetAttributes(h, ref a)) continue;
                            HidDeviceInfo d = new HidDeviceInfo();
                            d.Path = path; d.VendorId = a.VendorID; d.ProductId = a.ProductID; d.Version = a.VersionNumber;
                            d.Manufacturer = ReadString(h, 0); d.Product = ReadString(h, 1); d.Serial = ReadString(h, 2);
                            d.Name = d.Product.Length > 0 ? d.Product : d.Manufacturer;
                            d.HardwareId = "VID_" + a.VendorID.ToString("X4") + "&PID_" + a.ProductID.ToString("X4");
                            IntPtr pp;
                            if (HidD_GetPreparsedData(h, out pp)) {
                                try {
                                    HIDP_CAPS caps;
                                    if (HidP_GetCaps(pp, out caps) >= 0) {
                                        d.UsagePage = caps.UsagePage; d.Usage = caps.Usage;
                                        d.InputLength = caps.InputReportByteLength; d.OutputLength = caps.OutputReportByteLength;
                                        d.FeatureLength = caps.FeatureReportByteLength;
                                    }
                                } finally { HidD_FreePreparsedData(pp); }
                            }
                            found.Add(d);
                        } finally { CloseHandle(h); }
                    } finally { Marshal.FreeHGlobal(detail); }
                }
            } finally { SetupDiDestroyDeviceInfoList(set); }
            return found;
        }
    }

    internal sealed class HardwareInfoForm : Form {
        ListBox devices;
        TextBox details, activity;
        Label state;
        List<HidDeviceInfo> found = new List<HidDeviceInfo>();
        const int WM_INPUT = 0x00FF, RID_INPUT = 0x10000003, RIDI_DEVICENAME = 0x20000007;
        const uint RIDEV_INPUTSINK = 0x00000100;
        [StructLayout(LayoutKind.Sequential)] struct RAWINPUTDEVICE { public ushort UsagePage, Usage; public uint Flags; public IntPtr Target; }
        [StructLayout(LayoutKind.Sequential)] struct RAWINPUTHEADER { public uint Type, Size; public IntPtr Device, WParam; }
        [StructLayout(LayoutKind.Sequential)] struct RAWKEYBOARD { public ushort MakeCode, Flags, Reserved, VKey; public uint Message, ExtraInformation; }
        [StructLayout(LayoutKind.Explicit)] struct RAWUNION { [FieldOffset(0)] public RAWKEYBOARD Keyboard; }
        [StructLayout(LayoutKind.Sequential)] struct RAWINPUT { public RAWINPUTHEADER Header; public RAWUNION Data; }
        [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices, uint count, uint size);
        [DllImport("user32.dll", SetLastError = true)] static extern uint GetRawInputData(IntPtr raw, uint command, IntPtr data, ref uint size, uint headerSize);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, StringBuilder data, ref uint size);

        public HardwareInfoForm() {
            Text = "AJAZZ CONTROL — полная информация о клавиатуре";
            Width = 1040; Height = 700; MinimumSize = new Size(850, 580);
            StartPosition = FormStartPosition.CenterParent; BackColor = Color.FromArgb(15, 19, 25);
            ForeColor = Color.White; Font = new Font("Segoe UI", 9);
            Label title = new Label { Text = "ОБНАРУЖЕНИЕ И ИНФОРМАЦИЯ ОБ УСТРОЙСТВАХ", Location = new Point(18, 14), AutoSize = true, Font = new Font("Segoe UI", 14, FontStyle.Bold) };
            Controls.Add(title);
            Button refresh = new Button { Text = "ОБНОВИТЬ СПИСОК", Location = new Point(790, 12), Size = new Size(210, 34) };
            refresh.Click += delegate { ScanDevices(); }; Controls.Add(refresh);
            state = new Label { Text = "Сканирование HID устройств...", Location = new Point(20, 48), AutoSize = true, ForeColor = Color.LightGreen }; Controls.Add(state);
            devices = new ListBox { Location = new Point(20, 80), Size = new Size(420, 230), BackColor = Color.FromArgb(25, 31, 40), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            devices.SelectedIndexChanged += delegate { ShowSelected(); }; Controls.Add(devices);
            details = new TextBox { Location = new Point(455, 80), Size = new Size(545, 420), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, BackColor = Color.FromArgb(22, 27, 35), ForeColor = Color.Gainsboro, Font = new Font("Consolas", 9) }; Controls.Add(details);
            Label keys = new Label { Text = "ЖИВОЙ ТЕСТ КЛАВИШ — нажимай кнопки на клавиатуре (работает даже когда окно не в фокусе)", Location = new Point(20, 330), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.FromArgb(145, 180, 220) }; Controls.Add(keys);
            activity = new TextBox { Location = new Point(20, 358), Size = new Size(980, 125), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.FromArgb(22, 27, 35), ForeColor = Color.White, Font = new Font("Consolas", 10) }; Controls.Add(activity);
            Label note = new Label { Text = "Примечание: HID-отчёты и дескрипторы читаются без записи. Нажатия клавиш показываются через Windows Raw Input. Это не меняет подсветку.", Location = new Point(20, 505), Size = new Size(980, 42), ForeColor = Color.Silver }; Controls.Add(note);
            ScanDevices();
        }
        void ScanDevices() {
            devices.Items.Clear(); found = HidEnumerator.Scan();
            foreach (HidDeviceInfo d in found) devices.Items.Add(d);
            state.Text = "Найдено HID интерфейсов: " + found.Count + ". Ищи VID_1A2C / PID_9605.";
            state.ForeColor = Color.LightGreen;
            if (found.Count > 0) devices.SelectedIndex = 0;
            else details.Text = "HID-устройства не найдены. Проверь подключение клавиатуры и права Windows.";
        }
        void ShowSelected() {
            int n = devices.SelectedIndex;
            if (n < 0 || n >= found.Count) return;
            details.Text = found[n].FullText();
        }
        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            RAWINPUTDEVICE[] r = new RAWINPUTDEVICE[1];
            r[0].UsagePage = 1; r[0].Usage = 6; r[0].Flags = RIDEV_INPUTSINK; r[0].Target = Handle;
            if (!RegisterRawInputDevices(r, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE))))
                activity.Text = "Не удалось включить Raw Input: " + Marshal.GetLastWin32Error();
            else activity.Text = "Готово. Нажимай любые клавиши. Список обновляется в реальном времени.";
        }
        protected override void WndProc(ref Message m) {
            if (m.Msg == WM_INPUT) ReadKey(m.LParam);
            base.WndProc(ref m);
        }
        void ReadKey(IntPtr raw) {
            uint size = 0; uint header = (uint)Marshal.SizeOf(typeof(RAWINPUTHEADER));
            GetRawInputData(raw, RID_INPUT, IntPtr.Zero, ref size, header);
            if (size == 0) return;
            IntPtr mem = Marshal.AllocHGlobal((int)size);
            try {
                if (GetRawInputData(raw, RID_INPUT, mem, ref size, header) == size) {
                    RAWINPUT input = (RAWINPUT)Marshal.PtrToStructure(mem, typeof(RAWINPUT));
                    RAWKEYBOARD k = input.Data.Keyboard;
                    bool up = (k.Flags & 1) != 0;
                    string path = DeviceName(input.Header.Device);
                    string line = DateTime.Now.ToString("HH:mm:ss.fff") + "  " + (up ? "UP  " : "DOWN") +
                        "  VK=0x" + k.VKey.ToString("X2") + " (" + ((Keys)k.VKey).ToString() + ")" +
                        "  Scan=0x" + k.MakeCode.ToString("X2") + "  " + path;
                    activity.AppendText(Environment.NewLine + line);
                }
            } finally { Marshal.FreeHGlobal(mem); }
        }
        string DeviceName(IntPtr h) {
            uint size = 0; GetRawInputDeviceInfo(h, RIDI_DEVICENAME, null, ref size);
            if (size == 0) return "устройство не определено";
            StringBuilder b = new StringBuilder((int)size);
            if (GetRawInputDeviceInfo(h, RIDI_DEVICENAME, b, ref size) == UInt32.MaxValue) return "ошибка имени устройства";
            return b.ToString();
        }
    }
}