using Tetris.Core.Models;

namespace Tetris.Core.Randomization;

/// <summary>
/// 俄罗斯方块生成器接口。
/// 通过接口抽象支持在核心玩法中使用 7-Bag 公平随机，在单元测试中注入确定性方块序列。
/// </summary>
public interface IPieceGenerator
{
    /// <summary>
    /// 取出并返回下一个方块类型。
    /// </summary>
    TetrominoType Next();

    /// <summary>
    /// 预览即将生成的下一个方块类型（不消耗队列元素）。
    /// </summary>
    TetrominoType Peek();

    /// <summary>
    /// 创建当前生成器的独立深拷贝副本，确保原生成器与副本的后续发块序列互不干扰。
    /// </summary>
    IPieceGenerator Clone();
}
