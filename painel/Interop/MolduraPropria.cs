using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Color = System.Windows.Media.Color;

namespace AlfredoPainel.Interop;

/// <summary>
/// A moldura de uma janela que desenha a própria barra de título (46 px, no
/// estilo do Veenna Core e dos programas do Office).
///
/// <para><b>O defeito que isto evita.</b> Com <c>WindowChrome</c>, o Windows
/// ainda acha que a janela tem a moldura dele. Ao maximizar, põe a janela
/// alguns pixels para fora da tela de cada lado — 7 ou 8 a 100% de escala,
/// mais com DPI alto —, que é onde ficaria a borda de redimensionar. Como o
/// nosso conteúdo vai até a beirada, a janela fica maior que a tela: a barra
/// de título perde o topo e os botões de minimizar, maximizar e fechar ficam
/// colados (ou para fora) do canto.</para>
///
/// <para><b>O que a medição mostrou</b> (Windows 11, 1920×1080, barra de
/// tarefas de 48 px): o gancho de <c>WM_GETMINMAXINFO</c> entrega posição
/// 0,0 e tamanho 1920×1032, e mesmo assim a janela maximizada fica em
/// -8,-8 → 1928,1040. Com <c>WindowChrome</c> a janela mantém o estilo de
/// moldura redimensionável, e o Windows sempre infla a maximizada pela borda
/// invisível. Por isso o gancho sozinho nunca resolveu (nem no Veenna): quem
/// resolve é a margem, e o recorte evita o fio fora da tela.</para>
///
/// <para>São três defesas, e as três ficam ligadas:</para>
/// <list type="number">
/// <item><c>WM_GETMINMAXINFO</c>: o tamanho e a posição de maximizada passam a
/// ser exatamente a área útil do monitor em que a janela está (sem a barra de
/// tarefas). Não se marca <c>handled</c> nem se mexe no <c>MaxTrackSize</c>,
/// senão o encaixe nas bordas e o arrastar entre monitores quebram.</item>
/// <item>A sobra que ainda escapar (Windows que ignore a primeira defesa,
/// monitor com escala diferente) é medida — <c>GetWindowRect</c> contra a
/// área útil, em pixels de verdade, dividida pelo DPI — e devolvida como
/// margem da raiz. Recalculada a cada troca de estado e de tamanho.</item>
/// <item>Maximizada, a janela é recortada (<c>SetWindowRgn</c>) na área
/// útil, para a faixa que passa da tela não aparecer num monitor vizinho.</item>
/// </list>
///
/// <para>Para reproduzir o defeito, basta não chamar <see cref="Vigiar"/>:
/// maximize e compare o retângulo da janela com a área de trabalho.
/// <see cref="Medir"/> devolve essa conta, e o painel a escreve no console
/// com <c>--medir-moldura</c>.</para>
/// </summary>
public static class MolduraPropria
{
    /// <summary>
    /// Liga as duas defesas. <paramref name="raiz"/> é o elemento que recebe
    /// a margem de compensação — o primeiro filho da janela.
    /// </summary>
    public static void Vigiar(Window janela, FrameworkElement raiz)
    {
        void Ligar()
        {
            if (PresentationSource.FromVisual(janela) is HwndSource origem)
                origem.AddHook(AoReceberMensagem);
        }

        if (new WindowInteropHelper(janela).Handle != IntPtr.Zero) Ligar();
        else janela.SourceInitialized += (_, _) => Ligar();

        void Compensar()
        {
            raiz.Margin = Sobra(janela);
            Recortar(janela);
        }

        janela.StateChanged += (_, _) => Compensar();
        janela.SizeChanged += (_, _) => Compensar();
        janela.LocationChanged += (_, _) => Compensar();
        janela.Loaded += (_, _) => Compensar();
    }

    /// <summary>
    /// Pinta o que o WPF não pinta (o fundo do HWND, preto por padrão, que
    /// aparece como um fio ao redimensionar) e pede os cantos arredondados de
    /// volta: o Windows deixa de arredondar quem desenha a própria barra.
    /// </summary>
    public static void Pintar(Window janela, Color fundo, Color borda, bool escuro)
    {
        var hwnd = new WindowInteropHelper(janela).Handle;
        if (hwnd == IntPtr.Zero) return;

        if (HwndSource.FromHwnd(hwnd) is { CompositionTarget: { } alvo })
            alvo.BackgroundColor = fundo;

        Definir(hwnd, DwmwaUseImmersiveDarkMode, escuro ? 1 : 0);
        Definir(hwnd, DwmwaWindowCornerPreference, DwmwcpRound);
        Definir(hwnd, DwmwaCaptionColor, ColorRef(fundo));
        Definir(hwnd, DwmwaBorderColor, ColorRef(borda));

        // O Mica do painel antigo pedia fundo de sistema; aqui o fundo é nosso.
        Definir(hwnd, DwmwaSystemBackdropType, 1);
    }

    /// <summary>
    /// Quanto a janela passa da área útil do monitor, em unidades do WPF.
    /// Zero quando ela não está maximizada.
    /// </summary>
    public static Thickness Sobra(Window janela)
    {
        if (janela.WindowState != WindowState.Maximized) return default;
        var m = Medir(janela);
        return m is null ? default : m.Value.Sobra;
    }

    private static bool _recortada;

    /// <summary>
    /// Terceira defesa: maximizada, a janela é recortada (região do Windows)
    /// exatamente na área útil. Sem isso, a faixa de 8 px que passa da tela
    /// continua pintada — num segundo monitor, ela aparece como um fio escuro
    /// grudado na borda. Restaurada, a região sai, e o Windows volta a
    /// arredondar os cantos e desenhar a sombra.
    /// </summary>
    private static void Recortar(Window janela)
    {
        var hwnd = new WindowInteropHelper(janela).Handle;
        if (hwnd == IntPtr.Zero) return;

        try
        {
            if (janela.WindowState == WindowState.Maximized &&
                GetWindowRect(hwnd, out var r) &&
                MonitorFromWindow(hwnd, MonitorDefaultToNearest) is var monitor && monitor != IntPtr.Zero)
            {
                var info = new MonitorInfo { Tamanho = Marshal.SizeOf<MonitorInfo>() };
                if (!GetMonitorInfoW(monitor, ref info)) return;

                // Coordenadas da região são relativas ao canto da janela.
                var regiao = CreateRectRgn(
                    info.Trabalho.Esquerda - r.Esquerda,
                    info.Trabalho.Topo - r.Topo,
                    info.Trabalho.Direita - r.Esquerda,
                    info.Trabalho.Baixo - r.Topo);

                if (regiao != IntPtr.Zero && SetWindowRgn(hwnd, regiao, true) == 0) DeleteObject(regiao);
                _recortada = true;
            }
            else if (_recortada)
            {
                SetWindowRgn(hwnd, IntPtr.Zero, true);
                _recortada = false;
            }
        }
        catch { /* sem o recorte sobra o fio fora da tela, nada mais */ }
    }

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRectRgn(int esquerda, int topo, int direita, int baixo);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr objeto);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hwnd, IntPtr regiao, bool redesenhar);

    /// <summary>A conta inteira, para diagnóstico: retângulo, área útil e sobra.</summary>
    public static (Rect Janela, Rect AreaUtil, Thickness Sobra)? Medir(Window janela)
    {
        try
        {
            var hwnd = new WindowInteropHelper(janela).Handle;
            if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var r)) return null;

            var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            if (monitor == IntPtr.Zero) return null;

            var info = new MonitorInfo { Tamanho = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfoW(monitor, ref info)) return null;

            var dpi = VisualTreeHelper.GetDpi(janela);
            double X(int v) => Math.Max(0, v) / dpi.DpiScaleX;
            double Y(int v) => Math.Max(0, v) / dpi.DpiScaleY;

            var sobra = new Thickness(
                X(info.Trabalho.Esquerda - r.Esquerda),
                Y(info.Trabalho.Topo - r.Topo),
                X(r.Direita - info.Trabalho.Direita),
                Y(r.Baixo - info.Trabalho.Baixo));

            return (
                new Rect(r.Esquerda, r.Topo, r.Direita - r.Esquerda, r.Baixo - r.Topo),
                new Rect(info.Trabalho.Esquerda, info.Trabalho.Topo,
                         info.Trabalho.Direita - info.Trabalho.Esquerda,
                         info.Trabalho.Baixo - info.Trabalho.Topo),
                sobra);
        }
        catch
        {
            return null;
        }
    }

    // ------------------------------------------------------------- Win32

    private const int WmGetMinMaxInfo = 0x0024;
    private const uint MonitorDefaultToNearest = 2;

    private static IntPtr AoReceberMensagem(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WmGetMinMaxInfo) return IntPtr.Zero;

        try
        {
            var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            if (monitor == IntPtr.Zero) return IntPtr.Zero;

            var info = new MonitorInfo { Tamanho = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfoW(monitor, ref info)) return IntPtr.Zero;

            var mmi = Marshal.PtrToStructure<MinMaxInfo>(lParam);

            // Relativo ao canto do monitor, não ao da área de trabalho virtual.
            mmi.MaxPosition.X = info.Trabalho.Esquerda - info.Monitor.Esquerda;
            mmi.MaxPosition.Y = info.Trabalho.Topo - info.Monitor.Topo;
            mmi.MaxSize.X = info.Trabalho.Direita - info.Trabalho.Esquerda;
            mmi.MaxSize.Y = info.Trabalho.Baixo - info.Trabalho.Topo;

            Marshal.StructureToPtr(mmi, lParam, true);
        }
        catch
        {
            // sem a correção a janela maximiza do jeito do Windows: feio, não quebrado
        }

        return IntPtr.Zero;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Ponto { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo { public Ponto Reservado, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Retangulo { public int Esquerda, Topo, Direita, Baixo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Tamanho; public Retangulo Monitor, Trabalho; public uint Flags; }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hwnd, out Retangulo rect);

    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaSystemBackdropType = 38;
    private const int DwmwcpRound = 2;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int valor, int tamanho);

    private static void Definir(IntPtr hwnd, int atributo, int valor)
    {
        try { DwmSetWindowAttribute(hwnd, atributo, ref valor, sizeof(int)); }
        catch { /* Windows 10: segue sem o acabamento */ }
    }

    private static int ColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);
}
