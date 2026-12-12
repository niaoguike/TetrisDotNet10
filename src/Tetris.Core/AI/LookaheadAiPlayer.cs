using Tetris.Core.Engine;
using Tetris.Core.Models;

namespace Tetris.Core.AI;

/// <summary>
/// 基于启发式评估与 2 步前瞻搜索（当前块 + Next 块）的俄罗斯方块 AI 自动玩家。
/// 全部推演均基于 <see cref="Board.Clone"/> 独立副本完成，对原对局状态零副作用。
/// </summary>
public sealed class LookaheadAiPlayer
{
    private readonly BoardHeuristicEvaluator _evaluator;
    private readonly int _beamWidth;

    /// <summary>
    /// 初始化前瞻搜索 AI 玩家。
    /// </summary>
    /// <param name="evaluator">棋盘启发式评估器；为空时使用默认评估器。</param>
    /// <param name="beamWidth">2 步前瞻搜索时保留的第 1 步最优候选数（集束宽度，默认 6）。</param>
    public LookaheadAiPlayer(BoardHeuristicEvaluator? evaluator = null, int beamWidth = 6)
    {
        _evaluator = evaluator ?? new BoardHeuristicEvaluator();
        _beamWidth = Math.Max(1, beamWidth);
    }

    /// <summary>
    /// 为当前游戏状态搜索最优落点方案。
    /// </summary>
    /// <param name="state">当前游戏状态（不会被修改）。</param>
    /// <param name="enableTwoPlyLookahead">是否开启结合 Next 方块的 2 步前瞻搜索。</param>
    /// <returns>找到的最佳落点；若无合法落点则返回 null。</returns>
    public AiPlacement? FindBestPlacement(GameState state, bool enableTwoPlyLookahead = true)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.Status != GameStatus.Running)
        {
            return null;
        }

        var firstStepCandidates = EnumeratePlacements(state.Board, state.CurrentPiece.Type);
        if (firstStepCandidates.Count == 0)
        {
            return null;
        }

        // 若关闭 2 步前瞻或无下一块信息，直接返回 1 步最优解
        if (!enableTwoPlyLookahead || state.NextPieceType == TetrominoType.None)
        {
            var best1Ply = firstStepCandidates[0];
            for (int i = 1; i < firstStepCandidates.Count; i++)
            {
                if (firstStepCandidates[i].ImmediateScore > best1Ply.ImmediateScore)
                {
                    best1Ply = firstStepCandidates[i];
                }
            }

            return new AiPlacement(
                best1Ply.Rotation,
                best1Ply.OriginColumn,
                best1Ply.ImmediateScore,
                best1Ply.ClearedLines);
        }

        // 按 1 步评估分降序排序并截取前 _beamWidth 个高潜候选，兼顾 2 步棋力与毫秒级响应速度
        firstStepCandidates.Sort((a, b) => b.ImmediateScore.CompareTo(a.ImmediateScore));
        int expandCount = Math.Min(_beamWidth, firstStepCandidates.Count);

        AiPlacement? globalBest = null;
        for (int i = 0; i < expandCount; i++)
        {
            var step1 = firstStepCandidates[i];
            double bestSecondStepScore = EvaluateBestNextScore(step1.ResultBoard, state.NextPieceType);

            // 综合分 = 当前步直接消行激励 + 展开 Next 方块后的最优局面评估
            double combinedScore = (0.35 * step1.ImmediateScore) + (0.65 * bestSecondStepScore);

            if (globalBest is null || combinedScore > globalBest.Value.Score)
            {
                globalBest = new AiPlacement(
                    step1.Rotation,
                    step1.OriginColumn,
                    combinedScore,
                    step1.ClearedLines);
            }
        }

        return globalBest;
    }

    /// <summary>
    /// 将目标落点转换为供 UI 平滑逐步执行的原子操控队列（旋转 -> 水平移动 -> 硬降）。
    /// </summary>
    public Queue<AiAction> BuildActionQueue(Tetromino currentPiece, AiPlacement target)
    {
        ArgumentNullException.ThrowIfNull(currentPiece);

        var actions = new Queue<AiAction>();
        int rotationsNeeded = ((target.TargetRotation - currentPiece.RotationState) % 4 + 4) % 4;
        for (int i = 0; i < rotationsNeeded; i++)
        {
            actions.Enqueue(AiAction.RotateClockwise);
        }

        int deltaCol = target.TargetOriginColumn - currentPiece.Origin.Column;
        if (deltaCol < 0)
        {
            for (int i = 0; i < -deltaCol; i++)
            {
                actions.Enqueue(AiAction.MoveLeft);
            }
        }
        else if (deltaCol > 0)
        {
            for (int i = 0; i < deltaCol; i++)
            {
                actions.Enqueue(AiAction.MoveRight);
            }
        }

        actions.Enqueue(AiAction.HardDrop);
        return actions;
    }

    /// <summary>
    /// 闭环执行单步微操（旋转 -> 水平对齐目标列 -> 硬降），避免踢墙偏移导致开环错位。
    /// </summary>
    /// <returns>若本步已执行硬降（当前方块决策完毕）返回 true；若仍需继续步进返回 false。</returns>
    public bool ExecuteSingleStepTowardsTarget(GameEngine engine, AiPlacement target)
    {
        ArgumentNullException.ThrowIfNull(engine);

        if (engine.State.Status != GameStatus.Running)
        {
            return true;
        }

        var piece = engine.State.CurrentPiece;

        // 阶段 1：先对齐旋转态
        if (piece.RotationState != target.TargetRotation)
        {
            if (engine.RotateClockwise())
            {
                return false;
            }

            // 若贴顶无法直接旋转（如 I 型方块在 Row=-1），先下移 1 格腾出空间
            if (engine.MoveDown() && engine.RotateClockwise())
            {
                return false;
            }

            // 实在无法旋转则直接落底，防止死循环
            engine.HardDrop();
            return true;
        }

        // 阶段 2：旋转到位后闭环对齐目标列
        if (piece.Origin.Column < target.TargetOriginColumn)
        {
            if (engine.MoveRight())
            {
                return false;
            }
        }
        else if (piece.Origin.Column > target.TargetOriginColumn)
        {
            if (engine.MoveLeft())
            {
                return false;
            }
        }

        // 阶段 3：列与旋转均已就位（或侧向受阻），执行硬降落位
        engine.HardDrop();
        return true;
    }

    /// <summary>
    /// 一次性在指定引擎上搜索并执行一步最优落子（适用于批量量化评测或极速模拟）。
    /// </summary>
    public bool TryExecuteBestMove(GameEngine engine, bool enableTwoPlyLookahead = true)
    {
        ArgumentNullException.ThrowIfNull(engine);

        var best = FindBestPlacement(engine.State, enableTwoPlyLookahead);
        if (best is null)
        {
            return false;
        }

        // 设置步数上限防止任何极端拓扑下陷入死循环
        for (int step = 0; step < 32 && engine.State.Status == GameStatus.Running; step++)
        {
            if (ExecuteSingleStepTowardsTarget(engine, best.Value))
            {
                return true;
            }
        }

        if (engine.State.Status == GameStatus.Running)
        {
            engine.HardDrop();
        }

        return true;
    }

    private double EvaluateBestNextScore(Board boardAfterFirst, TetrominoType nextType)
    {
        int distinctRotations = GetDistinctRotationCount(nextType);
        double bestScore = double.NegativeInfinity;

        for (int rot = 0; rot < distinctRotations; rot++)
        {
            var offsets = TetrominoDefinitions.GetOffsets(nextType, rot);
            GetOffsetBounds(offsets, out int minOffsetRow, out int minOffsetCol, out int maxOffsetCol);

            int minOriginCol = -minOffsetCol;
            int maxOriginCol = boardAfterFirst.Columns - 1 - maxOffsetCol;
            int spawnRow = -minOffsetRow;

            for (int col = minOriginCol; col <= maxOriginCol; col++)
            {
                var piece = new Tetromino(nextType, new GridPoint(spawnRow, col), rot);
                if (!boardAfterFirst.CanPlace(piece))
                {
                    continue;
                }

                DropToBottom(boardAfterFirst, piece);

                var simBoard = boardAfterFirst.Clone();
                simBoard.LockPiece(piece);
                int cleared = simBoard.ClearFullLines();
                double score = _evaluator.Evaluate(simBoard, cleared);

                if (score > bestScore)
                {
                    bestScore = score;
                }
            }
        }

        // 若 Next 方块无处可放（即将触发 GameOver），施加极大负分惩罚
        return double.IsNegativeInfinity(bestScore) ? -10000.0 : bestScore;
    }

    private List<CandidatePlacement> EnumeratePlacements(Board board, TetrominoType type)
    {
        int distinctRotations = GetDistinctRotationCount(type);
        var candidates = new List<CandidatePlacement>(distinctRotations * board.Columns);

        for (int rot = 0; rot < distinctRotations; rot++)
        {
            var offsets = TetrominoDefinitions.GetOffsets(type, rot);
            GetOffsetBounds(offsets, out int minOffsetRow, out int minOffsetCol, out int maxOffsetCol);

            int minOriginCol = -minOffsetCol;
            int maxOriginCol = board.Columns - 1 - maxOffsetCol;
            int spawnRow = -minOffsetRow;

            for (int col = minOriginCol; col <= maxOriginCol; col++)
            {
                var piece = new Tetromino(type, new GridPoint(spawnRow, col), rot);
                if (!board.CanPlace(piece))
                {
                    continue;
                }

                DropToBottom(board, piece);

                var simBoard = board.Clone();
                simBoard.LockPiece(piece);
                int cleared = simBoard.ClearFullLines();
                double score = _evaluator.Evaluate(simBoard, cleared);

                candidates.Add(new CandidatePlacement(rot, col, score, cleared, simBoard));
            }
        }

        return candidates;
    }

    private static void DropToBottom(Board board, Tetromino piece)
    {
        while (true)
        {
            piece.Move(1, 0);
            if (!board.CanPlace(piece))
            {
                piece.Move(-1, 0);
                return;
            }
        }
    }

    private static int GetDistinctRotationCount(TetrominoType type) => type switch
    {
        TetrominoType.O => 1,
        TetrominoType.I or TetrominoType.S or TetrominoType.Z => 2,
        _ => 4
    };

    private static void GetOffsetBounds(
        IReadOnlyList<GridPoint> offsets,
        out int minRow,
        out int minCol,
        out int maxCol)
    {
        minRow = int.MaxValue;
        minCol = int.MaxValue;
        maxCol = int.MinValue;

        for (int i = 0; i < offsets.Count; i++)
        {
            var p = offsets[i];
            if (p.Row < minRow) minRow = p.Row;
            if (p.Column < minCol) minCol = p.Column;
            if (p.Column > maxCol) maxCol = p.Column;
        }
    }

    private readonly record struct CandidatePlacement(
        int Rotation,
        int OriginColumn,
        double ImmediateScore,
        int ClearedLines,
        Board ResultBoard);
}
