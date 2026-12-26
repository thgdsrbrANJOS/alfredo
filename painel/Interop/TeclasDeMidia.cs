using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace AlfredoPainel.Interop;

/// <summary>
/// As teclas de mídia do teclado — tocar/pausar, próxima, anterior e parar
/// — mandando no Alfredo mesmo com o painel atrás de tudo, ou na bandeja.
///
/// Elas não chegam pela janela como uma tecla comum: quem as recebe é quem
/// as reservou no Windows com <c>RegisterHotKey</c>. Reservar é exclusivo e
/// vale para a máquina inteira, então enquanto estiverem nossas o Spotify e
/// o navegador deixam de responder a elas. É por isso que isto é opcional e
/// pode ser desligado nos Ajustes.
///
/// A reserva pode simplesmente falhar, sem erro nenhum: se outro programa
/// chegou primeiro, o Windows recusa aquela tecla. Por isso
/// <see cref="Ligar"/> diz quantas conseguiu — informação que a interface
/// mostra em vez de fingir que deu certo.
/// </summary>
public sealed class TeclasDeMidia : IDisposable
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr janela, int id, uint modificadores, uint tecla);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr janela, int id);

    private const int WM_HOTKEY = 0x0312;

    // Os códigos das teclas de mídia, como o Windows as numera.
    private const uint VK_MEDIA_NEXT = 0xB0;
    private const uint VK_MEDIA_PREV = 0xB1;
    private const uint VK_MEDIA_STOP = 0xB2;
    private const uint VK_MEDIA_PLAY_PAUSE = 0xB3;

    /// <summary>Qual tecla de mídia a pessoa apertou.</summary>
    public enum Tecla { TocarOuPausar, Proxima, Anterior, Parar }

    private readonly record struct Reserva(int Id, uint Codigo, Tecla Qual);

    private static readonly Reserva[] Todas =
    [
        new(9001, VK_MEDIA_PLAY_PAUSE, Tecla.TocarOuPausar),
        new(9002, VK_MEDIA_NEXT, Tecla.Proxima),
        new(9003, VK_MEDIA_PREV, Tecla.Anterior),
        new(9004, VK_MEDIA_STOP, Tecla.Parar),
    ];

    private readonly IntPtr _janela;
    private readonly HwndSource _fonte;
    private readonly List<Reserva> _minhas = [];

    public event Action<Tecla>? Apertou;

    public bool Ligada => _minhas.Count > 0;

    /// <summary>
    /// Precisa da janela já criada: antes do <c>SourceInitialized</c> não
    /// existe identificador para o Windows entregar a tecla.
    /// </summary>
    public TeclasDeMidia(Window janela)
    {
        _fonte = (HwndSource)PresentationSource.FromVisual(janela)!;
        _janela = _fonte.Handle;

        _fonte.AddHook(Peneira);
    }

    /// <summary>Reserva as teclas. Devolve quantas o Windows cedeu.</summary>
    public int Ligar()
    {
        Desligar();

        foreach (var r in Todas)
        {
            if (RegisterHotKey(_janela, r.Id, 0, r.Codigo)) _minhas.Add(r);
        }

        return _minhas.Count;
    }

    /// <summary>Devolve as teclas ao Windows, para os outros programas.</summary>
    public void Desligar()
    {
        foreach (var r in _minhas) UnregisterHotKey(_janela, r.Id);

        _minhas.Clear();
    }

    private IntPtr Peneira(IntPtr janela, int mensagem, IntPtr wParam, IntPtr lParam, ref bool tratada)
    {
        if (mensagem != WM_HOTKEY) return IntPtr.Zero;

        var id = wParam.ToInt32();

        foreach (var r in _minhas)
        {
            if (r.Id != id) continue;

            Apertou?.Invoke(r.Qual);
            tratada = true;
            break;
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        Desligar();
        _fonte.RemoveHook(Peneira);
    }
}
