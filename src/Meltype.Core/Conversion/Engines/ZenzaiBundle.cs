// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

namespace Meltype.Conversion.Engines;

/// <summary>
/// Zenzai の llama-server とモデル (GGUF) の場所。Meltype はどちらも同梱しないので、設定に書いた場所を使う。
/// llama-server の場所が空なら PATH の llama-server を探し (見つからなければ空 = Zenzai を使わない)、
/// モデルの場所が空なら空にする (モデルが無ければ Zenzai を使わない)。ZenzaiHolder は空を「使わない」とみなす。
/// </summary>
internal static class ZenzaiBundle
{
    /// <summary>PATH から探す llama-server のファイル名 (Windows は .exe も見る)。</summary>
    public static string ServerFileName => "llama-server";

    /// <summary>設定の llama-server の場所。空なら PATH の llama-server。見つからなければ空 (Zenzai を使わない)。</summary>
    /// <param name="searchPath">PATH の値 (試験で差し替える)。null なら環境変数の PATH。</param>
    public static string ServerPath(string configured, string? searchPath = null) =>
        configured?.Trim() is { Length: > 0 } path ? path : FindOnPath(ServerFileName, searchPath ?? Environment.GetEnvironmentVariable("PATH") ?? "");

    /// <summary>設定のモデルの場所。空なら空 (モデルは同梱しないので、Zenzai を使わない)。</summary>
    public static string ModelPath(string configured) => configured?.Trim() ?? "";

    private static string FindOnPath(string fileName, string searchPath)
    {
        foreach (var folder in searchPath.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var directory = folder.Trim().Trim('"');
            if (directory.Length == 0) continue;
            var candidate = Path.Combine(directory, fileName);
            if (File.Exists(candidate)) return candidate;
            if (OperatingSystem.IsWindows() && File.Exists(candidate + ".exe")) return candidate + ".exe";
        }
        return "";
    }
}
