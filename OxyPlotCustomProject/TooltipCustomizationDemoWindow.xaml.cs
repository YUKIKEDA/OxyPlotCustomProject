using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OxyPlot;
using OxyPlot.Wpf;

namespace OxyPlotCustomProject
{
    /// <summary>
    /// TooltipCustomizationDemoWindow.xaml の相互作用ロジック
    /// </summary>
    public partial class TooltipCustomizationDemoWindow : Window
    {
        private ParallelCoordinatesSeries _series = null!;
        private PlotModel _plotModel = null!;
        private Random _random = new Random(42); // 固定シードで再現可能なデータ
        
        public ICommand MouseDownCommand { get; }

        public TooltipCustomizationDemoWindow()
        {
            // マウスダウンコマンドを初期化
            MouseDownCommand = new RelayCommand<ScreenPoint>(OnMouseDown);
            
            InitializeComponent();
            
            // デフォルト値を設定
            HeaderFormatTextBox.Text = "Data Point {0}";
            DimensionFormatTextBox.Text = "{0}: {1}";
            
            InitializePlot();
            UpdateSampleData();
            UpdateTooltipPreview();
            
            // DataContextを設定
            DataContext = this;
        }

        /// <summary>
        /// マウスダウンイベントの処理
        /// </summary>
        /// <param name="point">クリックされたスクリーン座標</param>
        private void OnMouseDown(ScreenPoint point)
        {
            _series.HandleMouseDown(point);
        }

        /// <summary>
        /// プロットを初期化します
        /// </summary>
        private void InitializePlot()
        {
            _plotModel = new PlotModel { Title = "ツールチップカスタマイズデモ" };
            _series = new ParallelCoordinatesSeries
            {
                LineColor = OxyColors.Blue,
                LineThickness = 1.0,
                LineOpacity = 0.7,
                HighlightLineThickness = 3.0,
                SelectedLineThickness = 2.5,
                MouseSensitivity = 20.0
            };

            _plotModel.Series.Add(_series);
            PlotView.Model = _plotModel;
        }

        /// <summary>
        /// サンプルデータを更新します
        /// </summary>
        private void UpdateSampleData()
        {
            _series.Dimensions.Clear();

            // サンプルデータを生成
            var dataCount = 20;
            var dimensions = new[]
            {
                ("温度", 15.0, 35.0),
                ("圧力", 80.0, 150.0),
                ("速度", 5.0, 25.0),
                ("湿度", 30.0, 80.0),
                ("重量", 10.0, 50.0)
            };

            foreach (var (label, min, max) in dimensions)
            {
                var values = new double[dataCount];
                for (int i = 0; i < dataCount; i++)
                {
                    values[i] = min + _random.NextDouble() * (max - min);
                }
                _series.Dimensions.Add(new ParallelDimension(label, values));
            }

            // カラー値を生成
            _series.ColorValues = new double[dataCount];
            for (int i = 0; i < dataCount; i++)
            {
                _series.ColorValues[i] = _random.NextDouble();
            }

            // カラースケールを設定
            _series.ColorScale = new List<ColorScalePoint>
            {
                new ColorScalePoint(0.0, OxyColors.Blue),
                new ColorScalePoint(0.5, OxyColors.Yellow),
                new ColorScalePoint(1.0, OxyColors.Red)
            };

            UpdateDataInfo();
            _plotModel.InvalidatePlot(false);
        }

        /// <summary>
        /// データ情報を更新します
        /// </summary>
        private void UpdateDataInfo()
        {
            if (_series.Dimensions == null || _series.Dimensions.Count == 0)
            {
                DataInfoTextBlock.Text = "データがありません";
                return;
            }

            var info = $"データポイント数: {_series.Dimensions[0].Values.Length}\n";
            info += $"次元数: {_series.Dimensions.Count}\n\n";
            
            info += "次元情報:\n";
            foreach (var dimension in _series.Dimensions)
            {
                info += $"• {dimension.Label}: [{dimension.Range[0]:F1}, {dimension.Range[1]:F1}]\n";
            }

            DataInfoTextBlock.Text = info;
        }

        /// <summary>
        /// カスタマイズ方法が変更されたときの処理
        /// </summary>
        private void CustomizationMethodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CustomizationMethodComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                var method = selectedItem.Tag.ToString();
                
                // 設定パネルの表示/非表示を制御
                FormatSettingsGroupBox.Visibility = method == "Format" ? Visibility.Visible : Visibility.Collapsed;
                LanguageSettingsGroupBox.Visibility = method == "MultiLanguage" ? Visibility.Visible : Visibility.Collapsed;

                // カスタマイズを適用
                ApplyCustomization(method);
                UpdateTooltipPreview();
            }
        }

        /// <summary>
        /// カスタマイズを適用します
        /// </summary>
        private void ApplyCustomization(string method)
        {
            switch (method)
            {
                case "Default":
                    ApplyDefaultCustomization();
                    break;
                case "Format":
                    ApplyFormatCustomization();
                    break;
                case "CustomBasic":
                    ApplyCustomBasicCustomization();
                    break;
                case "CustomAdvanced":
                    ApplyCustomAdvancedCustomization();
                    break;
                case "Conditional":
                    ApplyConditionalCustomization();
                    break;
                case "MultiLanguage":
                    ApplyMultiLanguageCustomization();
                    break;
                default:
                    ApplyDefaultCustomization();
                    break;
            }
        }

        /// <summary>
        /// デフォルトカスタマイズを適用
        /// </summary>
        private void ApplyDefaultCustomization()
        {
            _series.CustomTooltipTextGenerator = null;
            _series.TooltipHeaderFormat = "Data Point {0}";
            _series.TooltipDimensionFormat = "{0}: {1}";
            _series.TooltipColorValueLabel = "Color Value";
            _series.TooltipNumberPrecision = 2;
            _series.ShowColorValueInTooltip = true;
        }

        /// <summary>
        /// フォーマットカスタマイズを適用
        /// </summary>
        private void ApplyFormatCustomization()
        {
            _series.CustomTooltipTextGenerator = null;
            _series.TooltipHeaderFormat = HeaderFormatTextBox.Text;
            _series.TooltipDimensionFormat = DimensionFormatTextBox.Text;
            _series.TooltipColorValueLabel = ColorValueLabelTextBox.Text;
            _series.TooltipNumberPrecision = (int)NumberPrecisionSlider.Value;
            _series.ShowColorValueInTooltip = ShowColorValueCheckBox.IsChecked ?? true;
        }

        /// <summary>
        /// 基本的なカスタムカスタマイズを適用
        /// </summary>
        private void ApplyCustomBasicCustomization()
        {
            _series.CustomTooltipTextGenerator = (lineIndex) =>
            {
                var lines = new List<string>();
                lines.Add($"=== データポイント {lineIndex + 1} ===");
                lines.Add("");

                for (int i = 0; i < _series.Dimensions.Count; i++)
                {
                    var dimension = _series.Dimensions[i];
                    if (lineIndex < dimension.Values.Length)
                    {
                        double value = dimension.Values[lineIndex];
                        string unit = GetUnitForDimension(dimension.Label);
                        lines.Add($"• {dimension.Label}: {value:F2} {unit}");
                    }
                }

                if (_series.ColorValues != null && lineIndex < _series.ColorValues.Length)
                {
                    lines.Add("");
                    double colorValue = _series.ColorValues[lineIndex];
                    string colorCategory = GetColorCategory(colorValue);
                    lines.Add($"色の分類: {colorCategory} ({colorValue:F2})");
                }

                return string.Join("\n", lines);
            };
        }

        /// <summary>
        /// 高度なカスタムカスタマイズを適用
        /// </summary>
        private void ApplyCustomAdvancedCustomization()
        {
            _series.CustomTooltipTextGenerator = (lineIndex) =>
            {
                var lines = new List<string>();
                
                lines.Add($"📊 データポイント {lineIndex + 1}");
                lines.Add(new string('─', 20));

                if (_series.Dimensions != null && _series.Dimensions.Count > 0)
                {
                    var stats = CalculateStatistics(lineIndex, _series.Dimensions);
                    lines.Add($"📈 統計情報:");
                    lines.Add($"   平均値: {stats.Average:F2}");
                    lines.Add($"   最大値: {stats.Max:F2}");
                    lines.Add($"   最小値: {stats.Min:F2}");
                    lines.Add("");
                }

                lines.Add("📋 詳細データ:");
                for (int i = 0; i < _series.Dimensions.Count; i++)
                {
                    var dimension = _series.Dimensions[i];
                    if (lineIndex < dimension.Values.Length)
                    {
                        double value = dimension.Values[lineIndex];
                        double normalizedValue = (value - dimension.Range[0]) / (dimension.Range[1] - dimension.Range[0]);
                        
                        lines.Add($"   {dimension.Label}:");
                        lines.Add($"     値: {value:F3}");
                        lines.Add($"     正規化値: {normalizedValue:P1}");
                        lines.Add($"     範囲: [{dimension.Range[0]:F1}, {dimension.Range[1]:F1}]");
                    }
                }

                var colorInfo = _series.GetLineColorInfo(lineIndex);
                if (colorInfo.ColorValue.HasValue)
                {
                    lines.Add("");
                    lines.Add("🎨 色情報:");
                    lines.Add($"   RGB: ({colorInfo.Color.R}, {colorInfo.Color.G}, {colorInfo.Color.B})");
                    lines.Add($"   値: {colorInfo.ColorValue.Value:F3}");
                }

                return string.Join("\n", lines);
            };
        }

        /// <summary>
        /// 条件付きカスタマイズを適用
        /// </summary>
        private void ApplyConditionalCustomization()
        {
            _series.CustomTooltipTextGenerator = (lineIndex) =>
            {
                if (IsHighValueDataPoint(lineIndex))
                {
                    return $"🔥 高値データポイント {lineIndex + 1}\n" +
                           "このデータポイントはすべての次元で高い値を持っています。";
                }
                else if (IsOutlierDataPoint(lineIndex))
                {
                    return $"⚠️ 外れ値データポイント {lineIndex + 1}\n" +
                           "このデータポイントは他のデータと大きく異なります。";
                }
                else
                {
                    return $"📊 データポイント {lineIndex + 1}\n" +
                           "通常のデータポイントです。";
                }
            };
        }

        /// <summary>
        /// 多言語カスタマイズを適用
        /// </summary>
        private void ApplyMultiLanguageCustomization()
        {
            var language = LanguageComboBox.SelectedItem is ComboBoxItem selectedItem 
                ? selectedItem.Tag.ToString() 
                : "ja";

            _series.CustomTooltipTextGenerator = (lineIndex) =>
            {
                var lines = new List<string>();
                
                string header = language switch
                {
                    "en" => $"Data Point {lineIndex + 1}",
                    "ja" => $"データポイント {lineIndex + 1}",
                    "fr" => $"Point de données {lineIndex + 1}",
                    _ => $"Data Point {lineIndex + 1}"
                };
                lines.Add(header);
                lines.Add("");

                for (int i = 0; i < _series.Dimensions.Count; i++)
                {
                    var dimension = _series.Dimensions[i];
                    if (lineIndex < dimension.Values.Length)
                    {
                        double value = dimension.Values[lineIndex];
                        string label = GetLocalizedLabel(dimension.Label, language);
                        lines.Add($"{label}: {value:F2}");
                    }
                }

                return string.Join("\n", lines);
            };
        }

        /// <summary>
        /// ツールチッププレビューを更新します
        /// </summary>
        private void UpdateTooltipPreview()
        {
            if (TooltipPreviewTextBlock == null)
                return;

            if (_series.Dimensions == null || _series.Dimensions.Count == 0)
            {
                TooltipPreviewTextBlock.Text = "データがありません";
                return;
            }

            // 最初のデータポイントのツールチップをプレビューとして表示
            var previewText = _series.CreateTooltipText(0);
            TooltipPreviewTextBlock.Text = previewText;
        }

        /// <summary>
        /// フォーマットテキストボックスが変更されたときの処理
        /// </summary>
        private void FormatTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (CustomizationMethodComboBox?.SelectedItem is ComboBoxItem selectedItem &&
                selectedItem.Tag?.ToString() == "Format")
            {
                ApplyFormatCustomization();
                UpdateTooltipPreview();
            }
        }

        /// <summary>
        /// 数値精度スライダーが変更されたときの処理
        /// </summary>
        private void NumberPrecisionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (NumberPrecisionTextBlock != null)
            {
                NumberPrecisionTextBlock.Text = $"{(int)e.NewValue}桁";
            }
            
            if (CustomizationMethodComboBox?.SelectedItem is ComboBoxItem selectedItem &&
                selectedItem.Tag?.ToString() == "Format")
            {
                ApplyFormatCustomization();
                UpdateTooltipPreview();
            }
        }

        /// <summary>
        /// カラー値表示チェックボックスが変更されたときの処理
        /// </summary>
        private void ShowColorValueCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (CustomizationMethodComboBox?.SelectedItem is ComboBoxItem selectedItem &&
                selectedItem.Tag?.ToString() == "Format")
            {
                ApplyFormatCustomization();
                UpdateTooltipPreview();
            }
        }

        /// <summary>
        /// 言語が変更されたときの処理
        /// </summary>
        private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CustomizationMethodComboBox?.SelectedItem is ComboBoxItem selectedItem &&
                selectedItem.Tag?.ToString() == "MultiLanguage")
            {
                ApplyMultiLanguageCustomization();
                UpdateTooltipPreview();
            }
        }

        /// <summary>
        /// リセットボタンがクリックされたときの処理
        /// </summary>
        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            CustomizationMethodComboBox.SelectedIndex = 0;
            HeaderFormatTextBox.Text = "Data Point {0}";
            DimensionFormatTextBox.Text = "{0}: {1}";
            ColorValueLabelTextBox.Text = "Color Value";
            NumberPrecisionSlider.Value = 2;
            ShowColorValueCheckBox.IsChecked = true;
            LanguageComboBox.SelectedIndex = 1; // 日本語
        }

        /// <summary>
        /// サンプルデータ更新ボタンがクリックされたときの処理
        /// </summary>
        private void UpdateSampleDataButton_Click(object sender, RoutedEventArgs e)
        {
            UpdateSampleData();
            UpdateTooltipPreview();
        }

        // ヘルパーメソッド群
        private string GetUnitForDimension(string dimensionLabel)
        {
            return dimensionLabel.ToLower() switch
            {
                "温度" => "°C",
                "圧力" => "Pa",
                "速度" => "m/s",
                "湿度" => "%",
                "重量" => "kg",
                _ => ""
            };
        }

        private string GetColorCategory(double colorValue)
        {
            return colorValue switch
            {
                < 0.3 => "低",
                < 0.7 => "中",
                _ => "高"
            };
        }

        private (double Average, double Max, double Min) CalculateStatistics(int lineIndex, List<ParallelDimension> dimensions)
        {
            var values = new List<double>();
            foreach (var dimension in dimensions)
            {
                if (lineIndex < dimension.Values.Length)
                {
                    values.Add(dimension.Values[lineIndex]);
                }
            }

            if (values.Count == 0)
                return (0, 0, 0);

            return (values.Average(), values.Max(), values.Min());
        }

        private bool IsHighValueDataPoint(int lineIndex)
        {
            if (_series.Dimensions == null || _series.Dimensions.Count == 0)
                return false;

            foreach (var dimension in _series.Dimensions)
            {
                if (lineIndex < dimension.Values.Length)
                {
                    double normalizedValue = (dimension.Values[lineIndex] - dimension.Range[0]) / (dimension.Range[1] - dimension.Range[0]);
                    if (normalizedValue < 0.8)
                        return false;
                }
            }
            return true;
        }

        private bool IsOutlierDataPoint(int lineIndex)
        {
            // 簡略化された外れ値判定
            if (_series.Dimensions == null || _series.Dimensions.Count == 0)
                return false;

            var values = new List<double>();
            foreach (var dimension in _series.Dimensions)
            {
                if (lineIndex < dimension.Values.Length)
                {
                    values.Add(dimension.Values[lineIndex]);
                }
            }

            if (values.Count == 0) return false;

            var mean = values.Average();
            var stdDev = Math.Sqrt(values.Select(v => Math.Pow(v - mean, 2)).Average());
            
            // 2標準偏差を超える値を外れ値とする
            return values.Any(v => Math.Abs(v - mean) > 2 * stdDev);
        }

        private string GetLocalizedLabel(string originalLabel, string? language)
        {
            return language switch
            {
                "en" => originalLabel switch
                {
                    "温度" => "Temperature",
                    "圧力" => "Pressure",
                    "速度" => "Speed",
                    "湿度" => "Humidity",
                    "重量" => "Weight",
                    _ => originalLabel
                },
                "ja" => originalLabel,
                "fr" => originalLabel switch
                {
                    "温度" => "Température",
                    "圧力" => "Pression",
                    "速度" => "Vitesse",
                    "湿度" => "Humidité",
                    "重量" => "Poids",
                    _ => originalLabel
                },
                _ => originalLabel
            };
        }
    }
}
