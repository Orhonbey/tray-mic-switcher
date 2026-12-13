// "Windows açılışında başlat" ayarı.
// Kullanıcının kendi Run kaydını (HKCU\...\Run) kullanır; yönetici izni gerekmez.
// Görev Yöneticisi'nde "Devre dışı" yapılmışsa onu da dikkate alır (StartupApproved).
// Eski sürümlerin Başlangıç klasörüne koyduğu kısayolu da tanır ve kaldırır.
using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

public static class Baslangic {
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ApprovedRun = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    const string ApprovedFolder = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";
    const string Name = "MikrofonSecici";
    const string LnkName = "Mikrofon Secici.lnk";

    static string Command { get { return "\"" + Application.ExecutablePath + "\""; } }
    static string Lnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), LnkName); } }

    // Görev Yöneticisi'nde devre dışı bırakılmış mı (ilk bayt tekse devre dışı)
    static bool Disabled(string key, string value) {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(key)) {
            byte[] b = k == null ? null : k.GetValue(value) as byte[];
            return b != null && b.Length > 0 && (b[0] & 1) == 1;
        }
    }

    static void DeleteValue(string key, string value) {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(key, true)) {
            if (k != null) k.DeleteValue(value, false);
        }
    }

    static bool RunExists() {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) {
            return k != null && k.GetValue(Name) != null;
        }
    }

    public static bool Acik() {
        if (RunExists() && !Disabled(ApprovedRun, Name)) return true;
        if (File.Exists(Lnk) && !Disabled(ApprovedFolder, LnkName)) return true;
        return false;
    }

    public static void Ayarla(bool acik) {
        // eski kısayolu her durumda kaldır (tek yöntem: Run kaydı)
        if (File.Exists(Lnk)) File.Delete(Lnk);
        DeleteValue(ApprovedFolder, LnkName);
        DeleteValue(ApprovedRun, Name); // "devre dışı" işaretini temizle
        if (acik) {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) k.SetValue(Name, Command);
        } else {
            DeleteValue(RunKey, Name);
        }
    }

    // Program taşındıysa kayıttaki yolu güncelle
    public static void YoluGuncelle() {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true)) {
            if (k == null) return;
            string cur = k.GetValue(Name) as string;
            if (cur != null && !string.Equals(cur, Command, StringComparison.OrdinalIgnoreCase)) k.SetValue(Name, Command);
        }
    }
}
