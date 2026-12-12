using System.IO;
using System.Text;

namespace AutoDefrag;

/// <summary>
/// 停止标记的统一读写入口。
///
/// 每个任务由 UI 生成 runid 并通过命令行传给 worker；用户点“停止”时把同一个 runid
/// 写进标记文件。这样 worker 启动时只清理“上次遗留/其他任务”的标记，不会抹掉
/// 用户刚刚提交的本次停止请求；检查/预览也不会被上次异常停止留下的标记截断。
/// </summary>
public static class StopFlag
{
    private const string RunIdPrefix = "runid=";
    private static string _currentRunId = string.Empty;

    /// <summary>当前进程所属任务的 runid；worker 从 --runid 参数载入。</summary>
    public static string CurrentRunId => _currentRunId;

    public static string FilePath => AppPaths.StopFlagFile;

    public static bool Exists
    {
        get
        {
            try { return File.Exists(FilePath); }
            catch { return false; }
        }
    }

    public static void SetCurrentRunId(string? runId)
    {
        if (!string.IsNullOrWhiteSpace(runId)) _currentRunId = runId.Trim();
    }

    /// <summary>记录一次停止请求；显式传入 runid 用于 UI 侧（UI 不解析自己的 --runid）。</summary>
    public static void Request(string? runId = null)
    {
        AppPaths.Ensure();
        var id = (runId ?? _currentRunId).Trim();
        var text = $"stop requested at {DateTime.Now:yyyy-MM-dd HH:mm:ss}{Environment.NewLine}{RunIdPrefix}{id}";
        File.WriteAllText(FilePath, text, new UTF8Encoding(false));
    }

    /// <summary>标记是否属于当前任务。没有 runid 的旧格式一律按“过期”处理。</summary>
    private static bool IsForCurrentRun()
    {
        if (!Exists || _currentRunId.Length == 0) return false;

        string content;
        try { content = File.ReadAllText(FilePath); }
        catch { return false; }

        foreach (var raw in content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = raw.Trim();
            if (!line.StartsWith(RunIdPrefix, StringComparison.OrdinalIgnoreCase)) continue;
            var id = line[RunIdPrefix.Length..].Trim();
            return string.Equals(id, _currentRunId, StringComparison.Ordinal);
        }

        return false;
    }

    /// <summary>任务开始前调用：只删除不属于本次任务的残留标记。</summary>
    public static void ClearStale()
    {
        if (!Exists || IsForCurrentRun()) return;
        TryDelete("上次遗留或其他任务的停止标记");
    }

    /// <summary>任务结束后调用：清理本次任务的标记，避免影响下一次。</summary>
    public static void Clear()
    {
        if (!Exists) return;
        TryDelete("本次任务的停止标记");
    }

    private static void TryDelete(string what)
    {
        try
        {
            File.Delete(FilePath);
            Logger.Info($"已清理{what}: {FilePath}");
        }
        catch (Exception ex)
        {
            Logger.Warn($"清理停止标记失败（{what}）: {ex.Message}");
        }
    }
}
