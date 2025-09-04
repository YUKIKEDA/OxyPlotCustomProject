# OxyPlot Custom Project

このプロジェクトには、OxyPlot用のカスタムシリーズとツールチップカスタマイズ機能が含まれています。

## 含まれる機能

### 1. CustomScatterLineSeries
誤差線付きの散布図点を線で繋ぐカスタムシリーズ

主な特徴:
- `ScatterErrorSeries` を継承し、点同士を線で接続します。
- 誤差線（Error bars）とマーカーは親クラスの描画をそのまま使用します。
- 線の色・太さ・接合スタイルをプロパティで設定できます。

### 2. ParallelCoordinatesSeries
並列座標プロット用のカスタムシリーズ

主な特徴:
- 多次元データの可視化
- インタラクティブな線のハイライトと選択
- カスタマイズ可能なツールチップ
- カラースケール対応

### 3. ツールチップカスタマイズ機能
ParallelCoordinatesSeriesのツールチップを柔軟にカスタマイズできます。

主な特徴:
- カスタムツールチップテキスト生成器
- フォーマット文字列のカスタマイズ
- 数値表示精度の設定
- 多言語対応
- 条件付きツールチップ表示

## 使用例

### CustomScatterLineSeries の使用例

```csharp
using OxyPlot;
using OxyPlot.Wpf;

var model = new PlotModel { Title = "CustomScatterLineSeries Example" };

var series = new OxyPlotCustomProject.CustomScatterLineSeries
{
    LineColor = OxyColors.SteelBlue,
    LineThickness = 1.5,
    MarkerType = MarkerType.Circle,
    MarkerSize = 4
};

// 代入方法: ScatterErrorPoint(x, y, errorX, errorY, size, value, tag)
series.Points.Add(new ScatterErrorPoint(0, 0, 0.5, 0.2, 4, 0, null));
series.Points.Add(new ScatterErrorPoint(1, 1, 0.3, 0.3, 4, 0, null));
series.Points.Add(new ScatterErrorPoint(2, 0.5, 0.2, 0.4, 4, 0, null));

model.Series.Add(series);
```

### ParallelCoordinatesSeries の使用例

```csharp
var series = new ParallelCoordinatesSeries
{
    LineColor = OxyColors.Blue,
    LineThickness = 1.0,
    LineOpacity = 0.7
};

// 次元データを追加
series.Dimensions.Add(new ParallelDimension("温度", new double[] { 20, 25, 30, 35 }));
series.Dimensions.Add(new ParallelDimension("圧力", new double[] { 100, 120, 110, 130 }));
series.Dimensions.Add(new ParallelDimension("速度", new double[] { 10, 15, 12, 18 }));

model.Series.Add(series);
```

### ツールチップカスタマイズの使用例

#### 基本的なカスタマイズ

```csharp
var series = new ParallelCoordinatesSeries();

// フォーマット文字列のカスタマイズ
series.TooltipHeaderFormat = "データポイント #{0}";
series.TooltipDimensionFormat = "{0} = {1}";
series.TooltipColorValueLabel = "色の値";
series.TooltipNumberPrecision = 3; // 小数点以下3桁
```

#### カスタムツールチップ生成器

```csharp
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
            lines.Add($"• {dimension.Label}: {value:F2}");
        }
    }

    return string.Join("\n", lines);
};
```

#### 多言語対応ツールチップ

```csharp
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
```

詳細な使用例については、`TooltipCustomizationExample.cs` ファイルを参照してください。

## デモアプリケーション

### ツールチップカスタマイズデモ

アプリケーションを実行すると、メインウィンドウから「ツールチップカスタマイズデモ」ボタンをクリックして、インタラクティブなデモウィンドウを開くことができます。

デモウィンドウの機能：
- **リアルタイムプレビュー**: カスタマイズ設定を変更すると、ツールチップのプレビューが即座に更新されます
- **複数のカスタマイズ方法**: 6種類の異なるカスタマイズ方法を試すことができます
- **サンプルデータ**: 自動生成された多次元データでツールチップをテストできます
- **インタラクティブ操作**: プロット上の線をクリックして実際のツールチップを確認できます

#### デモで試せるカスタマイズ方法

1. **デフォルト**: 標準のツールチップ表示
2. **フォーマット文字列**: ヘッダー、次元値、カラー値のフォーマットをカスタマイズ
3. **カスタム生成器（基本）**: 単位付きの値表示と色の分類
4. **カスタム生成器（高度）**: 統計情報、正規化値、RGB値などの詳細情報
5. **条件付きツールチップ**: データの特性に応じて異なるツールチップを表示
6. **多言語対応**: 英語、日本語、フランス語での表示

#### 使用方法

1. アプリケーションを起動
2. メインウィンドウで「ツールチップカスタマイズデモ」をクリック
3. 左側のパネルでカスタマイズ方法を選択
4. 設定を調整（フォーマット文字列や言語など）
5. 右側のプロットで線をクリックしてツールチップを確認
6. 「サンプルデータ更新」ボタンで新しいデータを生成してテスト
