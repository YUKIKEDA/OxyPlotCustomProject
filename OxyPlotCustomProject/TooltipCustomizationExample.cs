using System;
using System.Collections.Generic;
using OxyPlot;
using OxyPlot.Series;

namespace OxyPlotCustomProject
{
    /// <summary>
    /// ツールチップカスタマイズの使用例
    /// </summary>
    public static class TooltipCustomizationExample
    {
        /// <summary>
        /// 基本的なツールチップカスタマイズの例
        /// </summary>
        public static void BasicCustomizationExample()
        {
            var series = new ParallelCoordinatesSeries();

            // 1. フォーマット文字列のカスタマイズ
            series.TooltipHeaderFormat = "データポイント #{0}";
            series.TooltipDimensionFormat = "{0} = {1}";
            series.TooltipColorValueLabel = "色の値";
            series.TooltipNumberPrecision = 3; // 小数点以下3桁
            series.ShowColorValueInTooltip = true;

            // 2. カスタムツールチップテキスト生成器の使用
            series.CustomTooltipTextGenerator = (lineIndex) =>
            {
                var lines = new List<string>();
                lines.Add($"=== データポイント {lineIndex + 1} ===");
                lines.Add("");

                // 各次元の値をカスタムフォーマットで表示
                for (int i = 0; i < series.Dimensions.Count; i++)
                {
                    var dimension = series.Dimensions[i];
                    if (lineIndex < dimension.Values.Length)
                    {
                        double value = dimension.Values[lineIndex];
                        string unit = GetUnitForDimension(dimension.Label);
                        lines.Add($"• {dimension.Label}: {value:F2} {unit}");
                    }
                }

                // カラー値の表示
                if (series.ColorValues != null && lineIndex < series.ColorValues.Length)
                {
                    lines.Add("");
                    double colorValue = series.ColorValues[lineIndex];
                    string colorCategory = GetColorCategory(colorValue);
                    lines.Add($"色の分類: {colorCategory} ({colorValue:F2})");
                }

                return string.Join("\n", lines);
            };
        }

        /// <summary>
        /// 高度なツールチップカスタマイズの例
        /// </summary>
        public static void AdvancedCustomizationExample()
        {
            var series = new ParallelCoordinatesSeries();

            // 複雑なカスタムツールチップ生成器
            series.CustomTooltipTextGenerator = (lineIndex) =>
            {
                var lines = new List<string>();
                
                // ヘッダー
                lines.Add($"📊 データポイント {lineIndex + 1}");
                lines.Add(new string('─', 20));

                // 統計情報
                if (series.Dimensions != null && series.Dimensions.Count > 0)
                {
                    var stats = CalculateStatistics(lineIndex, series.Dimensions);
                    lines.Add($"📈 統計情報:");
                    lines.Add($"   平均値: {stats.Average:F2}");
                    lines.Add($"   最大値: {stats.Max:F2}");
                    lines.Add($"   最小値: {stats.Min:F2}");
                    lines.Add("");
                }

                // 各次元の詳細情報
                lines.Add("📋 詳細データ:");
                for (int i = 0; i < series.Dimensions.Count; i++)
                {
                    var dimension = series.Dimensions[i];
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

                // カラー値の詳細
                var colorInfo = series.GetLineColorInfo(lineIndex);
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
        /// 条件付きツールチップの例
        /// </summary>
        public static void ConditionalTooltipExample()
        {
            var series = new ParallelCoordinatesSeries();

            series.CustomTooltipTextGenerator = (lineIndex) =>
            {
                // 特定の条件に基づいて異なるツールチップを表示
                if (IsHighValueDataPoint(lineIndex, series))
                {
                    return CreateHighValueTooltip(lineIndex, series);
                }
                else if (IsOutlierDataPoint(lineIndex, series))
                {
                    return CreateOutlierTooltip(lineIndex, series);
                }
                else
                {
                    return CreateNormalTooltip(lineIndex, series);
                }
            };
        }

        /// <summary>
        /// 多言語対応ツールチップの例
        /// </summary>
        public static void MultiLanguageTooltipExample()
        {
            var series = new ParallelCoordinatesSeries();
            string language = "ja"; // "en", "ja", "fr" など

            series.CustomTooltipTextGenerator = (lineIndex) =>
            {
                var lines = new List<string>();
                
                // 言語に応じたヘッダー
                string header = language switch
                {
                    "en" => $"Data Point {lineIndex + 1}",
                    "ja" => $"データポイント {lineIndex + 1}",
                    "fr" => $"Point de données {lineIndex + 1}",
                    _ => $"Data Point {lineIndex + 1}"
                };
                lines.Add(header);
                lines.Add("");

                // 各次元の値を言語に応じて表示
                for (int i = 0; i < series.Dimensions.Count; i++)
                {
                    var dimension = series.Dimensions[i];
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

        // ヘルパーメソッド群
        private static string GetUnitForDimension(string dimensionLabel)
        {
            return dimensionLabel.ToLower() switch
            {
                "temperature" => "°C",
                "pressure" => "Pa",
                "speed" => "m/s",
                "weight" => "kg",
                _ => ""
            };
        }

        private static string GetColorCategory(double colorValue)
        {
            return colorValue switch
            {
                < 0.3 => "低",
                < 0.7 => "中",
                _ => "高"
            };
        }

        private static (double Average, double Max, double Min) CalculateStatistics(int lineIndex, List<ParallelDimension>? dimensions)
        {
            if (dimensions == null)
                return (0, 0, 0);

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

        private static bool IsHighValueDataPoint(int lineIndex, ParallelCoordinatesSeries series)
        {
            if (series.Dimensions == null || series.Dimensions.Count == 0)
                return false;

            // すべての次元で高い値を持つかチェック
            foreach (var dimension in series.Dimensions)
            {
                if (lineIndex < dimension.Values.Length)
                {
                    double normalizedValue = (dimension.Values[lineIndex] - dimension.Range[0]) / (dimension.Range[1] - dimension.Range[0]);
                    if (normalizedValue < 0.8) // 80%未満の場合は高値ではない
                        return false;
                }
            }
            return true;
        }

        private static bool IsOutlierDataPoint(int lineIndex, ParallelCoordinatesSeries series)
        {
            // 外れ値の判定ロジック（簡略化）
            return false; // 実装は省略
        }

        private static string CreateHighValueTooltip(int lineIndex, ParallelCoordinatesSeries series)
        {
            return $"🔥 高値データポイント {lineIndex + 1}\n" +
                   "このデータポイントはすべての次元で高い値を持っています。";
        }

        private static string CreateOutlierTooltip(int lineIndex, ParallelCoordinatesSeries series)
        {
            return $"⚠️ 外れ値データポイント {lineIndex + 1}\n" +
                   "このデータポイントは他のデータと大きく異なります。";
        }

        private static string CreateNormalTooltip(int lineIndex, ParallelCoordinatesSeries series)
        {
            return $"📊 データポイント {lineIndex + 1}\n" +
                   "通常のデータポイントです。";
        }

        private static string GetLocalizedLabel(string originalLabel, string language)
        {
            return language switch
            {
                "en" => originalLabel,
                "ja" => originalLabel switch
                {
                    "Temperature" => "温度",
                    "Pressure" => "圧力",
                    "Speed" => "速度",
                    "Weight" => "重量",
                    _ => originalLabel
                },
                "fr" => originalLabel switch
                {
                    "Temperature" => "Température",
                    "Pressure" => "Pression",
                    "Speed" => "Vitesse",
                    "Weight" => "Poids",
                    _ => originalLabel
                },
                _ => originalLabel
            };
        }
    }
}
