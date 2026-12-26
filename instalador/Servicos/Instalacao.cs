using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;

namespace AlfredoInstalador.Servicos;

/// <summary>O que a pessoa escolheu na tela de opcoes.</summary>
public sealed class Opcoes
{
    public string Pasta { get; set; } = PadraoDaPasta;

    public bool AtalhoNaAreaDeTrabalho { get; set; } = true;
    public bool AbrirComOWindows { get; set; }
    public bool InstalarRequisitos { get; set; } = true;
    public bool AbrirAoTerminar { get; set; } = true;

    public static string PadraoDaPasta => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Alfredo");
}

/// <summary>
/// A instalacao, do zero ao painel aberto.
///
/// Cada passo avisa onde esta e o que esta fazendo. Nenhum passo some em
/// silencio: se o winget recusar um pacote, a pessoa le o motivo na tela e
/// decide se continua sem ele.
/// </summary>
public static class Instalacao
{
    public static string Versao =>
        Assembly.GetExecutingAssembly().GetName().Version is { } v
            ? $"{v.Major}.{v.Minor}.{v.Build}"
            : "2.0.0";

    public static async Task ExecutarAsync(
        Opcoes opcoes,
        Action<string, double> passo,
        Action<string> log,
        CancellationToken parar)
    {
        var requisitos = opcoes.InstalarRequisitos ? Requisitos.Faltando() : [];

        // Pesos somando 1. O winget e quem demora, e so conta se houver o
        // que instalar — senao a barra ficaria parada em 15% sem motivo.
        var pesoRequisitos = requisitos.Count > 0 ? 0.40 : 0.0;
        var pesoDepois = 1.0 - 0.10 - pesoRequisitos - 0.25 - 0.10;

        double feito = 0;

        void Avancar(string titulo, double peso, double dentro = 1.0) =>
            passo(titulo, Math.Clamp(feito + peso * dentro, 0, 1));

        // ------------------------------------------------- 1. abrir espaco
        passo(T("Fechando o Alfredo, se estiver aberto"), feito);
        await FecharParaDesinstalarAsync(log, parar);
        feito += 0.10;

        // --------------------------------------------- 2. copiar os arquivos
        log(T("Instalando em {0}", opcoes.Pasta));

        await Carga.ExtrairAsync(
            opcoes.Pasta,
            p => Avancar(T("Copiando os arquivos"), 0.25, p),
            log, parar);

        feito += 0.25;

        // O desinstalador e este mesmo exe, copiado para dentro da pasta.
        //
        // Ele carrega a carga de novo, e sim, isso engorda a instalacao. Ja
        // tentei compilar uma versao magra e por dentro do zip: o exe que
        // voce carrega ficou 56 MB maior, porque o que ja esta comprimido
        // nao comprime duas vezes. Entre inchar o arquivo que viaja e
        // inchar a pasta num disco de terabyte, escolhi o disco.
        var desinstalador = Path.Combine(opcoes.Pasta, Registro.NomeDoDesinstalador);

        File.Copy(Environment.ProcessPath!, desinstalador, overwrite: true);
        log(T("Desinstalador em {0}", desinstalador));

        // Quem trocou o idioma no instalador leva a escolha para o painel e
        // para o desinstalador. Sem troca, os dois seguem o Windows.
        var arquivoIdioma = Path.Combine(opcoes.Pasta, "idioma.txt");
        if (App.IdiomaEscolhido is { } idioma)
            File.WriteAllText(arquivoIdioma, idioma);
        else if (!App.Atualizando && File.Exists(arquivoIdioma))
            File.Delete(arquivoIdioma);

        // --------------------------------------------- 3. programas de apoio
        if (requisitos.Count > 0)
        {
            if (!Requisitos.WingetDisponivel())
            {
                log(T("O winget não está nesta máquina. Instale à mão: ") +
                    string.Join(", ", requisitos.Select(r => r.Nome)) + ".");
            }
            else
            {
                var fatia = pesoRequisitos / requisitos.Count;

                foreach (var r in requisitos)
                {
                    passo(T("Instalando {0}", r.Nome), feito);

                    try
                    {
                        await Requisitos.InstalarAsync(r, log, parar);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception e)
                    {
                        // Um apoio que falhou nao derruba a instalacao: o
                        // painel abre e avisa o que falta.
                        log(T("Não instalei {0}: {1}", r.Nome, e.Message));
                        log(T("Instale depois com: winget install --id {0}", r.Pacote));
                    }

                    feito += fatia;
                }

                Ambiente.RecarregarCaminho();
            }
        }

        // ------------------------------------------- 4. dependencias do bot
        passo(T("Baixando as bibliotecas do bot"), feito);

        var pastaBot = Path.Combine(opcoes.Pasta, "bot");

        if (Processos.NoCaminho("npm") && Directory.Exists(pastaBot))
        {
            log(T("npm install (isso leva um minuto na primeira vez)…"));

            // Via cmd.exe porque npm e um .cmd, e o CreateProcess do Windows
            // nao sabe rodar script de lote direto.
            var codigo = await Processos.RodarAsync(
                Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                "/d /c npm install --omit=dev --no-audit --no-fund",
                log, parar, pastaBot);

            if (codigo != 0)
                log(T("O npm devolveu {0}. Rode \"npm install\" na pasta do bot para ver o motivo com calma.", codigo));
            else
                log(T("Bibliotecas do bot instaladas."));
        }
        else
        {
            log(T("Sem npm no caminho: as bibliotecas do bot ficam para depois. Abra a pasta do bot e rode \"npm install\"."));
        }

        feito += pesoDepois;

        // ------------------------------------------------- 5. atalhos
        passo(T("Criando os atalhos"), feito);

        var painel = Path.Combine(opcoes.Pasta, "painel", "AlfredoPainel.exe");

        Atalhos.Criar(Atalhos.MenuIniciar, painel, "Painel do Alfredo");
        log(T("Atalho no menu Iniciar."));

        if (opcoes.AtalhoNaAreaDeTrabalho)
        {
            Atalhos.Criar(Atalhos.AreaDeTrabalho, painel, "Painel do Alfredo");
            log(T("Atalho na área de trabalho."));
        }
        else
        {
            Atalhos.Remover(Atalhos.AreaDeTrabalho);
        }

        if (opcoes.AbrirComOWindows)
        {
            Atalhos.Criar(Atalhos.ComOWindows, painel, "Painel do Alfredo", minimizado: true);
            log(T("Vai abrir junto com o Windows, minimizado na bandeja."));
        }
        else
        {
            Atalhos.Remover(Atalhos.ComOWindows);
        }

        feito += 0.10;

        // ------------------------------------------------- 6. registro
        passo(T("Registrando no Windows"), feito);

        Registro.Registrar(opcoes.Pasta, Versao, TamanhoEmKb(opcoes.Pasta));
        log(T("Aparece agora em Configurações → Aplicativos instalados."));

        passo(T("Pronto"), 1);
    }

    /// <summary>
    /// Pede ao bot que se desligue pelo proprio canal dele e fecha o painel.
    /// Arquivo em uso e o motivo numero um de instalacao pela metade.
    /// </summary>
    internal static async Task FecharParaDesinstalarAsync(Action<string> log, CancellationToken parar)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };

            await http.PostAsync(
                "http://127.0.0.1:49731/acao",
                new StringContent("{\"acao\":\"desligar\"}", System.Text.Encoding.UTF8, "application/json"),
                parar);

            log(T("Pedi ao bot que se desligasse."));
            await Task.Delay(1500, parar);
        }
        catch (OperationCanceledException) when (parar.IsCancellationRequested) { throw; }
        catch { /* ninguem atendeu: o bot nao estava de pe */ }

        // So o painel: fechar o painel leva o bot junto (ele vive amarrado
        // ao painel), e o bot leva o yt-dlp e o ffmpeg dele. Fechar todo
        // ffmpeg da maquina, como antes, derrubava o trabalho de quem estava
        // usando o ffmpeg para outra coisa.
        foreach (var nome in new[] { "AlfredoPainel" })
        {
            foreach (var p in Process.GetProcessesByName(nome))
            {
                try
                {
                    p.Kill(entireProcessTree: true);
                    p.WaitForExit(5000);
                    log(T("Fechei {0}.", nome));
                }
                catch { }
                finally { p.Dispose(); }
            }
        }
    }

    private static long TamanhoEmKb(string pasta)
    {
        try
        {
            var bytes = new DirectoryInfo(pasta)
                .EnumerateFiles("*", SearchOption.AllDirectories)
                .Sum(f => f.Length);

            return bytes / 1024;
        }
        catch
        {
            return 0;
        }
    }
}
