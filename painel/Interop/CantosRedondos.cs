using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace AlfredoPainel.Interop;

/// <summary>
/// Arredonda os cantos de um controle que, por dentro, é uma janela do
/// Windows — o WebView2, no nosso caso.
///
/// O <c>CornerRadius</c> e o <c>ClipToBounds</c> do WPF não valem para ele.
/// O navegador não é desenhado pelo WPF: é uma janela Win32 colada por cima,
/// e o Windows a pinta depois, inteira e retangular. O resultado é o canto
/// quadrado aparecendo por baixo da moldura arredondada, com uma falha
/// visível de uns poucos pixels.
///
/// A saída é pedir ao próprio Windows: uma região arredondada na janela
/// hospedada, que é o recorte que ele aplica ao pintar. Como a região é
/// medida em pixels de verdade, e não nas unidades do WPF, ela precisa do
/// DPI do monitor e de ser refeita a cada mudança de tamanho.
/// </summary>
public static class CantosRedondos
{
    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRoundRectRgn(
        int esquerda, int topo, int direita, int fundo, int larguraElipse, int alturaElipse);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr janela, IntPtr regiao, bool redesenhar);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr objeto);

    /// <summary>
    /// Arredonda o controle agora e a cada vez que ele mudar de tamanho.
    /// </summary>
    /// <param name="alvo">O controle hospedeiro, como o WebView2.</param>
    /// <param name="raio">O raio em unidades do WPF, igual ao da moldura.</param>
    public static void Vigiar(HwndHost alvo, double raio)
    {
        alvo.SizeChanged += (_, _) => Aplicar(alvo, raio);
        alvo.Loaded += (_, _) => Aplicar(alvo, raio);

        Aplicar(alvo, raio);
    }

    private static void Aplicar(HwndHost alvo, double raio)
    {
        try
        {
            if (alvo.Handle == IntPtr.Zero) return;
            if (alvo.ActualWidth <= 0 || alvo.ActualHeight <= 0) return;

            var escala = VisualTreeHelper.GetDpi(alvo).DpiScaleX;

            var largura = (int)Math.Round(alvo.ActualWidth * escala);
            var altura = (int)Math.Round(alvo.ActualHeight * escala);
            var canto = (int)Math.Round(raio * escala * 2);

            // O retângulo da região exclui a borda direita e a de baixo, daí
            // o +1: sem ele falta uma coluna e uma linha de pixel.
            var regiao = CreateRoundRectRgn(0, 0, largura + 1, altura + 1, canto, canto);

            if (regiao == IntPtr.Zero) return;

            // Com sucesso, a janela passa a ser dona da região e cuida de
            // liberá-la; só precisamos apagar a nossa cópia se falhar.
            if (SetWindowRgn(alvo.Handle, regiao, true) == 0) DeleteObject(regiao);
        }
        catch
        {
            // canto quadrado é feio, não é motivo para derrubar o painel
        }
    }
}
