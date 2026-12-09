namespace Tetris.Core.Models;

/// <summary>
/// 七种经典方块的四态顺时针旋转坐标偏移表。
/// </summary>
public static class TetrominoDefinitions
{
    /// <summary>
    /// 所有可参与游戏生成的七种有效方块类型。
    /// </summary>
    public static readonly TetrominoType[] AllTypes =
    [
        TetrominoType.I,
        TetrominoType.O,
        TetrominoType.T,
        TetrominoType.S,
        TetrominoType.Z,
        TetrominoType.J,
        TetrominoType.L
    ];

    /// <summary>
    /// 各类型方块在四个顺时针旋转态（0: 0°, 1: 90°, 2: 180°, 3: 270°）下的相对偏移坐标。
    /// </summary>
    private static readonly Dictionary<TetrominoType, GridPoint[][]> ShapeTable = new()
    {
        [TetrominoType.I] =
        [
            [new(1, 0), new(1, 1), new(1, 2), new(1, 3)],
            [new(0, 2), new(1, 2), new(2, 2), new(3, 2)],
            [new(2, 0), new(2, 1), new(2, 2), new(2, 3)],
            [new(0, 1), new(1, 1), new(2, 1), new(3, 1)]
        ],
        [TetrominoType.O] =
        [
            [new(0, 1), new(0, 2), new(1, 1), new(1, 2)],
            [new(0, 1), new(0, 2), new(1, 1), new(1, 2)],
            [new(0, 1), new(0, 2), new(1, 1), new(1, 2)],
            [new(0, 1), new(0, 2), new(1, 1), new(1, 2)]
        ],
        [TetrominoType.T] =
        [
            [new(0, 1), new(1, 0), new(1, 1), new(1, 2)],
            [new(0, 1), new(1, 1), new(1, 2), new(2, 1)],
            [new(1, 0), new(1, 1), new(1, 2), new(2, 1)],
            [new(0, 1), new(1, 0), new(1, 1), new(2, 1)]
        ],
        [TetrominoType.S] =
        [
            [new(0, 1), new(0, 2), new(1, 0), new(1, 1)],
            [new(0, 1), new(1, 1), new(1, 2), new(2, 2)],
            [new(1, 1), new(1, 2), new(2, 0), new(2, 1)],
            [new(0, 0), new(1, 0), new(1, 1), new(2, 1)]
        ],
        [TetrominoType.Z] =
        [
            [new(0, 0), new(0, 1), new(1, 1), new(1, 2)],
            [new(0, 2), new(1, 1), new(1, 2), new(2, 1)],
            [new(1, 0), new(1, 1), new(2, 1), new(2, 2)],
            [new(0, 1), new(1, 0), new(1, 1), new(2, 0)]
        ],
        [TetrominoType.J] =
        [
            [new(0, 0), new(1, 0), new(1, 1), new(1, 2)],
            [new(0, 1), new(0, 2), new(1, 1), new(2, 1)],
            [new(1, 0), new(1, 1), new(1, 2), new(2, 2)],
            [new(0, 1), new(1, 1), new(2, 0), new(2, 1)]
        ],
        [TetrominoType.L] =
        [
            [new(0, 2), new(1, 0), new(1, 1), new(1, 2)],
            [new(0, 1), new(1, 1), new(2, 1), new(2, 2)],
            [new(1, 0), new(1, 1), new(1, 2), new(2, 0)],
            [new(0, 0), new(0, 1), new(1, 1), new(2, 1)]
        ]
    };

    /// <summary>
    /// 获取指定方块在特定旋转态下的相对单元格坐标列表。
    /// </summary>
    /// <param name="type">方块类型（不可为 <see cref="TetrominoType.None"/>）。</param>
    /// <param name="rotationState">旋转态索引，自动规范化到 [0, 3]。</param>
    public static IReadOnlyList<GridPoint> GetOffsets(TetrominoType type, int rotationState)
    {
        if (!ShapeTable.TryGetValue(type, out var rotations))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "无效的方块类型。");
        }

        int normalizedRotation = ((rotationState % 4) + 4) % 4;
        return rotations[normalizedRotation];
    }

    /// <summary>
    /// 计算方块在指定列宽棋盘顶部的默认生成原点（水平居中，顶部紧贴第 0 行）。
    /// </summary>
    /// <param name="type">方块类型。</param>
    /// <param name="boardColumns">棋盘列数。</param>
    public static GridPoint GetSpawnOrigin(TetrominoType type, int boardColumns = GameConstants.BoardColumns)
    {
        // I 型方块在 0° 状态占第 1 行，因此原点行设为 -1，使其视觉上紧贴棋盘最顶行（第 0 行）生成
        int spawnRow = type == TetrominoType.I ? -1 : 0;
        int spawnColumn = (boardColumns - 4) / 2;
        return new GridPoint(spawnRow, spawnColumn);
    }
}
