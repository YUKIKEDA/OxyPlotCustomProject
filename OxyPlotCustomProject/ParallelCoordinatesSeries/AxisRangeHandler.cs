using OxyPlot;

namespace OxyPlotCustomProject.ParallelCoordinatesSeries
{
    /// <summary>
    /// 軸の表示範囲を調整するハンドラー（ハンドルをドラッグして上下限値を設定）
    /// </summary>
    public class AxisRangeHandler : IParallelCoordinatesInteractionHandler
    {
        private bool _isEnabled = true;
        private bool _isDragging = false;
        private int _draggedAxisIndex = -1;
        private bool _isDraggingMin = false; // true: 最小値ハンドル, false: 最大値ハンドル
        private const double HandleSize = 12.0;
        private const double HandleClickTolerance = 15.0;
        private const double BrushWidth = 10.0; // 選択ブラシの幅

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
                        _isDragging = false;
                        _draggedAxisIndex = -1;
                    }
                }
            }
        }

        /// <summary>
        /// ハンドルの色
        /// </summary>
        public OxyColor HandleColor { get; set; } = OxyColors.Magenta;

        /// <summary>
        /// 選択ブラシの色
        /// </summary>
        public OxyColor BrushColor { get; set; } = OxyColor.FromArgb(100, 255, 0, 255); // 半透明のマゼンタ

        /// <summary>
        /// 範囲外の線の透明度
        /// </summary>
        public double OutOfRangeLineOpacity { get; set; } = 0.1;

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

            // ハンドルがクリックされたかチェック
            var clickedHandle = FindClickedHandle(series, point);
            if (clickedHandle.HasValue)
            {
                var (axisIndex, isMin) = clickedHandle.Value;
                _isDragging = true;
                _draggedAxisIndex = axisIndex;
                _isDraggingMin = isMin;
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
            if (!IsEnabled || !_isDragging || _draggedAxisIndex < 0 || series.Dimensions == null || series.Dimensions.Count == 0)
            {
                return false;
            }

            if (_draggedAxisIndex >= series.Dimensions.Count)
            {
                return false;
            }

            var dimension = series.Dimensions[_draggedAxisIndex];
            double availableHeight = series.PlotModel.PlotArea.Height - 2 * series.PlotAreaMargin;
            double plotBottom = series.PlotModel.PlotArea.Bottom - series.PlotAreaMargin;

            // Y座標から値を逆算
            double normalizedY = (plotBottom - point.Y) / availableHeight;
            double value = dimension.Range[0] + normalizedY * (dimension.Range[1] - dimension.Range[0]);

            // 値を範囲内にクランプ
            value = Math.Max(dimension.Range[0], Math.Min(dimension.Range[1], value));

            // 表示範囲を更新
            if (_isDraggingMin)
            {
                // 最小値ハンドル：最大値より小さくする必要がある
                dimension.DisplayRangeMin = Math.Min(value, dimension.DisplayRangeMax - (dimension.Range[1] - dimension.Range[0]) * 0.01);
            }
            else
            {
                // 最大値ハンドル：最小値より大きくする必要がある
                dimension.DisplayRangeMax = Math.Max(value, dimension.DisplayRangeMin + (dimension.Range[1] - dimension.Range[0]) * 0.01);
            }

            series.PlotModel?.InvalidatePlot(false);
            return true;
        }

        /// <summary>
        /// 追加の描画処理を行います（ハンドルと選択ブラシを描画）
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
            double plotTop = series.PlotModel.PlotArea.Top + series.PlotAreaMargin;
            double availableWidth = series.PlotModel.PlotArea.Width - 2 * series.HorizontalMargin;

            for (int axisIndex = 0; axisIndex < series.Dimensions.Count; axisIndex++)
            {
                var dimension = series.Dimensions[axisIndex];
                double axisX = series.PlotModel.PlotArea.Left + series.HorizontalMargin + availableWidth * axisIndex / (series.Dimensions.Count - 1);

                // 表示範囲を正規化してY座標を計算
                double normalizedMin = (dimension.DisplayRangeMin - dimension.Range[0]) / (dimension.Range[1] - dimension.Range[0]);
                double normalizedMax = (dimension.DisplayRangeMax - dimension.Range[0]) / (dimension.Range[1] - dimension.Range[0]);
                double yMin = plotBottom - normalizedMin * availableHeight;
                double yMax = plotBottom - normalizedMax * availableHeight;

                // 選択ブラシを描画（表示範囲内の領域）
                double brushTop = Math.Min(yMin, yMax);
                double brushBottom = Math.Max(yMin, yMax);
                double brushHeight = brushBottom - brushTop;

                if (brushHeight > 0)
                {
                    var brushRect = new OxyRect(
                        axisX - BrushWidth / 2,
                        brushTop,
                        BrushWidth,
                        brushHeight
                    );
                    rc.DrawRectangle(
                        brushRect,
                        BrushColor,
                        OxyColors.Transparent,
                        0,
                        EdgeRenderingMode.Automatic
                    );
                }

                // 最小値ハンドルを描画
                bool isDraggingMin = _isDragging && _draggedAxisIndex == axisIndex && _isDraggingMin;
                RenderHandle(rc, new ScreenPoint(axisX, yMin), isDraggingMin, true);

                // 最大値ハンドルを描画
                bool isDraggingMax = _isDragging && _draggedAxisIndex == axisIndex && !_isDraggingMin;
                RenderHandle(rc, new ScreenPoint(axisX, yMax), isDraggingMax, false);
            }
        }

        /// <summary>
        /// ハンドルを描画します
        /// </summary>
        /// <param name="rc">レンダリングコンテキスト</param>
        /// <param name="position">ハンドルの位置</param>
        /// <param name="isDragging">ドラッグ中かどうか</param>
        /// <param name="isMin">最小値ハンドルかどうか</param>
        private void RenderHandle(IRenderContext rc, ScreenPoint position, bool isDragging, bool isMin)
        {
            double size = isDragging ? HandleSize * 1.5 : HandleSize;
            var color = isDragging ? OxyColors.Orange : HandleColor;

            // ハンドルを矩形として描画（横方向に長い）
            var handleRect = new OxyRect(
                position.X - size / 2,
                position.Y - size / 2,
                size,
                size
            );

            rc.DrawRectangle(
                handleRect,
                color,
                OxyColors.White,
                2.0,
                EdgeRenderingMode.Automatic
            );

            // 中央に線を描画（視認性向上のため）
            rc.DrawLine(
                new[]
                {
                    new ScreenPoint(position.X - size / 2, position.Y),
                    new ScreenPoint(position.X + size / 2, position.Y)
                },
                OxyColors.White,
                1.5,
                EdgeRenderingMode.Automatic
            );
        }

        /// <summary>
        /// クリックされたハンドルを検出します
        /// </summary>
        /// <param name="series">対象のシリーズ</param>
        /// <param name="point">クリックされたスクリーン座標</param>
        /// <returns>クリックされたハンドルの軸インデックスと最小値ハンドルかどうかのタプル（見つからない場合はnull）</returns>
        private (int axisIndex, bool isMin)? FindClickedHandle(ParallelCoordinatesSeries series, ScreenPoint point)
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
            bool nearestIsMin = false;

            for (int axisIndex = 0; axisIndex < series.Dimensions.Count; axisIndex++)
            {
                var dimension = series.Dimensions[axisIndex];
                double axisX = series.PlotModel.PlotArea.Left + series.HorizontalMargin + availableWidth * axisIndex / (series.Dimensions.Count - 1);

                // X座標が軸に近いかチェック
                double distanceToAxis = Math.Abs(point.X - axisX);
                if (distanceToAxis > HandleClickTolerance)
                {
                    continue;
                }

                // 表示範囲を正規化してY座標を計算
                double normalizedMin = (dimension.DisplayRangeMin - dimension.Range[0]) / (dimension.Range[1] - dimension.Range[0]);
                double normalizedMax = (dimension.DisplayRangeMax - dimension.Range[0]) / (dimension.Range[1] - dimension.Range[0]);
                double yMin = plotBottom - normalizedMin * availableHeight;
                double yMax = plotBottom - normalizedMax * availableHeight;

                // 最小値ハンドルとの距離をチェック
                double distanceToMin = Math.Sqrt(Math.Pow(point.X - axisX, 2) + Math.Pow(point.Y - yMin, 2));
                if (distanceToMin <= HandleSize / 2 + HandleClickTolerance && distanceToMin < minDistance)
                {
                    minDistance = distanceToMin;
                    nearestAxisIndex = axisIndex;
                    nearestIsMin = true;
                }

                // 最大値ハンドルとの距離をチェック
                double distanceToMax = Math.Sqrt(Math.Pow(point.X - axisX, 2) + Math.Pow(point.Y - yMax, 2));
                if (distanceToMax <= HandleSize / 2 + HandleClickTolerance && distanceToMax < minDistance)
                {
                    minDistance = distanceToMax;
                    nearestAxisIndex = axisIndex;
                    nearestIsMin = false;
                }
            }

            return nearestAxisIndex >= 0 ? (nearestAxisIndex, nearestIsMin) : null;
        }

        /// <summary>
        /// ドラッグを終了します（マウスアップ時に呼び出す）
        /// </summary>
        public void EndDragging()
        {
            _isDragging = false;
            _draggedAxisIndex = -1;
        }
    }
}

