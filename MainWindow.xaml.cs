
using System.Windows;
using System.Windows.Controls;
using SortVisualizer.Views;

namespace SortVisualizer {
  public partial class MainWindow : Window {
    public MainWindow() {
      InitializeComponent();
    }

    private void OnTileClick(object sender, RoutedEventArgs e) {
      Button? button = sender as Button;
      if (button == null) return;

      string? tag = button.Tag as string;
      if (string.IsNullOrEmpty(tag)) {
        MessageBox.Show(
            "Эта работа ещё не сделана",
            "В разработке",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
        return;
      }

      switch (tag) {
        case "Sort":
          SortWindow sortWindow = new SortWindow();
          sortWindow.Owner = this;
          sortWindow.ShowDialog();
          break;

        case "Work2":
          DichotomyWindow dichotomyWindow = new DichotomyWindow();
          dichotomyWindow.Owner = this;
          dichotomyWindow.ShowDialog();
          break;

        case "GoldenSection":
          GoldenSectionWindow goldenWindow = new GoldenSectionWindow();
          goldenWindow.Owner = this;
          goldenWindow.ShowDialog();
          break;

        case "NewtonMethod":
          NewtonMethodWindow newtonWindow = new NewtonMethodWindow();
          newtonWindow.Owner = this;
          newtonWindow.ShowDialog();
          break;

        case "Integral":
          IntegralWindow integralWindow = new IntegralWindow();
          integralWindow.Owner = this;
          integralWindow.ShowDialog();
          break;

        case "LeastSquares":
          LeastSquaresWindow leastSquaresWindow = new LeastSquaresWindow();
          leastSquaresWindow.Owner = this;
          leastSquaresWindow.ShowDialog();
          break;
      }
    }
  }
}
