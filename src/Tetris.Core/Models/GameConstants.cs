namespace Tetris.Core.Models;

/// <summary>
/// 俄罗斯方块核心规则与棋盘尺寸常量定义。
/// 严格遵循作业需求：12 列 × 16 行，一次消除 k 行得 100 × k 分。
/// </summary>
public static class GameConstants
{
    /// <summary>
    /// 棋盘列数（宽度）。
    /// </summary>
    public const int BoardColumns = 12;

    /// <summary>
    /// 棋盘行数（高度）。
    /// </summary>
    public const int BoardRows = 16;

    /// <summary>
    /// 单次消行每行对应的基础分值（一次消除 k 行得 100 × k 分）。
    /// </summary>
    public const int PointsPerClearedLine = 100;

    /// <summary>
    /// 每累计消除多少行提升 1 个等级。
    /// </summary>
    public const int LinesPerLevel = 10;

    /// <summary>
    /// 初始等级。
    /// </summary>
    public const int InitialLevel = 1;
}
