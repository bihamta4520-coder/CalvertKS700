using System.Windows.Controls;
using CalvertKS700.Visualization3D.ViewModels;

namespace CalvertKS700.Visualization3D.Views;

/// <summary>
/// Interaction logic for View3DView.xaml
/// </summary>
public partial class View3DView : UserControl
{
    public View3DView()
    {
        InitializeComponent();
    }

    public View3DView(View3DViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }
}