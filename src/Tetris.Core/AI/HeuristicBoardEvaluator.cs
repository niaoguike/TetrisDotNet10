using Tetris.Core.Models;

namespace Tetris.Core.AI;

/// <summary>
/// 基于棋盘高度、空洞数、凹凸度与可消行数的线性启发式评估器。
/// </summary>
public sealed class HeuristicBoardEvaluator : IBoardEvaluator
{
    private readonly HeuristicWeights _weights;

    /// <summary>
    /// 使用指定权重初始化启发式评估器；未提供时使用 <see cref="HeuristicWeights.Default"/>。
    /// </summary>
    public HeuristicBoardEvaluator(HeuristicWeights? weights = null)
    {
        _weights = weights ?? HeuristicWeights.Default;
    }

    /// <inheritdoc />
    public BoardMetrics Analyze(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        int rows = board.Rows;
        int columns = board.Columns;

        var columnHeights = new int[columns];
        int aggregateHeight = 0;
        int maxHeight = 0;
        int holes = 0;

        for (int col = 0; col < columns; col++)
        {
            bool seenBlock = false;
            int colHeight = 0;

            for (int row = 0; row < rows; row++)
            {
                if (!board.IsEmpty(row, col))
                {
                    if (!seenBlock)
                    {
                        seenBlock = true;
                        colHeight = rows - row;
                    }
                }
                else if (seenBlock)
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
        for (int col = 0; col < columns - 1; col++)
        {
            bumpiness += Math.Abs(columnHeights[col] - columnHeights[col + 1]);
        }

        int completeLines = 0;
        for (int row = 0; row < rows; row++)
        {
            bool full = true;
            for (int col = 0; col < columns; col++)
            {
                if (board.IsEmpty(row, col))
                {
                    full = false;
                    break;
                }
            }

            if (full)
            {
                completeLines++;
            }
        }

        return new BoardMetrics(
            AggregateHeight: aggregateHeight,
            MaxHeight: maxHeight,
            Holes: holes,
            Bumpiness: bumpiness,
            CompleteLines: completeLines);
    }

    /// <inheritdoc />
    public double Evaluate(Board board)
    {
        BoardMetrics metrics = Analyze(board);

        return _weights.AggregateHeightWeight * metrics.AggregateHeight
             + _weights.CompleteLinesWeight * metrics.CompleteLines
             + _weights.HolesWeight * metrics.Holes
             + _weights.BumpinessWeight * metrics.Bumpiness;
    }
}
