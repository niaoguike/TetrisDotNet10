using Tetris.Core.AI;
using Tetris.Core.Models;

namespace Tetris.Core.Tests;

public class BoardEvaluatorTests
{
    private readonly HeuristicBoardEvaluator _evaluator = new();

    [Fact]
    public void Analyze_EmptyBoard_ReturnsAllZeroMetrics()
    {
        var board = new Board();

        BoardMetrics metrics = _evaluator.Analyze(board);

        Assert.Equal(0, metrics.AggregateHeight);
        Assert.Equal(0, metrics.MaxHeight);
        Assert.Equal(0, metrics.Holes);
        Assert.Equal(0, metrics.Bumpiness);
        Assert.Equal(0, metrics.CompleteLines);
        Assert.Equal(0.0, _evaluator.Evaluate(board));
    }

    [Fact]
    public void Analyze_ComputesHeightsAndBumpinessCorrectly()
    {
        var board = new Board(rows: 6, columns: 4);
        // Column 0: height 3 (rows 3,4,5)
        board.SetCell(3, 0, TetrominoType.I);
        board.SetCell(4, 0, TetrominoType.I);
        board.SetCell(5, 0, TetrominoType.I);
        // Column 1: height 1 (row 5)
        board.SetCell(5, 1, TetrominoType.O);
        // Column 2: height 2 (rows 4,5)
        board.SetCell(4, 2, TetrominoType.T);
        board.SetCell(5, 2, TetrominoType.T);
        // Column 3: height 0

        BoardMetrics metrics = _evaluator.Analyze(board);

        Assert.Equal(6, metrics.AggregateHeight); // 3 + 1 + 2 + 0
        Assert.Equal(3, metrics.MaxHeight);
        Assert.Equal(0, metrics.Holes);
        Assert.Equal(5, metrics.Bumpiness); // |3-1| + |1-2| + |2-0| = 2 + 1 + 2
        Assert.Equal(0, metrics.CompleteLines);
    }

    [Fact]
    public void Analyze_CountsHolesBelowOccupiedCells()
    {
        var board = new Board(rows: 6, columns: 3);
        // Column 0: block at row 2, empty at rows 3,4, block at row 5 -> 2 holes
        board.SetCell(2, 0, TetrominoType.L);
        board.SetCell(5, 0, TetrominoType.L);
        // Column 1: block at row 4, empty at row 5 -> 1 hole
        board.SetCell(4, 1, TetrominoType.J);

        BoardMetrics metrics = _evaluator.Analyze(board);

        Assert.Equal(3, metrics.Holes);
        Assert.Equal(6, metrics.AggregateHeight); // 4 + 2 + 0
    }

    [Fact]
    public void Analyze_CountsCompleteLines()
    {
        var board = new Board(rows: 4, columns: 4);
        for (int col = 0; col < 4; col++)
        {
            board.SetCell(2, col, TetrominoType.I);
            board.SetCell(3, col, TetrominoType.I);
        }

        BoardMetrics metrics = _evaluator.Analyze(board);

        Assert.Equal(2, metrics.CompleteLines);
        Assert.Equal(8, metrics.AggregateHeight);
        Assert.Equal(0, metrics.Bumpiness);
    }

    [Fact]
    public void Evaluate_PrefersFlatCleanBoardOverHoleyBumpyBoard()
    {
        var cleanBoard = new Board(rows: 6, columns: 4);
        for (int col = 0; col < 4; col++)
        {
            cleanBoard.SetCell(5, col, TetrominoType.O);
        }

        var holeyBoard = new Board(rows: 6, columns: 4);
        holeyBoard.SetCell(2, 0, TetrominoType.T);
        holeyBoard.SetCell(4, 1, TetrominoType.T);
        holeyBoard.SetCell(5, 2, TetrominoType.T);

        double cleanScore = _evaluator.Evaluate(cleanBoard);
        double holeyScore = _evaluator.Evaluate(holeyBoard);

        Assert.True(cleanScore > holeyScore);
    }

    [Fact]
    public void Analyze_NullBoard_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _evaluator.Analyze(null!));
    }
}
