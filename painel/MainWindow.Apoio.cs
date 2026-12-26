using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using AlfredoPainel.Servicos;

namespace AlfredoPainel;

/// <summary>
/// "Apoie o projeto": o coração da barra de título abre um cartão com o QR
/// code e o link da doação pelo PayPal. Nada além disso — nenhum lembrete,
/// nenhuma janela que aparece sozinha.
/// </summary>
public partial class MainWindow
{
    private void BtnApoio_Click(object sender, RoutedEventArgs e) => AbrirApoio();

    private void AbrirApoio()
    {
        // O navegador embutido é uma janela do Windows por cima do WPF e
        // ficaria na frente do cartão. Saindo da página dele, ele some.
        if (Abas.SelectedIndex == 2) Abas.SelectedIndex = 1;

        ImgQrApoio.Source ??= new BitmapImage(
            new Uri("pack://application:,,,/Recursos/doacao-qr.png", UriKind.Absolute));

        PainelApoio.Visibility = Visibility.Visible;
        PreviewKeyDown -= Apoio_PreviewKeyDown;
        PreviewKeyDown += Apoio_PreviewKeyDown;
    }

    private void FecharApoio()
    {
        PainelApoio.Visibility = Visibility.Collapsed;
        PreviewKeyDown -= Apoio_PreviewKeyDown;
    }

    private void Apoio_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key != Key.Escape || PainelApoio.Visibility != Visibility.Visible) return;
        FecharApoio();
        e.Handled = true;
    }

    /// <summary>Clique no véu, fora do cartão, fecha.</summary>
    private void PainelApoio_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource == PainelApoio) FecharApoio();
    }

    private void BtnFecharApoio_Click(object sender, RoutedEventArgs e) => FecharApoio();

    private void BtnDoar_Click(object sender, RoutedEventArgs e) => AbrirNoNavegador(Links.Doacao);

    private void BtnCopiarApoio_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.Windows.Clipboard.SetText(Links.Doacao);
            Avisar(T("Link de doação copiado."));
        }
        catch
        {
            // A área de transferência às vezes está presa por outro programa.
            Avisar(T("Não consegui copiar agora. Tente de novo."), AlfredoPainel.Interop.TipoAviso.Erro);
        }
    }
}
