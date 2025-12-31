using System.Windows;
using AgendaDesk.ViewModels;

namespace AgendaDesk;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}
