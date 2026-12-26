using System.Windows;
using System.Windows.Threading;
using AlfredoPainel.Interop;
using AlfredoPainel.Servicos;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using MessageBoxResult = System.Windows.MessageBoxResult;

namespace AlfredoPainel;

/// <summary>Procura, baixa e instala versões novas do Alfredo.</summary>
public partial class MainWindow
{
    private ManifestoDeVersao? _versaoNova;
    private bool _baixando;
    private bool _relogioLigado;

    /// <summary>Painel que passa dias aberto na bandeja também fica sabendo.</summary>
    private readonly DispatcherTimer _relogioDeVersao = new() { Interval = TimeSpan.FromHours(6) };

    private async Task ProcurarAtualizacaoAsync(bool silencioso)
    {
        if (_baixando) return;

        if (!_relogioLigado)
        {
            // Uma vez só: ligar e desligar a opção não pode empilhar ouvintes.
            _relogioLigado = true;
            _relogioDeVersao.Tick += async (_, _) =>
            {
                if (ProcessoBot.AtualizarSozinho) await ProcurarAtualizacaoAsync(silencioso: true);
            };
        }

        if (ProcessoBot.AtualizarSozinho && !_relogioDeVersao.IsEnabled) _relogioDeVersao.Start();

        BtnProcurarAtualizacao.IsEnabled = false;
        TxtEstadoAtualizacao.Text = T("Procurando…");

        try
        {
            _versaoNova = await Atualizador.ProcurarAsync();

            if (_versaoNova is null)
            {
                TxtEstadoAtualizacao.Text =
                    T("Você está na versão mais recente ({0}). Conferido às {1:HH:mm}.", ObterVersao(), DateTime.Now);
                BtnAtualizacao.Visibility = Visibility.Collapsed;
                return;
            }

            TxtAtualizacao.Text = T("Atualizar para {0}", _versaoNova.Versao);
            BtnAtualizacao.ToolTip = T("Versão nova publicada. Clique para ver o que mudou e instalar.");
            BtnAtualizacao.Visibility = Visibility.Visible;
            TxtEstadoAtualizacao.Text = T("A versão {0} está disponível. Use o botão azul na barra de título.", _versaoNova.Versao);

            AnotarNoLog(T("Versão nova do Alfredo disponível: {0}.", _versaoNova.Versao));

            if (_bandeja is not null && !IsActive)
            {
                _bandeja.ShowBalloonTip(5000, "Alfredo",
                    T("A versão {0} do Alfredo está disponível.", _versaoNova.Versao),
                    System.Windows.Forms.ToolTipIcon.None);
            }
        }
        catch (Exception ex)
        {
            TxtEstadoAtualizacao.Text = T("Não deu para conferir agora: {0}", ex.Message);
            if (!silencioso) AnotarNoLog(T("Atualização: {0}", ex.Message));
        }
        finally
        {
            BtnProcurarAtualizacao.IsEnabled = true;
        }
    }

    private async void BtnProcurarAtualizacao_Click(object sender, RoutedEventArgs e) =>
        await ProcurarAtualizacaoAsync(silencioso: false);

    private void ChkAtualizarSozinho_Click(object sender, RoutedEventArgs e)
    {
        ProcessoBot.AtualizarSozinho = ChkAtualizarSozinho.IsChecked == true;
        if (!ProcessoBot.AtualizarSozinho) _relogioDeVersao.Stop();
        else _ = ProcurarAtualizacaoAsync(silencioso: true);
    }

    private async void BtnAtualizacao_Click(object sender, RoutedEventArgs e)
    {
        if (_versaoNova is not { } m || _baixando) return;

        var notas = string.IsNullOrWhiteSpace(m.Notas) ? "" : T("\n\nO que mudou:\n{0}", m.Notas.Trim());

        var tocando = _bot.EstaRodando || _botOnline;
        var aviso = tocando
            ? T("\n\nO Alfredo vai sair do canal de voz durante a atualização e volta quando você ligá-lo de novo.")
            : "";

        if (Caixa.Mostrar(this,
                T("Instalar o Alfredo {0}? Você está na {1}.{2}{3}\n\nO Windows vai pedir permissão de administrador. O token e as configurações ficam como estão.", m.Versao, ObterVersao(), notas, aviso),
                T("Atualizar o Alfredo"), MessageBoxButton.YesNo, MessageBoxImage.Question,
                textoSim: T("Atualizar agora"), textoNao: T("Depois")) != MessageBoxResult.Yes)
        {
            return;
        }

        _baixando = true;
        BtnAtualizacao.IsEnabled = false;

        try
        {
            var progresso = new Progress<double>(p => TxtAtualizacao.Text = T("Baixando {0:P0}", p));
            var instalador = await Atualizador.BaixarAsync(m, progresso);

            TxtAtualizacao.Text = T("Abrindo o instalador…");

            if (!Atualizador.AbrirInstalador(instalador))
            {
                TxtAtualizacao.Text = T("Atualizar para {0}", m.Versao);
                AnotarNoLog(T("Atualização cancelada: o Windows não recebeu permissão de administrador."));
                return;
            }

            AnotarNoLog(T("Instalando o Alfredo {0}. O painel fecha e volta sozinho.", m.Versao));

            // O instalador fecharia o painel à força; saindo nós mesmos, o
            // bot é dispensado com educação e o ícone some da bandeja.
            await SairDeVerdadeAsync();
        }
        catch (Exception ex)
        {
            TxtAtualizacao.Text = T("Atualizar para {0}", m.Versao);
            Caixa.Mostrar(this, ex.Message, T("A atualização não deu certo"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            _baixando = false;
            BtnAtualizacao.IsEnabled = true;
        }
    }
}
