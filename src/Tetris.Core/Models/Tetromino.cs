namespace Tetris.Core.Models;

/// <summary>
/// 表示当前正在棋盘中下落和操控的活动方块。
/// </summary>
public sealed class Tetromino
{
    /// <summary>
    /// 方块类型。
    /// </summary>
    public TetrominoType Type { get; }

    /// <summary>
    /// 当前旋转态（0..3，分别代表 0°、90°、180°、270°）。
    /// </summary>
    public int RotationState { get; private set; }

    /// <summary>
    /// 方块局部坐标系原点在棋盘中的位置。
    /// </summary>
    public GridPoint Origin { get; private set; }

    /// <summary>
    /// 创建一个活动方块实例。
    /// </summary>
    /// <param name="type">方块类型。</param>
    /// <param name="origin">初始原点坐标。</param>
    /// <param name="rotationState">初始旋转态。</param>
    public Tetromino(TetrominoType type, GridPoint origin, int rotationState = 0)
    {
        if (type == TetrominoType.None)
        {
            throw new ArgumentException("活动方块类型不能为 None。", nameof(type));
        }

        Type = type;
        Origin = origin;
        RotationState = ((rotationState % 4) + 4) % 4;
    }

    /// <summary>
    /// 使用指定棋盘列宽的默认顶部居中位置创建活动方块。
    /// </summary>
    public static Tetromino CreateAtSpawn(TetrominoType type, int boardColumns = GameConstants.BoardColumns) =>
        new(type, TetrominoDefinitions.GetSpawnOrigin(type, boardColumns), 0);

    /// <summary>
    /// 返回当前活动方块在棋盘上占据的四个绝对网格坐标。
    /// </summary>
    public IEnumerable<GridPoint> GetOccupiedCells()
    {
        var offsets = TetrominoDefinitions.GetOffsets(Type, RotationState);
        for (int i = 0; i < offsets.Count; i++)
        {
            yield return Origin + offsets[i];
        }
    }

    /// <summary>
    /// 按指定行列偏移量平移方块。
    /// </summary>
    public void Move(int deltaRow, int deltaColumn)
    {
        Origin = new GridPoint(Origin.Row + deltaRow, Origin.Column + deltaColumn);
    }

    /// <summary>
    /// 顺时针旋转 90°。
    /// </summary>
    public void RotateClockwise()
    {
        RotationState = (RotationState + 1) % 4;
    }

    /// <summary>
    /// 逆时针旋转 90°。
    /// </summary>
    public void RotateCounterClockwise()
    {
        RotationState = (RotationState + 3) % 4;
    }

    /// <summary>
    /// 创建当前活动方块的独立深拷贝副本。
    /// </summary>
    public Tetromino Clone() => new(Type, Origin, RotationState);
}
