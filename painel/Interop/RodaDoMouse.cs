using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AlfredoPainel.Interop;

/// <summary>
/// Faz a roda do mouse rolar sempre a página, nunca a caixinha embaixo do
/// cursor.
///
/// O problema é antigo no WPF: todo <see cref="ScrollViewer"/> — e todo
/// <c>ListBox</c>, que tem um por dentro — consome o evento da roda mesmo
/// quando não tem absolutamente nada para rolar. O resultado é a página
/// travar quando o ponteiro passa por cima da fila ou do console, sem
/// nenhum sinal visível do porquê.
///
/// A correção vale para a janela inteira, sem precisar marcar elemento por
/// elemento: um class handler no evento de PRÉ-visualização da roda. Ele é
/// tunelado, ou seja, vai de fora para dentro, e o ScrollViewer não mexe
/// nessa fase — por isso dá para decidir antes de qualquer um deles agir.
///
/// A regra é uma linha: quem tem outro ScrollViewer acima de si entrega a
/// roda para ele; quem não tem é o de fora, o que rola a página, e fica com
/// ela. As barras de rolagem das caixas internas continuam lá, arrastáveis,
/// para quem quiser percorrer um console comprido.
/// </summary>
public static class RodaDoMouse
{
    private static bool _ligado;

    /// <summary>Liga a regra para toda a aplicação. Chamar uma vez.</summary>
    public static void SempreRolarAPagina()
    {
        if (_ligado) return;
        _ligado = true;

        EventManager.RegisterClassHandler(
            typeof(ScrollViewer),
            UIElement.PreviewMouseWheelEvent,
            new MouseWheelEventHandler(Entregar));
    }

    private static void Entregar(object remetente, MouseWheelEventArgs e)
    {
        if (e.Handled || remetente is not ScrollViewer meu) return;

        var deFora = AcimaDe(meu);
        if (deFora is null) return;

        // Marcar a pré-visualização impede o ScrollViewer de baixo de rolar:
        // o evento borbulhante nem chega a existir. Em troca, levantamos ele
        // à mão no de fora, que é quem deveria ter recebido desde o começo.
        e.Handled = true;

        deFora.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = UIElement.MouseWheelEvent,
            Source = meu,
        });
    }

    /// <summary>O ScrollViewer mais próximo acima deste, se houver.</summary>
    private static ScrollViewer? AcimaDe(DependencyObject no)
    {
        // Árvore visual, não lógica: o ScrollViewer de um ListBox mora
        // dentro do template dele, e só a visual atravessa isso.
        for (var pai = VisualTreeHelper.GetParent(no); pai is not null;
             pai = VisualTreeHelper.GetParent(pai))
        {
            if (pai is ScrollViewer achado) return achado;
        }

        return null;
    }
}
