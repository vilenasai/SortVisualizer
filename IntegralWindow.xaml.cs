using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using NCalc;

namespace SortVisualizer.Views {
  public partial class IntegralWindow : Window {
    private const int GraphPoints = 500;
    private const int ReferenceN = 32768;
    private const int SearchMaxN = 4096;

    private Func<double, double>? _lastFunction;
    private double _lastA;
    private double _lastB;

    private List<(int N, double Value)> _history = new List<(int, double)>();
    private int _optimalN = 0;
    private int _userN = 0;
    private int _lastMethod = 0;
    private int _lastRectType = 0;

    public IntegralWindow() {
      InitializeComponent();
      Loaded += (_, _) => DrawGraph();
    }

    private void NumericOnly_PreviewTextInput(object sender, TextCompositionEventArgs e) {
      foreach (char c in e.Text) {
        if (!char.IsDigit(c) && c != '.' && c != ',' && c != '-' && c != '+' && c != 'e' && c != 'E') {
          e.Handled = true;
          return;
        }
      }
    }

    private void OnExitClick(object sender, RoutedEventArgs e) => Close();

    private void CmbMethod_SelectionChanged(object sender, SelectionChangedEventArgs e) {
      if (CmbRectType == null || CmbMethod == null) return;
      CmbRectType.Visibility = CmbMethod.SelectedIndex == 0
        ? Visibility.Visible
        : Visibility.Collapsed;
    }

    private void OnCalculateClick(object sender, RoutedEventArgs e) {
      if (!TryGetParameters(out double a, out double b, out double epsilon, out Func<double, double>? function)) return;
      if (function == null) return;

      if (!int.TryParse(TxtN.Text, out int startN) || startN < 1) {
        ShowError("Количество разбиений N должно быть целым числом >= 1.");
        return;
      }

      int methodIndex = CmbMethod.SelectedIndex;
      int rectType = CmbRectType.SelectedIndex;

      if (methodIndex == 2 && startN < 2) startN = 2;
      if (methodIndex == 2 && startN % 2 != 0) startN++;
      TxtN.Text = startN.ToString();

      _lastA = a;
      _lastB = b;
      _lastFunction = function;
      _lastMethod = methodIndex;
      _lastRectType = rectType;
      _history.Clear();
      _optimalN = 0;
      _userN = startN;

      try {
        int digits = GetPrecisionDigits(epsilon);
        _optimalN = FindOptimalN(function, a, b, methodIndex, rectType, digits);

        UpdateResultText(a, b, epsilon, methodIndex);
        DrawGraph();
      }
      catch (Exception ex) {
        _optimalN = 0;
        ShowError("Ошибка расчёта: " + ex.Message);
      }
    }

    private int FindOptimalN(
      Func<double, double> function,
      double a,
      double b,
      int methodIndex,
      int rectType,
      int digits) {

      double referenceValue = CalculateIntegral(
        function, a, b, ReferenceN, methodIndex, rectType
      );
      double roundedReference = Math.Round(referenceValue, digits);

      int startN = methodIndex == 2 ? 2 : 1;
      int step = methodIndex == 2 ? 2 : 1;
      int bestN = startN;
      double bestDifference = double.MaxValue;

      for (int n = startN; n <= SearchMaxN; n += step) {
        double currentValue = CalculateIntegral(
          function, a, b, n, methodIndex, rectType
        );

        _history.Add((n, currentValue));

        double roundedCurrent = Math.Round(currentValue, digits);
        double difference = Math.Abs(currentValue - referenceValue);

        if (difference < bestDifference) {
          bestDifference = difference;
          bestN = n;
        }

        if (roundedCurrent == roundedReference) {
          return n;
        }
      }

      return bestN;
    }

    private static int GetPrecisionDigits(double epsilon) {
      decimal decimalEpsilon = (decimal)epsilon;
      int[] bits = decimal.GetBits(decimalEpsilon);
      return Math.Min(15, (bits[3] >> 16) & 0x7F);
    }

    private double CalculateIntegral(
      Func<double, double> f,
      double a,
      double b,
      int n,
      int method,
      int rectType = 0) {

      double h = (b - a) / n;
      double sum = 0;

      if (method == 0) {
        for (int i = 0; i < n; i++) {
          double x;
          if (rectType == 1) x = a + (i + 1) * h;      // Правые
          else if (rectType == 2) x = a + (i + 0.5) * h; // Средние
          else x = a + i * h;                          // Левые

          sum += f(x);
        }
        return sum * h;
      }
      else if (method == 1) {
        sum = (f(a) + f(b)) / 2.0;
        for (int i = 1; i < n; i++) {
          sum += f(a + i * h);
        }
        return sum * h;
      }
      else {
        // Метод Симпсона. n уже гарантированно четное.
        sum = f(a) + f(b);
        for (int i = 1; i < n; i++) {
          sum += f(a + i * h) * (i % 2 == 0 ? 2 : 4);
        }
        return sum * h / 3.0;
      }
    }

    private void UpdateResultText(double a, double b, double epsilon, int methodIndex) {
      string methodName = (CmbMethod.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? CmbMethod.Text;
      CultureInfo ru = CultureInfo.GetCultureInfo("ru-RU");
      var optimalResult = _history.First(x => x.N == _optimalN);
      int digits = GetPrecisionDigits(epsilon);

      double userResult = CalculateIntegral(
        _lastFunction!, a, b, _userN, methodIndex, _lastRectType
      );

      string rectName = "";
      if (methodIndex == 0) {
        string rectTypeName = (CmbRectType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? CmbRectType.Text;
        rectName = " (" + rectTypeName.ToLower() + ")";
      }

      ResultMethod.Text = methodName + rectName;
      UserNValue.Text = _userN.ToString();
      UserIntegralValue.Text = userResult.ToString("F" + digits, ru);
      OptimalNValue.Text = _optimalN.ToString();
      OptimalIntegralValue.Text = optimalResult.Value.ToString("F" + digits, ru);
      ResultStatus.Text = "Расчёт успешно выполнен";
    }

    private void OnDrawGraphClick(object sender, RoutedEventArgs e) {
      if (TryGetParameters(out double a, out double b, out _, out Func<double, double>? function)) {
        if (!int.TryParse(TxtN.Text, out int n) || n < 1) {
          ShowError("Количество разбиений N должно быть целым числом >= 1.");
          return;
        }

        if (CmbMethod.SelectedIndex == 2 && n % 2 != 0) {
          n++;
          TxtN.Text = n.ToString();
        }

        _lastFunction = function;
        _lastA = a;
        _lastB = b;
        _lastMethod = CmbMethod.SelectedIndex;
        _lastRectType = CmbRectType.SelectedIndex;
        _history.Clear();
        _optimalN = 0;
        _userN = n;

        ResultStatus.Text = "График построен. Для получения результатов нажмите «Вычислить».";
        ResultMethod.Text = "Ожидание расчёта";
        UserNValue.Text = "—";
        UserIntegralValue.Text = "—";
        OptimalNValue.Text = "—";
        OptimalIntegralValue.Text = "—";

        DrawGraph();
      }
    }

    private void OnClearClick(object sender, RoutedEventArgs e) {
      TxtA.Text = "0";
      TxtB.Text = "3.14";
      TxtE.Text = "0.001";
      TxtFunction.Text = "sin(x)";
      TxtN.Text = "2";

      CmbMethod.SelectedIndex = 0;
      CmbRectType.SelectedIndex = 0;

      ResultStatus.Text = "Введите параметры и нажмите «Вычислить».";
      ResultMethod.Text = "Результат вычисления";
      UserNValue.Text = "—";
      UserIntegralValue.Text = "—";
      OptimalNValue.Text = "—";
      OptimalIntegralValue.Text = "—";

      _history.Clear();
      _optimalN = 0;
      _userN = 0;
      _lastFunction = null;

      GraphCanvas.Children.Clear();
    }

    private void GraphCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => DrawGraph();

    private void DrawGraph() {
      GraphCanvas.Children.Clear();

      if (_lastFunction == null || GraphCanvas.ActualWidth < 50 || GraphCanvas.ActualHeight < 50) return;

      double width = GraphCanvas.ActualWidth;
      double height = GraphCanvas.ActualHeight;
      double padding = 40;

      double plotWidth = width - 2 * padding;
      double plotHeight = height - 2 * padding;

      if (plotWidth <= 0 || plotHeight <= 0) return;

      double xPadding = (_lastB - _lastA) * 0.1;
      double displayXMin = _lastA - xPadding;
      double displayXMax = _lastB + xPadding;

      double[] xValues = new double[GraphPoints];
      double[] yValues = new double[GraphPoints];

      double yMin = double.MaxValue;
      double yMax = double.MinValue;

      for (int i = 0; i < GraphPoints; i++) {
        double x = displayXMin + (displayXMax - displayXMin) * i / (GraphPoints - 1);
        xValues[i] = x;

        try {
          yValues[i] = _lastFunction(x);
        }
        catch {
          yValues[i] = double.NaN;
        }

        if (!double.IsNaN(yValues[i]) && !double.IsInfinity(yValues[i])) {
          if (yValues[i] < yMin) yMin = yValues[i];
          if (yValues[i] > yMax) yMax = yValues[i];
        }
      }

      if (yMin == double.MaxValue || yMax == double.MinValue) return;

      if (Math.Abs(yMax - yMin) < 1e-9) yMax = yMin + 1;

      double displayYMin = yMin - (yMax - yMin) * 0.1;
      double displayYMax = yMax + (yMax - yMin) * 0.1;

      if (_optimalN > 0 || _userN > 0) {
        displayYMin = Math.Min(displayYMin, 0);
        displayYMax = Math.Max(displayYMax, 0);
      }

      if (Math.Abs(displayYMax - displayYMin) < 1e-5) {
        displayYMax = displayYMin + 10;
      }

      double xRange = displayXMax - displayXMin;
      double yRange = displayYMax - displayYMin;

      double scaleX = plotWidth / xRange;
      double scaleY = plotHeight / yRange;

      double MapX(double x) => padding + (x - displayXMin) * scaleX;
      double MapY(double y) => padding + (displayYMax - y) * scaleY;

      double zeroPixelX = MapX(0);
      double zeroPixelY = MapY(0);

      bool hasZeroY = displayYMin <= 0 && displayYMax >= 0;
      bool hasZeroX = displayXMin <= 0 && displayXMax >= 0;

      double gridStepX = GetNiceStep(xRange);
      double gridStepY = GetNiceStep(yRange);

      for (double x = Math.Floor(displayXMin / gridStepX) * gridStepX; x <= displayXMax; x += gridStepX) {
        double px = MapX(x);

        if (px >= 0 && px <= width) {
          GraphCanvas.Children.Add(new Line {
            X1 = px,
            Y1 = 0,
            X2 = px,
            Y2 = height,
            Stroke = Brushes.Gainsboro,
            StrokeThickness = 1
          });
        }
      }

      for (double y = Math.Floor(displayYMin / gridStepY) * gridStepY; y <= displayYMax; y += gridStepY) {
        double py = MapY(y);

        if (py >= 0 && py <= height) {
          GraphCanvas.Children.Add(new Line {
            X1 = 0,
            Y1 = py,
            X2 = width,
            Y2 = py,
            Stroke = Brushes.Gainsboro,
            StrokeThickness = 1
          });
        }
      }

      if (_optimalN > 0) {
        int displayN = Math.Min(_optimalN, 500);
        if (_lastMethod == 2 && displayN % 2 != 0) displayN--;
        DrawIntegrationArea(
          _lastFunction, _lastA, _lastB, displayN, _lastMethod, _lastRectType, MapX, MapY
        );
      }

      if (hasZeroY) {
        GraphCanvas.Children.Add(new Line {
          X1 = 0,
          Y1 = zeroPixelY,
          X2 = width,
          Y2 = zeroPixelY,
          Stroke = Brushes.Black,
          StrokeThickness = 1.5
        });

        GraphCanvas.Children.Add(new Polygon {
          Points = new PointCollection {
            new Point(width - 5, zeroPixelY),
            new Point(width - 15, zeroPixelY - 5),
            new Point(width - 15, zeroPixelY + 5)
          },
          Fill = Brushes.Black
        });

        AddText("x", width - 20, zeroPixelY - 20, Brushes.Black);
      }

      if (hasZeroX) {
        GraphCanvas.Children.Add(new Line {
          X1 = zeroPixelX,
          Y1 = 0,
          X2 = zeroPixelX,
          Y2 = height,
          Stroke = Brushes.Black,
          StrokeThickness = 1.5
        });

        GraphCanvas.Children.Add(new Polygon {
          Points = new PointCollection {
            new Point(zeroPixelX, 5),
            new Point(zeroPixelX - 5, 15),
            new Point(zeroPixelX + 5, 15)
          },
          Fill = Brushes.Black
        });

        AddText("y", zeroPixelX + 10, 10, Brushes.Black);
      }

      if (hasZeroX && hasZeroY) {
        AddText("0", zeroPixelX - 12, zeroPixelY + 4, Brushes.Black);
      }

      for (double x = Math.Floor(displayXMin / gridStepX) * gridStepX; x <= displayXMax; x += gridStepX) {
        if (Math.Abs(x) < 0.001) continue;
        double px = MapX(x);

        if (px >= 0 && px <= width) {
          GraphCanvas.Children.Add(new Line {
            X1 = px,
            Y1 = zeroPixelY - 3,
            X2 = px,
            Y2 = zeroPixelY + 3,
            Stroke = Brushes.Black,
            StrokeThickness = 1
          });
          AddText(x.ToString("0.##"), px - 10, zeroPixelY + 8, Brushes.Black);
        }
      }

      for (double y = Math.Floor(displayYMin / gridStepY) * gridStepY; y <= displayYMax; y += gridStepY) {
        if (Math.Abs(y) < 0.001) continue;
        double py = MapY(y);

        if (py >= 0 && py <= height) {
          GraphCanvas.Children.Add(new Line {
            X1 = zeroPixelX - 3,
            Y1 = py,
            X2 = zeroPixelX + 3,
            Y2 = py,
            Stroke = Brushes.Black,
            StrokeThickness = 1
          });
          AddText(y.ToString("0.##"), zeroPixelX - 45, py - 6, Brushes.Black);
        }
      }

      GraphCanvas.Children.Add(new Line {
        X1 = MapX(_lastA),
        Y1 = 0,
        X2 = MapX(_lastA),
        Y2 = height,
        Stroke = Brushes.LightCoral,
        StrokeThickness = 1.5
      });

      GraphCanvas.Children.Add(new Line {
        X1 = MapX(_lastB),
        Y1 = 0,
        X2 = MapX(_lastB),
        Y2 = height,
        Stroke = Brushes.LightCoral,
        StrokeThickness = 1.5
      });

      Polyline? currentLine = null;
      double prevY = double.NaN;

      for (int i = 0; i < GraphPoints; i++) {
        if (!double.IsNaN(yValues[i]) && !double.IsInfinity(yValues[i])) {
          double currentY = yValues[i];

          if (currentY > displayYMax || currentY < displayYMin) {
            if (currentLine != null && currentLine.Points.Count > 1) {
              GraphCanvas.Children.Add(currentLine);
            }
            currentLine = null;
            prevY = currentY;
            continue;
          }

          if (!double.IsNaN(prevY) && Math.Abs(currentY - prevY) > yRange) {
            if (currentLine != null && currentLine.Points.Count > 1) {
              GraphCanvas.Children.Add(currentLine);
            }
            currentLine = new Polyline {
              Stroke = new SolidColorBrush(Color.FromRgb(180, 120, 140)),
              StrokeThickness = 2.5
            };
          }
          else if (currentLine == null) {
            currentLine = new Polyline {
              Stroke = new SolidColorBrush(Color.FromRgb(180, 120, 140)),
              StrokeThickness = 2.5
            };
          }

          currentLine.Points.Add(new Point(MapX(xValues[i]), MapY(currentY)));
          prevY = currentY;
        }
        else {
          if (currentLine != null && currentLine.Points.Count > 1) {
            GraphCanvas.Children.Add(currentLine);
          }
          currentLine = null;
          prevY = double.NaN;
        }
      }

      if (currentLine != null && currentLine.Points.Count > 1) {
        GraphCanvas.Children.Add(currentLine);
      }

      if (_lastFunction != null) {
        if (_optimalN > 0) {
          int displayN = Math.Min(_optimalN, 500);
          DrawDivisionLines(_lastFunction, _lastA, _lastB, displayN, MapX, MapY, Brushes.Orange, 1, 0.3);
        }
        if (_userN > 0) {
          int displayUserN = Math.Min(_userN, 500);
          DrawDivisionLines(_lastFunction, _lastA, _lastB, displayUserN, MapX, MapY, Brushes.Red, 2, 1);
        }
      }
    }

    private void DrawIntegrationArea(
      Func<double, double> function, double a, double b, int n, int method, int rectType,
      Func<double, double> mapX, Func<double, double> mapY) {

      double h = (b - a) / n;
      Brush fill = new SolidColorBrush(Color.FromArgb(75, 218, 165, 105));
      Brush outline = Brushes.Peru;

      if (method == 0) {
        for (int i = 0; i < n; i++) {
          double x1 = a + i * h;
          double x2 = a + (i + 1) * h;

          double sampleX;
          if (rectType == 1) sampleX = x2;
          else if (rectType == 2) sampleX = (x1 + x2) / 2;
          else sampleX = x1;

          try {
            double y = function(sampleX);
            Polygon rectangle = new Polygon {
              Points = new PointCollection {
                new Point(mapX(x1), mapY(0)),
                new Point(mapX(x1), mapY(y)),
                new Point(mapX(x2), mapY(y)),
                new Point(mapX(x2), mapY(0))
              },
              Fill = fill,
              Stroke = outline,
              StrokeThickness = 0.7
            };
            GraphCanvas.Children.Add(rectangle);
          }
          catch { }
        }
      }
      else if (method == 1) {
        for (int i = 0; i < n; i++) {
          double x1 = a + i * h;
          double x2 = a + (i + 1) * h;

          try {
            double y1 = function(x1);
            double y2 = function(x2);
            Polygon trapezoid = new Polygon {
              Points = new PointCollection {
                new Point(mapX(x1), mapY(0)),
                new Point(mapX(x1), mapY(y1)),
                new Point(mapX(x2), mapY(y2)),
                new Point(mapX(x2), mapY(0))
              },
              Fill = fill,
              Stroke = outline,
              StrokeThickness = 0.8
            };
            GraphCanvas.Children.Add(trapezoid);
          }
          catch { }
        }
      }
      else if (method == 2) {
        if (n % 2 != 0) n++;
        h = (b - a) / n;

        for (int i = 0; i < n; i += 2) {
          double x1 = a + i * h;
          double x2 = a + (i + 1) * h;
          double x3 = a + (i + 2) * h;

          try {
            double y1 = function(x1);
            double y2 = function(x2);
            double y3 = function(x3);

            PointCollection points = new PointCollection {
              new Point(mapX(x1), mapY(0))
            };

            int curveSteps = 16;

            for (int j = 0; j <= curveSteps; j++) {
              double t = j / (double)curveSteps;
              double x = x1 + (x3 - x1) * t;

              double l1 = (x - x2) * (x - x3) / ((x1 - x2) * (x1 - x3));
              double l2 = (x - x1) * (x - x3) / ((x2 - x1) * (x2 - x3));
              double l3 = (x - x1) * (x - x2) / ((x3 - x1) * (x3 - x2));

              double y = y1 * l1 + y2 * l2 + y3 * l3;
              points.Add(new Point(mapX(x), mapY(y)));
            }

            points.Add(new Point(mapX(x3), mapY(0)));

            Polygon parabolaArea = new Polygon {
              Points = points,
              Fill = fill,
              Stroke = outline,
              StrokeThickness = 0.8
            };
            GraphCanvas.Children.Add(parabolaArea);
          }
          catch { }
        }
      }
    }

    private void DrawDivisionLines(
      Func<double, double> function, double a, double b, int n,
      Func<double, double> mapX, Func<double, double> mapY,
      Brush color, double thickness, double opacity) {

      double h = (b - a) / n;

      for (int i = 0; i <= n; i++) {
        double x = a + i * h;

        try {
          double y = function(x);
          GraphCanvas.Children.Add(new Line {
            X1 = mapX(x),
            Y1 = mapY(0),
            X2 = mapX(x),
            Y2 = mapY(y),
            Stroke = color,
            StrokeThickness = thickness,
            Opacity = opacity
          });
        }
        catch { }
      }
    }

    private double GetNiceStep(double range) {
      double roughStep = range / 10.0;
      if (roughStep <= 0 || double.IsNaN(roughStep) || double.IsInfinity(roughStep)) {
        return 1;
      }

      double mag = Math.Pow(10, Math.Floor(Math.Log10(roughStep)));
      double norm = roughStep / mag;

      if (norm < 1.5) return mag;
      if (norm < 3.5) return 2 * mag;
      if (norm < 7.5) return 5 * mag;

      return 10 * mag;
    }

    private void AddText(string text, double x, double y, Brush color) {
      TextBlock textBlock = new TextBlock {
        Text = text,
        Foreground = color,
        FontSize = 9,
        FontWeight = FontWeights.SemiBold
      };

      Canvas.SetLeft(textBlock, x);
      Canvas.SetTop(textBlock, y);

      GraphCanvas.Children.Add(textBlock);
    }

    private bool TryGetParameters(
      out double a, out double b, out double epsilon, out Func<double, double>? function) {

      a = 0; b = 0; epsilon = 0; function = null;

      if (!double.TryParse(TxtA.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out a)) {
        ShowError("Параметр a должен быть числом.");
        return false;
      }

      if (!double.TryParse(TxtB.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out b)) {
        ShowError("Параметр b должен быть числом.");
        return false;
      }

      if (!double.TryParse(TxtE.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out epsilon)) {
        ShowError("Точность e должна быть числом.");
        return false;
      }

      if (a >= b) {
        ShowError("Должно выполняться условие a < b.");
        return false;
      }

      if (epsilon <= 0) {
        ShowError("Точность e должна быть больше нуля.");
        return false;
      }

      string formula = TxtFunction.Text;

      if (string.IsNullOrWhiteSpace(formula) || !formula.Contains("x")) {
        ShowError("Формула должна содержать x.");
        return false;
      }

      try {
        string norm = NormalizeFormula(formula);

        NCalc.Expression expression = new NCalc.Expression(norm);
        expression.Parameters["x"] = 1.0;
        expression.Evaluate();

        function = x => {
          expression.Parameters["x"] = x;
          object? result = expression.Evaluate();
          double value = Convert.ToDouble(result, CultureInfo.InvariantCulture);

          if (double.IsNaN(value) || double.IsInfinity(value)) {
            throw new Exception("Функция не определена в этой точке.");
          }

          return value;
        };

        return true;
      }
      catch (Exception ex) {
        ShowError("Ошибка в формуле: " + ex.Message);
        return false;
      }
    }

    private static string NormalizeFormula(string formula) {
      string result = formula.Trim()
        .Replace('−', '-')
        .Replace('–', '-')
        .Replace('—', '-')
        .Replace('х', 'x')
        .Replace('Х', 'x');

      result = Regex.Replace(result, @"\be\s*\^\s*", "Exp", RegexOptions.IgnoreCase);
      result = Regex.Replace(result, @"\bln\b", "Log", RegexOptions.IgnoreCase);

      string[] funcs = {
        "asin", "acos", "atan", "sinh", "cosh", "tanh",
        "sin", "cos", "tan", "sqrt", "abs", "exp", "log", "pow"
      };

      foreach (string f in funcs) {
        string cap = char.ToUpperInvariant(f[0]) + f.Substring(1);
        result = Regex.Replace(result, $@"\b{f}\b", cap, RegexOptions.IgnoreCase);
      }

      Regex powRegex = new Regex(
        @"(\([^)]+\)|[a-zA-Z0-9\.]+(?:\s*\([^)]+\))?)\s*\^\s*(\([^)]+\)|[a-zA-Z0-9\.]+(?:\s*\([^)]+\))?)"
      );

      while (powRegex.IsMatch(result)) {
        result = powRegex.Replace(result, "Pow($1, $2)");
      }

      return result;
    }

    private void ShowError(string message) {
      MessageBox.Show(message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
  }
}