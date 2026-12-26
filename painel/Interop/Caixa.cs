using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Button = System.Windows.Controls.Button;
using Orientation = System.Windows.Controls.Orientation;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Application = System.Windows.Application;

using FontFamily = System.Windows.Media.FontFamily;
using Brushes = System.Windows.Media.Brushes;
using Control = System.Windows.Controls.Control;

namespace AlfredoPainel.Interop;

/// <summary>
/// A caixa de mensagem do painel, no lugar da <see cref="MessageBox"/> do
/// Windows. Mesma assinatura e mesmo retorno, para trocar uma pela outra sem
/// mexer na lógica; mas com as cores, a fonte e os cantos do tema em uso —
/// a do Windows saía sempre clara, cinza e quadrada, no meio de um painel
/// escuro.
///
/// É uma janela de verdade, modal, e não uma camada dentro da principal:
/// assim ela fica por cima também do navegador embutido (o WebView2 é uma
/// janela à parte e cobriria qualquer camada do WPF).
/// </summary>
public static class Caixa
{
    public static MessageBoxResult Mostrar(string texto, string titulo,
        MessageBoxButton botoes = MessageBoxButton.OK,
        MessageBoxImage icone = MessageBoxImage.None) =>
        Mostrar(null, texto, titulo, botoes, icone);

    public static MessageBoxResult Mostrar(Window? dono, string texto, string titulo,
        MessageBoxButton botoes = MessageBoxButton.OK,
        MessageBoxImage icone = MessageBoxImage.None,
        string? textoSim = null, string? textoNao = null)
    {
        dono ??= Application.Current?.Windows.OfType<Window>().FirstOrDefault(j => j.IsActive)
                 ?? Application.Current?.MainWindow;

        // Com o dono escondido na bandeja, centralizar nele joga a caixa
        // num lugar que ninguém está olhando.
        if (dono is { IsVisible: false } || dono?.WindowState == WindowState.Minimized) dono = null;

        var resultado = botoes is MessageBoxButton.OK ? MessageBoxResult.OK : MessageBoxResult.Cancel;
        if (botoes is MessageBoxButton.YesNo) resultado = MessageBoxResult.No;

        var janela = new Window
        {
            Title = titulo,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            SizeToContent = SizeToContent.WidthAndHeight,
            ShowInTaskbar = dono is null,
            Topmost = dono is null,
            WindowStartupLocation = dono is null
                ? WindowStartupLocation.CenterScreen
                : WindowStartupLocation.CenterOwner,
            Owner = dono,
            UseLayoutRounding = true,
        };
        janela.SetResourceReference(Control.FontFamilyProperty, "Fonte");

        // ------------------------------------------------------- corpo
        var icon = Icone(icone);

        var tituloTxt = new TextBlock
        {
            Text = titulo,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap,
        };
        tituloTxt.SetResourceReference(TextBlock.FontFamilyProperty, "FonteTitulo");
        tituloTxt.SetResourceReference(TextBlock.ForegroundProperty, "PincelTexto");

        var corpoTxt = new TextBlock
        {
            Text = texto,
            FontSize = 13,
            LineHeight = 19,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0),
        };
        corpoTxt.SetResourceReference(TextBlock.ForegroundProperty, "PincelTextoSuave");

        var textos = new StackPanel();
        textos.Children.Add(tituloTxt);
        textos.Children.Add(corpoTxt);

        var topo = new Grid { Margin = new Thickness(24, 22, 24, 22) };
        topo.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        topo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        if (icon is not null)
        {
            icon.Margin = new Thickness(0, 1, 14, 0);
            topo.Children.Add(icon);
        }
        Grid.SetColumn(textos, 1);
        topo.Children.Add(textos);

        // ----------------------------------------------------- botões
        var fileira = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
        };

        Button Botao(string rotulo, MessageBoxResult valor, bool principal)
        {
            var b = new Button
            {
                Content = rotulo,
                MinWidth = 96,
                Margin = new Thickness(8, 0, 0, 0),
                IsDefault = principal,
            };
            b.SetResourceReference(FrameworkElement.StyleProperty, principal ? "BotaoDestaque" : "BotaoBase");
            b.Click += (_, _) => { resultado = valor; janela.Close(); };
            fileira.Children.Add(b);
            return b;
        }

        Button primeiro;
        switch (botoes)
        {
            case MessageBoxButton.OKCancel:
                primeiro = Botao("OK", MessageBoxResult.OK, true);
                Botao(T("Cancelar"), MessageBoxResult.Cancel, false);
                break;
            case MessageBoxButton.YesNo:
                primeiro = Botao(textoSim ?? T("Sim"), MessageBoxResult.Yes, true);
                Botao(textoNao ?? T("Não"), MessageBoxResult.No, false);
                break;
            case MessageBoxButton.YesNoCancel:
                primeiro = Botao(textoSim ?? T("Sim"), MessageBoxResult.Yes, true);
                Botao(textoNao ?? T("Não"), MessageBoxResult.No, false);
                Botao(T("Cancelar"), MessageBoxResult.Cancel, false);
                break;
            default:
                primeiro = Botao("OK", MessageBoxResult.OK, true);
                break;
        }

        var rodape = new Border
        {
            Padding = new Thickness(24, 14, 24, 14),
            CornerRadius = new CornerRadius(0, 0, 8, 8),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = fileira,
        };
        rodape.SetResourceReference(Border.BackgroundProperty, "PincelFundo");
        rodape.SetResourceReference(Border.BorderBrushProperty, "PincelBordaCamada");

        var pilha = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(rodape, Dock.Bottom);
        pilha.Children.Add(rodape);
        pilha.Children.Add(topo);

        var cartao = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(24),   // espaço para a sombra
            MinWidth = 380,
            MaxWidth = 480,
            Child = pilha,
            Effect = new DropShadowEffect
            {
                BlurRadius = 28, ShadowDepth = 6, Direction = 270, Opacity = 0.45, Color = Colors.Black,
            },
        };
        cartao.SetResourceReference(Border.BackgroundProperty, "PincelCamada");
        cartao.SetResourceReference(Border.BorderBrushProperty, "PincelBordaForte");

        // Arrasta pelo corpo, como uma janela com barra de título.
        cartao.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed) janela.DragMove();
        };

        janela.Content = cartao;

        janela.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) janela.Close();
            else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
            {
                try { System.Windows.Clipboard.SetText($"{titulo}\n\n{texto}"); } catch { }
            }
        };

        janela.Loaded += (_, _) => primeiro.Focus();

        if (icone is MessageBoxImage.Warning or MessageBoxImage.Error)
            System.Media.SystemSounds.Exclamation.Play();

        janela.ShowDialog();
        return resultado;
    }

    /// <summary>Um círculo com o símbolo, na cor do tipo de aviso.</summary>
    private static FrameworkElement? Icone(MessageBoxImage tipo)
    {
        var (glifo, pincel) = tipo switch
        {
            MessageBoxImage.Error    => ("", "PincelVermelho"),   // X
            MessageBoxImage.Warning  => ("", "PincelOuro"),       // triângulo
            MessageBoxImage.Question => ("", "PincelDestaque"),   // ?
            MessageBoxImage.Information => ("", "PincelDestaque"), // i
            _ => (null, null),
        };
        if (glifo is null) return null;

        var simbolo = new TextBlock
        {
            Text = glifo,
            FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
            FontSize = 18,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        simbolo.SetResourceReference(TextBlock.ForegroundProperty, pincel!);

        var fundo = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(18),
            VerticalAlignment = VerticalAlignment.Top,
            Child = simbolo,
        };
        fundo.SetResourceReference(Border.BackgroundProperty, "PincelCartaoForte");
        return fundo;
    }
}
