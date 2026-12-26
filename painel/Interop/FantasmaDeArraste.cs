using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Brush = System.Windows.Media.Brush;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace AlfredoPainel.Interop;

/// <summary>
/// A cópia da faixa que gruda no cursor enquanto você arrasta, como no
/// Spotify e no YouTube Music do celular.
///
/// O arraste nativo do WPF move dados, não pixels: ele troca o cursor por
/// uma setinha e deixa a pessoa adivinhar o que está carregando. Aqui
/// desenhamos a própria linha da lista, inclinada de leve e com sombra, por
/// cima de tudo — numa camada de adorno, que fica acima da janela inteira e
/// não atrapalha o teste de clique.
///
/// O desenho é um <see cref="VisualBrush"/> do elemento original: não é uma
/// foto, é o mesmo visual sendo pintado de novo. Se o tema mudar no meio do
/// arraste, o fantasma muda junto.
/// </summary>
public sealed class FantasmaDeArraste : Adorner
{
    private readonly Brush _retrato;
    private readonly Size _tamanho;
    private readonly Vector _pega;
    private readonly UIElement _camada;

    private Point _cursor;

    /// <param name="camada">Quem é adornado: use a raiz da janela.</param>
    /// <param name="original">A linha que está sendo arrastada.</param>
    /// <param name="pega">Onde dentro dela o cursor pegou.</param>
    public FantasmaDeArraste(UIElement camada, FrameworkElement original, Vector pega)
        : base(camada)
    {
        _camada = camada;
        _pega = pega;
        _tamanho = new Size(original.ActualWidth, original.ActualHeight);

        _retrato = new VisualBrush(original) { Stretch = Stretch.None };

        // O fantasma não participa de nada: não recebe clique, não entra no
        // layout, só é pintado.
        IsHitTestVisible = false;

        Effect = new DropShadowEffect
        {
            BlurRadius = 22,
            ShadowDepth = 6,
            Direction = 270,
            Opacity = 0.5,
            Color = Colors.Black,
        };
    }

    /// <summary>Põe o fantasma onde o cursor está, em coordenadas de tela.</summary>
    public void SeguirOCursor()
    {
        if (!GetCursorPos(out var p)) return;

        _cursor = _camada.PointFromScreen(new Point(p.X, p.Y));

        // A camada de adorno só repinta quando mandamos; sem isto o fantasma
        // ficaria parado onde nasceu.
        AdornerLayer.GetAdornerLayer(_camada)?.Update();
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var canto = new Rect(
            _cursor.X - _pega.X,
            _cursor.Y - _pega.Y,
            _tamanho.Width,
            _tamanho.Height);

        // Um grau e pouco de inclinação, com o eixo no ponto da pega: é o
        // detalhe que faz parecer que a faixa foi levantada da lista.
        dc.PushTransform(new RotateTransform(1.5, _cursor.X, _cursor.Y));
        dc.PushOpacity(0.92);

        dc.DrawRoundedRectangle(_retrato, null, canto, 8, 8);

        dc.Pop();
        dc.Pop();
    }

    // ----------------------------------------------------------- Win32

    // Durante um arraste o WPF não entrega posição de mouse por evento fora
    // do controle de origem; perguntamos ao Windows onde o cursor está.
    [StructLayout(LayoutKind.Sequential)]
    private struct PONTO
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out PONTO ponto);
}
