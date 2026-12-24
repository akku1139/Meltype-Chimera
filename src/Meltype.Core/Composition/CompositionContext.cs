// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using Meltype.Conversion;
using Meltype.Detection;
using static Meltype.Libraries.Chars.TextChars;

using Meltype.Notation;

namespace Meltype.Composition;

/// <summary>キャレットの前後と直前の確定から、判定・変換・学習の文脈を作る。</summary>
internal static class CompositionContext
{
    /// <summary>自分の確定の記録に残す文字数。文脈を使う側で最も長い Zenzai の文脈 (EngineContext.Passage の 100 文字) が入る長さ。</summary>
    private const int OwnTextLength = 100;

    /// <summary>
    /// 入力欄の文脈 (<see cref="TextEnv.Context"/>)。キャレットの前後の文字だけから決める。
    /// キャレットの前の文字は、フロントが渡した文字 (この出来事で確定した文字を入れたもの)。読めないときと、最後に確定したときのまま変わっていないときは、確定の記録を使う:
    /// Meltype キーボード・fcitx5・IBus は、確定した文字がアプリに入る前の文字を渡すことがある (Meltype キーボードは、変換中は変換を始めたときに読んだ文字を渡し続ける)。
    /// </summary>
    internal static TextContext ContextOf(CompositionState state, CompositionEnv env)
    {
        var before = state.Last is { } own && (env.Before is null || env.Before == own.Shown) ? own.Text : CompositionOutput.Before(env);
        var after = CompositionOutput.After(env);
        var englishSentence = env.Detector.Words.IsEnglishSentence(before);
        return new TextContext(before, LanguageBefore(before), englishSentence, IsEnglishNameContext(before, englishSentence), after, LanguageOfStart(after));
    }

    /// <summary>入力欄の末尾に Meltype が直前に確定したパスがあるか。</summary>
    internal static bool AfterCommittedPath(CompositionState state, string before)
    {
        if (state.Last is not { } own || !before.EndsWith(own.Text, StringComparison.Ordinal)) return false;
        return ProtectedSpanScanner.Scan(before).Any(span => span.End == before.Length &&
            span.Kind is ProtectedKind.PosixPath or ProtectedKind.WindowsPath);
    }

    /// <summary>確定する text を記録する。</summary>
    internal static void NoteCommit(CompositionState state, CompositionEnv env, ComposedText text)
    {
        var committed = (env.Context().PrecedingText ?? "") + NotationRules.Read(NotationRules.Write(text, env.Settings.Punctuation), env.Settings.Punctuation);
        state.Last = new OwnCommit(env.Before, committed.Length > OwnTextLength ? committed[^OwnTextLength..] : committed);
    }

    internal static bool IsEnglishNameContext(string? text, WordJudge judge) => judge.IsEnglishNameContext(text);

    private static bool IsEnglishNameContext(string? text, bool isEnglishSentence)
    {
        if (!isEnglishSentence) return false;
        var words = text!.TrimEnd().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var last = words[^1].ToLowerInvariant();
        return last is "called" or "named" || words.Length >= 2 && last == "is" &&
            words[^2].ToLowerInvariant() is "name" or "surname" or "nickname";
    }
}
