using System.Diagnostics;
using Tetris.Core.AI;
using Tetris.Core.Engine;
using Tetris.Core.Models;
using Tetris.Core.Randomization;
using Xunit.Abstractions;

namespace Tetris.Core.Tests;

/// <summary>
/// AI 启发式特征提取、2 步前瞻搜索正确性及量化性能基准测试。
/// </summary>
public sealed class AiPlayerTests
{
    private readonly ITestOutputHelper _output;

    public AiPlayerTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void Evaluator_ShouldCorrectlyMeasureHeightHolesAndBumpiness()
    {
        var board = new Board();

        // 第 0 列高度 2（无空洞）
        board.SetCell(15, 0, TetrominoType.J);
        board.SetCell(14, 0, TetrominoType.J);

        // 第 1 列高度 3，且第 14、15 行均为空 -> 产生 2 个空洞
        board.SetCell(13, 1, TetrominoType.T);

        // 第 2 列高度 1（无空洞）
        board.SetCell(15, 2, TetrominoType.L);

        var features = BoardHeuristicEvaluator.ExtractFeatures(board);

        Assert.Equal(6, features.AggregateHeight); // 2 + 3 + 1
        Assert.Equal(3, features.MaxHeight);
        Assert.Equal(2, features.Holes);
        // 相邻差：|2-3| + |3-1| + |1-0| = 1 + 2 + 1 = 4
        Assert.Equal(4, features.Bumpiness);
    }

    [Fact]
    public void FindBestPlacement_ShouldNotMutateOriginalGameState()
    {
        var engine = new GameEngine(new SevenBagPieceGenerator(seed: 42));
        var ai = new LookaheadAiPlayer();

        var originBefore = engine.State.CurrentPiece.Origin;
        int rotationBefore = engine.State.CurrentPiece.RotationState;
        int scoreBefore = engine.State.Score;

        var placement = ai.FindBestPlacement(engine.State, enableTwoPlyLookahead: true);

        Assert.NotNull(placement);
        Assert.Equal(originBefore, engine.State.CurrentPiece.Origin);
        Assert.Equal(rotationBefore, engine.State.CurrentPiece.RotationState);
        Assert.Equal(scoreBefore, engine.State.Score);
        Assert.Equal(TetrominoType.None, engine.State.Board.GetCell(15, 0));
    }

    [Fact]
    public void AiPlayer_ShouldPreferImmediateLineClearMove()
    {
        var engine = new GameEngine(new FixedSequencePieceGenerator(TetrominoType.I, TetrominoType.O));

        // 底部 4 行仅留第 0 列为空，I 型方块竖直落入第 0 列即可一次消除 4 行（400 分 / 0x190）
        for (int row = GameConstants.BoardRows - 4; row < GameConstants.BoardRows; row++)
        {
            for (int col = 1; col < GameConstants.BoardColumns; col++)
            {
                engine.State.Board.SetCell(row, col, TetrominoType.J);
            }
        }

        var ai = new LookaheadAiPlayer();
        bool executed = ai.TryExecuteBestMove(engine, enableTwoPlyLookahead: true);

        Assert.True(executed);
        Assert.Equal(4, engine.State.LinesCleared);
        Assert.Equal(400, engine.State.Score);
        Assert.Equal("0x190", engine.State.ScoreHex);
    }

    [Fact]
    public void Benchmark_SingleTickLatencyAndTwoPlyAiPerformance()
    {
        // 1. 量化指标一：核心引擎单帧 Tick 平均耗时（10,000 次迭代）
        const int tickIterations = 10_000;
        var tickEngine = new GameEngine(new SevenBagPieceGenerator(seed: 777));
        var tickSw = Stopwatch.StartNew();
        for (int i = 0; i < tickIterations; i++)
        {
            if (tickEngine.State.Status != GameStatus.Running)
            {
                tickEngine.Restart(new SevenBagPieceGenerator(seed: 777 + i));
            }

            tickEngine.Tick();
        }
        tickSw.Stop();
        double avgTickMicroseconds = (tickSw.Elapsed.TotalMilliseconds * 1000.0) / tickIterations;

        // 2. 量化指标二：2-Ply 前瞻 AI 多局平均得分、平均消行数与单次决策耗时
        const int gamesCount = 5;
        const int maxPiecesPerGame = 180;
        var ai = new LookaheadAiPlayer(beamWidth: 6);

        int totalScore = 0;
        int totalLines = 0;
        int bestScore = 0;
        int totalDecisions = 0;
        double totalDecisionMs = 0;

        for (int g = 0; g < gamesCount; g++)
        {
            var engine = new GameEngine(new SevenBagPieceGenerator(seed: 2026 + g));
            for (int pieceIdx = 0; pieceIdx < maxPiecesPerGame && engine.State.Status == GameStatus.Running; pieceIdx++)
            {
                var sw = Stopwatch.StartNew();
                bool ok = ai.TryExecuteBestMove(engine, enableTwoPlyLookahead: true);
                sw.Stop();

                if (!ok)
                {
                    break;
                }

                totalDecisions++;
                totalDecisionMs += sw.Elapsed.TotalMilliseconds;
            }

            totalScore += engine.State.Score;
            totalLines += engine.State.LinesCleared;
            if (engine.State.Score > bestScore)
            {
                bestScore = engine.State.Score;
            }
        }

        double avgScore = (double)totalScore / gamesCount;
        double avgLines = (double)totalLines / gamesCount;
        double avgDecisionMs = totalDecisionMs / Math.Max(1, totalDecisions);

        _output.WriteLine($"[量化基准] 单帧 Tick 平均耗时 ({tickIterations} 次): {avgTickMicroseconds:F3} us");
        _output.WriteLine($"[量化基准] 2-Ply AI ({gamesCount} 局, 每局上限 {maxPiecesPerGame} 块): 平均得分 = {avgScore:F1} ({GameState.FormatHexScore((int)avgScore)}), 平均消行 = {avgLines:F1}, 最高分 = {bestScore} ({GameState.FormatHexScore(bestScore)}), 单次决策平均耗时 = {avgDecisionMs:F3} ms");

        // 合理性断言：核心 Tick 应远快于 1 ms，AI 应稳定消除多行且单次决策快于 50 ms
        Assert.True(avgTickMicroseconds < 1000.0);
        Assert.True(avgLines >= 20.0, $"期望 2-Ply AI 平均至少消除 20 行，实际 {avgLines:F1} 行。");
        Assert.True(avgDecisionMs < 50.0, $"期望单次 AI 决策耗时小于 50 ms，实际 {avgDecisionMs:F3} ms。");
    }
}
