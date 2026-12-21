// Bir uygulamaya (ör. PUBG) Windows'un varsayılanından ayrı mikrofon atar.
// Windows 11'deki "Ses karıştırıcı -> uygulama -> Giriş aygıtı" ayarının aynısı.
// Belgelenmemiş Windows arayüzü (EarTrumpet de bunu kullanır); Windows 10 21H2 ve sonrası.
// Windows bu seçimi programın dosya yoluna göre hatırlar, oyun kapanıp açılınca da geçerli kalır.
// Not: Bu Windows sürümünde tek bir uygulamanın mikrofon atamasını kaldırmak reddediliyor
// (E_INVALIDARG); yalnız hepsini birden sıfırlamak (Sifirla) çalışıyor.
using System;
using System.Runtime.InteropServices;

[Guid("ab3d4648-e242-459f-b02f-541c70306324"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
interface IAudioPolicyConfigFactory {
    [PreserveSig] int f01(); [PreserveSig] int f02(); [PreserveSig] int f03(); [PreserveSig] int f04();
    [PreserveSig] int f05(); [PreserveSig] int f06(); [PreserveSig] int f07(); [PreserveSig] int f08();
    [PreserveSig] int f09(); [PreserveSig] int f10(); [PreserveSig] int f11(); [PreserveSig] int f12();
    [PreserveSig] int f13(); [PreserveSig] int f14(); [PreserveSig] int f15(); [PreserveSig] int f16();
    [PreserveSig] int f17(); [PreserveSig] int f18(); [PreserveSig] int f19();
    [PreserveSig] int SetPersistedDefaultAudioEndpoint(uint processId, int flow, int role, IntPtr deviceId);
    [PreserveSig] int GetPersistedDefaultAudioEndpoint(uint processId, int flow, int role, [MarshalAs(UnmanagedType.HString)] out string deviceId);
    [PreserveSig] int ClearAllPersistedApplicationDefaultEndpoints();
}

public static class UygulamaMikrofonu {
    [DllImport("combase.dll", PreserveSig = false)]
    static extern void RoGetActivationFactory([MarshalAs(UnmanagedType.HString)] string id, [In] ref Guid iid, [MarshalAs(UnmanagedType.IInspectable)] out object factory);
    [DllImport("combase.dll", PreserveSig = false)]
    static extern void WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string s, int length, out IntPtr hstring);
    [DllImport("combase.dll", PreserveSig = false)]
    static extern void WindowsDeleteString(IntPtr hstring);

    const string Prefix = @"\\?\SWD#MMDEVAPI#";
    const string Suffix = "#{2eef81be-33fa-4800-9670-1cd474972c3f}"; // kayıt (capture) aygıtı
    const int eCapture = 1;
    static IAudioPolicyConfigFactory factory;

    static IAudioPolicyConfigFactory F() {
        if (factory == null) {
            Guid g = typeof(IAudioPolicyConfigFactory).GUID;
            object o;
            RoGetActivationFactory("Windows.Media.Internal.AudioPolicyConfig", ref g, out o);
            factory = (IAudioPolicyConfigFactory)o;
        }
        return factory;
    }

    // micId: Audio.List() içindeki Id
    public static void Ata(int pid, string micId) {
        string full = Prefix + micId + Suffix;
        IntPtr h;
        WindowsCreateString(full, full.Length, out h);
        try {
            for (int role = 0; role < 3; role++) { // konsol, multimedya, iletişim
                int hr = F().SetPersistedDefaultAudioEndpoint((uint)pid, eCapture, role, h);
                if (hr != 0) Marshal.ThrowExceptionForHR(hr);
            }
        } finally {
            WindowsDeleteString(h);
        }
    }

    // Atanmış mikrofonun Id'si; atanmamışsa null
    public static string Oku(int pid) {
        string s;
        int hr = F().GetPersistedDefaultAudioEndpoint((uint)pid, eCapture, 0, out s);
        if (hr != 0 || string.IsNullOrEmpty(s)) return null;
        if (s.StartsWith(Prefix)) s = s.Substring(Prefix.Length);
        if (s.EndsWith(Suffix)) s = s.Substring(0, s.Length - Suffix.Length);
        return s;
    }

    // Tüm uygulamaların ses aygıtı atamalarını kaldırır (Windows'un "Sıfırla" düğmesiyle aynı)
    public static void Sifirla() {
        int hr = F().ClearAllPersistedApplicationDefaultEndpoints();
        if (hr != 0) Marshal.ThrowExceptionForHR(hr);
    }
}
