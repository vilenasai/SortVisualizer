
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using NCalc;

namespace SortVisualizer.Views {
  public partial class NewtonMethodWindow : Window {
    private const int GraphPoints = 500;
    private const int MaxIterations = 100;
    private const double DerivativeStep = 1e-4;

    private Func<double, double>? _lastFunction;
    private double _lastA;
    private double _lastB;
    private string _lastFormula = "";
    private List<double> _steps = new List<double>();
    private int _currentStepIndex = -1;

    public NewtonMethodWindow() {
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

    private void OnExitClick(object sender, RoutedEventArgs e) {
      Close();
    }

    private void OnFindMinClick(object sender, RoutedEventArgs e) {
      if (!TryGetParameters(out double a, out double b, out double epsilon, out Func<double, double>? function)) return;
      if (function == null) return;

      _lastA = a;
      _lastB = b;
      _lastFunction = function;
      _lastFormula = TxtFunction.Text.Trim();

      _steps.Clear();
      _currentStepIndex = -1;
      DrawGraph();

      try {
        double x = a + (b - a) * 0.25;
        _steps.Add(x);

        for (int i = 0; i < MaxIterations; i++) {
          double df = (EvaluateChecked(function, x + DerivativeStep) -
                       EvaluateChecked(function, x - DerivativeStep)) /
                       (2 * DerivativeStep);

          if (Math.Abs(df) < epsilon) break;

          double d2f = (EvaluateChecked(function, x + DerivativeStep) -
                        2 * EvaluateChecked(function, x) +
                        EvaluateChecked(function, x - DerivativeStep)) /
                        (DerivativeStep * DerivativeStep);

          if (d2f <= 1e-9) {
            throw new InvalidOperationException("Вторая производная должна быть положительной. Метод Ньютона не может продолжить поиск минимума.");
          }

          double nextX = x - df / d2f;
          nextX = Math.Max(a, Math.Min(b, nextX));

          _steps.Add(nextX);

          if (Math.Abs(nextX - x) < epsilon) break;

          x = nextX;
        }

        _currentStepIndex = _steps.Count - 1;

        UpdateResultText();
        DrawGraph();
      }
      catch (Exception ex) {
        ShowError("Ошибка расчёта: " + ex.Message);
        _steps.Clear();
        _currentStepIndex = -1;
        DrawGraph();
      }
    }

    private void OnNextStepClick(object sender, RoutedEventArgs e) {
      if (!TryGetParameters(out double a, out double b, out double epsilon, out Func<double, double>? function)) return;
      if (function == null) return;

      string formula = TxtFunction.Text.Trim();

      if (_steps.Count == 0 || _lastFunction == null ||
          a != _lastA || b != _lastB || formula != _lastFormula) {

        _lastA = a;
        _lastB = b;
        _lastFunction = function;
        _lastFormula = formula;

        _steps.Clear();
        _steps.Add(a + (b - a) * 0.25);
        _currentStepIndex = 0;
      }

      if (_steps.Count >= MaxIterations + 1) {
        TxtResult.Text = "Достигнуто максимальное количество итераций.";
        return;
      }

      double x = _steps[_steps.Count - 1];

      try {
        double df = (EvaluateChecked(_lastFunction, x + DerivativeStep) -
                     EvaluateChecked(_lastFunction, x - DerivativeStep)) /
                     (2 * DerivativeStep);

        if (Math.Abs(df) < epsilon) {
          _currentStepIndex = _steps.Count - 1;
          UpdateResultText();
          TxtResult.Text = "Минимум найден. Необходимая точность достигнута.";
          DrawGraph();
          return;
        }

        double d2f = (EvaluateChecked(_lastFunction, x + DerivativeStep) -
                      2 * EvaluateChecked(_lastFunction, x) +
                      EvaluateChecked(_lastFunction, x - DerivativeStep)) /
                      (DerivativeStep * DerivativeStep);

        if (d2f <= 1e-9) {
          throw new InvalidOperationException("Вторая производная должна быть положительной.");
        }

        double nextX = x - df / d2f;
        nextX = Math.Max(a, Math.Min(b, nextX));

        _steps.Add(nextX);
        _currentStepIndex = _steps.Count - 1;

        UpdateResultText();

        if (Math.Abs(nextX - x) < epsilon) {
          TxtResult.Text = "Минимум найден. Необходимая точность достигнута.";
        }
        else {
          TxtResult.Text = $"Выполнен шаг {_currentStepIndex}. Нажмите «Следующий шаг» для продолжения.";
        }

        DrawGraph();
      }
      catch (Exception ex) {
        ShowError("Ошибка расчёта: " + ex.Message);
      }
    }

    private void UpdateResultText() {
      if (_steps.Count == 0 || _currentStepIndex < 0) return;

      double currentX = _steps[_currentStepIndex];
      double currentF = EvaluateChecked(_lastFunction!, currentX);

      CultureInfo ru = CultureInfo.GetCultureInfo("ru-RU");

      string stepsHistory = string.Join(" -> ", _steps
          .Take(_currentStepIndex + 1)
          .Select(s => s.ToString("F4", ru)));

      TxtResult.Text = $"Минимум найден: x ≈ {currentX.ToString("F6", ru)} (Шагов: {_currentStepIndex})";
      TxtFunctionValue.Text = $"f(x) ≈ {currentF.ToString("F6", ru)}\nТраектория: {stepsHistory}";
    }

    private void OnDrawGraphClick(object sender, RoutedEventArgs e) {
      if (TryGetParameters(out double a, out double b, out _, out Func<double, double>? function)) {
        _lastFunction = function;
        _lastA = a;
        _lastB = b;
        _lastFormula = TxtFunction.Text.Trim();

        _steps.Clear();
        _currentStepIndex = -1;

        TxtResult.Text = "График построен.";
        TxtFunctionValue.Text = "";

        DrawGraph();
      }
    }

    private void OnClearClick(object sender, RoutedEventArgs e) {
      TxtA.Text = "-2";
      TxtB.Text = "3";
      TxtE.Text = "0.001";
      TxtFunction.Text = "(x-1)^2 + 2";

      TxtResult.Text = "Введите данные и нажмите «Рассчитать».";
      TxtFunctionValue.Text = "";

      _steps.Clear();
      _currentStepIndex = -1;
      _lastFunction = null;
      _lastFormula = "";

      GraphCanvas.Children.Clear();
    }

    private static double EvaluateChecked(Func<double, double> function, double x) {
      double value = function(x);

      if (double.IsNaN(value) || double.IsInfinity(value)) {
        throw new InvalidOperationException("Некорректное значение функции.");
      }

      return value;
    }

    private void GraphCanvas_SizeChanged(object sender, SizeChangedEventArgs e) {
      DrawGraph();
    }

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

      for (double x = Math.Floor(displayXMin / gridStepX) * gridStepX;
           x <= displayXMax; x += gridStepX) {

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

      for (double y = Math.Floor(displayYMin / gridStepY) * gridStepY;
           y <= displayYMax; y += gridStepY) {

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

      for (double x = Math.Floor(displayXMin / gridStepX) * gridStepX;
           x <= displayXMax; x += gridStepX) {

        if (Math.Abs(x) < 0.001) continue;

        double px = MapX(x);

        if (px >= 0 && px <= width && hasZeroY) {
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

      for (double y = Math.Floor(displayYMin / gridStepY) * gridStepY;
           y <= displayYMax; y += gridStepY) {

        if (Math.Abs(y) < 0.001) continue;

        double py = MapY(y);

        if (py >= 0 && py <= height && hasZeroX) {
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

      if (_steps.Count > 0 && _currentStepIndex >= 0) {
        for (int i = 0; i <= _currentStepIndex && i < _steps.Count; i++) {
          double px = MapX(_steps[i]);

          double py;

          try {
            py = MapY(_lastFunction(_steps[i]));
          }
          catch {
            continue;
          }

          Ellipse dot = new Ellipse {
            Width = 12,
            Height = 12,
            Fill = i == _currentStepIndex ? Brushes.Coral : Brushes.LightBlue,
            Stroke = Brushes.White,
            StrokeThickness = 2,
            ToolTip = $"Шаг {i}: x = {_steps[i]:G6}"
          };

          Canvas.SetLeft(dot, px - 6);
          Canvas.SetTop(dot, py - 6);

          GraphCanvas.Children.Add(dot);
        }
      }
    }

    private double GetNiceStep(double range) {
      double roughStep = range / 10.0;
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
        out double a,
        out double b,
        out double epsilon,
        out Func<double, double>? function) {

      a = 0;
      b = 0;
      epsilon = 0;
      function = null;

      if (!double.TryParse(TxtA.Text.Replace(',', '.'),
          NumberStyles.Float, CultureInfo.InvariantCulture, out a)) {

        ShowError("Параметр a должен быть числом.");
        return false;
      }

      if (!double.TryParse(TxtB.Text.Replace(',', '.'),
          NumberStyles.Float, CultureInfo.InvariantCulture, out b)) {

        ShowError("Параметр b должен быть числом.");
        return false;
      }

      if (!double.TryParse(TxtE.Text.Replace(',', '.'),
          NumberStyles.Float, CultureInfo.InvariantCulture, out epsilon)) {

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

        NCalc.Expression testExpr = new NCalc.Expression(norm);
        testExpr.Parameters["x"] = 1.0;
        testExpr.Evaluate();

        function = x => {
          NCalc.Expression expr = new NCalc.Expression(norm);
          expr.Parameters["x"] = x;

          return Convert.ToDouble(
              expr.Evaluate(),
              CultureInfo.InvariantCulture
          );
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
      MessageBox.Show(
          message,
          "Ошибка",
          MessageBoxButton.OK,
          MessageBoxImage.Warning
      );
    }
  }
}
