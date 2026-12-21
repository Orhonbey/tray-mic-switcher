// Mikrofon Seçici: bildirim alanında (saatin yanında) durur.
// Sağ ya da sol tıkla -> listeden mikrofonu seç -> Windows'un varsayılan mikrofonu olur.
// Yanındaki hoparlör simgesi Hoparlor.cs dosyasındadır.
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

// Ses aygıtı (mikrofon ya da hoparlör)
class Mic { public string Id; public string Name; }

// Windows ses nesneleri iş biter bitmez bırakılır (Rel); çöp toplayıcıyı beklemez.
static class Audio {
    public const int Render = 0, Capture = 1; // hoparlör, mikrofon
    const int ACTIVE = 1;
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT pv);

    static IMMDeviceEnumerator enumerator; // bir kez oluşturulur, hep kullanılır
    static IMMDeviceEnumerator En() {
        if (enumerator == null) enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        return enumerator;
    }

    public static void Rel(object o) {
        if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o);
    }

    static string NameOf(IMMDevice d) {
        IPropertyStore ps = null;
        try {
            if (d.OpenPropertyStore(0, out ps) != 0) return "?";
            PKEY k = new PKEY { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
            PROPVARIANT v;
            if (ps.GetValue(ref k, out v) != 0) return "?";
            string s = v.vt == 31 ? Marshal.PtrToStringUni(v.p) : "?";
            PropVariantClear(ref v);
            return s;
        } finally { Rel(ps); }
    }

    public static List<Mic> List(int flow) {
        List<Mic> list = new List<Mic>();
        IMMDeviceCollection col = null;
        try {
            if (En().EnumAudioEndpoints(flow, ACTIVE, out col) != 0) return list;
            int n; col.GetCount(out n);
            for (int i = 0; i < n; i++) {
                IMMDevice d = null;
                try {
                    col.Item(i, out d);
                    string id; d.GetId(out id);
                    list.Add(new Mic { Id = id, Name = NameOf(d) });
                } finally { Rel(d); }
            }
        } finally { Rel(col); }
        return list;
    }

    // role: 0 = varsayılan, 2 = iletişim
    public static string DefaultId(int flow, int role) {
        IMMDevice d = null;
        try {
            if (En().GetDefaultAudioEndpoint(flow, role, out d) != 0 || d == null) return null;
            string id; d.GetId(out id);
            return id;
        } finally { Rel(d); }
    }

    // Varsayılan aygıtın istenen arayüzü (ör. ses düzeyi); aygıt yoksa null
    public static object ActivateDefault(int flow, Guid iid) {
        IMMDevice d = null;
        try {
            if (En().GetDefaultAudioEndpoint(flow, 0, out d) != 0 || d == null) return null;
            object o;
            return d.Activate(ref iid, 23, IntPtr.Zero, out o) == 0 ? o : null; // 23 = CLSCTX_ALL
        } finally { Rel(d); }
    }

    public static void SetDefault(string id) {
        IPolicyConfig p = (IPolicyConfig)new PolicyConfigClient();
        try {
            for (int role = 0; role < 3; role++) p.SetDefaultEndpoint(id, role); // konsol, multimedya, iletişim
        } finally { Rel(p); }
    }
}

class App : ApplicationContext {
    NotifyIcon tray;
    ContextMenuStrip menu;
    System.Windows.Forms.Timer timer;
    string cfgPath;
    bool keep;
    string keepId;
    Hoparlor hoparlor;
    bool hopKeep; string hopKeepId; // ayar dosyasından okunan hoparlör ayarı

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
        SolTiklaAc(tray);
        UpdateTip();
        hoparlor = new Hoparlor(hopKeep, hopKeepId, SaveCfg, Cikis);

        timer = new System.Windows.Forms.Timer();
        timer.Interval = 3000;
        timer.Tick += delegate { Tick(); hoparlor.Tick(); };
        timer.Start();
    }

    // Sol tık da sağ tık gibi menüyü açar
    public static void SolTiklaAc(NotifyIcon t) {
        t.MouseUp += delegate(object s, MouseEventArgs e) {
            if (e.Button == MouseButtons.Left) {
                MethodInfo mi = typeof(NotifyIcon).GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);
                if (mi != null) mi.Invoke(t, null);
            }
        };
    }

    // Eski menü öğelerini hemen bırak
    public static void Temizle(ContextMenuStrip menu) {
        ToolStripItem[] old = new ToolStripItem[menu.Items.Count];
        menu.Items.CopyTo(old, 0);
        menu.Items.Clear();
        foreach (ToolStripItem o in old) o.Dispose();
    }

    void Cikis() {
        timer.Stop();
        tray.Visible = false;
        hoparlor.Gizle();
        Application.Exit();
    }

    Font bold; // kalın yazı tipi bir kez oluşturulur
    Font Bold() {
        if (bold == null) bold = new Font(menu.Font, FontStyle.Bold);
        return bold;
    }

    void Build() {
        Temizle(menu);
        ToolStripMenuItem head = new ToolStripMenuItem("Mikrofon seç");
        head.Enabled = false;
        menu.Items.Add(head);

        List<Mic> mics;
        string def;
        try { mics = Audio.List(Audio.Capture); def = Audio.DefaultId(Audio.Capture, 0); }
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
            if (it.Checked) it.Font = Bold();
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
            if (keep) keepId = Audio.DefaultId(Audio.Capture, 0);
            SaveCfg();
        };
        menu.Items.Add(k);

        ToolStripMenuItem auto = new ToolStripMenuItem("Windows açılışında başlat");
        try { auto.Checked = Baslangic.Acik(); } catch { }
        auto.Click += delegate {
            bool on = !auto.Checked;
            try {
                Baslangic.Ayarla(on);
                tray.ShowBalloonTip(2000, on ? "Açılışta başlayacak" : "Açılışta başlamayacak",
                    on ? "Windows açılınca Mikrofon Seçici kendiliğinden başlar." : "Otomatik başlatma kapatıldı.", ToolTipIcon.Info);
            } catch (Exception ex) {
                tray.ShowBalloonTip(3000, "Ayar değiştirilemedi", ex.Message, ToolTipIcon.Error);
            }
        };
        menu.Items.Add(auto);

        ToolStripMenuItem settings = new ToolStripMenuItem("Windows ses ayarlarını aç");
        settings.Click += delegate { try { Process.Start("control.exe", "mmsys.cpl,,1"); } catch { } };
        menu.Items.Add(settings);

        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem exit = new ToolStripMenuItem("Çıkış");
        exit.Click += delegate { Cikis(); };
        menu.Items.Add(exit);
    }

    // ---------- PUBG ----------
    const string PubgExe = "TslGame";
    string pubgMicId;      // PUBG'ye atanacak mikrofon; null = otomatik ayar kapalı
    int lastPubgPid;

    // Sürecin kimliği (yoksa 0); Process nesneleri hemen bırakılır
    static int FindPid(string name) {
        Process[] ps = Process.GetProcessesByName(name);
        int pid = ps.Length > 0 ? ps[0].Id : 0;
        foreach (Process p in ps) p.Dispose();
        return pid;
    }

    public static ToolStripMenuItem Info(string text) {
        ToolStripMenuItem it = new ToolStripMenuItem(text);
        it.Enabled = false;
        return it;
    }

    ToolStripMenuItem PubgMenu(List<Mic> mics) {
        ToolStripMenuItem root = new ToolStripMenuItem("PUBG için mikrofon");
        root.DropDownItems.Add(Info(FindPid(PubgExe) != 0 ?"PUBG açık" : "PUBG kapalı: seçim oyun açılınca uygulanır"));
        root.DropDownItems.Add(new ToolStripSeparator());
        foreach (Mic m in mics) {
            Mic mic = m;
            ToolStripMenuItem it = new ToolStripMenuItem(mic.Name);
            it.Checked = mic.Id == pubgMicId;
            it.Click += delegate {
                pubgMicId = mic.Id;
                lastPubgPid = 0;
                SaveCfg();
                int pid = FindPid(PubgExe);
                if (pid != 0) AssignToApp(pid, mic, "PUBG");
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
        // ad -> (kimlik, pencere başlığı); Process nesneleri hemen bırakılır
        SortedDictionary<string, KeyValuePair<int, string>> apps = new SortedDictionary<string, KeyValuePair<int, string>>(StringComparer.OrdinalIgnoreCase);
        int self;
        using (Process me = Process.GetCurrentProcess()) self = me.Id;
        foreach (Process p in Process.GetProcesses()) {
            try {
                if (p.Id == self || p.MainWindowHandle == IntPtr.Zero || p.MainWindowTitle.Length == 0) continue;
                if (!apps.ContainsKey(p.ProcessName)) apps.Add(p.ProcessName, new KeyValuePair<int, string>(p.Id, p.MainWindowTitle));
            } catch {
            } finally { p.Dispose(); }
        }
        if (apps.Count == 0) root.DropDownItems.Add(Info("Açık uygulama bulunamadı"));
        foreach (KeyValuePair<string, KeyValuePair<int, string>> kv in apps) {
            int pid = kv.Value.Key;
            string title = kv.Value.Value;
            if (title.Length > 40) title = title.Substring(0, 37) + "...";
            string label = kv.Key + "  (" + title + ")";
            ToolStripMenuItem app = new ToolStripMenuItem(label);
            string current = null;
            try { current = UygulamaMikrofonu.Oku(pid); } catch { }
            if (current != null) app.Font = Bold();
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

    void PubgTick(List<Mic> mics) {
        if (pubgMicId == null) return;
        int pid = FindPid(PubgExe);
        if (pid == 0) { lastPubgPid = 0; return; }
        if (pid == lastPubgPid) return;
        lastPubgPid = pid;
        if (UygulamaMikrofonu.Oku(pid) == pubgMicId) return; // zaten doğru
        foreach (Mic m in mics) {
            if (m.Id == pubgMicId) { AssignToApp(pid, m, "PUBG"); return; }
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

    // Her 3 saniyede: mikrofon listesi ve varsayılan bir kez okunur, her iş bunu kullanır
    void Tick() {
        List<Mic> mics;
        try { mics = Audio.List(Audio.Capture); } catch { return; }
        try {
            string def = Audio.DefaultId(Audio.Capture, 0);
            if (keep && keepId != null && (def != keepId || Audio.DefaultId(Audio.Capture, 2) != keepId)) {
                foreach (Mic m in mics) {
                    if (m.Id == keepId) { // takılı değilse dokunma
                        Audio.SetDefault(keepId);
                        def = keepId;
                        tray.ShowBalloonTip(2000, "Mikrofon geri alındı", m.Name, ToolTipIcon.Info);
                        break;
                    }
                }
            }
            SetTip(mics, def);
        } catch { }
        try { PubgTick(mics); } catch { }
    }

    void UpdateTip() {
        try { SetTip(Audio.List(Audio.Capture), Audio.DefaultId(Audio.Capture, 0)); } catch { }
    }

    // Simgenin üstüne gelince çıkan yazı (Windows en çok 63 harf kabul eder)
    public static string Ipucu(string baslik, List<Mic> list, string def) {
        string name = "yok";
        foreach (Mic m in list) if (m.Id == def) name = m.Name;
        string tip = baslik + name;
        return tip.Length > 63 ? tip.Substring(0, 60) + "..." : tip;
    }

    string lastTip;
    void SetTip(List<Mic> mics, string def) {
        string tip = Ipucu("Mikrofon: ", mics, def);
        if (tip != lastTip) { tray.Text = tip; lastTip = tip; } // yalnız değişince
    }

    void LoadCfg() {
        try {
            if (!File.Exists(cfgPath)) return;
            string[] l = File.ReadAllLines(cfgPath);
            keep = l.Length > 0 && l[0] == "koru";
            keepId = l.Length > 1 && l[1].Length > 0 ? l[1] : null;
            pubgMicId = l.Length > 2 && l[2].Length > 0 ? l[2] : null;
            hopKeep = l.Length > 3 && l[3] == "koru";
            hopKeepId = l.Length > 4 && l[4].Length > 0 ? l[4] : null;
        } catch { }
    }

    void SaveCfg() {
        try {
            File.WriteAllLines(cfgPath, new string[] {
                keep ? "koru" : "serbest", keepId ?? "", pubgMicId ?? "",
                hoparlor.Koru ? "koru" : "serbest", hoparlor.KoruId ?? ""
            });
        } catch { }
    }

    static Icon MakeIcon() {
        Bitmap b = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(b)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(37, 120, 210))) g.FillEllipse(bg, 0, 0, 31, 31);
            using (GraphicsPath p = new GraphicsPath()) { // mikrofon kapsülü
                int x = 11, y = 5, h = 15, r = 10;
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
    static void Main(string[] args) {
        // Komut satırı: MikrofonSecici.exe --baslangic ac|kapat  (simge açmadan ayarlar ve çıkar)
        if (args.Length == 2 && args[0] == "--baslangic") {
            try { Baslangic.Ayarla(args[1] == "ac"); Environment.Exit(0); }
            catch { Environment.Exit(1); }
        }
        bool created;
        Mutex m = new Mutex(true, "MikrofonSecici_TekKopya", out created);
        if (!created) return; // zaten çalışıyor
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try { Baslangic.YoluGuncelle(); } catch { }
        Application.Run(new App());
        GC.KeepAlive(m);
    }
}
