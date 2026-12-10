using Tetris.Core.Models;
using Tetris.Core.Randomization;

namespace Tetris.Core.Engine;

/// <summary>
/// 俄罗斯方块核心游戏引擎。
/// 负责驱动方块移动、旋转踢墙、下落锁定、消行计分、等级加速及游戏结束判定，完全不依赖任何 UI 框架。
/// </summary>
public sealed class GameEngine
{
    /// <summary>
    /// 基础水平踢墙尝试顺序：原位 -> 左移 1 -> 右移 1 -> 左移 2 -> 右移 2。
    /// </summary>
    private static readonly int[] WallKickOffsets = [0, -1, 1, -2, 2];

    private IPieceGenerator _generator;
    private readonly int _rows;
    private readonly int _columns;

    /// <summary>
    /// 当前对局的权威状态快照。
    /// </summary>
    public GameState State { get; private set; }

    /// <summary>
    /// 当棋盘、活动方块、分数或运行状态发生变更时触发。
    /// </summary>
    public event Action? StateChanged;

    /// <summary>
    /// 初始化一局新的俄罗斯方块游戏。
    /// </summary>
    /// <param name="generator">方块生成器；为空时默认使用 <see cref="SevenBagPieceGenerator"/>。</param>
    /// <param name="rows">棋盘行数（默认 16）。</param>
    /// <param name="columns">棋盘列数（默认 12）。</param>
    public GameEngine(
        IPieceGenerator? generator = null,
        int rows = GameConstants.BoardRows,
        int columns = GameConstants.BoardColumns)
    {
        _rows = rows;
        _columns = columns;
        _generator = generator ?? new SevenBagPieceGenerator();
        State = CreateInitialState(_generator, _rows, _columns);
    }

    /// <summary>
    /// 使用外部独立创建的 <see cref="GameState"/> 与发块器构造引擎（支持状态恢复与 AI 推演克隆）。
    /// </summary>
    public GameEngine(GameState existingState, IPieceGenerator generator)
    {
        State = existingState ?? throw new ArgumentNullException(nameof(existingState));
        _generator = generator ?? throw new ArgumentNullException(nameof(generator));
        _rows = existingState.Board.Rows;
        _columns = existingState.Board.Columns;
    }

    /// <summary>
    /// 将当前活动方块向左移动 1 格。
    /// </summary>
    public bool MoveLeft() => TryMove(0, -1);

    /// <summary>
    /// 将当前活动方块向右移动 1 格。
    /// </summary>
    public bool MoveRight() => TryMove(0, 1);

    /// <summary>
    /// 软降：将当前活动方块向下移动 1 格（不主动锁定，触底则返回 false）。
    /// </summary>
    public bool MoveDown() => TryMove(1, 0);

    /// <summary>
    /// 顺时针旋转当前活动方块（支持基础水平踢墙）。
    /// </summary>
    public bool RotateClockwise() => TryRotate(clockwise: true);

    /// <summary>
    /// 逆时针旋转当前活动方块（支持基础水平踢墙）。
    /// </summary>
    public bool RotateCounterClockwise() => TryRotate(clockwise: false);

    /// <summary>
    /// 推进一个自然下落时钟步：可下落则下移 1 格，否则锁定方块、结算消行计分并生成下一个方块。
    /// </summary>
    /// <returns>若触发锁定并消行，返回本次消除的行数；否则返回 0。</returns>
    public int Tick()
    {
        if (State.Status != GameStatus.Running)
        {
            return 0;
        }

        if (TryMove(1, 0))
        {
            return 0;
        }

        return LockAndAdvance();
    }

    /// <summary>
    /// 硬降：立即将当前活动方块落至正下方最深合法位置并锁定结算。
    /// </summary>
    /// <returns>返回实际下落格数与本次消除行数。</returns>
    public (int DroppedRows, int ClearedLines) HardDrop()
    {
        if (State.Status != GameStatus.Running)
        {
            return (0, 0);
        }

        int dropped = 0;
        while (TryMoveInternal(1, 0))
        {
            dropped++;
        }

        int cleared = LockAndAdvance();
        return (dropped, cleared);
    }

    /// <summary>
    /// 计算当前活动方块的落底投影（幽灵方块），不改变引擎内部状态。
    /// </summary>
    public Tetromino GetGhostPiece()
    {
        var ghost = State.CurrentPiece.Clone();
        while (true)
        {
            ghost.Move(1, 0);
            if (!State.Board.CanPlace(ghost))
            {
                ghost.Move(-1, 0);
                return ghost;
            }
        }
    }

    /// <summary>
    /// 暂停当前进行中的对局。
    /// </summary>
    public void Pause()
    {
        if (State.Status == GameStatus.Running)
        {
            State.Status = GameStatus.Paused;
            NotifyStateChanged();
        }
    }

    /// <summary>
    /// 恢复已暂停的对局。
    /// </summary>
    public void Resume()
    {
        if (State.Status == GameStatus.Paused)
        {
            State.Status = GameStatus.Running;
            NotifyStateChanged();
        }
    }

    /// <summary>
    /// 在“运行中”与“已暂停”之间切换（游戏结束状态下无效）。
    /// </summary>
    public void TogglePause()
    {
        if (State.Status == GameStatus.Running)
        {
            Pause();
        }
        else if (State.Status == GameStatus.Paused)
        {
            Resume();
        }
    }

    /// <summary>
    /// 重新开始一局新游戏。
    /// </summary>
    /// <param name="newGenerator">可选的新发块器；为空时重新创建默认 7-Bag 发块器。</param>
    public void Restart(IPieceGenerator? newGenerator = null)
    {
        _generator = newGenerator ?? new SevenBagPieceGenerator();
        State = CreateInitialState(_generator, _rows, _columns);
        NotifyStateChanged();
    }

    /// <summary>
    /// 创建当前游戏引擎的完全独立深拷贝（含棋盘、活动方块、分数与发块器状态）。
    /// 常用于 AI 自动玩家的前瞻搜索模拟。
    /// </summary>
    public GameEngine Clone() => new(State.Clone(), _generator.Clone());

    private bool TryMove(int deltaRow, int deltaColumn)
    {
        if (State.Status != GameStatus.Running)
        {
            return false;
        }

        if (!TryMoveInternal(deltaRow, deltaColumn))
        {
            return false;
        }

        NotifyStateChanged();
        return true;
    }

    private bool TryMoveInternal(int deltaRow, int deltaColumn)
    {
        var candidate = State.CurrentPiece.Clone();
        candidate.Move(deltaRow, deltaColumn);

        if (!State.Board.CanPlace(candidate))
        {
            return false;
        }

        State.CurrentPiece = candidate;
        return true;
    }

    private bool TryRotate(bool clockwise)
    {
        if (State.Status != GameStatus.Running)
        {
            return false;
        }

        var rotated = State.CurrentPiece.Clone();
        if (clockwise)
        {
            rotated.RotateClockwise();
        }
        else
        {
            rotated.RotateCounterClockwise();
        }

        foreach (int colOffset in WallKickOffsets)
        {
            var candidate = rotated.Clone();
            candidate.Move(0, colOffset);
            if (State.Board.CanPlace(candidate))
            {
                State.CurrentPiece = candidate;
                NotifyStateChanged();
                return true;
            }
        }

        return false;
    }

    private int LockAndAdvance()
    {
        State.Board.LockPiece(State.CurrentPiece);
        int clearedLines = State.Board.ClearFullLines();

        if (clearedLines > 0)
        {
            State.LinesCleared += clearedLines;
            State.Score += ScoringRules.CalculateLineClearScore(clearedLines);
            State.Level = ScoringRules.CalculateLevel(State.LinesCleared);
            State.DropIntervalMs = ScoringRules.CalculateDropIntervalMs(State.Level);
        }

        // 生成下一个方块
        var nextType = _generator.Next();
        var spawned = Tetromino.CreateAtSpawn(nextType, State.Board.Columns);
        State.CurrentPiece = spawned;
        State.NextPieceType = _generator.Peek();

        // 若新方块出生即发生碰撞，则判定游戏结束
        if (!State.Board.CanPlace(spawned))
        {
            State.Status = GameStatus.GameOver;
        }

        NotifyStateChanged();
        return clearedLines;
    }

    private static GameState CreateInitialState(IPieceGenerator generator, int rows, int columns)
    {
        var board = new Board(rows, columns);
        var firstType = generator.Next();
        var currentPiece = Tetromino.CreateAtSpawn(firstType, columns);
        var nextType = generator.Peek();
        int initialLevel = GameConstants.InitialLevel;
        int dropInterval = ScoringRules.CalculateDropIntervalMs(initialLevel);
        var status = board.CanPlace(currentPiece) ? GameStatus.Running : GameStatus.GameOver;

        return new GameState(
            board,
            currentPiece,
            nextType,
            score: 0,
            level: initialLevel,
            linesCleared: 0,
            dropIntervalMs: dropInterval,
            status: status);
    }

    private void NotifyStateChanged() => StateChanged?.Invoke();
}
