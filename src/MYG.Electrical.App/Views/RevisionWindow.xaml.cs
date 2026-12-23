using System.Windows;
using MYG.Electrical.App.ViewModels;

namespace MYG.Electrical.App.Views;

public partial class RevisionWindow : Window
{
    public RevisionWindow(RevisionViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
    }

    private void OnOk(object sender, RoutedEventArgs e) => DialogResult = true;
}
