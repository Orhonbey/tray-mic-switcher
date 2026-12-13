// Mikrofon Seçici: bildirim alanında (saatin yanında) durur.
// Sağ ya da sol tıkla -> listeden mikrofonu seç -> Windows'un varsayılan mikrofonu olur.
// "Seçimi koru" açıksa başka bir program (ör. SteelSeries Sonar) değiştirirse geri alır.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator {
    [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection col);
    [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice dev);
}
[Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceCollection {
    [PreserveSig] int GetCount(out int count);
    [PreserveSig] int Item(int index, out IMMDevice dev);
}
[Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice {
    [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore ps);
    [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
}
[Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore {
    [PreserveSig] int GetCount(out int c);
    [PreserveSig] int GetAt(int i, out PKEY k);
    [PreserveSig] int GetValue(ref PKEY k, out PROPVARIANT v);
}
[StructLayout(LayoutKind.Sequential)] struct PKEY { public Guid fmtid; public int pid; }
[StructLayout(LayoutKind.Sequential)] struct PROPVARIANT { public short vt; short r1, r2, r3; public IntPtr p; IntPtr p2; }
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumerator { }

// Windows'un belgelenmemiş ama yaygın kullanılan "varsayılan aygıtı ayarla" arayüzü
[Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPolicyConfig {
    [PreserveSig] int a(); [PreserveSig] int b(); [PreserveSig] int c(); [PreserveSig] int d(); [PreserveSig] int e();
    [PreserveSig] int f(); [PreserveSig] int g(); [PreserveSig] int h(); [PreserveSig] int i(); [PreserveSig] int j();
    [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
}
[ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class PolicyConfigClient { }

class Mic { public string Id; public string Name; }

static class Audio {
    const int eCapture = 1, ACTIVE = 1;
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT pv);

    static string NameOf(IMMDevice d) {
        IPropertyStore ps;
        if (d.OpenPropertyStore(0, out ps) != 0) return "?";
        PKEY k = new PKEY { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
        PROPVARIANT v;
        if (ps.GetValue(ref k, out v) != 0) return "?";
        string s = v.vt == 31 ? Marshal.PtrToStringUni(v.p) : "?";
        PropVariantClear(ref v);
        return s;
    }

    public static List<Mic> Mics() {
        List<Mic> list = new List<Mic>();
        IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        IMMDeviceCollection col;
        if (en.EnumAudioEndpoints(eCapture, ACTIVE, out col) != 0) return list;
        int n; col.GetCount(out n);
        for (int i = 0; i < n; i++) {
            IMMDevice d; col.Item(i, out d);
            string id; d.GetId(out id);
            list.Add(new Mic { Id = id, Name = NameOf(d) });
        }
        return list;
    }

    public static string DefaultId() {
        IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        IMMDevice d;
        if (en.GetDefaultAudioEndpoint(eCapture, 0, out d) != 0 || d == null) return null;
        string id; d.GetId(out id);
        return id;
    }

    public static bool CommsMatches(string id) {
        IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        IMMDevice d;
        if (en.GetDefaultAudioEndpoint(eCapture, 2, out d) != 0 || d == null) return false;
        string cid; d.GetId(out cid);
        return cid == id;
    }

    public static void SetDefault(string id) {
        IPolicyConfig p = (IPolicyConfig)new PolicyConfigClient();
        for (int role = 0; role < 3; role++) p.SetDefaultEndpoint(id, role); // konsol, multimedya, iletişim
    }
}

class App : ApplicationContext {
    NotifyIcon tray;
    ContextMenuStrip menu;
    System.Windows.Forms.Timer timer;
    string cfgPath;
    bool keep;
    string keepId;

    public App() {
        cfgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ayarlar.txt");
        LoadCfg();

        menu = new ContextMenuStrip();
        menu.Opening += delegate(object s, System.ComponentModel.CancelEventArgs e) { Build(); e.Cancel = false; };
        Build();

        tray = new NotifyIcon();
        tray.Icon = MakeIcon();
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        tray.MouseUp += delegate(object s, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) {
                MethodInfo mi = typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);
                if (mi != null) mi.Invoke(tray, null);
            }
        };
        UpdateTip();

        timer = new System.Windows.Forms.Timer();
        timer.Interval = 3000;
        timer.Tick += delegate { Tick(); };
        timer.Start();
    }

    void Build() {
        menu.Items.Clear();
        ToolStripMenuItem head = new ToolStripMenuItem("Mikrofon seç");
        head.Enabled = false;
        menu.Items.Add(head);

        List<Mic> mics;
        string def;
        try { mics = Audio.Mics(); def = Audio.DefaultId(); }
        catch { mics = new List<Mic>(); def = null; }

        if (mics.Count == 0) {
            ToolStripMenuItem none = new ToolStripMenuItem("Etkin mikrofon bulunamadı");
            none.Enabled = false;
            menu.Items.Add(none);
        }
        foreach (Mic m in mics) {
            Mic mic = m;
            ToolStripMenuItem it = new ToolStripMenuItem(mic.Name);
            it.Checked = mic.Id == def;
            if (it.Checked) it.Font = new Font(it.Font, FontStyle.Bold);
            it.Click += delegate { Choose(mic); };
            menu.Items.Add(it);
        }

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(PubgMenu(mics));
        menu.Items.Add(AppsMenu(mics));

        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem k = new ToolStripMenuItem("Seçimi koru (başka program değiştirirse geri al)");
        k.Checked = keep;
        k.Click += delegate {
            keep = !keep;
            if (keep) keepId = Audio.DefaultId();
            SaveCfg();
        };
        menu.Items.Add(k);

        ToolStripMenuItem settings = new ToolStripMenuItem("Windows ses ayarlarını aç");
        settings.Click += delegate { try { Process.Start("control.exe", "mmsys.cpl,,1"); } catch { } };
        menu.Items.Add(settings);

        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem exit = new ToolStripMenuItem("Çıkış");
        exit.Click += delegate { timer.Stop(); tray.Visible = false; Application.Exit(); };
        menu.Items.Add(exit);
    }

    // ---------- PUBG ----------
    const string PubgExe = "TslGame";
    string pubgMicId;      // PUBG'ye atanacak mikrofon; null = otomatik ayar kapalı
    int lastPubgPid;

    static Process FindProc(string name) {
        Process[] ps = Process.GetProcessesByName(name);
        return ps.Length > 0 ? ps[0] : null;
    }

    static ToolStripMenuItem Info(string text) {
        ToolStripMenuItem it = new ToolStripMenuItem(text);
        it.Enabled = false;
        return it;
    }

    ToolStripMenuItem PubgMenu(List<Mic> mics) {
        ToolStripMenuItem root = new ToolStripMenuItem("PUBG için mikrofon");
        Process pubg = FindProc(PubgExe);
        root.DropDownItems.Add(Info(pubg != null ? "PUBG açık" : "PUBG kapalı: seçim oyun açılınca uygulanır"));
        root.DropDownItems.Add(new ToolStripSeparator());
        foreach (Mic m in mics) {
            Mic mic = m;
            ToolStripMenuItem it = new ToolStripMenuItem(mic.Name);
            it.Checked = mic.Id == pubgMicId;
            it.Click += delegate {
                pubgMicId = mic.Id;
                lastPubgPid = 0;
                SaveCfg();
                Process p = FindProc(PubgExe);
                if (p != null) AssignToApp(p.Id, mic, "PUBG");
                else tray.ShowBalloonTip(2500, "PUBG mikrofonu kaydedildi", mic.Name + "\nOyun açılınca otomatik ayarlanacak.", ToolTipIcon.Info);
            };
            root.DropDownItems.Add(it);
        }
        root.DropDownItems.Add(new ToolStripSeparator());
        ToolStripMenuItem off = new ToolStripMenuItem("Otomatik ayarlamayı kapat");
        off.Enabled = pubgMicId != null;
        off.Click += delegate { pubgMicId = null; SaveCfg(); };
        root.DropDownItems.Add(off);
        return root;
    }

    // ---------- Açık uygulamalar ----------
    ToolStripMenuItem AppsMenu(List<Mic> mics) {
        ToolStripMenuItem root = new ToolStripMenuItem("Açık uygulamaya mikrofon ata");
        SortedDictionary<string, Process> apps = new SortedDictionary<string, Process>(StringComparer.OrdinalIgnoreCase);
        int self = Process.GetCurrentProcess().Id;
        foreach (Process p in Process.GetProcesses()) {
            try {
                if (p.Id == self || p.MainWindowHandle == IntPtr.Zero || p.MainWindowTitle.Length == 0) continue;
                if (!apps.ContainsKey(p.ProcessName)) apps.Add(p.ProcessName, p);
            } catch { }
        }
        if (apps.Count == 0) root.DropDownItems.Add(Info("Açık uygulama bulunamadı"));
        foreach (KeyValuePair<string, Process> kv in apps) {
            int pid = kv.Value.Id;
            string title = kv.Value.MainWindowTitle;
            if (title.Length > 40) title = title.Substring(0, 37) + "...";
            string label = kv.Key + "  (" + title + ")";
            ToolStripMenuItem app = new ToolStripMenuItem(label);
            string current = null;
            try { current = UygulamaMikrofonu.Oku(pid); } catch { }
            if (current != null) app.Font = new Font(app.Font, FontStyle.Bold);
            foreach (Mic m in mics) {
                Mic mic = m;
                ToolStripMenuItem it = new ToolStripMenuItem(mic.Name);
                it.Checked = mic.Id == current;
                it.Click += delegate { AssignToApp(pid, mic, kv.Key); };
                app.DropDownItems.Add(it);
            }
            root.DropDownItems.Add(app);
        }
        root.DropDownItems.Add(new ToolStripSeparator());
        ToolStripMenuItem reset = new ToolStripMenuItem("Tüm uygulama atamalarını sıfırla...");
        reset.Click += delegate {
            DialogResult r = MessageBox.Show(
                "Bütün uygulamalara ayrı ayrı atanmış ses aygıtları (mikrofon ve hoparlör) kaldırılır, " +
                "hepsi yeniden Windows varsayılanını kullanır.\n\nWindows'un Ses karıştırıcısındaki \"Sıfırla\" düğmesiyle aynıdır. Devam edilsin mi?",
                "Mikrofon Seçici", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
            try {
                UygulamaMikrofonu.Sifirla();
                lastPubgPid = 0;
                tray.ShowBalloonTip(2000, "Sıfırlandı", "Uygulamalar Windows varsayılanını kullanıyor.", ToolTipIcon.Info);
            } catch (Exception ex) {
                tray.ShowBalloonTip(3000, "Sıfırlanamadı", ex.Message, ToolTipIcon.Error);
            }
        };
        root.DropDownItems.Add(reset);
        return root;
    }

    void AssignToApp(int pid, Mic mic, string appName) {
        try {
            UygulamaMikrofonu.Ata(pid, mic.Id);
            tray.ShowBalloonTip(2500, appName + " mikrofonu: " + mic.Name,
                "Oyun/uygulama hemen algılamazsa kapatıp yeniden aç.", ToolTipIcon.Info);
        } catch (Exception ex) {
            tray.ShowBalloonTip(3000, appName + " için atanamadı", ex.Message, ToolTipIcon.Error);
        }
    }

    void PubgTick() {
        if (pubgMicId == null) return;
        Process p = FindProc(PubgExe);
        if (p == null) { lastPubgPid = 0; return; }
        if (p.Id == lastPubgPid) return;
        lastPubgPid = p.Id;
        if (UygulamaMikrofonu.Oku(p.Id) == pubgMicId) return; // zaten doğru
        foreach (Mic m in Audio.Mics()) {
            if (m.Id == pubgMicId) { AssignToApp(p.Id, m, "PUBG"); return; }
        }
    }

    void Choose(Mic m) {
        try {
            Audio.SetDefault(m.Id);
            if (keep) { keepId = m.Id; SaveCfg(); }
            UpdateTip();
            tray.ShowBalloonTip(2000, "Mikrofon değişti", m.Name, ToolTipIcon.Info);
        } catch (Exception ex) {
            tray.ShowBalloonTip(3000, "Mikrofon değiştirilemedi", ex.Message, ToolTipIcon.Error);
        }
    }

    void Tick() {
        try {
            if (keep && keepId != null) {
                string def = Audio.DefaultId();
                if (def != keepId || !Audio.CommsMatches(keepId)) {
                    foreach (Mic m in Audio.Mics()) {
                        if (m.Id == keepId) { // takılı değilse dokunma
                            Audio.SetDefault(keepId);
                            tray.ShowBalloonTip(2000, "Mikrofon geri alındı", m.Name, ToolTipIcon.Info);
                            break;
                        }
                    }
                }
            }
            UpdateTip();
        } catch { }
        try { PubgTick(); } catch { }
    }

    void UpdateTip() {
        string name = "yok";
        try {
            string def = Audio.DefaultId();
            foreach (Mic m in Audio.Mics()) if (m.Id == def) name = m.Name;
        } catch { }
        string tip = "Mikrofon: " + name;
        if (tip.Length > 63) tip = tip.Substring(0, 60) + "...";
        tray.Text = tip;
    }

    void LoadCfg() {
        try {
            if (!File.Exists(cfgPath)) return;
            string[] l = File.ReadAllLines(cfgPath);
            keep = l.Length > 0 && l[0] == "koru";
            keepId = l.Length > 1 && l[1].Length > 0 ? l[1] : null;
            pubgMicId = l.Length > 2 && l[2].Length > 0 ? l[2] : null;
        } catch { }
    }

    void SaveCfg() {
        try { File.WriteAllLines(cfgPath, new string[] { keep ? "koru" : "serbest", keepId ?? "", pubgMicId ?? "" }); } catch { }
    }

    static Icon MakeIcon() {
        Bitmap b = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(b)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(37, 120, 210))) g.FillEllipse(bg, 0, 0, 31, 31);
            using (GraphicsPath p = new GraphicsPath()) { // mikrofon kapsülü
                int x = 11, y = 5, w = 10, h = 15, r = 10;
                p.AddArc(x, y, r, r, 180, 180);
                p.AddArc(x, y + h - r, r, r, 0, 180);
                p.CloseFigure();
                g.FillPath(Brushes.White, p);
            }
            using (Pen pen = new Pen(Color.White, 2.2f)) {
                g.DrawArc(pen, 8, 10, 16, 14, 0, 180); // tutacak
                g.DrawLine(pen, 16, 24, 16, 27);
                g.DrawLine(pen, 12, 27, 20, 27);
            }
        }
        return Icon.FromHandle(b.GetHicon());
    }
}

static class Program {
    [STAThread]
    static void Main() {
        bool created;
        Mutex m = new Mutex(true, "MikrofonSecici_TekKopya", out created);
        if (!created) return; // zaten çalışıyor
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new App());
        GC.KeepAlive(m);
    }
}
