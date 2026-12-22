// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

namespace Meltype.Config;

/// <summary>通常版とポータブル版でデータの保存先を切り替える。</summary>
public static class AppPaths
{
    private const string PortableMarker = "Meltype-Chimera.portable";

    /// <summary>
    /// 設定・学習データ・辞書の保存場所。MELTYPE_DATA_DIR は開発時の上書きに使う。
    /// ポータブル版は app の隣、通常版は LocalAppData を使う。
    /// </summary>
    public static string DataDirectory { get; } = ResolveDataDirectory(
        Environment.GetEnvironmentVariable("MELTYPE_DATA_DIR"),
        LocalAppData);

    // DoNotVerify が無いと、Unix ではフォルダー (~/.local/share) が無いときに空文字列を返し、保存先が相対パスになる (#2202)
    private static string LocalAppData =>
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);

    internal static string ResolveDataDirectory(string? overrideDirectory, string localAppDataDirectory)
    {
        if (overrideDirectory is { Length: > 0 })
            return overrideDirectory;
        return Path.Combine(localAppDataDirectory, "Meltype-Chimera");
    }

    /// <summary>
    /// 設定の説明で「データフォルダー」の直後に置き、この PC の保存場所を入れる印。説明は属性の定数で OS ごとに変えられないので、
    /// 設定画面に出すときに <see cref="WithDataDirectory"/> でこの PC の保存場所に置き換える
    /// (Linux 版に %LOCALAPPDATA% の Windows のパスが出ていた。#2109)。
    /// schema はほかの PC に渡ることがあるので、<see cref="WithoutDataDirectory"/> で印を消して「データフォルダー」とだけ書く。
    /// </summary>
    public const string DataDirectoryMark = "{DataDirectory}";

    public static string WithDataDirectory(string text) => text.Replace(DataDirectoryMark, $" ({DataDirectory}) ", StringComparison.Ordinal);

    public static string WithoutDataDirectory(string text) => text.Replace(DataDirectoryMark, "", StringComparison.Ordinal);

    /// <summary>旧名 (AutoIME・Meltype) のときの保存場所。AutoIME は Meltype の旧名、Meltype は Meltype-Chimera の旧名。</summary>
    private static IEnumerable<string> OldDataDirectories =>
        new[] { Path.Combine(LocalAppData, "AutoIME"), Path.Combine(LocalAppData, "Meltype") };

    /// <summary>旧名 (AutoIME) の設定・学習データ・ユーザー辞書があれば、新しい保存場所に移す。</summary>
    public static void MigrateFromOldName()
    {
        foreach (var oldDataDirectory in OldDataDirectories)
        {
            try
            {
                if (Directory.Exists(DataDirectory) || !Directory.Exists(oldDataDirectory)) continue;
                Directory.Move(oldDataDirectory, DataDirectory);
                Diagnostics.Log.Info($"旧名 ({Path.GetFileName(oldDataDirectory)}) の設定と学習データを {DataDirectory} に移しました。");
            }
            catch (Exception ex) when (DataFile.IsFileError(ex))
            {
                Diagnostics.Log.Warn($"旧名 ({Path.GetFileName(oldDataDirectory)}) の設定と学習データを移せませんでした: {ex.Message}");
            }
        }
    }

    public static string ConfigFile => Path.Combine(DataDirectory, "config.json");
    public static string StateFile => Path.Combine(DataDirectory, "state.json");
    public static string UserDictionaryFile => Path.Combine(DataDirectory, UserDictionaryFileName);

    /// <summary>ユーザー辞書のファイル名 (データフォルダの中)。</summary>
    public const string UserDictionaryFileName = "userdict.txt";

    public static string LogFile => Path.Combine(DataDirectory, "meltype.log");
    /// <summary>落ちたときの例外 (ファイルへのログが OFF でも書く)。</summary>
    public static string CrashLogFile => Path.Combine(DataDirectory, "crash.log");
}
