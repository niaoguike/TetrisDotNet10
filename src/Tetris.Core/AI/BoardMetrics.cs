namespace Tetris.Core.AI;

/// <summary>
/// 表示对游戏棋盘状态提取的启发式特征指标，用于 AI 落点评估。
/// </summary>
/// <param name="AggregateHeight">所有列高度之和。</param>
/// <param name="MaxHeight">所有列中的最大高度。</param>
/// <param name="Holes">棋盘中的空洞总数（上方存在已锁定方块的空格数量）。</param>
/// <param name="Bumpiness">棋盘表面凹凸度（相邻两列高度差的绝对值之和）。</param>
/// <param name="CompleteLines">当前已填满、可被消除的完整行数。</param>
public readonly record struct BoardMetrics(
    int AggregateHeight,
    int MaxHeight,
    int Holes,
    int Bumpiness,
    int CompleteLines);
