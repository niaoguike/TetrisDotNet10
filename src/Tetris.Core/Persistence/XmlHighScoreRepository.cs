using System.Text;
using System.Xml;
using System.Xml.Serialization;
using Tetris.Core.Models;

namespace Tetris.Core.Persistence;

/// <summary>
/// 基于本地 XML 文件的高分持久化仓储。
/// 采用原子写入（临时文件替换）并针对缺失、损坏、被占用、只读/无权限等异常提供全自动降级与恢复。
/// </summary>
public sealed class XmlHighScoreRepository : IHighScoreRepository
{
    private static readonly XmlSerializer Serializer = new(typeof(HighScoreRecord));

    /// <inheritdoc />
    public string FilePath { get; }

    /// <summary>
    /// 使用指定 XML 文件路径初始化高分仓储。
    /// </summary>
    /// <param name="filePath">XML 存档文件路径；为空时默认使用程序运行目录下的 highscore.xml。</param>
    public XmlHighScoreRepository(string? filePath = null)
    {
        FilePath = string.IsNullOrWhiteSpace(filePath)
            ? Path.Combine(AppContext.BaseDirectory, "highscore.xml")
            : Path.GetFullPath(filePath);
    }

    /// <inheritdoc />
    public HighScoreLoadResult Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                var defaultRecord = HighScoreRecord.CreateDefault();
                var initSave = SaveRecordInternal(defaultRecord);
                return initSave.Succeeded
                    ? new HighScoreLoadResult(
                        defaultRecord,
                        HighScoreLoadStatus.CreatedDefault,
                        "未检测到本地高分存档，已自动初始化新存档（0x0）。")
                    : new HighScoreLoadResult(
                        defaultRecord,
                        HighScoreLoadStatus.FallbackMemoryOnly,
                        $"未检测到存档且无法写入磁盘（{initSave.WarningMessage}），已降级为内存模式。");
            }

            HighScoreRecord? deserialized;
            bool isEmptyFile;

            // 显式限定文件流作用域，确保在触发损坏恢复（备份并原子覆盖原文件）前释放读句柄
            using (var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                isEmptyFile = stream.Length == 0;
                if (!isEmptyFile)
                {
                    var readerSettings = new XmlReaderSettings
                    {
                        DtdProcessing = DtdProcessing.Prohibit,
                        XmlResolver = null
                    };

                    using var xmlReader = XmlReader.Create(stream, readerSettings);
                    deserialized = Serializer.Deserialize(xmlReader) as HighScoreRecord;
                }
                else
                {
                    deserialized = null;
                }
            }

            if (isEmptyFile)
            {
                return RecoverFromCorruption("存档文件为空");
            }

            if (deserialized is null || deserialized.Score < 0)
            {
                return RecoverFromCorruption("存档内容无效或包含非法负分");
            }

            // 规范化十六进制字段，防止手工编辑导致十进制与十六进制不一致
            deserialized.ScoreHex = GameState.FormatHexScore(deserialized.Score);
            return new HighScoreLoadResult(deserialized, HighScoreLoadStatus.Loaded);
        }
        catch (Exception ex) when (ex is InvalidOperationException or XmlException)
        {
            return RecoverFromCorruption("XML 结构已损坏");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or PathTooLongException)
        {
            var fallback = HighScoreRecord.CreateDefault();
            return new HighScoreLoadResult(
                fallback,
                HighScoreLoadStatus.FallbackMemoryOnly,
                $"存档文件被占用或无访问权限（{ex.Message}），已降级为内存模式（0x0）。");
        }
    }

    /// <inheritdoc />
    public HighScoreSaveResult Save(int score)
    {
        var record = HighScoreRecord.Create(score);
        return SaveRecordInternal(record);
    }

    private HighScoreLoadResult RecoverFromCorruption(string reason)
    {
        string backupHint = TryBackupCorruptFile()
            ? "，原损坏文件已备份为 .corrupt.bak"
            : string.Empty;

        var defaultRecord = HighScoreRecord.CreateDefault();
        var rebuildResult = SaveRecordInternal(defaultRecord);

        if (rebuildResult.Succeeded)
        {
            return new HighScoreLoadResult(
                defaultRecord,
                HighScoreLoadStatus.RecoveredFromCorruption,
                $"检测到高分存档异常（{reason}）{backupHint}，已自动重置为 0x0。");
        }

        return new HighScoreLoadResult(
            defaultRecord,
            HighScoreLoadStatus.FallbackMemoryOnly,
            $"检测到高分存档异常（{reason}），且无法重写磁盘（{rebuildResult.WarningMessage}），已降级为内存模式。");
    }

    private bool TryBackupCorruptFile()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return false;
            }

            string backupPath = FilePath + ".corrupt.bak";
            File.Copy(FilePath, backupPath, overwrite: true);
            return true;
        }
        catch
        {
            // 备份失败（如目录只读）不得影响主恢复流程
            return false;
        }
    }

    private HighScoreSaveResult SaveRecordInternal(HighScoreRecord record)
    {
        string? tempPath = null;
        try
        {
            string? directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // 若目标文件存在且带有只读属性，直接返回明确警告，避免破坏外部只读保护策略或崩溃
            if (File.Exists(FilePath) && (File.GetAttributes(FilePath) & FileAttributes.ReadOnly) != 0)
            {
                return new HighScoreSaveResult(false, "存档文件为只读属性，最高分仅在本次运行内存中保留。");
            }

            tempPath = $"{FilePath}.{Guid.NewGuid():N}.tmp";
            var writerSettings = new XmlWriterSettings
            {
                Indent = true,
                Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
            };

            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var xmlWriter = XmlWriter.Create(stream, writerSettings))
            {
                Serializer.Serialize(xmlWriter, record);
            }

            // 原子替换目标文件，防止写入中途断电或崩溃导致半截 XML
            File.Move(tempPath, FilePath, overwrite: true);
            tempPath = null;
            return new HighScoreSaveResult(true);
        }
        catch (UnauthorizedAccessException)
        {
            return new HighScoreSaveResult(false, "目标目录无写入权限或为只读，最高分仅在本次运行内存中保留。");
        }
        catch (IOException)
        {
            return new HighScoreSaveResult(false, "存档文件正被其他程序占用，最高分仅在本次运行内存中保留。");
        }
        catch (Exception ex)
        {
            return new HighScoreSaveResult(false, $"存档写入失败（{ex.Message}），最高分仅在本次运行内存中保留。");
        }
        finally
        {
            if (tempPath is not null)
            {
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // 忽略临时文件清理失败
                }
            }
        }
    }
}
