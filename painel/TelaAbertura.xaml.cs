using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace AlfredoPainel;

/// <summary>
/// A tela que aparece enquanto o painel se monta por trás: retrato, nome, o
/// passo do carregamento e uma barra que anda suave. Sem moldura nem contorno.
/// </summary>
public partial class TelaAbertura : Window
{
    private static readonly IEasingFunction Suave = new CubicEase { EasingMode = EasingMode.EaseOut };

    public TelaAbertura()
    {
        InitializeComponent();

        try
        {
            var retrato = new BitmapImage();
            retrato.BeginInit();
            retrato.UriSource = new Uri("pack://application:,,,/Recursos/alfredo.png", UriKind.Absolute);
            retrato.DecodePixelWidth = 256;
            retrato.CacheOption = BitmapCacheOption.OnLoad;
            retrato.EndInit();
            retrato.Freeze();
            PincelRetrato.ImageSource = retrato;
        }
        catch { /* sem a arte, o quadrado fica vazio */ }

        TxtVersao.Text = T("Versão {0}", MainWindow.ObterVersao().TrimStart('v'));

        // Recorta o brilho com os mesmos cantos do cartão.
        Brilho.SizeChanged += (_, e) => Brilho.Clip = new System.Windows.Media.RectangleGeometry(
            new Rect(e.NewSize), 20, 20);

        Loaded += (_, _) => Entrar();
    }

    /// <summary>Entra crescendo de leve e esmaecendo.</summary>
    private void Entrar()
    {
        var tempo = TimeSpan.FromMilliseconds(260);
        Raiz.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, tempo) { EasingFunction = Suave });
        Escala.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, 1, tempo) { EasingFunction = Suave });
        Escala.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, 1, tempo) { EasingFunction = Suave });
    }

    /// <summary>Mostra o passo atual e leva a barra até <paramref name="fracao"/> (0 a 1).</summary>
    public void Passo(string texto, double fracao)
    {
        TxtPasso.Text = texto;

        Progresso.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty,
            new DoubleAnimation(Math.Clamp(fracao, 0.04, 1), TimeSpan.FromMilliseconds(380))
            {
                EasingFunction = Suave,
            });
    }

    /// <summary>Some esmaecendo e fecha.</summary>
    public Task SumirAsync()
    {
        var feito = new TaskCompletionSource();
        var animacao = new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)) { EasingFunction = Suave };
        animacao.Completed += (_, _) =>
        {
            Close();
            feito.TrySetResult();
        };
        Raiz.BeginAnimation(OpacityProperty, animacao);
        return feito.Task;
    }
}
