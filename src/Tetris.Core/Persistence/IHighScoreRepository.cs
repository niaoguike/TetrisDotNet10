namespace Tetris.Core.Persistence;

/// <summary>
/// 历史最高分持久化仓储接口。
/// </summary>
public interface IHighScoreRepository
{
    /// <summary>
    /// 存档文件的绝对路径。
    /// </summary>
    string FilePath { get; }

    /// <summary>
    /// 加载历史最高分。无论文件缺失、损坏、被占用或无权限，均保证返回有效记录且不崩溃。
    /// </summary>
    HighScoreLoadResult Load();

    /// <summary>
    /// 持久化历史最高分。若因只读或占用导致写入失败，返回失败状态与提示而不抛出未处理异常。
    /// </summary>
    HighScoreSaveResult Save(int score);
}
