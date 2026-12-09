namespace Tetris.Core.Models;

/// <summary>
/// 表示俄罗斯方块游戏棋盘（默认 12 列 × 16 行），负责存储已锁定方块及执行边界、碰撞与消行操作。
/// </summary>
public sealed class Board
{
    private readonly TetrominoType[,] _cells;

    /// <summary>
    /// 棋盘总行数（默认 16）。
    /// </summary>
    public int Rows { get; }

    /// <summary>
    /// 棋盘总列数（默认 12）。
    /// </summary>
    public int Columns { get; }

    /// <summary>
    /// 初始化指定尺寸的空棋盘。
    /// </summary>
    /// <param name="rows">棋盘行数，必须大于 0。</param>
    /// <param name="columns">棋盘列数，必须大于 0。</param>
    public Board(int rows = GameConstants.BoardRows, int columns = GameConstants.BoardColumns)
    {
        if (rows <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rows), "棋盘行数必须大于 0。");
        }

        if (columns <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(columns), "棋盘列数必须大于 0。");
        }

        Rows = rows;
        Columns = columns;
        _cells = new TetrominoType[rows, columns];
    }

    /// <summary>
    /// 内部拷贝构造函数，用于高效深拷贝。
    /// </summary>
    private Board(int rows, int columns, TetrominoType[,] copiedCells)
    {
        Rows = rows;
        Columns = columns;
        _cells = copiedCells;
    }

    /// <summary>
    /// 判断指定坐标是否在棋盘合法边界内。
    /// </summary>
    public bool IsInside(int row, int column) =>
        row >= 0 && row < Rows && column >= 0 && column < Columns;

    /// <summary>
    /// 判断指定坐标是否合法且为空单元格。
    /// </summary>
    public bool IsEmpty(int row, int column) =>
        IsInside(row, column) && _cells[row, column] == TetrominoType.None;

    /// <summary>
    /// 读取指定位置的单元格类型。
    /// </summary>
    public TetrominoType GetCell(int row, int column)
    {
        ValidateBounds(row, column);
        return _cells[row, column];
    }

    /// <summary>
    /// 设置指定位置的单元格类型。
    /// </summary>
    public void SetCell(int row, int column, TetrominoType value)
    {
        ValidateBounds(row, column);
        _cells[row, column] = value;
    }

    /// <summary>
    /// 判断给定活动方块能否无碰撞地放置在当前棋盘中。
    /// </summary>
    public bool CanPlace(Tetromino piece)
    {
        ArgumentNullException.ThrowIfNull(piece);

        foreach (var cell in piece.GetOccupiedCells())
        {
            if (!IsEmpty(cell.Row, cell.Column))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// 将活动方块锁定写入棋盘。
    /// </summary>
    public void LockPiece(Tetromino piece)
    {
        ArgumentNullException.ThrowIfNull(piece);

        foreach (var cell in piece.GetOccupiedCells())
        {
            if (IsInside(cell.Row, cell.Column))
            {
                _cells[cell.Row, cell.Column] = piece.Type;
            }
        }
    }

    /// <summary>
    /// 检查并消除所有已填满的完整行，上方剩余行依次下移补位。
    /// </summary>
    /// <returns>本次消除的行数。</returns>
    public int ClearFullLines()
    {
        int clearedCount = 0;
        int writeRow = Rows - 1;

        for (int readRow = Rows - 1; readRow >= 0; readRow--)
        {
            if (IsRowFull(readRow))
            {
                clearedCount++;
            }
            else
            {
                if (writeRow != readRow)
                {
                    CopyRow(readRow, writeRow);
                }

                writeRow--;
            }
        }

        for (int row = writeRow; row >= 0; row--)
        {
            ClearRow(row);
        }

        return clearedCount;
    }

    /// <summary>
    /// 清空整个棋盘。
    /// </summary>
    public void Clear()
    {
        Array.Clear(_cells, 0, _cells.Length);
    }

    /// <summary>
    /// 创建当前棋盘的完全独立深拷贝，修改副本不会影响原棋盘。
    /// </summary>
    public Board Clone()
    {
        var copy = (TetrominoType[,])_cells.Clone();
        return new Board(Rows, Columns, copy);
    }

    private bool IsRowFull(int row)
    {
        for (int col = 0; col < Columns; col++)
        {
            if (_cells[row, col] == TetrominoType.None)
            {
                return false;
            }
        }

        return true;
    }

    private void CopyRow(int sourceRow, int targetRow)
    {
        for (int col = 0; col < Columns; col++)
        {
            _cells[targetRow, col] = _cells[sourceRow, col];
        }
    }

    private void ClearRow(int row)
    {
        for (int col = 0; col < Columns; col++)
        {
            _cells[row, col] = TetrominoType.None;
        }
    }

    private void ValidateBounds(int row, int column)
    {
        if (!IsInside(row, column))
        {
            throw new ArgumentOutOfRangeException(
                $"坐标 ({row}, {column}) 超出棋盘范围 ({Rows}x{Columns})。");
        }
    }
}
