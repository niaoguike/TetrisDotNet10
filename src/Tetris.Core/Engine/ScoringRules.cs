using Tetris.Core.Models;

namespace Tetris.Core.Engine;

/// <summary>
/// 俄罗斯方块计分、等级与下落加速规则计算器。
/// </summary>
public static class ScoringRules
{
    /// <summary>
    /// 1 级时的初始自然下落间隔（毫秒）。
    /// </summary>
    public const int BaseDropIntervalMs = 800;

    /// <summary>
    /// 每提升 1 个等级减少的下落间隔（毫秒）。
    /// </summary>
    public const int IntervalStepMs = 70;

    /// <summary>
    /// 最快自然下落间隔下限（毫秒），避免高等级下完全不可操控。
    /// </summary>
    public const int MinDropIntervalMs = 100;

    /// <summary>
    /// 计算单次消行得分：严格按照需求，一次消除 k 行得 100 × k 分。
    /// </summary>
    /// <param name="clearedLines">单次消除的行数 k。</param>
    public static int CalculateLineClearScore(int clearedLines)
    {
        if (clearedLines <= 0)
        {
            return 0;
        }

        return clearedLines * GameConstants.PointsPerClearedLine;
    }

    /// <summary>
    /// 根据累计消除总行数计算当前等级（每消除 10 行升 1 级，起始为 1 级）。
    /// </summary>
    /// <param name="totalLinesCleared">累计消除的总行数。</param>
    public static int CalculateLevel(int totalLinesCleared)
    {
        int safeLines = Math.Max(0, totalLinesCleared);
        return GameConstants.InitialLevel + (safeLines / GameConstants.LinesPerLevel);
    }

    /// <summary>
    /// 根据当前等级计算自动下落时间间隔（毫秒）。
    /// </summary>
    /// <param name="level">当前等级。</param>
    public static int CalculateDropIntervalMs(int level)
    {
        int safeLevel = Math.Max(GameConstants.InitialLevel, level);
        int rawInterval = BaseDropIntervalMs - ((safeLevel - 1) * IntervalStepMs);
        return Math.Max(MinDropIntervalMs, rawInterval);
    }
}
