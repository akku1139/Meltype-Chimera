// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Config;
using Meltype.Conversion;
using Meltype.Conversion.Engines;

namespace Meltype.Tests;

/// <summary>Zenzai の既定値と場所の解決 (同梱はしない: llama-server は空なら PATH、モデルは空なら Zenzai を使わない)。</summary>
public static class ZenzaiDefaultTests
{
    [Fact]
    public static void ZenzaiDefault_NewSettingsUseZenzai()
    {
        Assert.True(new Settings().UseZenzai, "新しい設定では Zenzai を使う");
        Assert.Equal("", new Settings().ZenzaiServerPath, "場所は空 (PATH の llama-server を使う)");
        Assert.Equal("", new Settings().ZenzaiModelPath, "モデルの場所は空 (Zenzai を使わない)");
    }

    [Fact]
    public static void ZenzaiDefault_MigratesOnlyUntouchedOff()
    {
        foreach (var (json, expected, why) in new[]
        {
            ("{ \"SettingsVersion\": 8, \"UseZenzai\": false }", true, "前の既定 (OFF・場所が空) は ON にする"),
            ("{ \"SettingsVersion\": 8, \"UseZenzai\": false, \"ZenzaiModelPath\": \"C:\\\\m.gguf\" }", false, "自分で場所を書いて OFF にした人はそのまま"),
            ("{ \"SettingsVersion\": 8, \"UseZenzai\": true, \"ZenzaiServerPath\": \"C:\\\\s.exe\" }", true, "ON はそのまま"),
            ($"{{ \"SettingsVersion\": {Settings.CurrentVersion}, \"UseZenzai\": false }}", false, "移行の後に OFF にしたものは戻さない"),
        })
        {
            using var directory = new TempDirectory();
            Assert.Equal(expected, Settings.Load(directory.Write("config.json", json)).UseZenzai, why);
        }
    }

    [Fact]
    public static void ZenzaiBundle_EmptyServerUsesPathAndEmptyModelDisables()
    {
        using var directory = new TempDirectory();
        var server = directory.Write(Path.Combine("bin", ZenzaiBundle.ServerFileName), "");
        var searchPath = Path.GetDirectoryName(server)! + Path.PathSeparator + directory.File("missing");
        Assert.Equal(server, ZenzaiBundle.ServerPath("  ", searchPath), "llama-server の場所が空なら PATH の llama-server");
        Assert.Equal("", ZenzaiBundle.ServerPath("", directory.File("missing")), "PATH に無ければ空 (Zenzai を使わない)");
        Assert.Equal("/opt/llama-server", ZenzaiBundle.ServerPath(" /opt/llama-server ", searchPath), "書いた場所を優先する");
        Assert.Equal("", ZenzaiBundle.ModelPath("  "), "モデルの場所が空なら Zenzai を使わない (モデルは同梱しない)");
        Assert.Equal("D:\\my.gguf", ZenzaiBundle.ModelPath(" D:\\my.gguf "), "書いた場所を優先する");
        // モデルの場所が空なら ZenzaiHolder は Zenzai を作らない (変換は Mozc で続ける)
        using var holder = new ZenzaiHolder((_, _, _) => throw new InvalidOperationException("空なら作らない"));
        Assert.True(holder.Get(ZenzaiBundle.ServerPath("", searchPath), ZenzaiBundle.ModelPath("")) is null, "モデルの場所が空なら Zenzai を使わない");
    }
}
