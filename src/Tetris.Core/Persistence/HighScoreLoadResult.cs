namespace Tetris.Core.Persistence;

/// <summary>
/// 高分存档加载状态分类，供界面层决定是否展示非阻塞恢复提示。
/// </summary>
public enum HighScoreLoadStatus
{
    /// <summary>
    /// 成功从本地 XML 文件读取到有效最高分。
    /// </summary>
    Loaded = 0,

    /// <summary>
    /// 存档文件不存在，已自动初始化默认记录（0x0）。
    /// </summary>
    CreatedDefault = 1,

    /// <summary>
    /// 原存档文件损坏或包含非法数据，已自动备份并重置为默认值（0x0）。
    /// </summary>
    RecoveredFromCorruption = 2,

    /// <summary>
    /// 因文件被占用、权限不足或目录只读，无法读写磁盘，已降级为内存模式运行。
    /// </summary>
    FallbackMemoryOnly = 3
}

/// <summary>
/// 封装高分加载结果及可选的用户友好提示信息。
/// </summary>
/// <param name="Record">当前生效的最高分记录。</param>
/// <param name="Status">加载状态。</param>
/// <param name="WarningMessage">当发生缺失初始化、损坏恢复或降级时提供的非阻塞提示文本。</param>
public sealed record HighScoreLoadResult(
    HighScoreRecord Record,
    HighScoreLoadStatus Status,
    string? WarningMessage = null);

/// <summary>
/// 封装高分保存结果，确保持久化失败时以结构化结果降级而非抛出未捕获异常。
/// </summary>
/// <param name="Succeeded">是否成功写入磁盘。</param>
/// <param name="WarningMessage">保存失败时的友好提示（如文件被占用或目录只读）。</param>
public sealed record HighScoreSaveResult(
    bool Succeeded,
    string? WarningMessage = null);
