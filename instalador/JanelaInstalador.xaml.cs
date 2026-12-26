using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using AlfredoInstalador.Servicos;
using AlfredoPainel.Interop;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;
using MessageBoxButton = System.Windows.MessageBoxButton;
using MessageBoxImage = System.Windows.MessageBoxImage;
using MessageBoxResult = System.Windows.MessageBoxResult;
using Path = System.IO.Path;
using Shapes = System.Windows.Shapes;

namespace AlfredoInstalador;

public partial class JanelaInstalador : Window
{
    private enum Pagina { Inicio, Termos, Opcoes, Trabalhando, Fim }

    private Pagina _pagina = Pagina.Inicio;

    /// <summary>Só o modo foto liga: desenha a atualização sem atualizar nada.</summary>
    private bool _pareceAtualizacao = false;

#if DEBUG
    /// <summary>Só no Debug: grava a tela pedida num PNG e fecha.</summary>
    public async void Fotografar(string arquivo, int pagina)
    {
        // 0 a 2: as telas de escolha. 3: progresso. 4: fim que deu certo.
        // 5: fim com erro. 6: progresso da atualização (sem atualizar nada).
        switch (pagina)
        {
            case 3 or 6:
                if (pagina == 6)
                {
                    _pareceAtualizacao = true;
                    Title = T("Atualizando o Alfredo");
                    TxtTitulo.Text = T("Atualizando o Alfredo");
                }

                _pagina = Pagina.Trabalhando;
                Pintar();
                Escrever(T("Instalador do Alfredo {0}", Instalacao.Versao));
                Escrever(T("Destino: {0}", _opcoes.Pasta));
                Escrever(T("{0} arquivos copiados.", 1234));
                Escrever(T("npm install (isso leva um minuto na primeira vez)…"));
                await Task.Delay(300);
                Passo(T("Baixando as bibliotecas do bot"), 0.62);
                break;

            case 4:
                _pagina = Pagina.Fim;
                _terminouBem = true;
                _opcoes.AbrirAoTerminar = true;
                if (_desinstalando)
                {
                    TxtFimTitulo.Text = T("Alfredo removido");
                    TxtFim.Text = T("Saiu tudo. Suas configurações ficaram em %APPDATA%\\Alfredo, esperando uma próxima instalação.");
                }
                else
                {
                    TxtFimTitulo.Text = T("Alfredo instalado");
                    TxtFim.Text = T("O painel está no menu Iniciar. Na primeira vez ele vai pedir o token do seu bot: cole na janela do painel, nunca em conversa. O painel guarda cifrado e não mostra de volta.");
                }
                Escrever(T("Pronto"));
                Pintar();
                break;

            case 5 or 7:
                _vendoDetalhes = pagina == 7;
                _pagina = Pagina.Fim;
                TxtFimTitulo.Text = T("Não deu");
                TxtFim.Text = T("A instalação parou: {0}", "Access denied");
                PintarSelo("PincelVermelho", "GeoAviso");
                Escrever(T("ERRO: {0}", "System.UnauthorizedAccessException: Access denied"));
                Pintar();
                break;

            default:
                _pagina = (Pagina)Math.Clamp(pagina, 0, 2);
                if (_pagina == Pagina.Opcoes)
                {
                    MontarRequisitos();
                    AtualizarEspaco();
                }
                Pintar();
                break;
        }

        await Task.Delay(1500);
        await Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);

        // A borda do template da janela: tem o tamanho da área útil inteira,
        // margens incluídas, e já pinta o fundo do tema.
        var raiz = (FrameworkElement)VisualTreeHelper.GetChild(this, 0);
        var quadro = new RenderTargetBitmap(
            (int)Math.Ceiling(raiz.ActualWidth), (int)Math.Ceiling(raiz.ActualHeight), 96, 96, PixelFormats.Pbgra32);

        var fundo = new DrawingVisual();
        using (var dc = fundo.RenderOpen())
            dc.DrawRectangle((Brush)FindResource("PincelFundo"), null, new Rect(0, 0, quadro.Width, quadro.Height));
        quadro.Render(fundo);
        quadro.Render(raiz);

        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(quadro));
        using (var saida = File.Create(arquivo)) png.Save(saida);

        Application.Current.Shutdown();
    }
#endif

    private readonly Opcoes _opcoes = new();
    private readonly StringBuilder _console = new();
    private CancellationTokenSource? _cancelar;
    private bool _trabalhando;
    private bool _terminouBem;
    private CheckBox? _chkApagarDados;

    private readonly bool _desinstalando = App.Desinstalando;

    public JanelaInstalador()
    {
        InitializeComponent();

        App.TemaMudou += escuro =>
        {
            JanelaModerna.Aplicar(this, escuro);
            AtualizarIconeDoTema();
        };

        Loaded += async (_, _) =>
        {
            JanelaModerna.Aplicar(this, App.EstaEscuro);
            AtualizarIconeDoTema();

            // "Desinstalar em silencio" e o que o Windows chama quando remove
            // o programa sozinho, por script ou por politica. Sem pergunta,
            // sem tela de fim: faz e sai.
            if (_desinstalando && App.Silencioso)
            {
                Hide();
                _pagina = Pagina.Trabalhando;

                await DesinstalarAsync();
                Application.Current.Shutdown();
            }

            if (App.Atualizando && !_desinstalando && Carga.Existe) await AtualizarAsync();
        };

        CarregarRetrato();
        MontarInicio();
        CarregarTextosLegais();

        CaixaPasta.Text = _opcoes.Pasta;
        CaixaPasta.TextChanged += (_, _) => AtualizarEspaco();

        Pintar();
    }

    // ================================================== aparência =========

    private void CarregarRetrato()
    {
        // Reduzido pelo decodificador do Windows, com filtro de qualidade
        // (o dobro do tamanho, para telas a 200%): deixar o WPF encolher
        // 768 px para 48 na hora deixa o rosto serrilhado.
        try
        {
            var retrato = new BitmapImage();
            retrato.BeginInit();
            retrato.UriSource = new Uri("pack://application:,,,/Recursos/alfredo.png", UriKind.Absolute);
            retrato.DecodePixelWidth = 96;
            retrato.CacheOption = BitmapCacheOption.OnLoad;
            retrato.EndInit();
            retrato.Freeze();
            PincelRetrato.ImageSource = retrato;
        }
        catch { /* sem a arte, o quadrado fica vazio */ }

        // O ícone da janela vem do .ico, que já tem cada tamanho desenhado.
        try
        {
            Icon = BitmapFrame.Create(
                new Uri("pack://application:,,,/Recursos/alfredo.ico", UriKind.Absolute));
        }
        catch { }
    }

    private void BtnTema_Click(object sender, RoutedEventArgs e) =>
        App.AplicarTema(App.Proximo());

    private bool _trocandoIdioma;

    /// <summary>
    /// Português ↔ English. Os textos são resolvidos ao montar a janela,
    /// então troca-se a janela inteira, no mesmo lugar e tamanho.
    /// </summary>
    private void BtnIdioma_Click(object sender, RoutedEventArgs e)
    {
        AlfredoPainel.Servicos.Idioma.Inicializar(EhIngles ? Portugues : Ingles);
        App.IdiomaEscolhido = Atual;

        var nova = new JanelaInstalador
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = Left,
            Top = Top,
            Width = Width,
            Height = Height,
        };

        Application.Current.MainWindow = nova;
        nova.Show();

        _trocandoIdioma = true;
        Close();
    }

    private void AtualizarIconeDoTema()
    {
        var (chave, dica) = App.TemaAtual switch
        {
            Tema.Claro => ("GeoSol", T("Tema: claro")),
            Tema.Escuro => ("GeoLua", T("Tema: escuro")),
            _ => ("GeoMonitor", T("Tema: segue o Windows")),
        };

        IconeTema.Data = (Geometry)Application.Current.Resources[chave];
        BtnTema.ToolTip = dica;
    }

    // ================================================== página 1 ==========

    private void MontarInicio()
    {
        if (_desinstalando)
        {
            Title = T("Desinstalar o Alfredo");
            TxtTitulo.Text = T("Desinstalar o Alfredo");
            TxtBoasVindasTitulo.Text = T("Até a próxima");
            TxtRotuloLista.Text = T("O QUE VAI SAIR");

            var onde = Registro.PastaInstalada() ?? T("esta máquina");

            TxtBoasVindas.Text =
                T("Isto remove o painel e o bot de {0}, junto com os atalhos. O seu bot no Discord continua existindo: ele vive no Portal do Desenvolvedor, não aqui.", onde);

            ListaDoQueVem.Children.Add(Linha(T("Arquivos do painel e do bot")));
            ListaDoQueVem.Children.Add(Linha(T("Atalhos do menu Iniciar e da área de trabalho")));
            ListaDoQueVem.Children.Add(Linha(T("Registro em Aplicativos instalados")));
            ListaDoQueVem.Children.Add(Linha(
                T("Node.js, yt-dlp e FFmpeg ficam — outros programas podem usá-los"), cinza: true));

            _chkApagarDados = new CheckBox
            {
                Style = (Style)FindResource("Interruptor"),
                Margin = new Thickness(0, 18, 0, 0),
                Content = T("Apagar também o token, as configurações e o login do navegador"),
            };

            ListaDoQueVem.Children.Add(_chkApagarDados);

            TxtVersaoCarga.Text = Registro.VersaoInstalada() is { } v
                ? T("Versão instalada: {0}", v)
                : "";

            return;
        }

        ListaDoQueVem.Children.Add(Linha(T("Painel do Alfredo — a janela que liga e comanda o bot")));
        ListaDoQueVem.Children.Add(Linha(T("O bot de música, com o código inteiro em texto")));
        ListaDoQueVem.Children.Add(Linha(T("Atalho no menu Iniciar e desinstalador registrado")));
        ListaDoQueVem.Children.Add(Linha(
            T("Node.js, yt-dlp, FFmpeg e WebView2, se faltarem, pelo winget")));

        var carga = Carga.Existe ? T("{0} MB a copiar", Carga.Tamanho / (1024 * 1024)) : T("sem carga embutida");
        TxtVersaoCarga.Text = T("Versão {0} · {1}", Instalacao.Versao, carga);
    }

    private StackPanel Linha(string texto, bool cinza = false)
    {
        var caixa = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(0, 0, 0, 9),
        };

        caixa.Children.Add(new Shapes.Path
        {
            Data = (Geometry)Application.Current.Resources["GeoCerto"],
            Fill = (Brush)FindResource(cinza ? "PincelTextoFraco" : "PincelDestaque"),
            Stretch = Stretch.Uniform,
            Width = 14,
            Height = 14,
            Margin = new Thickness(0, 2, 10, 0),
            VerticalAlignment = VerticalAlignment.Top,
        });

        caixa.Children.Add(new TextBlock
        {
            Text = texto,
            Style = (Style)FindResource(cinza ? "Subtitulo" : "Legal"),
            Margin = new Thickness(0),
            MaxWidth = 560,
        });

        return caixa;
    }

    // ================================================== página 2 ==========

    private string _termos = "";
    private string _privacidade = "";

    private void CarregarTextosLegais()
    {
        _termos = LerEmbutido(EhIngles ? "Alfredo.Termos.en.txt" : "Alfredo.Termos.txt");
        _privacidade = LerEmbutido(EhIngles ? "Alfredo.Privacidade.en.txt" : "Alfredo.Privacidade.txt");

        MostrarLegal(_termos);
    }

    private static string LerEmbutido(string nome)
    {
        using var fluxo = Assembly.GetExecutingAssembly().GetManifestResourceStream(nome);

        if (fluxo is null) return T("(texto não encontrado neste instalador)");

        using var leitor = new StreamReader(fluxo, Encoding.UTF8);
        return leitor.ReadToEnd();
    }

    /// <summary>
    /// Um formatador de três linhas: "## " vira título, "- " vira item,
    /// o resto vira parágrafo. Não vale carregar um interpretador de
    /// Markdown para dois arquivos nossos.
    /// </summary>
    private void MostrarLegal(string texto)
    {
        TextoLegal.Children.Clear();
        RoloLegal.ScrollToTop();

        var paragrafo = new StringBuilder();

        void Fechar()
        {
            if (paragrafo.Length == 0) return;

            TextoLegal.Children.Add(new TextBlock
            {
                Text = paragrafo.ToString(),
                Style = (Style)FindResource("Legal"),
            });

            paragrafo.Clear();
        }

        foreach (var cru in texto.Replace("\r", "").Split('\n'))
        {
            var linha = cru.TrimEnd();

            if (linha.StartsWith("## "))
            {
                Fechar();

                TextoLegal.Children.Add(new TextBlock
                {
                    Text = linha[3..],
                    Style = (Style)FindResource("LegalTitulo"),
                });

                continue;
            }

            if (linha.StartsWith("- "))
            {
                Fechar();

                TextoLegal.Children.Add(new TextBlock
                {
                    Text = "·  " + linha[2..],
                    Style = (Style)FindResource("Legal"),
                    Margin = new Thickness(12, 0, 0, 6),
                });

                continue;
            }

            if (linha.Length == 0)
            {
                Fechar();
                continue;
            }

            // Linha que continua a anterior: o arquivo quebra em 72 colunas,
            // a janela não precisa herdar essa quebra.
            if (paragrafo.Length > 0 && !linha.StartsWith("  ")) paragrafo.Append(' ');

            paragrafo.Append(linha.TrimStart());
        }

        Fechar();
    }

    private void AbaLegal_Checked(object sender, RoutedEventArgs e)
    {
        if (TextoLegal is null) return;

        MostrarLegal(AbaPrivacidade.IsChecked == true ? _privacidade : _termos);
    }

    private void ChkAceito_Mudou(object sender, RoutedEventArgs e) => Pintar();

    // ================================================== página 3 ==========

    private void MontarRequisitos()
    {
        ListaRequisitos.Children.Clear();

        // Cada "presente" pergunta ao where.exe: uma vez só por item, em vez
        // de três (a lista, o Faltando e a conta do winget), que travavam a
        // tela por um instante ao chegar aqui.
        var faltam = 0;

        foreach (var r in Requisitos.Todos)
        {
            var presente = r.Presente;
            if (!presente) faltam++;

            var caixa = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 8),
            };

            caixa.Children.Add(new Shapes.Path
            {
                Data = (Geometry)Application.Current.Resources[presente ? "GeoCerto" : "GeoMais"],
                Fill = (Brush)FindResource(presente ? "PincelVerde" : "PincelOuro"),
                Stretch = Stretch.Uniform,
                Width = 13,
                Height = 13,
                Margin = new Thickness(0, 1, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
            });

            caixa.Children.Add(new TextBlock
            {
                Text = presente
                    ? T("{0} — já está aqui", r.Nome)
                    : T("{0} — vai ser instalado ({1})", r.Nome, r.Para),
                Style = (Style)FindResource("Subtitulo"),
                VerticalAlignment = VerticalAlignment.Center,
            });

            ListaRequisitos.Children.Add(caixa);
        }

        if (faltam > 0 && !Requisitos.WingetDisponivel())
        {
            ListaRequisitos.Children.Add(new TextBlock
            {
                Text = T("O winget não existe nesta máquina. O que falta terá de ser instalado à mão depois."),
                Style = (Style)FindResource("Subtitulo"),
                Foreground = (Brush)FindResource("PincelOuro"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0),
            });
        }
    }

    private void AtualizarEspaco()
    {
        if (TxtEspaco is null) return;

        try
        {
            var raiz = Path.GetPathRoot(CaixaPasta.Text);

            if (string.IsNullOrWhiteSpace(raiz))
            {
                TxtEspaco.Text = T("Esse caminho não parece válido.");
                return;
            }

            var livre = new DriveInfo(raiz).AvailableFreeSpace / (1024 * 1024);
            var precisa = Math.Max(1, Carga.Tamanho / (1024 * 1024) * 3);

            TxtEspaco.Text = livre < precisa
                ? T("Atenção: {0} livres em {1}, e a instalação pede cerca de {2}.", Tamanho(livre), raiz, Tamanho(precisa))
                : T("{0} livres em {1}. A instalação ocupa cerca de {2}.", Tamanho(livre), raiz, Tamanho(precisa));
        }
        catch
        {
            TxtEspaco.Text = T("Não consegui medir o espaço desse caminho.");
        }
    }

    /// <summary>MB até 1 GB; daí em diante GB com uma casa ("357,5 GB").</summary>
    private static string Tamanho(long mb) =>
        mb < 1024
            ? string.Format(Cultura, "{0} MB", mb)
            : string.Format(Cultura, "{0:0.#} GB", mb / 1024.0);

    private void BtnProcurar_Click(object sender, RoutedEventArgs e)
    {
        var dialogo = new Microsoft.Win32.OpenFolderDialog
        {
            Title = T("Onde instalar o Alfredo"),
            InitialDirectory = Directory.Exists(CaixaPasta.Text)
                ? CaixaPasta.Text
                : Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        };

        if (dialogo.ShowDialog(this) != true) return;

        var escolhida = dialogo.FolderName;

        // Quem escolhe "Arquivos de Programas" quer instalar DENTRO dela, não
        // espalhar o painel e o bot no meio dos outros programas.
        if (!Path.GetFileName(escolhida.TrimEnd(Path.DirectorySeparatorChar))
                 .Equals("Alfredo", StringComparison.OrdinalIgnoreCase))
        {
            escolhida = Path.Combine(escolhida, "Alfredo");
        }

        CaixaPasta.Text = escolhida;
    }

    // ================================================== navegação =========

    private void Pintar()
    {
        PaginaInicio.Visibility = Ver(Pagina.Inicio);
        PaginaTermos.Visibility = Ver(Pagina.Termos);
        PaginaOpcoes.Visibility = Ver(Pagina.Opcoes);
        // No fim, "ver o que aconteceu" volta a mostrar o console.
        var detalhes = _pagina == Pagina.Fim && _vendoDetalhes;
        PaginaInstalando.Visibility = detalhes ? Visibility.Visible : Ver(Pagina.Trabalhando);
        PaginaFim.Visibility = detalhes ? Visibility.Collapsed : Ver(Pagina.Fim);
        BtnDetalhes.Visibility = _pagina == Pagina.Fim && !_terminouBem
            ? Visibility.Visible
            : Visibility.Collapsed;

        var total = _desinstalando ? 2 : 4;

        var numero = _pagina switch
        {
            Pagina.Inicio => 1,
            Pagina.Termos => 2,
            Pagina.Opcoes => 3,
            _ => total,
        };

        var nome = _pagina switch
        {
            Pagina.Inicio => _desinstalando ? T("o que vai sair") : T("boas-vindas"),
            Pagina.Termos => T("termos e privacidade"),
            Pagina.Opcoes => T("opções"),
            Pagina.Trabalhando => _desinstalando ? T("desinstalando") : T("instalando"),
            _ => T("fim"),
        };

        // A atualização não tem passos para contar: diz de onde para onde vai.
        TxtPasso.Text = (App.Atualizando || _pareceAtualizacao) && !_desinstalando
            ? T("Da versão {0} para a {1}", Registro.VersaoInstalada() ?? "?", Instalacao.Versao)
            : T("Passo {0} de {1} — {2}", numero, total, nome);

        BtnIdioma.Content = EhIngles ? "Português" : "English";

        // Trocar o idioma refaz a janela do começo: só vale na primeira tela.
        BtnIdioma.Visibility = _pagina == Pagina.Inicio && !App.Atualizando
            ? Visibility.Visible
            : Visibility.Collapsed;

        BtnVoltar.Visibility = _pagina is Pagina.Termos or Pagina.Opcoes || detalhes
            ? Visibility.Visible
            : Visibility.Collapsed;

        BtnSeguir.Content = _pagina switch
        {
            Pagina.Inicio => _desinstalando ? T("Desinstalar") : T("Continuar"),
            Pagina.Termos => T("Continuar"),
            Pagina.Opcoes => _desinstalando ? T("Desinstalar") : T("Instalar"),
            Pagina.Trabalhando => T("Cancelar"),
            _ => _terminouBem && !_desinstalando && _opcoes.AbrirAoTerminar
                ? T("Abrir o painel")
                : T("Fechar"),
        };

        // Desinstalar leva segundos e não tem volta no meio: cancelar ali só
        // deixaria a remoção pela metade, então o botão fica apagado.
        BtnSeguir.IsEnabled = (_pagina != Pagina.Termos || ChkAceito.IsChecked == true)
            && !(_pagina == Pagina.Trabalhando && _desinstalando);

        BtnSeguir.Style = (Style)FindResource(
            _pagina == Pagina.Inicio && _desinstalando ? "BotaoPerigo" : "BotaoDestaque");

        TxtRodape.Text = _pagina switch
        {
            Pagina.Termos when ChkAceito.IsChecked != true =>
                T("Marque a caixa para continuar."),
            Pagina.Opcoes => T("Nenhum dado seu sai desta máquina."),
            Pagina.Trabalhando => "",
            _ => "",
        };
    }

    private Visibility Ver(Pagina p) => _pagina == p ? Visibility.Visible : Visibility.Collapsed;

    private bool _vendoDetalhes;

    private void BtnDetalhes_Click(object sender, RoutedEventArgs e)
    {
        _vendoDetalhes = true;
        Pintar();
    }

    private void BtnVoltar_Click(object sender, RoutedEventArgs e)
    {
        if (_vendoDetalhes)
        {
            _vendoDetalhes = false;
            Pintar();
            return;
        }

        _pagina = _pagina switch
        {
            Pagina.Opcoes => Pagina.Termos,
            Pagina.Termos => Pagina.Inicio,
            _ => _pagina,
        };

        Pintar();
    }

    private async void BtnSeguir_Click(object sender, RoutedEventArgs e)
    {
        switch (_pagina)
        {
            case Pagina.Inicio when _desinstalando:
                if (Caixa.Mostrar(this,
                        T("Remover o Alfredo desta máquina?"),
                        T("Desinstalar"), MessageBoxButton.YesNo,
                        MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

                _pagina = Pagina.Trabalhando;
                Pintar();
                await DesinstalarAsync();
                return;

            case Pagina.Inicio:
                if (!Carga.Existe)
                {
                    Caixa.Mostrar(this,
                        T("Este instalador saiu sem a carga dentro — não há o que instalar. Gere-o de novo com empacotar.ps1."),
                        T("Instalador incompleto"), MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                _pagina = Pagina.Termos;
                Pintar();
                return;

            case Pagina.Termos:
                _pagina = Pagina.Opcoes;
                MontarRequisitos();
                AtualizarEspaco();
                Pintar();
                return;

            case Pagina.Opcoes:
                _opcoes.Pasta = CaixaPasta.Text.Trim();

                if (!CaminhoAceitavel(_opcoes.Pasta)) return;

                _opcoes.InstalarRequisitos = ChkRequisitos.IsChecked == true;
                _opcoes.AtalhoNaAreaDeTrabalho = ChkAreaDeTrabalho.IsChecked == true;
                _opcoes.AbrirComOWindows = ChkComWindows.IsChecked == true;
                _opcoes.AbrirAoTerminar = ChkAbrirDepois.IsChecked == true;

                _pagina = Pagina.Trabalhando;
                Pintar();
                await InstalarAsync();
                return;

            case Pagina.Trabalhando:
                _cancelar?.Cancel();
                return;

            case Pagina.Fim:
                if (_terminouBem && !_desinstalando && _opcoes.AbrirAoTerminar) AbrirOPainel();
                Application.Current.Shutdown();
                return;
        }
    }

    private bool CaminhoAceitavel(string pasta)
    {
        if (string.IsNullOrWhiteSpace(pasta) || !Path.IsPathFullyQualified(pasta))
        {
            Caixa.Mostrar(this, T("Escreva um caminho completo, como C:\\Program Files\\Alfredo."),
                T("Caminho inválido"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        // A raiz de um disco não: o desinstalador apaga a pasta que instalou,
        // e apagar "D:\" seria o fim do disco da pessoa.
        if (Path.GetPathRoot(pasta)!.TrimEnd(Path.DirectorySeparatorChar)
                .Equals(pasta.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
        {
            Caixa.Mostrar(this,
                T("Não instalo na raiz de um disco: o desinstalador apaga a pasta que instalou, e aqui isso levaria o disco inteiro. Escolha uma subpasta."),
                T("Escolha uma subpasta"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        try
        {
            if (Directory.Exists(pasta) &&
                Directory.EnumerateFileSystemEntries(pasta).Any() &&
                !File.Exists(Path.Combine(pasta, Registro.NomeDoDesinstalador)))
            {
                return Caixa.Mostrar(this,
                    T("A pasta {0} já tem arquivos e não parece ser uma instalação do Alfredo. Os arquivos com o mesmo nome vão ser sobrescritos, e o desinstalador apaga essa pasta inteira depois. Continuar?", pasta),
                    T("A pasta não está vazia"), MessageBoxButton.YesNo,
                    MessageBoxImage.Warning) == MessageBoxResult.Yes;
            }
        }
        catch { /* sem permissão de listar: o próprio passo vai reclamar */ }

        return true;
    }

    // ================================================== trabalho ==========

    private async Task InstalarAsync()
    {
        _trabalhando = true;
        _cancelar = new CancellationTokenSource();

        Escrever(T("Instalador do Alfredo {0}", Instalacao.Versao));
        Escrever(T("Destino: {0}", _opcoes.Pasta));

        try
        {
            await Instalacao.ExecutarAsync(_opcoes, Passo, Escrever, _cancelar.Token);

            _terminouBem = true;

            TxtFimTitulo.Text = T("Alfredo instalado");
            TxtFim.Text =
                T("O painel está no menu Iniciar. Na primeira vez ele vai pedir o token do seu bot: cole na janela do painel, nunca em conversa. O painel guarda cifrado e não mostra de volta.");
        }
        catch (OperationCanceledException)
        {
            TxtFimTitulo.Text = T("Instalação cancelada");
            TxtFim.Text =
                T("Parei no meio. O que já foi para {0} ficou lá; apague a pasta à mão, ou rode o instalador de novo para terminar.", _opcoes.Pasta);

            PintarSelo("PincelOuro", "GeoAviso");
            Escrever(T("Cancelado por você."));
        }
        catch (Exception erro)
        {
            TxtFim.Text = T("A instalação parou: {0}", erro.Message);
            TxtFimTitulo.Text = T("Não deu");

            PintarSelo("PincelVermelho", "GeoAviso");
            Escrever(T("ERRO: {0}", erro));
        }
        finally
        {
            _trabalhando = false;
            _cancelar?.Dispose();
            _cancelar = null;

            _pagina = Pagina.Fim;
            Pintar();
        }
    }

    /// <summary>
    /// A atualização que o painel dispara. A pessoa já aceitou os termos e
    /// escolheu as opções na primeira instalação: aqui só se repete o que
    /// ela escolheu, lido do que existe no disco, e vai direto para a barra
    /// de progresso. Dando certo, o painel novo abre sozinho e esta janela
    /// fecha; dando errado, a tela de fim fica, com o erro e o console.
    /// </summary>
    private async Task AtualizarAsync()
    {
        Title = T("Atualizando o Alfredo");
        TxtTitulo.Text = T("Atualizando o Alfredo");

        _opcoes.Pasta = Registro.PastaInstalada() ?? Opcoes.PadraoDaPasta;
        _opcoes.AtalhoNaAreaDeTrabalho = File.Exists(Atalhos.AreaDeTrabalho);
        _opcoes.AbrirComOWindows = File.Exists(Atalhos.ComOWindows);
        _opcoes.InstalarRequisitos = true;   // só o que faltar
        _opcoes.AbrirAoTerminar = true;

        Escrever(T("Atualizando de {0} para {1}", Registro.VersaoInstalada() ?? "?", Instalacao.Versao));

        _pagina = Pagina.Trabalhando;
        Pintar();

        await InstalarAsync();

        if (!_terminouBem) return;

        TxtFimTitulo.Text = T("Alfredo {0} instalado", Instalacao.Versao);
        TxtFim.Text = T("Abrindo o painel de novo…");

        AbrirOPainel();
        await Task.Delay(1200);
        Application.Current.Shutdown();
    }

    private async Task DesinstalarAsync()
    {
        _trabalhando = true;
        _cancelar = new CancellationTokenSource();

        var apagarDados = _chkApagarDados?.IsChecked == true;

        Escrever(T("Desinstalando o Alfredo…"));

        try
        {
            await Desinstalacao.ExecutarAsync(apagarDados, Passo, Escrever, _cancelar.Token);

            _terminouBem = true;

            TxtFimTitulo.Text = T("Alfredo removido");
            TxtFim.Text = apagarDados
                ? T("Saiu tudo, inclusive o token e as configurações. Obrigado pela companhia.")
                : T("Saiu tudo. Suas configurações ficaram em %APPDATA%\\Alfredo, esperando uma próxima instalação.");
        }
        catch (Exception erro)
        {
            TxtFimTitulo.Text = T("Sobrou coisa");
            TxtFim.Text = T("A desinstalação parou: {0}", erro.Message);

            PintarSelo("PincelVermelho", "GeoAviso");
            Escrever(T("ERRO: {0}", erro));
        }
        finally
        {
            _trabalhando = false;
            _cancelar?.Dispose();
            _cancelar = null;

            _pagina = Pagina.Fim;
            Pintar();
        }
    }

    private void PintarSelo(string pincel, string geometria)
    {
        var cor = (SolidColorBrush)FindResource(pincel);

        IconeFim.Fill = cor;
        IconeFim.Data = (Geometry)Application.Current.Resources[geometria];

        SeloFim.Background = new SolidColorBrush(cor.Color) { Opacity = 0.2 };
    }

    private void Passo(string titulo, double quanto)
    {
        Dispatcher.Invoke(() =>
        {
            TxtAtividade.Text = titulo;
            TxtPorcento.Text = $"{Math.Round(quanto * 100)}%";

            var largura = TrilhoProgresso.ActualWidth;
            BarraProgresso.Width = double.IsNaN(largura) ? 0 : largura * Math.Clamp(quanto, 0, 1);
        });
    }

    private void Escrever(string linha)
    {
        Dispatcher.Invoke(() =>
        {
            _console.AppendLine(linha);

            // Um npm install despeja centenas de linhas; não guardamos tudo.
            if (_console.Length > 60_000) _console.Remove(0, 20_000);

            TxtConsole.Text = _console.ToString();
            RoloConsole.ScrollToEnd();
        });
    }

    private void AbrirOPainel()
    {
        try
        {
            var exe = Path.Combine(_opcoes.Pasta, "painel", "AlfredoPainel.exe");

            if (!File.Exists(exe)) return;

            // Elevados que somos, um Start normal abriria o painel como
            // administrador — e aí o cofre do token ficaria na conta errada.
            // O explorer.exe roda sem elevação e repassa isso ao filho.
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    "explorer.exe"),
                $"\"{exe}\"")
            {
                UseShellExecute = false,
            });
        }
        catch { /* o atalho no menu Iniciar continua lá */ }
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (_trocandoIdioma)
        {
            base.OnClosing(e);
            return;
        }

        if (_trabalhando)
        {
            var sair = Caixa.Mostrar(this,
                _desinstalando
                    ? T("Fechar agora deixa a desinstalação pela metade. Fechar mesmo?")
                    : T("Fechar agora deixa a instalação pela metade. Fechar mesmo?"),
                T("Ainda estou trabalhando"), MessageBoxButton.YesNo,
                MessageBoxImage.Warning) == MessageBoxResult.Yes;

            if (!sair)
            {
                e.Cancel = true;
                return;
            }

            _cancelar?.Cancel();
        }

        base.OnClosing(e);
        Application.Current.Shutdown();
    }
}
