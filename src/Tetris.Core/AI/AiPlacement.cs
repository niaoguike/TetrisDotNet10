namespace Tetris.Core.AI;

/// <summary>
/// AI 对当前方块规划的目标落点方案。
/// </summary>
/// <param name="TargetRotation">目标旋转态（0..3）。</param>
/// <param name="TargetOriginColumn">目标原点列索引。</param>
/// <param name="Score">该落点（含前瞻搜索）对应的综合评估分值。</param>
/// <param name="ImmediateLinesCleared">当前方块落下后直接消除的行数。</param>
public readonly record struct AiPlacement(
    int TargetRotation,
    int TargetOriginColumn,
    double Score,
    int ImmediateLinesCleared);

/// <summary>
/// AI 逐步操控游戏引擎的原子动作枚举（用于 UI 观战演示时的平滑动画播放）。
/// </summary>
public enum AiAction
{
    RotateClockwise,
    MoveLeft,
    MoveRight,
    HardDrop
}
