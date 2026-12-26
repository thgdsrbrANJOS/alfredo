using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using Colors = System.Windows.Media.Colors;
using Brushes = System.Windows.Media.Brushes;

namespace AlfredoPainel.Interop;

/// <summary>
/// Dá à janela o acabamento do Windows 11: fundo Mica, cantos arredondados e
/// barra de título na cor do tema.
///
/// Tudo por DWM, sem biblioteca externa. Em Windows 10 as chamadas falham em
/// silêncio e a janela fica sólida — feia, não quebrada.
/// </summary>
public static class JanelaModerna
{
    private enum Atributo
    {
        UseImmersiveDarkMode = 20,
        WindowCornerPreference = 33,
        SystemBackdropType = 38,
    }

    private enum Canto { Padrao = 0, NaoArredondar = 1, Arredondar = 2, ArredondarPouco = 3 }

    private enum Fundo { Automatico = 0, Nenhum = 1, Mica = 2, Acrilico = 3, MicaAlt = 4 }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attr, ref int valor, int tamanho);

    [StructLayout(LayoutKind.Sequential)]
    private struct MARGENS
    {
        public int Esquerda, Direita, Topo, Base;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGENS margens);

    private static void Definir(IntPtr hwnd, Atributo atributo, int valor)
    {
        if (hwnd == IntPtr.Zero) return;
        try { DwmSetWindowAttribute(hwnd, (int)atributo, ref valor, sizeof(int)); }
        catch { /* versão de Windows sem suporte: segue sem o enfeite */ }
    }

    /// <summary>Windows 11 build 22000 em diante tem Mica.</summary>
    public static bool SuportaMica =>
        Environment.OSVersion.Version.Major >= 10 && Environment.OSVersion.Version.Build >= 22000;

    /// <summary>
    /// Aplica o acabamento. Chame depois de a janela ter handle (SourceInitialized
    /// ou Loaded), e de novo a cada troca de tema.
    /// </summary>
    public static void Aplicar(Window janela, bool escuro)
    {
        var hwnd = new WindowInteropHelper(janela).Handle;
        if (hwnd == IntPtr.Zero) return;

        Definir(hwnd, Atributo.UseImmersiveDarkMode, escuro ? 1 : 0);
        Definir(hwnd, Atributo.WindowCornerPreference, (int)Canto.Arredondar);

        if (SuportaMica)
        {
            // Para o Mica aparecer, a área de cliente precisa ser transparente:
            // o DWM desenha o fundo atrás dela.
            Definir(hwnd, Atributo.SystemBackdropType, (int)Fundo.MicaAlt);

            var origem = HwndSource.FromHwnd(hwnd);
            if (origem is not null) origem.CompositionTarget.BackgroundColor = Colors.Transparent;

            janela.Background = Brushes.Transparent;

            // Sem estender a moldura para dentro da area de cliente, o DWM nao
            // desenha o Mica ali: a janela fica preta em vez de translucida.
            // -1 em todas as bordas significa "a janela inteira".
            var margens = new MARGENS { Esquerda = -1, Direita = -1, Topo = -1, Base = -1 };
            try { DwmExtendFrameIntoClientArea(hwnd, ref margens); } catch { }
        }
    }

    /// <summary>O usuário pediu tema claro ou escuro nas configurações do Windows?</summary>
    public static bool SistemaEstaEscuro()
    {
        try
        {
            using var chave = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");

            // 0 = escuro, 1 = claro. Ausente: assume claro.
            return chave?.GetValue("AppsUseLightTheme") is int valor && valor == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Cor de destaque escolhida pelo usuário no Windows.</summary>
    public static Color? CorDeDestaque()
    {
        try
        {
            using var chave = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            if (chave?.GetValue("AccentColor") is int abgr)
            {
                // O registro guarda em ABGR, não ARGB.
                var b = (byte)((abgr >> 16) & 0xFF);
                var g = (byte)((abgr >> 8) & 0xFF);
                var r = (byte)(abgr & 0xFF);
                return Color.FromRgb(r, g, b);
            }
        }
        catch { }
        return null;
    }
}
