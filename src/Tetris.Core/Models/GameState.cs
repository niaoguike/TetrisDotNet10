namespace Tetris.Core.Models;

/// <summary>
/// 游戏核心状态容器，完全独立于界面层，支持无 UI 环境创建与深拷贝。
/// </summary>
public sealed class GameState
{
    /// <summary>
    /// 游戏棋盘（默认 12 列 × 16 行）。
    /// </summary>
    public Board Board { get; }

    /// <summary>
    /// 当前正在下落的方块；若对局结束前尚未生成可为空。
    /// </summary>
    public Tetromino CurrentPiece { get; internal set; }

    /// <summary>
    /// 下一个即将出现的方块类型（用于预览面板显示）。
    /// </summary>
    public TetrominoType NextPieceType { get; internal set; }

    /// <summary>
    /// 当前累计得分（十进制内部数值）。
    /// </summary>
    public int Score { get; internal set; }

    /// <summary>
    /// 当前分数的十六进制格式化表示（严格对齐作业“十六进制展示分数”要求，如 0x0、0x64）。
    /// </summary>
    public string ScoreHex => FormatHexScore(Score);

    /// <summary>
    /// 当前等级（从 1 开始，随消行数提升）。
    /// </summary>
    public int Level { get; internal set; }

    /// <summary>
    /// 累计消除的总行数。
    /// </summary>
    public int LinesCleared { get; internal set; }

    /// <summary>
    /// 当前等级对应的自动下落时间间隔（毫秒）。
    /// </summary>
    public int DropIntervalMs { get; internal set; }

    /// <summary>
    /// 当前对局运行状态。
    /// </summary>
    public GameStatus Status { get; internal set; }

    /// <summary>
    /// 创建一个独立的游戏状态实例（无需任何 UI 依赖）。
    /// </summary>
    public GameState(
        Board board,
        Tetromino currentPiece,
        TetrominoType nextPieceType,
        int score = 0,
        int level = GameConstants.InitialLevel,
        int linesCleared = 0,
        int dropIntervalMs = 800,
        GameStatus status = GameStatus.Running)
    {
        Board = board ?? throw new ArgumentNullException(nameof(board));
        CurrentPiece = currentPiece ?? throw new ArgumentNullException(nameof(currentPiece));
        NextPieceType = nextPieceType;
        Score = score;
        Level = level;
        LinesCleared = linesCleared;
        DropIntervalMs = dropIntervalMs;
        Status = status;
    }

    /// <summary>
    /// 创建当前游戏状态的完全独立深拷贝副本。
    /// 修改副本中的棋盘、当前方块或得分等字段，均不会影响原状态。
    /// </summary>
    public GameState Clone() =>
        new(
            Board.Clone(),
            CurrentPiece.Clone(),
            NextPieceType,
            Score,
            Level,
            LinesCleared,
            DropIntervalMs,
            Status);

    /// <summary>
    /// 将非负整数分数格式化为统一的十六进制文本。
    /// </summary>
    public static string FormatHexScore(int score)
    {
        int safeScore = Math.Max(0, score);
        return $"0x{safeScore:X}";
    }
}
