using System;
using System.Collections.Generic;
using System.Linq;
using OxyPlot;

namespace OxyPlotCustomProject.ParallelCoordinatesSeries
{
    /// <summary>
    /// 点追加機能を提供するハンドラー
    /// </summary>
    public class PointAdditionHandler : IParallelCoordinatesInteractionHandler
    {
        private double[]? _currentPoint;
        private double[]? _addedPoint; // 追加された点（1つのみ）
        private bool _isEnabled = true;
        private bool _isDragging = false;
        private int _draggedAxisIndex = -1;
        private const double MarkerSize = 8.0;
        private const double MarkerClickTolerance = 10.0; // マーカークリック判定の許容距離

        /// <summary>
        /// ハンドラーが有効かどうか
        /// </summary>
        public bool IsEnabled 
        { 
            get => _isEnabled;
            set
            {
                if (_isEnabled != value)
                {
                    _isEnabled = value;
                    if (!value)
                    {
                        _currentPoint = null;
                        _isDragging = false;
                        _draggedAxisIndex = -1;
                    }
                }
            }
        }

        /// <summary>
        /// 新しいプロット点が追加されたときに発生するイベント
        /// </summary>
        public event EventHandler<PointAddedEventArgs>? PointAdded;

        /// <summary>
        /// マウスクリック時の処理を行います
        /// </summary>
        /// <param name="series">対象のシリーズ</param>
        /// <param name="point">クリックされたスクリーン座標</param>
        /// <returns>処理を行った場合はtrue、そうでなければfalse</returns>
        public bool HandleMouseDown(ParallelCoordinatesSeries series, ScreenPoint point)
        {
            if (!IsEnabled || series.Dimensions == null || series.Dimensions.Count == 0)
            {
                return false;
            }

            // 追加された点のマーカーがクリックされたかチェック（ドラッグ開始）
            if (_addedPoint != null)
            {
                var clickedMarker = FindClickedMarker(series, point, _addedPoint);
                if (clickedMarker.HasValue)
                {
                    var (axisIndex, _) = clickedMarker.Value;
                    _isDragging = true;
                    _draggedAxisIndex = axisIndex;
                    series.PlotModel?.InvalidatePlot(false);
                    return true;
                }
            }

            // 軸上のクリック位置を検出
            var axisClick = FindNearestAxisClick(series, point);
            if (axisClick.HasValue)
            {
                var (axisIndex, value) = axisClick.Value;
                
                // 追加された点が既に存在する場合は、その点の値を更新
                if (_addedPoint != null)
                {
                    _addedPoint[axisIndex] = value;
                    series.PlotModel?.InvalidatePlot(false);
                    return true;
                }
                
                // 追加された点が存在しない場合は新規作成
                if (_currentPoint == null)
                {
                    _currentPoint = new double[series.Dimensions.Count];
                    // 初期値は未設定状態（NaN）で初期化
                    for (int i = 0; i < series.Dimensions.Count; i++)
                    {
                        _currentPoint[i] = double.NaN;
                    }
                }
                
                // クリックされた軸の値を更新
                _currentPoint[axisIndex] = value;
                
                // すべての軸の値が設定されているかチェック
                bool allValuesSet = true;
                for (int i = 0; i < _currentPoint.Length; i++)
                {
                    if (double.IsNaN(_currentPoint[i]))
                    {
                        allValuesSet = false;
                        break;
                    }
                }
                
                // すべての軸の値が設定された場合、新しいプロット点を追加（1つのみ）
                if (allValuesSet)
                {
                    AddNewPlotPoint(series, _currentPoint);
                    
                    // 追加中の点をクリア
                    _currentPoint = null;
                }
                
                series.PlotModel?.InvalidatePlot(false);
                return true;
            }

            return false;
        }

        /// <summary>
        /// マウス移動時の処理を行います
        /// </summary>
        /// <param name="series">対象のシリーズ</param>
        /// <param name="point">マウスの現在位置</param>
        /// <returns>処理を行った場合はtrue、そうでなければfalse</returns>
        public bool HandleMouseMove(ParallelCoordinatesSeries series, ScreenPoint point)
        {
            if (!IsEnabled || !_isDragging || _addedPoint == null || series.Dimensions == null || series.Dimensions.Count == 0)
            {
                return false;
            }

            // ドラッグ中の処理：ドラッグ中の軸の値を更新
            if (_draggedAxisIndex >= 0 && _draggedAxisIndex < series.Dimensions.Count)
            {
                var dimension = series.Dimensions[_draggedAxisIndex];
                double availableHeight = series.PlotModel.PlotArea.Height - 2 * series.PlotAreaMargin;
                double plotBottom = series.PlotModel.PlotArea.Bottom - series.PlotAreaMargin;
                
                // Y座標から値を逆算
                double normalizedY = (plotBottom - point.Y) / availableHeight;
                double value = dimension.Range[0] + normalizedY * (dimension.Range[1] - dimension.Range[0]);
                
                // 値が範囲内かチェックしてクランプ
                value = Math.Max(dimension.Range[0], Math.Min(dimension.Range[1], value));
                
                // 値を更新
                _addedPoint[_draggedAxisIndex] = value;
                
                // イベントを発生させる
                PointAdded?.Invoke(this, new PointAddedEventArgs(_addedPoint));
                
                series.PlotModel?.InvalidatePlot(false);
                return true;
            }

            return false;
        }

        /// <summary>
        /// 追加の描画処理を行います
        /// </summary>
        /// <param name="series">対象のシリーズ</param>
        /// <param name="rc">レンダリングコンテキスト</param>
        public void Render(ParallelCoordinatesSeries series, IRenderContext rc)
        {
            if (!IsEnabled || series.Dimensions == null || series.Dimensions.Count == 0)
            {
                return;
            }

            double availableHeight = series.PlotModel.PlotArea.Height - 2 * series.PlotAreaMargin;
            double plotBottom = series.PlotModel.PlotArea.Bottom - series.PlotAreaMargin;
            double availableWidth = series.PlotModel.PlotArea.Width - 2 * series.HorizontalMargin;

            // 追加された点を描画（1つのみ）
            if (_addedPoint != null)
            {
                RenderPoint(series, rc, _addedPoint, availableHeight, plotBottom, availableWidth, OxyColors.Red, 3.0, false, _isDragging, _draggedAxisIndex);
            }

            // 現在追加中の点を描画（まだ設定されていない軸がある場合は破線）
            if (_currentPoint != null)
            {
                bool allAxesSet = _currentPoint.All(v => !double.IsNaN(v));
                RenderPoint(series, rc, _currentPoint, availableHeight, plotBottom, availableWidth, OxyColors.Red, 3.0, !allAxesSet, false, -1);
            }
        }

        /// <summary>
        /// プロット点を描画します
        /// </summary>
        /// <param name="series">対象のシリーズ</param>
        /// <param name="rc">レンダリングコンテキスト</param>
        /// <param name="pointValues">各軸の値の配列</param>
        /// <param name="availableHeight">利用可能な高さ</param>
        /// <param name="plotBottom">プロットエリアの下端</param>
        /// <param name="availableWidth">利用可能な幅</param>
        /// <param name="color">色</param>
        /// <param name="thickness">太さ</param>
        /// <param name="useDashedLine">破線を使用するかどうか</param>
        /// <param name="isDragging">ドラッグ中かどうか</param>
        /// <param name="draggedAxisIndex">ドラッグ中の軸インデックス</param>
        private void RenderPoint(ParallelCoordinatesSeries series, IRenderContext rc, double[] pointValues, 
            double availableHeight, double plotBottom, double availableWidth, OxyColor color, double thickness, bool useDashedLine, bool isDragging, int draggedAxisIndex)
        {
            var screenPoints = new List<ScreenPoint>();

            // 各次元の値を取得してスクリーン座標に変換
            for (int dimIndex = 0; dimIndex < Math.Min(series.Dimensions.Count, pointValues.Length); dimIndex++)
            {
                var dimension = series.Dimensions[dimIndex];
                double value = pointValues[dimIndex];
                
                if (double.IsNaN(value))
                {
                    continue;
                }
                
                double normalizedValue = (value - dimension.Range[0]) / (dimension.Range[1] - dimension.Range[0]);
                
                double y = plotBottom - normalizedValue * availableHeight;
                double x = series.PlotModel.PlotArea.Left + series.HorizontalMargin + availableWidth * dimIndex / (series.Dimensions.Count - 1);

                screenPoints.Add(new ScreenPoint(x, y));
            }

            // 線分として描画
            if (screenPoints.Count > 1)
            {
                for (int i = 0; i < screenPoints.Count - 1; i++)
                {
                    if (useDashedLine)
                    {
                        // 破線で描画
                        DrawDashedLine(rc, screenPoints[i], screenPoints[i + 1], color, thickness);
                    }
                    else
                    {
                        // 実線で描画
                        rc.DrawLine(
                            new[] { screenPoints[i], screenPoints[i + 1] },
                            color,
                            thickness,
                            EdgeRenderingMode.Automatic
                        );
                    }
                }
            }

            // マーカーを描画
            for (int i = 0; i < screenPoints.Count; i++)
            {
                var screenPoint = screenPoints[i];
                bool isDraggedMarker = isDragging && i == draggedAxisIndex;
                
                // ドラッグ中のマーカーは大きく強調表示
                double markerSize = isDraggedMarker ? MarkerSize * 1.5 : MarkerSize;
                var markerColor = isDraggedMarker ? OxyColors.Orange : color;
                double strokeThickness = isDraggedMarker ? 2.0 : 1.0;
                
                rc.DrawMarker(
                    screenPoint,
                    MarkerType.Circle,
                    null,
                    markerSize,
                    markerColor,
                    markerColor,
                    strokeThickness,
                    EdgeRenderingMode.Automatic
                );

                // ドラッグ中のマーカーの値を表示
                if (isDraggedMarker && series.Dimensions != null && i < series.Dimensions.Count)
                {
                    var dimension = series.Dimensions[i];
                    double value = pointValues[i];
                    string valueText = value.ToString("F2"); // 小数点以下2桁で表示

                    // 値の表示位置（マーカーの右側に少しオフセット）
                    var textPosition = new ScreenPoint(screenPoint.X + markerSize + 5.0, screenPoint.Y);

                    // 背景を描画（読みやすくするため）
                    var textSize = rc.MeasureText(valueText, series.FontFamily ?? "Arial", series.AxisLabelFontSize, FontWeights.Bold);
                    var backgroundRect = new OxyRect(
                        textPosition.X - 3,
                        textPosition.Y - textSize.Height / 2 - 2,
                        textSize.Width + 6,
                        textSize.Height + 4
                    );
                    rc.DrawRectangle(
                        backgroundRect,
                        OxyColor.FromArgb(220, 255, 255, 255), // 半透明の白背景
                        OxyColors.DarkOrange,
                        1.5,
                        EdgeRenderingMode.Automatic
                    );

                    // 値をテキストで描画
                    rc.DrawText(
                        textPosition,
                        valueText,
                        OxyColors.DarkOrange,
                        fontFamily: series.FontFamily ?? "Arial",
                        fontSize: series.AxisLabelFontSize,
                        fontWeight: FontWeights.Bold,
                        rotation: 0,
                        horizontalAlignment: HorizontalAlignment.Left,
                        verticalAlignment: VerticalAlignment.Middle
                    );
                }
            }
        }

        /// <summary>
        /// 新しいプロット点を追加モード専用の変数に保存します（元のデータには追加しない、1つのみ）
        /// </summary>
        /// <param name="series">対象のシリーズ</param>
        /// <param name="pointValues">各軸の値の配列</param>
        private void AddNewPlotPoint(ParallelCoordinatesSeries series, double[] pointValues)
        {
            if (pointValues == null)
            {
                return;
            }

            // 追加された点のコピーを作成して保存（1つのみ、元のデータには追加しない）
            var pointCopy = new double[pointValues.Length];
            Array.Copy(pointValues, pointCopy, pointValues.Length);
            _addedPoint = pointCopy;

            // イベントを発生させる
            PointAdded?.Invoke(this, new PointAddedEventArgs(pointValues));
            
            // プロットを再描画
            series.PlotModel?.InvalidatePlot(false);
        }

        /// <summary>
        /// 指定した点に最も近い軸上のクリック位置を検出します
        /// </summary>
        /// <param name="series">対象のシリーズ</param>
        /// <param name="point">スクリーン座標の点</param>
        /// <returns>軸のインデックスと値のタプル（見つからない場合はnull）</returns>
        private (int axisIndex, double value)? FindNearestAxisClick(ParallelCoordinatesSeries series, ScreenPoint point)
        {
            if (series.Dimensions == null || series.Dimensions.Count == 0)
            {
                return null;
            }

            double availableHeight = series.PlotModel.PlotArea.Height - 2 * series.PlotAreaMargin;
            double plotBottom = series.PlotModel.PlotArea.Bottom - series.PlotAreaMargin;
            double availableWidth = series.PlotModel.PlotArea.Width - 2 * series.HorizontalMargin;

            double minDistance = double.MaxValue;
            int nearestAxisIndex = -1;
            double nearestValue = 0;

            for (int axisIndex = 0; axisIndex < series.Dimensions.Count; axisIndex++)
            {
                var dimension = series.Dimensions[axisIndex];
                double axisX = series.PlotModel.PlotArea.Left + series.HorizontalMargin + availableWidth * axisIndex / (series.Dimensions.Count - 1);
                
                // 軸のX座標からの距離をチェック
                double distanceToAxis = Math.Abs(point.X - axisX);
                
                if (distanceToAxis < series.MouseSensitivity && distanceToAxis < minDistance)
                {
                    // Y座標から値を逆算
                    double normalizedY = (plotBottom - point.Y) / availableHeight;
                    double value = dimension.Range[0] + normalizedY * (dimension.Range[1] - dimension.Range[0]);
                    
                    // 値が範囲内かチェック
                    if (value >= dimension.Range[0] && value <= dimension.Range[1])
                    {
                        minDistance = distanceToAxis;
                        nearestAxisIndex = axisIndex;
                        nearestValue = value;
                    }
                }
            }

            return nearestAxisIndex >= 0 ? (nearestAxisIndex, nearestValue) : null;
        }

        /// <summary>
        /// 破線を描画します
        /// </summary>
        private void DrawDashedLine(IRenderContext rc, ScreenPoint start, ScreenPoint end, OxyColor color, double thickness)
        {
            const double dashLength = 5.0;
            const double gapLength = 3.0;
            
            double dx = end.X - start.X;
            double dy = end.Y - start.Y;
            double length = Math.Sqrt(dx * dx + dy * dy);
            
            if (length < 1e-10)
            {
                return;
            }
            
            double unitX = dx / length;
            double unitY = dy / length;
            
            double currentLength = 0;
            bool isDrawing = true;
            
            while (currentLength < length)
            {
                double segmentLength = isDrawing ? dashLength : gapLength;
                double nextLength = Math.Min(currentLength + segmentLength, length);
                
                if (isDrawing)
                {
                    var segmentStart = new ScreenPoint(
                        start.X + currentLength * unitX,
                        start.Y + currentLength * unitY
                    );
                    var segmentEnd = new ScreenPoint(
                        start.X + nextLength * unitX,
                        start.Y + nextLength * unitY
                    );
                    
                    rc.DrawLine(
                        new[] { segmentStart, segmentEnd },
                        color,
                        thickness,
                        EdgeRenderingMode.Automatic
                    );
                }
                
                currentLength = nextLength;
                isDrawing = !isDrawing;
            }
        }

        /// <summary>
        /// 追加中の点と追加された点をクリアします
        /// </summary>
        public void ClearCurrentPoint()
        {
            _currentPoint = null;
            _addedPoint = null;
            _isDragging = false;
            _draggedAxisIndex = -1;
        }

        /// <summary>
        /// 現在追加中の点が存在するかどうか
        /// </summary>
        public bool HasCurrentPoint => _currentPoint != null && _currentPoint.Any(v => !double.IsNaN(v));

        /// <summary>
        /// 追加された点の数（0または1）
        /// </summary>
        public int AddedPointsCount => _addedPoint != null ? 1 : 0;

        /// <summary>
        /// ドラッグを終了します（マウスアップ時に呼び出す）
        /// </summary>
        public void EndDragging()
        {
            _isDragging = false;
            _draggedAxisIndex = -1;
        }

        /// <summary>
        /// クリックされたマーカーを検出します
        /// </summary>
        /// <param name="series">対象のシリーズ</param>
        /// <param name="point">クリックされたスクリーン座標</param>
        /// <param name="pointValues">プロット点の値の配列</param>
        /// <returns>クリックされたマーカーの軸インデックスと値のタプル（見つからない場合はnull）</returns>
        private (int axisIndex, double value)? FindClickedMarker(ParallelCoordinatesSeries series, ScreenPoint point, double[] pointValues)
        {
            if (pointValues == null || series.Dimensions == null || series.Dimensions.Count == 0)
            {
                return null;
            }

            double availableHeight = series.PlotModel.PlotArea.Height - 2 * series.PlotAreaMargin;
            double plotBottom = series.PlotModel.PlotArea.Bottom - series.PlotAreaMargin;
            double availableWidth = series.PlotModel.PlotArea.Width - 2 * series.HorizontalMargin;

            double minDistance = double.MaxValue;
            int nearestAxisIndex = -1;
            double nearestValue = 0;

            for (int dimIndex = 0; dimIndex < Math.Min(series.Dimensions.Count, pointValues.Length); dimIndex++)
            {
                double value = pointValues[dimIndex];
                if (double.IsNaN(value))
                {
                    continue;
                }

                var dimension = series.Dimensions[dimIndex];
                double normalizedValue = (value - dimension.Range[0]) / (dimension.Range[1] - dimension.Range[0]);
                
                double y = plotBottom - normalizedValue * availableHeight;
                double x = series.PlotModel.PlotArea.Left + series.HorizontalMargin + availableWidth * dimIndex / (series.Dimensions.Count - 1);

                var markerPoint = new ScreenPoint(x, y);
                double distance = Math.Sqrt(Math.Pow(point.X - markerPoint.X, 2) + Math.Pow(point.Y - markerPoint.Y, 2));
                
                // マーカーのサイズを考慮したクリック判定
                if (distance <= MarkerSize + MarkerClickTolerance && distance < minDistance)
                {
                    minDistance = distance;
                    nearestAxisIndex = dimIndex;
                    nearestValue = value;
                }
            }

            return nearestAxisIndex >= 0 ? (nearestAxisIndex, nearestValue) : null;
        }
    }
}

