using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace AlfredoPainel;

/// <summary>
/// Troca de página com movimento: a página nova entra esmaecendo e subindo
/// alguns pixels, em vez de aparecer seca — o que dava a impressão de que o
/// painel tinha travado por um instante.
/// </summary>
public partial class MainWindow
{
    private static readonly Duration DuracaoDaTroca = TimeSpan.FromMilliseconds(220);

    /// <summary>Desligado durante o pré-carregamento, que passa por todas as páginas.</summary>
    internal bool SemTransicao { get; set; }

    private ContentPresenter? _areaDaPagina;

    private void AnimarTrocaDePagina()
    {
        if (SemTransicao || App.ModoFoto is not null) return;

        if (_areaDaPagina is null)
        {
            _areaDaPagina = Abas.Template?.FindName("PART_SelectedContentHost", Abas) as ContentPresenter;
            if (_areaDaPagina is null) return;

            // O que vem do modelo chega congelado, e objeto congelado não
            // anima: o deslocamento é nosso, criado aqui.
            _areaDaPagina.RenderTransform = new TranslateTransform();
        }

        var deslize = (TranslateTransform)_areaDaPagina.RenderTransform;

        var suave = new CubicEase { EasingMode = EasingMode.EaseOut };

        _areaDaPagina.BeginAnimation(OpacityProperty,
            new DoubleAnimation(0, 1, DuracaoDaTroca) { EasingFunction = suave });

        deslize.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(12, 0, DuracaoDaTroca) { EasingFunction = suave });
    }
}
