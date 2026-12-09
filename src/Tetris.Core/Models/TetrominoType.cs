namespace Tetris.Core.Models;

/// <summary>
/// 棋盘单元格状态及七种经典俄罗斯方块类型枚举。
/// </summary>
public enum TetrominoType
{
    /// <summary>
    /// 空单元格（无方块占据）。
    /// </summary>
    None = 0,

    /// <summary>
    /// I 型长条方块。
    /// </summary>
    I = 1,

    /// <summary>
    /// O 型田字方块。
    /// </summary>
    O = 2,

    /// <summary>
    /// T 型方块。
    /// </summary>
    T = 3,

    /// <summary>
    /// S 型方块。
    /// </summary>
    S = 4,

    /// <summary>
    /// Z 型方块。
    /// </summary>
    Z = 5,

    /// <summary>
    /// J 型方块。
    /// </summary>
    J = 6,

    /// <summary>
    /// L 型方块。
    /// </summary>
    L = 7
}
