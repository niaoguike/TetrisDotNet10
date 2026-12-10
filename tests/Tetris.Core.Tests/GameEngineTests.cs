using Tetris.Core.Engine;
using Tetris.Core.Models;
using Tetris.Core.Randomization;

namespace Tetris.Core.Tests;

/// <summary>
/// GameEngine 核心玩法、旋转踢墙、100*k 计分、等级加速与状态深拷贝单元测试。
/// </summary>
public sealed class GameEngineTests
{
    [Fact]
    public void MoveLeftAndRight_ShouldStopAtBoardWalls()
    {
        var engine = new GameEngine(new FixedSequencePieceGenerator(TetrominoType.O));

        // 持续左移直到贴墙
        int moves = 0;
        while (engine.MoveLeft())
        {
            moves++;
            Assert.True(moves <= 12);
        }

        // O 型方块在最左侧应占据第 0、1 列
        int minCol = engine.State.CurrentPiece.GetOccupiedCells().Min(c => c.Column);
        Assert.Equal(0, minCol);
        Assert.False(engine.MoveLeft());

        // 持续右移直到贴右墙
        while (engine.MoveRight())
        {
        }

        int maxCol = engine.State.CurrentPiece.GetOccupiedCells().Max(c => c.Column);
        Assert.Equal(GameConstants.BoardColumns - 1, maxCol);
        Assert.False(engine.MoveRight());
    }

    [Fact]
    public void RotateClockwise_NearRightWall_ShouldApplyWallKick()
    {
        var engine = new GameEngine(new FixedSequencePieceGenerator(TetrominoType.I));

        // I 型方块下移 2 格后竖直旋转并推到最右墙
        engine.MoveDown();
        engine.MoveDown();
        Assert.True(engine.RotateClockwise()); // 变为竖条（90°）

        while (engine.MoveRight())
        {
        }

        // 紧贴右墙时再次顺时针旋转为横条（180°），依靠踢墙机制应向左微调并成功旋转
        bool rotated = engine.RotateClockwise();
        Assert.True(rotated);
        Assert.Equal(2, engine.State.CurrentPiece.RotationState);
        Assert.All(engine.State.CurrentPiece.GetOccupiedCells(), cell =>
            Assert.True(engine.State.Board.IsInside(cell.Row, cell.Column)));
    }

    [Theory]
    [InlineData(1, 100, "0x64")]
    [InlineData(2, 200, "0xC8")]
    [InlineData(3, 300, "0x12C")]
    [InlineData(4, 400, "0x190")]
    public void HardDrop_LineClearScoring_ShouldMatch100TimesKAndHexFormat(
        int linesToClear,
        int expectedScore,
        string expectedHex)
    {
        var engine = new GameEngine(new FixedSequencePieceGenerator(TetrominoType.I));

        // 预留第 6 列为空，填满底部 linesToClear 行的其余 11 列
        for (int offset = 0; offset < linesToClear; offset++)
        {
            int row = GameConstants.BoardRows - 1 - offset;
            for (int col = 0; col < GameConstants.BoardColumns; col++)
            {
                if (col != 6)
                {
                    engine.State.Board.SetCell(row, col, TetrominoType.J);
                }
            }
        }

        // 下移 1 格并旋转为竖条（90° 状态下局部列为 2，默认出生列为 4 -> 绝对列正好为 6）
        Assert.True(engine.MoveDown());
        Assert.True(engine.RotateClockwise());

        var (_, cleared) = engine.HardDrop();

        Assert.Equal(linesToClear, cleared);
        Assert.Equal(expectedScore, engine.State.Score);
        Assert.Equal(expectedHex, engine.State.ScoreHex);
    }

    [Fact]
    public void Clearing10Lines_ShouldIncreaseLevelAndSpeedUpDropInterval()
    {
        var engine = new GameEngine(new FixedSequencePieceGenerator(TetrominoType.I));
        int initialInterval = engine.State.DropIntervalMs;

        // 通过连续 3 次 4 行消除（共 12 行）触发升至第 2 级
        for (int round = 0; round < 3; round++)
        {
            for (int row = GameConstants.BoardRows - 4; row < GameConstants.BoardRows; row++)
            {
                for (int col = 0; col < GameConstants.BoardColumns; col++)
                {
                    if (col != 6)
                    {
                        engine.State.Board.SetCell(row, col, TetrominoType.T);
                    }
                }
            }

            engine.MoveDown();
            engine.RotateClockwise();
            engine.HardDrop();
        }

        Assert.Equal(12, engine.State.LinesCleared);
        Assert.Equal(1200, engine.State.Score);
        Assert.Equal("0x4B0", engine.State.ScoreHex);
        Assert.Equal(2, engine.State.Level);
        Assert.True(engine.State.DropIntervalMs < initialInterval);
    }

    [Fact]
    public void PauseAndResume_ShouldBlockActionsWhilePaused()
    {
        var engine = new GameEngine(new FixedSequencePieceGenerator(TetrominoType.T));
        var originBefore = engine.State.CurrentPiece.Origin;

        engine.Pause();
        Assert.Equal(GameStatus.Paused, engine.State.Status);
        Assert.False(engine.MoveLeft());
        Assert.False(engine.RotateClockwise());
        Assert.Equal(0, engine.Tick());
        Assert.Equal(originBefore, engine.State.CurrentPiece.Origin);

        engine.Resume();
        Assert.Equal(GameStatus.Running, engine.State.Status);
        Assert.True(engine.MoveLeft());
    }

    [Fact]
    public void SpawnCollision_ShouldTriggerGameOver()
    {
        var engine = new GameEngine(new FixedSequencePieceGenerator(TetrominoType.O));

        // 连续硬降 O 型方块直到堆满顶部触发 GameOver
        int safetySteps = 0;
        while (engine.State.Status == GameStatus.Running && safetySteps < 20)
        {
            engine.HardDrop();
            safetySteps++;
        }

        Assert.Equal(GameStatus.GameOver, engine.State.Status);
    }

    [Fact]
    public void EngineAndStateClone_ShouldBeCompletelyIsolatedFromOriginal()
    {
        var original = new GameEngine(new SevenBagPieceGenerator(seed: 2026));
        var cloned = original.Clone();

        // 在副本上执行硬降，原引擎状态不应受任何影响
        int scoreBefore = original.State.Score;
        var originBefore = original.State.CurrentPiece.Origin;
        var nextBefore = original.State.NextPieceType;

        cloned.MoveLeft();
        cloned.HardDrop();

        Assert.Equal(scoreBefore, original.State.Score);
        Assert.Equal(originBefore, original.State.CurrentPiece.Origin);
        Assert.Equal(nextBefore, original.State.NextPieceType);
        Assert.Equal(TetrominoType.None, original.State.Board.GetCell(GameConstants.BoardRows - 1, 4));
    }

    [Fact]
    public void SevenBagGenerator_Every7Pieces_ShouldContainAll7DistinctTypes()
    {
        var generator = new SevenBagPieceGenerator(seed: 12345);
        var cloned = generator.Clone();

        var firstBag = new List<TetrominoType>();
        var clonedBag = new List<TetrominoType>();

        for (int i = 0; i < 7; i++)
        {
            firstBag.Add(generator.Next());
            clonedBag.Add(cloned.Next());
        }

        Assert.Equal(7, firstBag.Distinct().Count());
        Assert.Equal(firstBag, clonedBag);
    }
}
