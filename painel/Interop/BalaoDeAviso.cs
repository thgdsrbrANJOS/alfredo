using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Point = System.Windows.Point;

using FontFamily = System.Windows.Media.FontFamily;
using Brushes = System.Windows.Media.Brushes;
using Control = System.Windows.Controls.Control;

namespace AlfredoPainel.Interop;

public enum TipoAviso { Certo, Erro, Info }

/// <summary>
/// O aviso curto que aparece embaixo, no centro, e some sozinho: "Na fila:
/// tal música", "Entre num canal de voz"... Existe um só. Um aviso novo
/// toma o lugar do anterior em vez de empilhar.
///
/// É uma janela sem moldura, filha da principal, e não um elemento dentro
/// dela: o navegador embutido (WebView2) é uma janela à parte, e qualquer
/// coisa desenhada pelo WPF ficaria escondida atrás dele — justo na aba de
/// onde mais se adiciona música. Filha, ela acompanha a principal: fica na
/// frente dela, minimiza junto e não aparece na barra de tarefas. Também
/// não rouba o foco de quem está digitando.
/// </summary>
public sealed class BalaoDeAviso
{
    private readonly Window _dono;
    private readonly Func<Point> _ancora;
    private readonly Window _janela;
    private readonly Border _cartao;
    private readonly TextBlock _texto;
    private readonly TextBlock _simbolo;
    private readonly Border _bolinha;
    private readonly TranslateTransform _deslize = new();
    private readonly DispatcherTimer _relogio = new();

    /// <param name="dono">A janela principal.</param>
    /// <param name="ancora">
    /// Onde fica o pé do aviso, em pixels da tela: o centro da borda de
    /// baixo da área das páginas, acima do tocador.
    /// </param>
    public BalaoDeAviso(Window dono, Func<Point> ancora)
    {
        _dono = dono;
        _ancora = ancora;

        _simbolo = new TextBlock
        {
            FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
            FontSize = 11,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _bolinha = new Border
        {
            Width = 20,
            Height = 20,
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _simbolo,
        };

        _texto = new TextBlock
        {
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 440,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxHeight = 40,   // duas linhas, no máximo
        };
        _texto.SetResourceReference(TextBlock.ForegroundProperty, "PincelTexto");
        _texto.SetResourceReference(TextBlock.FontFamilyProperty, "Fonte");

        var linha = new StackPanel { Orientation = Orientation.Horizontal };
        linha.Children.Add(_bolinha);
        linha.Children.Add(_texto);

        _cartao = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 10, 16, 10),
            Margin = new Thickness(20, 12, 20, 20),   // espaço para a sombra
            Child = linha,
            RenderTransform = _deslize,
            Effect = new DropShadowEffect
            {
                BlurRadius = 20, ShadowDepth = 4, Direction = 270, Opacity = 0.35, Color = Colors.Black,
            },
            Cursor = System.Windows.Input.Cursors.Hand,
            ToolTip = T("Clique para fechar"),
        };
        _cartao.SetResourceReference(Border.BackgroundProperty, "PincelMenu");
        _cartao.SetResourceReference(Border.BorderBrushProperty, "PincelBordaForte");
        _cartao.MouseLeftButtonUp += (_, _) => Esconder();

        _janela = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.WidthAndHeight,
            ShowInTaskbar = false,
            ShowActivated = false,
            Focusable = false,
            Owner = dono,
            Content = _cartao,
            UseLayoutRounding = true,
        };
        _janela.SourceInitialized += (_, _) => NaoRoubarFoco(_janela);
        _janela.SizeChanged += (_, _) => Posicionar();

        _relogio.Tick += (_, _) => Esconder();

        // Acompanha a principal. Minimizada ou na bandeja, o aviso some.
        dono.LocationChanged += (_, _) => Posicionar();
        dono.SizeChanged += (_, _) => Posicionar();
        dono.StateChanged += (_, _) =>
        {
            if (dono.WindowState == WindowState.Minimized) EsconderJa();
            else Posicionar();
        };
        dono.IsVisibleChanged += (_, _) => { if (!dono.IsVisible) EsconderJa(); };
    }

    /// <summary>Mostra o aviso, trocando o que estiver na tela.</summary>
    public void Mostrar(string texto, TipoAviso tipo = TipoAviso.Certo)
    {
        if (!_dono.IsVisible || _dono.WindowState == WindowState.Minimized) return;

        _texto.Text = texto;
        _texto.ToolTip = texto.Length > 80 ? texto : null;

        (_simbolo.Text, var cor) = tipo switch
        {
            TipoAviso.Erro => ("", "PincelVermelho"),
            TipoAviso.Info => ("", "PincelDestaque"),
            _              => ("", "PincelVerde"),
        };
        _bolinha.SetResourceReference(Border.BackgroundProperty, cor);

        // Erro fica mais tempo: é o que pede alguma ação de quem leu.
        _relogio.Stop();
        _relogio.Interval = TimeSpan.FromSeconds(tipo == TipoAviso.Erro ? 6 : 3.2);
        _relogio.Start();

        var jaVisivel = _janela.IsVisible && _cartao.Opacity > 0.5;

        if (!_janela.IsVisible) _janela.Show();
        Posicionar();

        _cartao.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(1, TimeSpan.FromMilliseconds(140)));

        // Entrando: sobe um pouquinho. Trocando: só um "piscar" de leve,
        // para dar para notar que a mensagem é outra.
        _deslize.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation
        {
            From = jaVisivel ? 3 : 10,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(jaVisivel ? 120 : 200),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        });
    }

    private void Esconder()
    {
        _relogio.Stop();
        if (!_janela.IsVisible) return;

        var sumir = new DoubleAnimation(0, TimeSpan.FromMilliseconds(180));
        sumir.Completed += (_, _) =>
        {
            // Pode ter chegado outro aviso durante a saída.
            if (!_relogio.IsEnabled) _janela.Hide();
        };
        _cartao.BeginAnimation(UIElement.OpacityProperty, sumir);
    }

    private void EsconderJa()
    {
        _relogio.Stop();
        _cartao.BeginAnimation(UIElement.OpacityProperty, null);
        _cartao.Opacity = 0;
        _janela.Hide();
    }

    private void Posicionar()
    {
        if (!_janela.IsVisible) return;

        var fonte = PresentationSource.FromVisual(_dono);
        if (fonte?.CompositionTarget is null) return;

        // Âncora em pixels da tela → unidades do WPF.
        var pe = fonte.CompositionTarget.TransformFromDevice.Transform(_ancora());

        _janela.Left = pe.X - _janela.ActualWidth / 2;
        _janela.Top = pe.Y - _janela.ActualHeight;
    }

    // ----------------------------------------------------------- Win32

    private const int GwlExStyle = -20;
    private const int WsExNoActivate = 0x08000000;
    private const int WsExToolWindow = 0x00000080;

    private static void NaoRoubarFoco(Window janela)
    {
        var hwnd = new WindowInteropHelper(janela).Handle;
        var estilo = GetWindowLongW(hwnd, GwlExStyle);
        SetWindowLongW(hwnd, GwlExStyle, estilo | WsExNoActivate | WsExToolWindow);
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLongW(IntPtr hwnd, int indice);

    [DllImport("user32.dll")]
    private static extern int SetWindowLongW(IntPtr hwnd, int indice, int valor);
}
