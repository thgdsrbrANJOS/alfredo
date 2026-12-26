using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ContextMenu = System.Windows.Controls.ContextMenu;
using System.Windows.Interop;

namespace AlfredoPainel.Interop;

/// <summary>
/// Mostra um menu do WPF a partir do ícone da bandeja.
///
/// O menu nativo do NotifyIcon é um ToolStrip do WinForms: cinza, quadrado e
/// surdo ao tema. Um ContextMenu do WPF a gente estiliza à vontade — mas ele
/// precisa de uma janela com foco, senão não fecha quando você clica fora.
///
/// A solução é uma janela de 1 pixel, invisível e fora da barra de tarefas,
/// que existe só para segurar o foco enquanto o menu está aberto.
/// </summary>
public static class MenuFlutuante
{
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);

    public static void Mostrar(ContextMenu menu)
    {
        var ancora = new Window
        {
            Width = 1,
            Height = 1,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            AllowsTransparency = true,
            Background = System.Windows.Media.Brushes.Transparent,
            Opacity = 0,
            Left = -32000,
            Top = -32000,
            ShowActivated = true,
        };

        ancora.Show();
        SetForegroundWindow(new WindowInteropHelper(ancora).Handle);

        void Fechar(object? remetente, RoutedEventArgs e)
        {
            menu.Closed -= Fechar;
            menu.PlacementTarget = null;
            ancora.Close();
        }

        menu.Closed += Fechar;

        menu.PlacementTarget = ancora;
        menu.Placement = PlacementMode.MousePoint;
        menu.StaysOpen = false;
        menu.IsOpen = true;
    }
}
