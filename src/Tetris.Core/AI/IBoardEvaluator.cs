using Tetris.Core.Models;

namespace Tetris.Core.AI;

/// <summary>
/// 棋盘评估器接口，负责提取棋盘特征并计算启发式评分。
/// </summary>
public interface IBoardEvaluator
{
    /// <summary>
    /// 提取给定棋盘的各项结构特征指标。
    /// </summary>
    BoardMetrics Analyze(Board board);

    /// <summary>
    /// 对给定棋盘状态进行启发式评分，分值越高表示局面越优。
    /// </summary>
    double Evaluate(Board board);
}
