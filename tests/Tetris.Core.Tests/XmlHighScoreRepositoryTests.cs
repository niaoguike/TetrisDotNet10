using Tetris.Core.Persistence;

namespace Tetris.Core.Tests;

/// <summary>
/// XML 高分持久化及极端异常场景（缺失、损坏、负分、占用、只读）单元测试。
/// </summary>
public sealed class XmlHighScoreRepositoryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _filePath;

    public XmlHighScoreRepositoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "TetrisTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _filePath = Path.Combine(_tempDir, "highscore.xml");
    }

    [Fact]
    public void SaveAndLoad_ShouldPersistScoreAsXmlAndRestoreOnRestart()
    {
        var repo = new XmlHighScoreRepository(_filePath);

        var saveResult = repo.Save(1500);
        Assert.True(saveResult.Succeeded);
        Assert.True(File.Exists(_filePath));

        string xmlContent = File.ReadAllText(_filePath);
        Assert.Contains("<HighScoreRecord", xmlContent);
        Assert.Contains("<Score>1500</Score>", xmlContent);
        Assert.Contains("<ScoreHex>0x5DC</ScoreHex>", xmlContent);

        // 模拟程序重启，重新实例化仓储读取
        var reloaded = new XmlHighScoreRepository(_filePath).Load();
        Assert.Equal(HighScoreLoadStatus.Loaded, reloaded.Status);
        Assert.Equal(1500, reloaded.Record.Score);
        Assert.Equal("0x5DC", reloaded.Record.ScoreHex);
        Assert.Null(reloaded.WarningMessage);
    }

    [Fact]
    public void Load_WhenFileMissing_ShouldInitializeDefaultZeroWithoutCrashing()
    {
        var repo = new XmlHighScoreRepository(_filePath);

        var result = repo.Load();

        Assert.Equal(HighScoreLoadStatus.CreatedDefault, result.Status);
        Assert.Equal(0, result.Record.Score);
        Assert.Equal("0x0", result.Record.ScoreHex);
        Assert.True(File.Exists(_filePath));
        Assert.False(string.IsNullOrWhiteSpace(result.WarningMessage));
    }

    [Fact]
    public void Load_WhenXmlCorrupted_ShouldBackupAndRecoverToZero()
    {
        File.WriteAllText(_filePath, "<HighScoreRecord><Score>BROKEN_XML_NO_CLOSE_TAG");
        var repo = new XmlHighScoreRepository(_filePath);

        var result = repo.Load();

        Assert.Equal(HighScoreLoadStatus.RecoveredFromCorruption, result.Status);
        Assert.Equal(0, result.Record.Score);
        Assert.True(File.Exists(_filePath + ".corrupt.bak"));
        Assert.False(string.IsNullOrWhiteSpace(result.WarningMessage));

        // 恢复后的存档应可被后续正常读取
        var secondLoad = repo.Load();
        Assert.Equal(HighScoreLoadStatus.Loaded, secondLoad.Status);
        Assert.Equal(0, secondLoad.Record.Score);
    }

    [Fact]
    public void Load_WhenNegativeScoreInXml_ShouldTreatAsCorruptAndReset()
    {
        File.WriteAllText(_filePath,
            """
            <?xml version="1.0" encoding="utf-8"?>
            <HighScoreRecord>
              <SchemaVersion>1</SchemaVersion>
              <Score>-999</Score>
              <ScoreHex>0x0</ScoreHex>
            </HighScoreRecord>
            """);

        var repo = new XmlHighScoreRepository(_filePath);
        var result = repo.Load();

        Assert.Equal(HighScoreLoadStatus.RecoveredFromCorruption, result.Status);
        Assert.Equal(0, result.Record.Score);
    }

    [Fact]
    public void Load_WhenFileLockedExclusively_ShouldFallbackToMemoryModeGracefully()
    {
        var repo = new XmlHighScoreRepository(_filePath);
        repo.Save(500);

        // 模拟外部进程以完全独占锁打开存档文件
        using var lockStream = new FileStream(_filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var loadResult = repo.Load();
        Assert.Equal(HighScoreLoadStatus.FallbackMemoryOnly, loadResult.Status);
        Assert.Equal(0, loadResult.Record.Score);
        Assert.False(string.IsNullOrWhiteSpace(loadResult.WarningMessage));

        var saveResult = repo.Save(800);
        Assert.False(saveResult.Succeeded);
        Assert.False(string.IsNullOrWhiteSpace(saveResult.WarningMessage));
    }

    [Fact]
    public void Save_WhenFileIsReadOnly_ShouldFailGracefullyWithoutThrowing()
    {
        var repo = new XmlHighScoreRepository(_filePath);
        repo.Save(300);

        File.SetAttributes(_filePath, FileAttributes.ReadOnly);
        try
        {
            var saveResult = repo.Save(900);
            Assert.False(saveResult.Succeeded);
            Assert.False(string.IsNullOrWhiteSpace(saveResult.WarningMessage));
        }
        finally
        {
            File.SetAttributes(_filePath, FileAttributes.Normal);
        }
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                foreach (var file in Directory.GetFiles(_tempDir))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }

                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // 测试清理容错
        }
    }
}
