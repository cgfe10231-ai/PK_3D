using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class CodexUnityLogMirror
{
    private static readonly object Locker = new object();
    private static StreamWriter writer;
    private static string logPath;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Application.logMessageReceivedThreaded -= HandleLog;
        CloseWriter();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        logPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "CodexUnityDebug.log"));

        lock (Locker)
        {
            CloseWriter();
            writer = new StreamWriter(logPath, false, Encoding.UTF8)
            {
                AutoFlush = true
            };

            writer.WriteLine($"=== Unity log mirror started {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} ===");
            writer.WriteLine($"Project: {Path.GetFullPath(Path.Combine(Application.dataPath, ".."))}");
            writer.WriteLine();
        }

        Application.logMessageReceivedThreaded -= HandleLog;
        Application.logMessageReceivedThreaded += HandleLog;

        Debug.Log($"[CodexUnityLogMirror] Writing Unity logs to: {logPath}");
    }

    private static void HandleLog(string condition, string stackTrace, LogType type)
    {
        lock (Locker)
        {
            if (writer == null)
                return;

            writer.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] [{type}] {condition}");

            if (!string.IsNullOrWhiteSpace(stackTrace))
            {
                writer.WriteLine(stackTrace.TrimEnd());
            }

            writer.WriteLine();
        }
    }

    private static void CloseWriter()
    {
        lock (Locker)
        {
            if (writer == null)
                return;

            writer.Flush();
            writer.Dispose();
            writer = null;
        }
    }
}
