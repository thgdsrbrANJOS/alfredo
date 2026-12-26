using System.Windows;
using System.Windows.Controls;
using Size = System.Windows.Size;

namespace AlfredoPainel.Interop;

/// <summary>
/// Ocupa só o espaço que o layout sobrar, nunca pede mais.
///
/// O console mora numa página que rola. Sem isto, cada linha nova fazia a
/// caixa crescer junto com a página — a rolagem de dentro nunca entrava, e
/// as últimas linhas (as que importam) ficavam escondidas lá embaixo. Aqui
/// a caixa diz "preciso de zero" ao medir, toma a sobra da janela ao ser
/// posta no lugar (o MinHeight garante um mínimo legível), e o texto rola
/// por dentro.
/// </summary>
public sealed class SoOQueSobra : Decorator
{
    /// <summary>Última altura recebida; o filho é medido com ela.</summary>
    private double _altura = double.NaN;

    protected override Size MeasureOverride(Size disponivel)
    {
        // O filho não pode ser medido com altura infinita (a rolagem acharia
        // que cabe tudo e esconderia a barra), nem com uma altura diferente a
        // cada passada (a rolagem e a medida brigariam para sempre). Vai com
        // a última altura que a janela deu; na primeira vez, o mínimo.
        var altura = double.IsNaN(_altura) ? Math.Max(MinHeight, 0) : _altura;
        Child?.Measure(new Size(disponivel.Width, altura));

        // Para quem está em volta, nada: assim a página não cresce junto.
        return new Size(Child?.DesiredSize.Width ?? 0, 0);
    }

    protected override Size ArrangeOverride(Size final)
    {
        if (!final.Height.Equals(_altura))
        {
            // Mudou o espaço: uma medida nova, já com a altura certa. O
            // tamanho pedido continua zero, então a volta acaba aqui.
            _altura = final.Height;
            InvalidateMeasure();
        }

        Child?.Arrange(new Rect(final));
        return final;
    }
}
