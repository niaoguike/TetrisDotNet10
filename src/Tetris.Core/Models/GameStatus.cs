namespace Tetris.Core.Models;

/// <summary>
/// 表示俄罗斯方块对局的当前运行状态。
/// </summary>
public enum GameStatus
{
    /// <summary>
    /// 对局进行中。
    /// </summary>
    Running = 0,

    /// <summary>
    /// 对局已暂停（不响应移动、旋转与自动下落）。
    /// </summary>
    Paused = 1,

    /// <summary>
    /// 对局已结束（顶部无法放置新方块）。
    /// </summary>
    GameOver = 2
}
