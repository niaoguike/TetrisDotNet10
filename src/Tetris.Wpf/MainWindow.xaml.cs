using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Tetris.Core.AI;
using Tetris.Core.Engine;
using Tetris.Core.Models;
using Tetris.Core.Persistence;
using Tetris.Core.Randomization;
using Tetris.Wpf.Rendering;

namespace Tetris.Wpf;

/// <summary>
/// 支持的三种游玩模式。
/// </summary>
public enum GamePlayMode
{
    /// <summary>
    /// 经典单人手动游玩模式。
    /// </summary>
    SinglePlayer,

    /// <summary>
    /// AI 观战演示模式（由 2 步前瞻搜索 AI 接管主棋盘）。
    /// </summary>
    AiSpectator,

    /// <summary>
    /// 人机对战模式（左棋盘玩家手动操控，右棋盘 AI 独立同步迎战，共享公平发块种子）。
    /// </summary>
    HumanVsAi
}

/// <summary>
/// 俄罗斯方块 WPF 主窗口。
/// 仅负责渲染 <see cref="GameState"/>、响应用户输入、调度 AI 步进及调用本地 XML 持久化。
/// </summary>
public partial class MainWindow : Window
{
    private const int CellSize = 32;
    private const int PreviewCellSize = 24;

    // 针对快速连按与同时按键的节流阈值（毫秒）
    private const long MoveThrottleMs = 30;
    private const long RotateThrottleMs = 45;
    private const long HardDropThrottleMs = 80;

    // AI 观战与人机对战的步进节拍（毫秒）
    private const int AiSpectatorStepMs = 55;
    private const int AiBattleStepMs = 135;

    private static readonly Brush RunningBadgeBrush = CreateFrozenBrush("#34D399");
    private static readonly Brush PausedBadgeBrush = CreateFrozenBrush("#FBBF24");
    private static readonly Brush GameOverBadgeBrush = CreateFrozenBrush("#F87171");
    private static readonly Brush ActiveModeBrush = CreateFrozenBrush("#2563EB");
    private static readonly Brush InactiveModeBrush = CreateFrozenBrush("#334155");

    private readonly GameEngine _engine;
    private readonly GameEngine _aiOpponentEngine;
    private readonly LookaheadAiPlayer _aiPlayer = new();
    private readonly IHighScoreRepository _highScoreRepository;

    private readonly DispatcherTimer _dropTimer;
    private readonly DispatcherTimer _aiTimer;

    private readonly Rectangle[,] _boardCells = new Rectangle[GameConstants.BoardRows, GameConstants.BoardColumns];
    private readonly Rectangle[,] _aiBoardCells = new Rectangle[GameConstants.BoardRows, GameConstants.BoardColumns];
    private readonly Rectangle[,] _previewCells = new Rectangle[4, 4];

    private readonly HashSet<Key> _pressedKeys = [];
    private readonly Stopwatch _inputClock = Stopwatch.StartNew();
    private long _lastMoveTimestampMs = -1000;
    private long _lastRotateTimestampMs = -1000;
    private long _lastHardDropTimestampMs = -1000;
    private bool _isProcessingInput;

    private GamePlayMode _currentMode = GamePlayMode.SinglePlayer;
    private AiPlacement? _plannedAiPlacement;
    private int _highScore;

    public MainWindow()
    {
        InitializeComponent();

        _highScoreRepository = new XmlHighScoreRepository();
        _engine = new GameEngine();
        _aiOpponentEngine = new GameEngine();

        _engine.StateChanged += OnPrimaryEngineStateChanged;
        _aiOpponentEngine.StateChanged += OnAiOpponentStateChanged;

        _dropTimer = new DispatcherTimer(DispatcherPriority.Render);
        _dropTimer.Tick += OnDropTimerTick;

        _aiTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(AiSpectatorStepMs)
        };
        _aiTimer.Tick += OnAiTimerTick;

        InitializeBoardVisuals(BoardCanvas, _boardCells);
        InitializeBoardVisuals(AiBoardCanvas, _aiBoardCells);
        InitializePreviewVisuals();
        LoadInitialHighScore();

        SwitchMode(GamePlayMode.SinglePlayer);
        _dropTimer.Start();
    }

    private static void InitializeBoardVisuals(Canvas canvas, Rectangle[,] cellMatrix)
    {
        canvas.Children.Clear();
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
                canvas.Children.Add(rect);
                cellMatrix[row, col] = rect;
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

    private void SwitchMode(GamePlayMode mode)
    {
        _currentMode = mode;
        _plannedAiPlacement = null;
        _pressedKeys.Clear();

        ModeSingleButton.Background = mode == GamePlayMode.SinglePlayer ? ActiveModeBrush : InactiveModeBrush;
        ModeSpectatorButton.Background = mode == GamePlayMode.AiSpectator ? ActiveModeBrush : InactiveModeBrush;
        ModeVsAiButton.Background = mode == GamePlayMode.HumanVsAi ? ActiveModeBrush : InactiveModeBrush;

        bool isBattle = mode == GamePlayMode.HumanVsAi;
        AiBoardSection.Visibility = isBattle ? Visibility.Visible : Visibility.Collapsed;

        // 切换为双棋盘人机对战时适当加宽窗口以获得最佳观感
        if (isBattle && WindowState == WindowState.Normal && Width < 1160)
        {
            Width = 1180;
        }
        else if (!isBattle && WindowState == WindowState.Normal && Width > 960)
        {
            Width = 820;
        }

        MainBoardTitleText.Text = mode switch
        {
            GamePlayMode.SinglePlayer => "主棋盘 (12×16)",
            GamePlayMode.AiSpectator => "AI 观战演示 (12×16)",
            GamePlayMode.HumanVsAi => "玩家棋盘 (12×16)",
            _ => "主棋盘 (12×16)"
        };

        MainBoardSubInfoText.Text = mode switch
        {
            GamePlayMode.SinglePlayer => "手动控制",
            GamePlayMode.AiSpectator => "2-Ply 前瞻自动操控",
            GamePlayMode.HumanVsAi => "公平同种子对决",
            _ => string.Empty
        };

        RestartCurrentMode();
    }

    private void RestartCurrentMode()
    {
        _plannedAiPlacement = null;
        _pressedKeys.Clear();

        if (_currentMode == GamePlayMode.HumanVsAi)
        {
            // 人机对战使用相同随机种子，保证玩家与 AI 获得的 7-Bag 方块序列完全一致
            int sharedSeed = Random.Shared.Next();
            _engine.Restart(new SevenBagPieceGenerator(sharedSeed));
            _aiOpponentEngine.Restart(new SevenBagPieceGenerator(sharedSeed));
            _aiTimer.Interval = TimeSpan.FromMilliseconds(AiBattleStepMs);
            _aiTimer.Start();
        }
        else if (_currentMode == GamePlayMode.AiSpectator)
        {
            _engine.Restart();
            _aiTimer.Interval = TimeSpan.FromMilliseconds(AiSpectatorStepMs);
            _aiTimer.Start();
        }
        else
        {
            _aiTimer.Stop();
            _engine.Restart();
        }

        SyncDropTimerInterval();
        RenderAll();
    }

    private void OnDropTimerTick(object? sender, EventArgs e)
    {
        if (_engine.State.Status == GameStatus.Running)
        {
            _engine.Tick();
        }
    }

    private void OnAiTimerTick(object? sender, EventArgs e)
    {
        if (_currentMode == GamePlayMode.SinglePlayer)
        {
            return;
        }

        // 确定当前由 AI 驱动的目标引擎
        GameEngine targetEngine = _currentMode == GamePlayMode.AiSpectator ? _engine : _aiOpponentEngine;

        // 若主对局处于暂停或结束状态，AI 同步停止推进
        if (_engine.State.Status != GameStatus.Running || targetEngine.State.Status != GameStatus.Running)
        {
            return;
        }

        _plannedAiPlacement ??= _aiPlayer.FindBestPlacement(targetEngine.State, enableTwoPlyLookahead: true);
        if (_plannedAiPlacement is null)
        {
            return;
        }

        bool finishedPiece = _aiPlayer.ExecuteSingleStepTowardsTarget(targetEngine, _plannedAiPlacement.Value);
        if (finishedPiece)
        {
            _plannedAiPlacement = null;
        }
    }

    private void OnPrimaryEngineStateChanged()
    {
        // 仅人类玩家（单人模式或人机对战玩家侧）的成绩计入 XML 历史最高分，避免 AI 刷榜覆盖玩家纪录
        if (_currentMode != GamePlayMode.AiSpectator && _engine.State.Score > _highScore)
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

    private void OnAiOpponentStateChanged()
    {
        if (_currentMode == GamePlayMode.HumanVsAi)
        {
            RenderAiOpponent();
        }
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
        RenderBoard(_engine, _boardCells);
        RenderNextPiece(state.NextPieceType);

        ScoreHexText.Text = state.ScoreHex;
        HighScoreHexText.Text = GameState.FormatHexScore(_highScore);
        LevelText.Text = state.Level.ToString();
        LinesText.Text = state.LinesCleared.ToString();

        UpdateStatusOverlay(state);

        if (_currentMode == GamePlayMode.HumanVsAi)
        {
            RenderAiOpponent();
        }
    }

    private void RenderAiOpponent()
    {
        var aiState = _aiOpponentEngine.State;
        RenderBoard(_aiOpponentEngine, _aiBoardCells);
        AiScoreSummaryText.Text = $"HEX: {aiState.ScoreHex} | 级: {aiState.Level} | 行: {aiState.LinesCleared}";

        if (aiState.Status == GameStatus.GameOver)
        {
            AiOverlayPanel.Visibility = Visibility.Visible;
            AiOverlayTitleText.Text = "AI 已结束";
            AiOverlaySubtitleText.Text = $"AI 最终得分：{aiState.ScoreHex}";
        }
        else if (_engine.State.Status == GameStatus.Paused)
        {
            AiOverlayPanel.Visibility = Visibility.Visible;
            AiOverlayTitleText.Text = "已暂停";
            AiOverlaySubtitleText.Text = "等待玩家继续";
        }
        else
        {
            AiOverlayPanel.Visibility = Visibility.Collapsed;
        }
    }

    private static void RenderBoard(GameEngine engine, Rectangle[,] cellMatrix)
    {
        var state = engine.State;

        for (int row = 0; row < state.Board.Rows; row++)
        {
            for (int col = 0; col < state.Board.Columns; col++)
            {
                var cellType = state.Board.GetCell(row, col);
                var rect = cellMatrix[row, col];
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

        if (state.Status == GameStatus.GameOver)
        {
            return;
        }

        var ghost = engine.GetGhostPiece();
        foreach (var cell in ghost.GetOccupiedCells())
        {
            if (state.Board.IsInside(cell.Row, cell.Column))
            {
                var rect = cellMatrix[cell.Row, cell.Column];
                rect.Fill = TetrominoBrushPalette.GhostCellFill;
                rect.Stroke = TetrominoBrushPalette.GhostCellBorder;
            }
        }

        var pieceBrush = TetrominoBrushPalette.GetFill(state.CurrentPiece.Type);
        foreach (var cell in state.CurrentPiece.GetOccupiedCells())
        {
            if (state.Board.IsInside(cell.Row, cell.Column))
            {
                var rect = cellMatrix[cell.Row, cell.Column];
                rect.Fill = pieceBrush;
                rect.Stroke = TetrominoBrushPalette.PieceCellBorder;
            }
        }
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
                StatusBadgeText.Text = _currentMode switch
                {
                    GamePlayMode.AiSpectator => "AI 观战中",
                    GamePlayMode.HumanVsAi => "人机对战中",
                    _ => "运行中 · 12×16"
                };
                StatusBadgeText.Foreground = RunningBadgeBrush;
                break;

            case GameStatus.Paused:
                OverlayPanel.Visibility = Visibility.Visible;
                OverlayTitleText.Text = "已暂停";
                OverlaySubtitleText.Text = "按 P 键继续对局";
                PauseButton.Content = "继续 (P)";
                StatusBadgeText.Text = "已暂停";
                StatusBadgeText.Foreground = PausedBadgeBrush;
                break;

            case GameStatus.GameOver:
                OverlayPanel.Visibility = Visibility.Visible;
                OverlayTitleText.Text = _currentMode == GamePlayMode.HumanVsAi ? "对决结束" : "GAME OVER";
                OverlaySubtitleText.Text = _currentMode == GamePlayMode.HumanVsAi
                    ? $"玩家：{state.ScoreHex}  vs  AI：{_aiOpponentEngine.State.ScoreHex}\n按 R 重新开始对决"
                    : $"最终得分：{state.ScoreHex}　按 R 重新开始";
                PauseButton.Content = "暂停 (P)";
                StatusBadgeText.Text = "对局结束";
                StatusBadgeText.Foreground = GameOverBadgeBrush;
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

    private void ModeSingleButton_Click(object sender, RoutedEventArgs e) => SwitchMode(GamePlayMode.SinglePlayer);

    private void ModeSpectatorButton_Click(object sender, RoutedEventArgs e) => SwitchMode(GamePlayMode.AiSpectator);

    private void ModeVsAiButton_Click(object sender, RoutedEventArgs e) => SwitchMode(GamePlayMode.HumanVsAi);

    private void PauseButton_Click(object sender, RoutedEventArgs e) => TogglePauseAll();

    private void RestartButton_Click(object sender, RoutedEventArgs e) => RestartCurrentMode();

    private void TogglePauseAll()
    {
        _engine.TogglePause();
        if (_currentMode == GamePlayMode.HumanVsAi)
        {
            if (_engine.State.Status == GameStatus.Paused)
            {
                _aiOpponentEngine.Pause();
            }
            else if (_engine.State.Status == GameStatus.Running)
            {
                _aiOpponentEngine.Resume();
            }
            RenderAiOpponent();
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_isProcessingInput)
        {
            e.Handled = true;
            return;
        }

        _isProcessingInput = true;
        try
        {
            // 兼容中文输入法（IME）开启时的物理按键识别，防止 WASD 失灵
            Key key = e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
            _pressedKeys.Add(key);

            // 暂停与重开在所有模式下均响应
            if (key == Key.P)
            {
                if (!e.IsRepeat)
                {
                    TogglePauseAll();
                }
                e.Handled = true;
                return;
            }

            if (key == Key.R)
            {
                if (!e.IsRepeat)
                {
                    RestartCurrentMode();
                }
                e.Handled = true;
                return;
            }

            // AI 观战模式下屏蔽玩家方向与落子操作，避免干扰 AI 规划
            if (_currentMode == GamePlayMode.AiSpectator)
            {
                return;
            }

            long nowMs = _inputClock.ElapsedMilliseconds;
            bool leftHeld = _pressedKeys.Contains(Key.Left) || _pressedKeys.Contains(Key.A);
            bool rightHeld = _pressedKeys.Contains(Key.Right) || _pressedKeys.Contains(Key.D);

            switch (key)
            {
                case Key.Left or Key.A:
                    if (!rightHeld && (nowMs - _lastMoveTimestampMs >= MoveThrottleMs))
                    {
                        _engine.MoveLeft();
                        _lastMoveTimestampMs = nowMs;
                    }
                    e.Handled = true;
                    break;

                case Key.Right or Key.D:
                    if (!leftHeld && (nowMs - _lastMoveTimestampMs >= MoveThrottleMs))
                    {
                        _engine.MoveRight();
                        _lastMoveTimestampMs = nowMs;
                    }
                    e.Handled = true;
                    break;

                case Key.Down or Key.S:
                    if (nowMs - _lastMoveTimestampMs >= MoveThrottleMs)
                    {
                        _engine.MoveDown();
                        _lastMoveTimestampMs = nowMs;
                    }
                    e.Handled = true;
                    break;

                case Key.Up or Key.W:
                    if (!e.IsRepeat && (nowMs - _lastRotateTimestampMs >= RotateThrottleMs))
                    {
                        _engine.RotateClockwise();
                        _lastRotateTimestampMs = nowMs;
                    }
                    e.Handled = true;
                    break;

                case Key.Space:
                    if (!e.IsRepeat && (nowMs - _lastHardDropTimestampMs >= HardDropThrottleMs))
                    {
                        _engine.HardDrop();
                        _lastHardDropTimestampMs = nowMs;
                    }
                    e.Handled = true;
                    break;

                default:
                    break;
            }
        }
        finally
        {
            _isProcessingInput = false;
        }
    }

    private void Window_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        Key key = e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key;
        _pressedKeys.Remove(key);
    }

    private void Window_Deactivated(object sender, EventArgs e)
    {
        _pressedKeys.Clear();
    }

    private static SolidColorBrush CreateFrozenBrush(string hexColor)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hexColor)!;
        brush.Freeze();
        return brush;
    }
}
