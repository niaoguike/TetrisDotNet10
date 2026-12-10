using Tetris.Core.Models;

namespace Tetris.Core.Tests;

/// <summary>
/// 12×16 棋盘模型、碰撞检测、消行与深拷贝单元测试。
/// </summary>
public sealed class BoardTests
{
    [Fact]
    public void DefaultBoard_ShouldBe12ColumnsBy16Rows()
    {
        var board = new Board();

        Assert.Equal(12, board.Columns);
        Assert.Equal(16, board.Rows);
        Assert.True(board.IsEmpty(0, 0));
        Assert.True(board.IsEmpty(15, 11));
        Assert.False(board.IsInside(16, 0));
        Assert.False(board.IsInside(0, 12));
    }

    [Fact]
    public void CanPlace_ShouldDetectBoundaryAndOccupiedCellCollisions()
    {
        var board = new Board();

        // 越过左边界的 O 型方块（O 型局部列占 1、2，原点列为 -2 时绝对列为 -1、0）
        var outLeft = new Tetromino(TetrominoType.O, new GridPoint(0, -2));
        Assert.False(board.CanPlace(outLeft));

        // 越过底边界
        var outBottom = new Tetromino(TetrominoType.O, new GridPoint(15, 4));
        Assert.False(board.CanPlace(outBottom));

        // 合法位置
        var valid = new Tetromino(TetrominoType.O, new GridPoint(5, 4));
        Assert.True(board.CanPlace(valid));

        // 占据目标单元格后应发生重叠碰撞
        board.SetCell(5, 5, TetrominoType.T);
        Assert.False(board.CanPlace(valid));
    }

    [Fact]
    public void ClearFullLines_ShouldRemoveFilledRowsAndCollapseRowsAbove()
    {
        var board = new Board();

        // 填满第 14 行和第 15 行（共 2 行）
        for (int col = 0; col < board.Columns; col++)
        {
            board.SetCell(14, col, TetrominoType.I);
            board.SetCell(15, col, TetrominoType.J);
        }

        // 在第 13 行放置一个标记方块，验证消行后它准确下移 2 行到达第 15 行
        board.SetCell(13, 3, TetrominoType.T);

        int cleared = board.ClearFullLines();

        Assert.Equal(2, cleared);
        Assert.Equal(TetrominoType.T, board.GetCell(15, 3));
        Assert.Equal(TetrominoType.None, board.GetCell(13, 3));
        Assert.Equal(TetrominoType.None, board.GetCell(14, 0));
    }

    [Fact]
    public void Clone_ShouldCreateIndependentDeepCopy()
    {
        var original = new Board();
        original.SetCell(10, 5, TetrominoType.L);

        var copy = original.Clone();
        copy.SetCell(10, 5, TetrominoType.None);
        copy.SetCell(2, 2, TetrominoType.Z);

        Assert.Equal(TetrominoType.L, original.GetCell(10, 5));
        Assert.Equal(TetrominoType.None, original.GetCell(2, 2));
    }
}
