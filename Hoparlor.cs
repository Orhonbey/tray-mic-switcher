// Bildirim alanındaki ikinci simge: hoparlör.
// Tıkla -> ses düzeyini kaydır ya da listeden hoparlörü seç.
// Menü açıkken ses nesnesi elde tutulur (kaydırıcı anında tepki versin diye), kapanınca bırakılır.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolume {
    [PreserveSig] int a(); [PreserveSig] int b(); [PreserveSig] int c(); [PreserveSig] int d();
    [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid context);
    [PreserveSig] int e();
    [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
    [PreserveSig] int f(); [PreserveSig] int g(); [PreserveSig] int h(); [PreserveSig] int i();
    [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
    [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
}

// Varsayılan hoparlörün ana ses düzeyi
class SesDuzeyi : IDisposable {
    IAudioEndpointVolume v;
    Guid ctx = Guid.Empty;

    SesDuzeyi(IAudioEndpointVolume v) { this.v = v; }

    // Hoparlör yoksa null
    public static SesDuzeyi Ac() {
        object o = Audio.ActivateDefault(Audio.Render, typeof(IAudioEndpointVolume).GUID);
        return o == null ? null : new SesDuzeyi((IAudioEndpointVolume)o);
    }

    public int Yuzde {
        get { float f; return v.GetMasterVolumeLevelScalar(out f) == 0 ? (int)Math.Round(f * 100) : 0; }
        set { v.SetMasterVolumeLevelScalar(value / 100f, ref ctx); }
    }

    public bool Sessiz {
        get { bool m; return v.GetMute(out m) == 0 && m; }
        set { v.SetMute(value, ref ctx); }
    }

    public void Dispose() { Audio.Rel(v); v = null; }
}

// Menünün içindeki kaydırıcı: tıkla, sürükle ya da tekerleği çevir
class SesKaydirici : Control {
    const int Pay = 12, YaziGenisligi = 48;
    int deger;
    bool sessiz;
    public event Action<int> Degisti;

    public SesKaydirici(int deger, bool sessiz) {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        this.deger = deger;
        this.sessiz = sessiz;
    }

    int Yol { get { return Math.Max(1, Width - 2 * Pay - YaziGenisligi); } }

    public void Ayarla(int yeni) {
        yeni = Math.Max(0, Math.Min(100, yeni));
        if (yeni == deger && !sessiz) return;
        deger = yeni;
        sessiz = false; // ses düzeyi değişince ses de açılır
        Invalidate();
        if (Degisti != null) Degisti(deger);
    }

    public void Tekerlek(MouseEventArgs e) {
        HandledMouseEventArgs h = e as HandledMouseEventArgs;
        if (h != null) h.Handled = true; // menüye ikinci kez gitmesin
        Ayarla(deger + (e.Delta > 0 ? 2 : -2));
    }

    void Fare(MouseEventArgs e) {
        if (e.Button == MouseButtons.Left) Ayarla((int)Math.Round((e.X - Pay) * 100.0 / Yol));
    }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Fare(e); }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Fare(e); }
    protected override void OnMouseWheel(MouseEventArgs e) { Tekerlek(e); base.OnMouseWheel(e); }

    protected override void OnPaint(PaintEventArgs e) {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int y = Height / 2, x = Pay + Yol * deger / 100;
        Color renk = sessiz ? Color.Gray : Hoparlor.Renk;
        using (Pen bos = new Pen(Color.FromArgb(200, 200, 200), 4))
        using (Pen dolu = new Pen(renk, 4))
        using (SolidBrush topuz = new SolidBrush(renk)) {
            bos.StartCap = bos.EndCap = dolu.StartCap = dolu.EndCap = LineCap.Round;
            g.DrawLine(bos, Pay, y, Pay + Yol, y);
            if (x > Pay) g.DrawLine(dolu, Pay, y, x, y);
            g.FillEllipse(topuz, x - 8, y - 8, 16, 16);
        }
        TextRenderer.DrawText(g, sessiz ? "kapalı" : "%" + deger, Font,
            new Rectangle(Width - YaziGenisligi, 0, YaziGenisligi, Height), SystemColors.MenuText,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

class Hoparlor {
    public static readonly Color Renk = Color.FromArgb(20, 140, 95);

    public bool Koru;      // "Seçimi koru" açık mı
    public string KoruId;  // korunan hoparlör
    readonly Action kaydet, cikis;
    readonly NotifyIcon tray;
    readonly ContextMenuStrip menu;
    readonly Font bold;
    SesDuzeyi ses; // yalnız menü açıkken dolu
    SesKaydirici kaydirici;

    public Hoparlor(bool koru, string koruId, Action kaydet, Action cikis) {
        Koru = koru;
        KoruId = koruId;
        this.kaydet = kaydet;
        this.cikis = cikis;

        menu = new ContextMenuStrip();
        bold = new Font(menu.Font, FontStyle.Bold);
        menu.Opening += delegate(object s, System.ComponentModel.CancelEventArgs e) { Build(); e.Cancel = false; };
        menu.Closed += delegate { SesiBirak(); };
        menu.MouseWheel += delegate(object s, MouseEventArgs e) { if (kaydirici != null) kaydirici.Tekerlek(e); };
        Build();
        SesiBirak();

        tray = new NotifyIcon();
        tray.Icon = MakeIcon();
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        App.SolTiklaAc(tray);
        Tick();
    }

    public void Gizle() { tray.Visible = false; }

    void SesiBirak() {
        if (ses != null) ses.Dispose();
        ses = null;
    }

    void Build() {
        App.Temizle(menu);
        SesiBirak();
        kaydirici = null;

        List<Mic> list;
        string def;
        try { list = Audio.List(Audio.Render); def = Audio.DefaultId(Audio.Render, 0); }
        catch { list = new List<Mic>(); def = null; }
        try { ses = SesDuzeyi.Ac(); } catch { }

        if (ses != null) {
            bool sessiz = ses.Sessiz;
            kaydirici = new SesKaydirici(ses.Yuzde, sessiz);
            kaydirici.Degisti += delegate(int yuzde) {
                if (ses == null) return;
                ses.Yuzde = yuzde;
                if (ses.Sessiz) ses.Sessiz = false;
            };
            ToolStripControlHost host = new ToolStripControlHost(kaydirici);
            host.AutoSize = false;
            host.Size = new Size(280, 34);
            menu.Items.Add(host);

            ToolStripMenuItem kapat = new ToolStripMenuItem("Sesi kapat");
            kapat.Checked = sessiz;
            // menü kapanınca "ses" bırakıldığı için burada yeniden açılır
            kapat.Click += delegate {
                try { using (SesDuzeyi s = SesDuzeyi.Ac()) if (s != null) s.Sessiz = !sessiz; } catch { }
            };
            menu.Items.Add(kapat);
            menu.Items.Add(new ToolStripSeparator());
        }

        menu.Items.Add(App.Info(list.Count == 0 ? "Etkin hoparlör bulunamadı" : "Hoparlör seç"));
        foreach (Mic m in list) {
            Mic h = m;
            ToolStripMenuItem it = new ToolStripMenuItem(h.Name);
            it.Checked = h.Id == def;
            if (it.Checked) it.Font = bold;
            it.Click += delegate { Sec(h); };
            menu.Items.Add(it);
        }

        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem k = new ToolStripMenuItem("Seçimi koru (başka program değiştirirse geri al)");
        k.Checked = Koru;
        k.Click += delegate {
            Koru = !Koru;
            if (Koru) KoruId = Audio.DefaultId(Audio.Render, 0);
            kaydet();
        };
        menu.Items.Add(k);

        ToolStripMenuItem ayar = new ToolStripMenuItem("Windows ses ayarlarını aç");
        ayar.Click += delegate { try { Process.Start("control.exe", "mmsys.cpl,,0"); } catch { } };
        menu.Items.Add(ayar);

        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem exit = new ToolStripMenuItem("Çıkış");
        exit.Click += delegate { cikis(); };
        menu.Items.Add(exit);
    }

    void Sec(Mic h) {
        try {
            Audio.SetDefault(h.Id);
            if (Koru) { KoruId = h.Id; kaydet(); }
            Tick();
            tray.ShowBalloonTip(2000, "Hoparlör değişti", h.Name, ToolTipIcon.Info);
        } catch (Exception ex) {
            tray.ShowBalloonTip(3000, "Hoparlör değiştirilemedi", ex.Message, ToolTipIcon.Error);
        }
    }

    // Yalnız varsayılanın kimliği okunur; hoparlör listesi ancak bir şey değişince taranır
    string sonId;
    bool okundu;
    public void Tick() {
        try {
            string def = Audio.DefaultId(Audio.Render, 0);
            if (Koru && KoruId != null && (def != KoruId || Audio.DefaultId(Audio.Render, 2) != KoruId)) {
                foreach (Mic m in Audio.List(Audio.Render)) {
                    if (m.Id == KoruId) { // takılı değilse dokunma
                        Audio.SetDefault(KoruId);
                        def = KoruId;
                        tray.ShowBalloonTip(2000, "Hoparlör geri alındı", m.Name, ToolTipIcon.Info);
                        break;
                    }
                }
            }
            if (okundu && def == sonId) return;
            tray.Text = App.Ipucu("Hoparlör: ", Audio.List(Audio.Render), def);
            sonId = def;
            okundu = true;
        } catch { }
    }

    static Icon MakeIcon() {
        Bitmap b = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(b)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (SolidBrush bg = new SolidBrush(Renk)) g.FillEllipse(bg, 0, 0, 31, 31);
            g.FillPolygon(Brushes.White, new Point[] { // hoparlör gövdesi
                new Point(6, 12), new Point(10, 12), new Point(16, 7), new Point(16, 24), new Point(10, 19), new Point(6, 19)
            });
            using (Pen pen = new Pen(Color.White, 2.2f)) { // ses dalgaları
                g.DrawArc(pen, 13, 11, 9, 9, -50, 100);
                g.DrawArc(pen, 11, 7, 16, 17, -50, 100);
            }
        }
        return Icon.FromHandle(b.GetHicon());
    }
}
