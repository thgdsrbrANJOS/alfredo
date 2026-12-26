using System.Windows;
using AlfredoPainel.Interop;
using Point = System.Windows.Point;

namespace AlfredoPainel;

/// <summary>O aviso curto do rodapé e a limpeza da fila.</summary>
public partial class MainWindow
{
    private BalaoDeAviso? _balao;

    /// <summary>
    /// Mostra um aviso no centro, embaixo, acima do tocador. Some sozinho; um
    /// aviso novo toma o lugar do anterior.
    /// </summary>
    private void Avisar(string texto, TipoAviso tipo = TipoAviso.Certo)
    {
        _balao ??= new BalaoDeAviso(this, () =>
        {
            // Centro da janela na horizontal; na vertical, o pé da área das
            // páginas, que é onde começa o tocador.
            var meio = Raiz.PointToScreen(new Point(Raiz.ActualWidth / 2, 0));
            var pe = CamadaPaginas.PointToScreen(new Point(0, CamadaPaginas.ActualHeight));
            return new Point(meio.X, pe.Y);
        });

        _balao.Mostrar(texto, tipo);
    }

    private async void BtnLimparFila_Click(object sender, RoutedEventArgs e)
    {
        BtnLimparFila.IsEnabled = false;

        try
        {
            var r = await _cliente.EnviarAsync("limpar_fila");

            if (r.Ok)
            {
                AnotarNoLog(T("Fila limpa ({0}).", r.Mensagem));
                Avisar(T("Fila limpa. A música atual continua tocando."));
            }
            else
            {
                Avisar(Primeira(r.Mensagem) ?? T("Não consegui limpar a fila."), TipoAviso.Erro);
            }
        }
        finally
        {
            await AtualizarAsync();
        }
    }

    /// <summary>A mensagem do bot com a primeira letra maiúscula, para a tela.</summary>
    private static string? Primeira(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : char.ToUpper(texto[0]) + texto[1..];
}
