using Tetris.Core.Models;

namespace Tetris.Core.Randomization;

/// <summary>
/// 基于现代俄罗斯方块标准的 7-Bag 随机发块器。
/// 每次将七种方块打乱为一袋，避免长时间不出现某一种方块；
/// 内部使用轻量级 XorShift32 伪随机数状态，使整个生成器支持精确深拷贝。
/// </summary>
public sealed class SevenBagPieceGenerator : IPieceGenerator
{
    private uint _rngState;
    private readonly Queue<TetrominoType> _bag;

    /// <summary>
    /// 使用指定或随机种子初始化 7-Bag 发块器。
    /// </summary>
    /// <param name="seed">可选随机种子；为空时使用系统随机熵初始化。</param>
    public SevenBagPieceGenerator(int? seed = null)
    {
        int rawSeed = seed ?? Random.Shared.Next();
        // XorShift32 要求状态非 0
        _rngState = rawSeed == 0 ? 0x6D2B79F5u : unchecked((uint)rawSeed);
        _bag = new Queue<TetrominoType>(14);
        RefillBag();
    }

    /// <summary>
    /// 内部拷贝构造函数，用于完整复制随机数状态与当前剩余方块袋。
    /// </summary>
    private SevenBagPieceGenerator(uint rngState, IEnumerable<TetrominoType> bagSnapshot)
    {
        _rngState = rngState;
        _bag = new Queue<TetrominoType>(bagSnapshot);
    }

    /// <inheritdoc />
    public TetrominoType Next()
    {
        if (_bag.Count == 0)
        {
            RefillBag();
        }

        var next = _bag.Dequeue();
        if (_bag.Count == 0)
        {
            RefillBag();
        }

        return next;
    }

    /// <inheritdoc />
    public TetrominoType Peek()
    {
        if (_bag.Count == 0)
        {
            RefillBag();
        }

        return _bag.Peek();
    }

    /// <inheritdoc />
    public IPieceGenerator Clone() => new SevenBagPieceGenerator(_rngState, _bag);

    /// <summary>
    /// 使用 Fisher-Yates 洗牌算法向队列补充一整袋（7 种）方块。
    /// </summary>
    private void RefillBag()
    {
        var items = (TetrominoType[])TetrominoDefinitions.AllTypes.Clone();
        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = NextInt(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }

        for (int i = 0; i < items.Length; i++)
        {
            _bag.Enqueue(items[i]);
        }
    }

    /// <summary>
    /// XorShift32 伪随机数步进，返回 [0, maxExclusive) 范围内的整数。
    /// </summary>
    private int NextInt(int maxExclusive)
    {
        uint x = _rngState;
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        _rngState = x;
        return (int)(x % (uint)maxExclusive);
    }
}
