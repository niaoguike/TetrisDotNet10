using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tetris.Core.Engine;
using Tetris.Core.Models;
using Tetris.Core.Persistence;
using Tetris.Wpf.Rendering;

namespace Tetris.Wpf;

/// <summary>
/// 俄罗斯方块 WPF 主窗口。
/// 仅负责渲染 <see cref="GameState"/>、响应用户输入与调用本地 XML 持久化，不包含核心游戏规则计算。
/// </summary>
public partial class MainWindow : Window
{
    private const int CellSize = 32;
    private const int PreviewCellSize = 26;

    private readonly GameEngine _engine;
    private readonly IHighScoreRepository _highScoreRepository;
    private readonly DispatcherTimer _dropTimer;

    private readonly Rectangle[,] _boardCells = new Rectangle[GameConstants.BoardRows, GameConstants.BoardColumns];
    private readonly Rectangle[,] _previewCells = new Rectangle[4, 4];

    private int _highScore;

    public MainWindow()
    {
        InitializeComponent();

        _highScoreRepository = new XmlHighScoreRepository();
        _engine = new GameEngine();
        _engine.StateChanged += OnEngineStateChanged;

        _dropTimer = new DispatcherTimer(DispatcherPriority.Render);
        _dropTimer.Tick += OnDropTimerTick;

        InitializeBoardVisuals();
        InitializePreviewVisuals();
        LoadInitialHighScore();

        SyncDropTimerInterval();
        RenderAll();
        _dropTimer.Start();
    }

    private void InitializeBoardVisuals()
    {
        BoardCanvas.Children.Clear();
        for (int row = 0; row < GameConstants.BoardRows; row++)
        {
            for (int col = 0; col < GameConstants.BoardColumns; col++)
            {
                var rect = new Rectangle
                {
                    Width = CellSize - 1,
                    Height = CellSize - 1,
                    RadiusX = 3,
                    RadiusY = 3,
                    StrokeThickness = 1,
                    Fill = TetrominoBrushPalette.EmptyCellFill,
                    Stroke = TetrominoBrushPalette.EmptyCellBorder
                };

                Canvas.SetLeft(rect, col * CellSize);
                Canvas.SetTop(rect, row * CellSize);
                BoardCanvas.Children.Add(rect);
                _boardCells[row, col] = rect;
            }
        }
    }

    private void InitializePreviewVisuals()
    {
        NextPieceCanvas.Children.Clear();
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                var rect = new Rectangle
                {
                    Width = PreviewCellSize - 2,
                    Height = PreviewCellSize - 2,
                    RadiusX = 3,
                    RadiusY = 3,
                    StrokeThickness = 1,
                    Fill = TetrominoBrushPalette.EmptyCellFill,
                    Stroke = TetrominoBrushPalette.EmptyCellBorder
                };

                Canvas.SetLeft(rect, col * PreviewCellSize + 1);
                Canvas.SetTop(rect, row * PreviewCellSize + 1);
                NextPieceCanvas.Children.Add(rect);
                _previewCells[row, col] = rect;
            }
        }
    }

    private void LoadInitialHighScore()
    {
        var loadResult = _highScoreRepository.Load();
        _highScore = loadResult.Record.Score;

        if (!string.IsNullOrWhiteSpace(loadResult.WarningMessage))
        {
            ShowWarning(loadResult.WarningMessage);
        }
    }

    private void OnDropTimerTick(object? sender, EventArgs e)
    {
        if (_engine.State.Status == GameStatus.Running)
        {
            _engine.Tick();
        }
    }

    private void OnEngineStateChanged()
    {
        if (_engine.State.Score > _highScore)
        {
            _highScore = _engine.State.Score;
            var saveResult = _highScoreRepository.Save(_highScore);
            if (!saveResult.Succeeded && !string.IsNullOrWhiteSpace(saveResult.WarningMessage))
            {
                ShowWarning(saveResult.WarningMessage);
            }
        }

        SyncDropTimerInterval();
        RenderAll();
    }

    private void SyncDropTimerInterval()
    {
        var targetInterval = TimeSpan.FromMilliseconds(_engine.State.DropIntervalMs);
        if (_dropTimer.Interval != targetInterval)
        {
            _dropTimer.Interval = targetInterval;
        }
    }

    private void RenderAll()
    {
        var state = _engine.State;

        // 1. 渲染 12×16 棋盘底板与已锁定方块
        for (int row = 0; row < state.Board.Rows; row++)
        {
            for (int col = 0; col < state.Board.Columns; col++)
            {
                var cellType = state.Board.GetCell(row, col);
                var rect = _boardCells[row, col];
                if (cellType == TetrominoType.None)
                {
                    rect.Fill = TetrominoBrushPalette.EmptyCellFill;
                    rect.Stroke = TetrominoBrushPalette.EmptyCellBorder;
                }
                else
                {
                    rect.Fill = TetrominoBrushPalette.GetFill(cellType);
                    rect.Stroke = TetrominoBrushPalette.PieceCellBorder;
                }
            }
        }

        // 2. 渲染落底幽灵投影与当前活动方块
        if (state.Status != GameStatus.GameOver)
        {
            var ghost = _engine.GetGhostPiece();
            foreach (var cell in ghost.GetOccupiedCells())
            {
                if (state.Board.IsInside(cell.Row, cell.Column))
                {
                    var rect = _boardCells[cell.Row, cell.Column];
                    rect.Fill = TetrominoBrushPalette.GhostCellFill;
                    rect.Stroke = TetrominoBrushPalette.GhostCellBorder;
                }
            }

            var pieceBrush = TetrominoBrushPalette.GetFill(state.CurrentPiece.Type);
            foreach (var cell in state.CurrentPiece.GetOccupiedCells())
            {
                if (state.Board.IsInside(cell.Row, cell.Column))
                {
                    var rect = _boardCells[cell.Row, cell.Column];
                    rect.Fill = pieceBrush;
                    rect.Stroke = TetrominoBrushPalette.PieceCellBorder;
                }
            }
        }

        // 3. 渲染下一个方块预览
        RenderNextPiece(state.NextPieceType);

        // 4. 更新十六进制分数、历史最高分、等级、消行数及状态遮罩
        ScoreHexText.Text = state.ScoreHex;
        HighScoreHexText.Text = GameState.FormatHexScore(_highScore);
        LevelText.Text = state.Level.ToString();
        LinesText.Text = state.LinesCleared.ToString();

        UpdateStatusOverlay(state);
    }

    private void RenderNextPiece(TetrominoType nextType)
    {
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
            {
                _previewCells[row, col].Fill = TetrominoBrushPalette.EmptyCellFill;
                _previewCells[row, col].Stroke = TetrominoBrushPalette.EmptyCellBorder;
            }
        }

        if (nextType == TetrominoType.None)
        {
            return;
        }

        var offsets = TetrominoDefinitions.GetOffsets(nextType, 0);
        var brush = TetrominoBrushPalette.GetFill(nextType);
        foreach (var point in offsets)
        {
            if (point.Row is >= 0 and < 4 && point.Column is >= 0 and < 4)
            {
                _previewCells[point.Row, point.Column].Fill = brush;
                _previewCells[point.Row, point.Column].Stroke = TetrominoBrushPalette.PieceCellBorder;
            }
        }
    }

    private void UpdateStatusOverlay(GameState state)
    {
        switch (state.Status)
        {
            case GameStatus.Running:
                OverlayPanel.Visibility = Visibility.Collapsed;
                PauseButton.Content = "暂停 (P)";
                StatusBadgeText.Text = "运行中 · 12×16";
                StatusBadgeText.Foreground = (Brush)new BrushConverter().ConvertFromString("#34D399")!;
                break;

            case GameStatus.Paused:
                OverlayPanel.Visibility = Visibility.Visible;
                OverlayTitleText.Text = "已暂停";
                OverlaySubtitleText.Text = "按 P 键继续对局";
                PauseButton.Content = "继续 (P)";
                StatusBadgeText.Text = "已暂停";
                StatusBadgeText.Foreground = (Brush)new BrushConverter().ConvertFromString("#FBBF24")!;
                break;

            case GameStatus.GameOver:
                OverlayPanel.Visibility = Visibility.Visible;
                OverlayTitleText.Text = "GAME OVER";
                OverlaySubtitleText.Text = $"最终得分：{state.ScoreHex}　按 R 重新开始";
                PauseButton.Content = "暂停 (P)";
                StatusBadgeText.Text = "对局结束";
                StatusBadgeText.Foreground = (Brush)new BrushConverter().ConvertFromString("#F87171")!;
                break;
        }
    }

    private void ShowWarning(string message)
    {
        WarningBannerText.Text = message;
        WarningBanner.Visibility = Visibility.Visible;
    }

    private void DismissWarningButton_Click(object sender, RoutedEventArgs e)
    {
        WarningBanner.Visibility = Visibility.Collapsed;
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e)
    {
        _engine.TogglePause();
    }

    private void RestartButton_Click(object sender, RoutedEventArgs e)
    {
        _engine.Restart();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Left or Key.A:
                _engine.MoveLeft();
                e.Handled = true;
                break;
            case Key.Right or Key.D:
                _engine.MoveRight();
                e.Handled = true;
                break;
            case Key.Down or Key.S:
                _engine.MoveDown();
                e.Handled = true;
                break;
            case Key.Up or Key.W:
                _engine.RotateClockwise();
                e.Handled = true;
                break;
            case Key.Space:
                _engine.HardDrop();
                e.Handled = true;
                break;
            case Key.P:
                _engine.TogglePause();
                e.Handled = true;
                break;
            case Key.R:
                _engine.Restart();
                e.Handled = true;
                break;
        }
    }

    private void Window_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        // 为后续输入状态机扩展预留
    }

    private void Window_Deactivated(object sender, EventArgs e)
    {
        // 窗口失焦处理占位
    }
}
