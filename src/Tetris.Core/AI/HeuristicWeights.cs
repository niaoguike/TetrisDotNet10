namespace Tetris.Core.AI;

/// <summary>
/// 启发式棋盘评估权重配置。
/// </summary>
/// <param name="AggregateHeightWeight">各列总高度权重（通常为负值，惩罚堆高）。</param>
/// <param name="CompleteLinesWeight">可消除行数权重（通常为正值，鼓励消行）。</param>
/// <param name="HolesWeight">空洞数量权重（通常为负值，惩罚制造空洞）。</param>
/// <param name="BumpinessWeight">表面凹凸度权重（通常为负值，鼓励平整堆叠）。</param>
public sealed record HeuristicWeights(
    double AggregateHeightWeight = -0.510066,
    double CompleteLinesWeight = 0.760666,
    double HolesWeight = -0.35663,
    double BumpinessWeight = -0.184483)
{
    /// <summary>
    /// 默认的启发式评估权重组合。
    /// </summary>
    public static HeuristicWeights Default { get; } = new();
}
