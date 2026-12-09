namespace Tetris.Core.Models;

/// <summary>
/// 表示棋盘上的二维网格坐标（行、列均从 0 开始，行向下递增，列向右递增）。
/// </summary>
/// <param name="Row">行索引。</param>
/// <param name="Column">列索引。</param>
public readonly record struct GridPoint(int Row, int Column)
{
    /// <summary>
    /// 将两个网格坐标分量相加，常用于局部偏移量转换为棋盘绝对坐标。
    /// </summary>
    public static GridPoint operator +(GridPoint left, GridPoint right) =>
        new(left.Row + right.Row, left.Column + right.Column);
}
