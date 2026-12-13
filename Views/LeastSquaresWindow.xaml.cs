
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SortVisualizer.Views {
  public partial class LeastSquaresWindow : Window {
    private readonly ObservableCollection<PointItem> _points = new();

    private ApproximationResult _linearResult;
    private ApproximationResult _quadraticResult;

    private const double GraphPadding = 45;

    public LeastSquaresWindow() {
      InitializeComponent();

      PointsGrid.ItemsSource = _points;
      UpdatePointCount();
    }

    private void OnAddPointClick(object sender, RoutedEventArgs e) {
      if (!TryParseNumber(TxtX.Text, out double x) ||
          !TryParseNumber(TxtY.Text, out double y)) {
        MessageBox.Show(
            "Введите корректные числовые значения X и Y.",
            "Ошибка ввода",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);

        return;
      }

      _points.Add(new PointItem {
        Index = _points.Count + 1,
        X = x,
        Y = y
      });

      TxtX.Clear();
      TxtY.Clear();

      UpdatePointCount();
      ResetResults();
    }

    private void OnDeletePointClick(object sender, RoutedEventArgs e) {
      if (PointsGrid.SelectedItem is not PointItem selectedPoint) {
        MessageBox.Show(
            "Выберите точку для удаления.",
            "Удаление точки",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        return;
      }

      _points.Remove(selectedPoint);

      UpdateIndexes();
      UpdatePointCount();
      ResetResults();
    }

    private void OnGenerateClick(object sender, RoutedEventArgs e) {
      _points.Clear();

      Random random = new();

      for (int i = -5; i <= 5; i++) {
        double x = i;
        double y = 2 + 1.5 * x + 0.3 * x * x;
        y += random.NextDouble() * 2 - 1;

        _points.Add(new PointItem {
          Index = _points.Count + 1,
          X = x,
          Y = y
        });
      }

      UpdatePointCount();
      ResetResults();

      CalculateAll();
    }

    private void OnCalculateLinearClick(object sender, RoutedEventArgs e) {
      CalculateLinear();
      DrawGraph();
    }

    private void OnCalculateQuadraticClick(object sender, RoutedEventArgs e) {
      CalculateQuadratic();
      DrawGraph();
    }

    private void OnCalculateAllClick(object sender, RoutedEventArgs e) {
      CalculateAll();
    }

    private void CalculateAll() {
      CalculateLinear();
      CalculateQuadratic();
      DrawGraph();
    }

    private void CalculateLinear() {
      CommitGridChanges();

      if (_points.Count < 2) {
        _linearResult = null;
        TxtLinear.Text = "Для линейной аппроксимации необходимо минимум 2 точки.";
        return;
      }

      try {
        double[,] matrix =
        {
                    { _points.Count, _points.Sum(p => p.X) },
                    { _points.Sum(p => p.X), _points.Sum(p => p.X * p.X) }
                };

        double[] rightSide =
        {
                    _points.Sum(p => p.Y),
                    _points.Sum(p => p.X * p.Y)
                };

        double[] coefficients = SolveSystem(matrix, rightSide);

        double a0 = coefficients[0];
        double a1 = coefficients[1];

        double error = _points.Sum(p =>
        {
          double predicted = a0 + a1 * p.X;
          return Math.Pow(p.Y - predicted, 2);
        });

        _linearResult = new ApproximationResult {
          A0 = a0,
          A1 = a1,
          A2 = 0,
          Error = error,
          Degree = 1
        };

        TxtLinear.Text =
            $"f(x) = {FormatCoefficient(a0)} " +
            $"{FormatSignedCoefficient(a1)} · x" +
            Environment.NewLine + Environment.NewLine +
            $"a₀ = {a0:F6}" + Environment.NewLine +
            $"a₁ = {a1:F6}" + Environment.NewLine +
            $"Сумма квадратов ошибок: {error:F6}";
      }
      catch (Exception ex) {
        _linearResult = null;
        TxtLinear.Text = "Не удалось выполнить расчёт: " + ex.Message;
      }
    }

    private void CalculateQuadratic() {
      CommitGridChanges();

      if (_points.Count < 3) {
        _quadraticResult = null;
        TxtQuadratic.Text = "Для квадратичной аппроксимации необходимо минимум 3 точки.";
        return;
      }

      try {
        double sumX = _points.Sum(p => p.X);
        double sumX2 = _points.Sum(p => Math.Pow(p.X, 2));
        double sumX3 = _points.Sum(p => Math.Pow(p.X, 3));
        double sumX4 = _points.Sum(p => Math.Pow(p.X, 4));

        double[,] matrix =
        {
                    { _points.Count, sumX, sumX2 },
                    { sumX, sumX2, sumX3 },
                    { sumX2, sumX3, sumX4 }
                };

        double[] rightSide =
        {
                    _points.Sum(p => p.Y),
                    _points.Sum(p => p.X * p.Y),
                    _points.Sum(p => p.X * p.X * p.Y)
                };

        double[] coefficients = SolveSystem(matrix, rightSide);

        double a0 = coefficients[0];
        double a1 = coefficients[1];
        double a2 = coefficients[2];

        double error = _points.Sum(p =>
        {
          double predicted = a0 + a1 * p.X + a2 * p.X * p.X;
          return Math.Pow(p.Y - predicted, 2);
        });

        _quadraticResult = new ApproximationResult {
          A0 = a0,
          A1 = a1,
          A2 = a2,
          Error = error,
          Degree = 2
        };

        TxtQuadratic.Text =
            $"f(x) = {FormatCoefficient(a0)} " +
            $"{FormatSignedCoefficient(a1)} · x " +
            $"{FormatSignedCoefficient(a2)} · x²" +
            Environment.NewLine + Environment.NewLine +
            $"a₀ = {a0:F6}" + Environment.NewLine +
            $"a₁ = {a1:F6}" + Environment.NewLine +
            $"a₂ = {a2:F6}" + Environment.NewLine +
            $"Сумма квадратов ошибок: {error:F6}";
      }
      catch (Exception ex) {
        _quadraticResult = null;
        TxtQuadratic.Text = "Не удалось выполнить расчёт: " + ex.Message;
      }
    }

    private double[] SolveSystem(double[,] matrix, double[] rightSide) {
      int n = rightSide.Length;

      double[,] augmented = new double[n, n + 1];

      for (int i = 0; i < n; i++) {
        for (int j = 0; j < n; j++) {
          augmented[i, j] = matrix[i, j];
        }

        augmented[i, n] = rightSide[i];
      }

      for (int i = 0; i < n; i++) {
        int maxRow = i;

        for (int k = i + 1; k < n; k++) {
          if (Math.Abs(augmented[k, i]) >
              Math.Abs(augmented[maxRow, i])) {
            maxRow = k;
          }
        }

        if (Math.Abs(augmented[maxRow, i]) < 1e-12) {
          throw new InvalidOperationException(
              "Система уравнений вырождена. Проверьте расположение точек.");
        }

        for (int j = i; j <= n; j++) {
          double temp = augmented[i, j];
          augmented[i, j] = augmented[maxRow, j];
          augmented[maxRow, j] = temp;
        }

        double pivot = augmented[i, i];

        for (int j = i; j <= n; j++) {
          augmented[i, j] /= pivot;
        }

        for (int k = 0; k < n; k++) {
          if (k == i)
            continue;

          double factor = augmented[k, i];

          for (int j = i; j <= n; j++) {
            augmented[k, j] -= factor * augmented[i, j];
          }
        }
      }

      double[] result = new double[n];

      for (int i = 0; i < n; i++) {
        result[i] = augmented[i, n];
      }

      return result;
    }

    private void DrawGraph() {
      if (GraphCanvas == null)
        return;

      GraphCanvas.Children.Clear();

      if (_points.Count == 0)
        return;

      double width = GraphCanvas.ActualWidth;
      double height = GraphCanvas.ActualHeight;

      if (width < 100 || height < 100)
        return;

      double minX = _points.Min(p => p.X);
      double maxX = _points.Max(p => p.X);

      double minY = _points.Min(p => p.Y);
      double maxY = _points.Max(p => p.Y);

      double rangeX = Math.Max(maxX - minX, 1);
      double rangeY = Math.Max(maxY - minY, 1);

      minX -= rangeX * 0.15;
      maxX += rangeX * 0.15;
      minY -= rangeY * 0.2;
      maxY += rangeY * 0.2;

      if (_linearResult != null || _quadraticResult != null) {
        int samples = 100;

        for (int i = 0; i <= samples; i++) {
          double x = minX + (maxX - minX) * i / samples;

          if (_linearResult != null) {
            double y = _linearResult.Predict(x);
            minY = Math.Min(minY, y);
            maxY = Math.Max(maxY, y);
          }

          if (_quadraticResult != null) {
            double y = _quadraticResult.Predict(x);
            minY = Math.Min(minY, y);
            maxY = Math.Max(maxY, y);
          }
        }
      }

      rangeX = Math.Max(maxX - minX, 1e-9);
      rangeY = Math.Max(maxY - minY, 1e-9);

      double graphWidth = width - GraphPadding * 2;
      double graphHeight = height - GraphPadding * 2;

      double ToScreenX(double x) {
        return GraphPadding + (x - minX) / rangeX * graphWidth;
      }

      double ToScreenY(double y) {
        return height - GraphPadding -
               (y - minY) / rangeY * graphHeight;
      }

      DrawGrid(width, height, minX, maxX, minY, maxY,
          ToScreenX, ToScreenY);

      if (_linearResult != null) {
        DrawApproximation(
            _linearResult,
            minX,
            maxX,
            ToScreenX,
            ToScreenY,
            Color.FromRgb(193, 113, 83));
      }

      if (_quadraticResult != null) {
        DrawApproximation(
            _quadraticResult,
            minX,
            maxX,
            ToScreenX,
            ToScreenY,
            Color.FromRgb(117, 143, 111));
      }

      foreach (PointItem point in _points) {
        double x = ToScreenX(point.X);
        double y = ToScreenY(point.Y);

        Ellipse marker = new() {
          Width = 11,
          Height = 11,
          Fill = new SolidColorBrush(Color.FromRgb(219, 137, 103)),
          Stroke = Brushes.White,
          StrokeThickness = 2
        };

        Canvas.SetLeft(marker, x - 5.5);
        Canvas.SetTop(marker, y - 5.5);

        GraphCanvas.Children.Add(marker);
      }
    }

    private void DrawGrid(
        double width,
        double height,
        double minX,
        double maxX,
        double minY,
        double maxY,
        Func<double, double> toScreenX,
        Func<double, double> toScreenY) {
      for (int i = 0; i <= 10; i++) {
        double x = minX + (maxX - minX) * i / 10;
        double screenX = toScreenX(x);

        AddLine(
            screenX,
            GraphPadding,
            screenX,
            height - GraphPadding,
            Color.FromRgb(239, 228, 221),
            1);

        TextBlock label = new() {
          Text = x.ToString("0.##"),
          FontSize = 10,
          Foreground = new SolidColorBrush(Color.FromRgb(133, 111, 99))
        };

        Canvas.SetLeft(label, screenX - 15);
        Canvas.SetTop(label, height - GraphPadding + 8);
        GraphCanvas.Children.Add(label);
      }

      for (int i = 0; i <= 10; i++) {
        double y = minY + (maxY - minY) * i / 10;
        double screenY = toScreenY(y);

        AddLine(
            GraphPadding,
            screenY,
            width - GraphPadding,
            screenY,
            Color.FromRgb(239, 228, 221),
            1);

        TextBlock label = new() {
          Text = y.ToString("0.##"),
          FontSize = 10,
          Foreground = new SolidColorBrush(Color.FromRgb(133, 111, 99))
        };

        Canvas.SetLeft(label, 5);
        Canvas.SetTop(label, screenY - 7);
        GraphCanvas.Children.Add(label);
      }
    }

    private void DrawApproximation(
        ApproximationResult result,
        double minX,
        double maxX,
        Func<double, double> toScreenX,
        Func<double, double> toScreenY,
        Color color) {
      int samples = 150;

      Polyline line = new() {
        Stroke = new SolidColorBrush(color),
        StrokeThickness = 2.5,
        StrokeLineJoin = PenLineJoin.Round
      };

      for (int i = 0; i <= samples; i++) {
        double x = minX + (maxX - minX) * i / samples;
        double y = result.Predict(x);

        line.Points.Add(new System.Windows.Point(
            toScreenX(x),
            toScreenY(y)));
      }

      GraphCanvas.Children.Add(line);
    }

    private void AddLine(
        double x1,
        double y1,
        double x2,
        double y2,
        Color color,
        double thickness) {
      Line line = new() {
        X1 = x1,
        Y1 = y1,
        X2 = x2,
        Y2 = y2,
        Stroke = new SolidColorBrush(color),
        StrokeThickness = thickness
      };

      GraphCanvas.Children.Add(line);
    }

    private void GraphCanvas_SizeChanged(
        object sender,
        SizeChangedEventArgs e) {
      DrawGraph();
    }

    private void OnClearClick(object sender, RoutedEventArgs e) {
      _points.Clear();

      UpdatePointCount();
      ResetResults();

      TxtX.Clear();
      TxtY.Clear();
    }

    private void OnExitClick(object sender, RoutedEventArgs e) {
      Close();
    }

    private void ResetResults() {
      _linearResult = null;
      _quadraticResult = null;

      TxtLinear.Text = "Добавьте точки и выполните расчёт.";
      TxtQuadratic.Text = "Добавьте точки и выполните расчёт.";

      DrawGraph();
    }

    private void UpdatePointCount() {
      TxtPointCount.Text = $"Количество точек: {_points.Count}";
    }

    private void UpdateIndexes() {
      for (int i = 0; i < _points.Count; i++) {
        _points[i].Index = i + 1;
      }

      PointsGrid.Items.Refresh();
    }

    private void CommitGridChanges() {
      PointsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
      PointsGrid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private bool TryParseNumber(string value, out double result) {
      return double.TryParse(
                 value,
                 NumberStyles.Float,
                 CultureInfo.CurrentCulture,
                 out result)
             ||
             double.TryParse(
                 value,
                 NumberStyles.Float,
                 CultureInfo.InvariantCulture,
                 out result);
    }

    private string FormatCoefficient(double value) {
      return value.ToString("F6");
    }

    private string FormatSignedCoefficient(double value) {
      return value >= 0
          ? "+ " + value.ToString("F6")
          : "- " + Math.Abs(value).ToString("F6");
    }

    private class ApproximationResult {
      public double A0 { get; set; }
      public double A1 { get; set; }
      public double A2 { get; set; }
      public double Error { get; set; }
      public int Degree { get; set; }

      public double Predict(double x) {
        return Degree == 1
            ? A0 + A1 * x
            : A0 + A1 * x + A2 * x * x;
      }
    }

    public class PointItem : INotifyPropertyChanged {
      private int _index;
      private double _x;
      private double _y;

      public int Index {
        get => _index;
        set {
          _index = value;
          OnPropertyChanged(nameof(Index));
        }
      }

      public double X {
        get => _x;
        set {
          _x = value;
          OnPropertyChanged(nameof(X));
        }
      }

      public double Y {
        get => _y;
        set {
          _y = value;
          OnPropertyChanged(nameof(Y));
        }
      }

      public event PropertyChangedEventHandler PropertyChanged;

      private void OnPropertyChanged(string propertyName) {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
      }
    }
  }
}
