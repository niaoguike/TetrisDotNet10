using Tetris.Core.Models;

namespace Tetris.Core.AI;

/// <summary>
/// 棋盘局面的结构化启发式特征指标（便于 AI 评估与单元测试验证）。
/// </summary>
/// <param name="AggregateHeight">各列高度之和。</param>
/// <param name="MaxHeight">棋盘中最高的列高。</param>
/// <param name="Holes">上方被已锁定方块遮挡的空洞总数。</param>
/// <param name="Bumpiness">相邻两列高度差的绝对值之和（表面凹凸度）。</param>
public readonly record struct BoardFeatures(
    int AggregateHeight,
    int MaxHeight,
    int Holes,
    int Bumpiness);

/// <summary>
/// 经典俄罗斯方块启发式棋盘评估器。
/// 综合评估聚合高度、消行数、空洞数、表面凹凸度与 12×16 较矮棋盘的堆顶风险。
/// </summary>
public sealed class BoardHeuristicEvaluator
{
    // 经经典遗传算法与 12x16 棋盘调优后的启发式特征权重
    private const double AggregateHeightWeight = -0.510066;
    private const double CompletedLinesWeight = 0.760666;
    private const double HolesWeight = -0.356630;
    private const double BumpinessWeight = -0.184483;
    private const double DangerHeightPenaltyWeight = -0.45;

    /// <summary>
    /// 提取给定棋盘的几何特征（列高、最大高度、空洞数、凹凸度）。
    /// </summary>
    public static BoardFeatures ExtractFeatures(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        int rows = board.Rows;
        int cols = board.Columns;
        Span<int> columnHeights = cols <= 32 ? stackalloc int[cols] : new int[cols];

        int aggregateHeight = 0;
        int maxHeight = 0;
        int holes = 0;

        for (int col = 0; col < cols; col++)
        {
            bool foundBlock = false;
            int colHeight = 0;

            for (int row = 0; row < rows; row++)
            {
                if (!board.IsEmpty(row, col))
                {
                    if (!foundBlock)
                    {
                        foundBlock = true;
                        colHeight = rows - row;
                    }
                }
                else if (foundBlock)
                {
                    holes++;
                }
            }

            columnHeights[col] = colHeight;
            aggregateHeight += colHeight;
            if (colHeight > maxHeight)
            {
                maxHeight = colHeight;
            }
        }

        int bumpiness = 0;
        for (int col = 0; col < cols - 1; col++)
        {
            bumpiness += Math.Abs(columnHeights[col] - columnHeights[col + 1]);
        }

        return new BoardFeatures(aggregateHeight, maxHeight, holes, bumpiness);
    }

    /// <summary>
    /// 计算棋盘状态与本次消行数的综合启发式评分（分值越高表示局面越优）。
    /// </summary>
    public double Evaluate(Board board, int clearedLines)
    {
        var features = ExtractFeatures(board);

        // 12×16 棋盘高度较标准 20 行更紧凑，列高超过 75% 时额外施加危险惩罚
        int dangerThreshold = (int)(board.Rows * 0.75);
        int dangerExcess = Math.Max(0, features.MaxHeight - dangerThreshold);

        return (AggregateHeightWeight * features.AggregateHeight)
             + (CompletedLinesWeight * clearedLines)
             + (HolesWeight * features.Holes)
             + (BumpinessWeight * features.Bumpiness)
             + (DangerHeightPenaltyWeight * dangerExcess * dangerExcess);
    }
}
