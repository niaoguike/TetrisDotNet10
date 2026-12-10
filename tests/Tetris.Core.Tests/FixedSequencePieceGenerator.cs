using Tetris.Core.Models;
using Tetris.Core.Randomization;

namespace Tetris.Core.Tests;

/// <summary>
/// 仅供单元测试使用的确定性方块序列生成器（循环吐出预设方块序列）。
/// </summary>
internal sealed class FixedSequencePieceGenerator : IPieceGenerator
{
    private readonly TetrominoType[] _sequence;
    private int _index;

    public FixedSequencePieceGenerator(params TetrominoType[] sequence)
    {
        if (sequence is null || sequence.Length == 0)
        {
            throw new ArgumentException("测试方块序列不能为空。", nameof(sequence));
        }

        _sequence = (TetrominoType[])sequence.Clone();
        _index = 0;
    }

    private FixedSequencePieceGenerator(TetrominoType[] sequence, int index)
    {
        _sequence = sequence;
        _index = index;
    }

    public TetrominoType Next()
    {
        var item = _sequence[_index % _sequence.Length];
        _index++;
        return item;
    }

    public TetrominoType Peek() => _sequence[_index % _sequence.Length];

    public IPieceGenerator Clone() => new FixedSequencePieceGenerator(_sequence, _index);
}
