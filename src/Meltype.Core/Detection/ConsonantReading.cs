// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 Meltype Contributors

using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Meltype.Detection;

/// <summary>
/// 母音を打たずに子音だけ並べた入力の読み (#8: knj → かんじ)。
/// 子音 1 文字 (と、ky・sh などの 2 文字の組) をその行のかな (k → か・き・く・け・こ) に読んでいき、
/// 辞書の語の頭 (<see cref="ReadingLattice.IsWordPrefix"/>) に当たる読みだけ残す (ありえない母音の付け足しは木から落とす)。
/// 語になる所で区切りながら最後まで読んだ読みを、語の重みの合計 (語ごとに <see cref="WordPenalty"/> を足す) の軽い順に返す。
/// </summary>
internal static class ConsonantReading
{
    // 1 語ごとに足す重み。長く 1 語で読める読み (かんじ) を、細かく区切る読み (か+ん+じ) より先にする
    private const double WordPenalty = 0.5;
    // 返す読みの数 (変換の候補に並べる)
    private const int MaxResults = 4;
    // 読みの長さの上限 (入力は MaxSpan まで。辞書の語を長くつなぐ読みを止める)
    private const int MaxKanaLength = 24;
    // 途中の読みの候補の数 (爆発を防ぐ)
    private const int MaxSearchStates = 20000;

    /// <summary>子音 1 文字・2 文字の組 → その音のかな。表に無い英字 (母音・c 単独・x など) は子音だけの入力とみなさない。</summary>
    private static readonly FrozenDictionary<string, ImmutableArray<string>> Sounds = new Dictionary<string, ImmutableArray<string>>(StringComparer.Ordinal)
    {
        ["k"] = ["か", "き", "く", "け", "こ"],
        ["ky"] = ["きゃ", "きゅ", "きょ"],
        ["s"] = ["さ", "し", "す", "せ", "そ"],
        ["sh"] = ["し", "しゃ", "しゅ", "しょ"],
        ["t"] = ["た", "ち", "つ", "て", "と"],
        ["ts"] = ["つ"],
        ["ch"] = ["ち", "ちゃ", "ちゅ", "ちょ"],
        ["n"] = ["ん"],
        ["ny"] = ["にゃ", "にゅ", "にょ"],
        ["h"] = ["は", "ひ", "ふ", "へ", "ほ"],
        ["f"] = ["ふ"],
        ["m"] = ["ま", "み", "む", "め", "も"],
        ["my"] = ["みゃ", "みゅ", "みょ"],
        ["y"] = ["や", "ゆ", "よ"],
        ["r"] = ["ら", "り", "る", "れ", "ろ"],
        ["ry"] = ["りゃ", "りゅ", "りょ"],
        ["w"] = ["わ", "を"],
        ["g"] = ["が", "ぎ", "ぐ", "げ", "ご"],
        ["gy"] = ["ぎゃ", "ぎゅ", "ぎょ"],
        ["z"] = ["ざ", "じ", "ず", "ぜ", "ぞ"],
        ["j"] = ["じ", "じゃ", "じゅ", "じょ"],
        ["jy"] = ["じゃ", "じゅ", "じょ"],
        ["d"] = ["だ", "ぢ", "づ", "で", "ど"],
        ["b"] = ["ば", "び", "ぶ", "べ", "ぼ"],
        ["by"] = ["びゃ", "びゅ", "びょ"],
        ["p"] = ["ぱ", "ぴ", "ぷ", "ぺ", "ぽ"],
        ["py"] = ["ぴゃ", "ぴゅ", "ぴょ"],
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// 子音だけの入力 raw (小文字の英字、2 文字以上、Sounds に無い英字を含まない) の、辞書の語になる読み (重みの軽い順に MaxResults 件)。
    /// 読めなければ空。
    /// </summary>
    public static IReadOnlyList<string> Read(string raw, ReadingLattice lattice)
    {
        if (raw.Length is < 2 or > 48 || !Possible(raw, 0)) return [];
        List<(string Kana, double Cost)> found = [];
        var visited = 0;
        Boundary(0, "", 0);
        return [.. found.GroupBy(f => f.Kana).Select(g => g.MinBy(f => f.Cost)).OrderBy(f => f!.Cost).ThenBy(f => f!.Kana, StringComparer.Ordinal)
            .Take(MaxResults).Select(f => f!.Kana)];

        // 語の境目 (letter 文字目まで読んだ)
        void Boundary(int letter, string kana, double cost)
        {
            if (++visited > MaxSearchStates || kana.Length > MaxKanaLength) return;
            if (letter == raw.Length) { found.Add((kana, cost)); return; }
            ExtendWord(letter, letter, "", kana, cost);
        }

        // 語の頭 (start) から子音を読み足して、語になる所ごとに次の語へ進む
        void ExtendWord(int start, int letter, string word, string prefix, double prefixCost)
        {
            if (++visited > MaxSearchStates || word.Length > MaxKanaLength) return;
            if (letter > start)
            {
                // 辞書の語の頭に当たらない読みは、これより先も当たらない
                if (!lattice.IsWordPrefix(word)) return;
                if (WordCost(lattice, word) is { } wordCost) Boundary(letter, prefix + word, prefixCost + wordCost + WordPenalty);
            }
            if (letter == raw.Length) return;
            foreach (var (length, sound) in Options(raw, letter))
                foreach (var kana in Sounds[sound])
                    ExtendWord(start, letter + length, word + kana, prefix, prefixCost);
        }
    }

    /// <summary>letter 文字目から読める音 (2 文字の組を先に、無ければ 1 文字)。</summary>
    private static IEnumerable<(int Length, string Sound)> Options(string raw, int letter)
    {
        if (letter + 1 < raw.Length && Sounds.ContainsKey(raw.AsSpan(letter, 2).ToString())) yield return (2, raw[letter..(letter + 2)]);
        yield return (1, raw[letter].ToString());
    }

    /// <summary>raw の letter 文字目から Sounds に無い英字を読まずに終われるか (子音だけの入力か)。</summary>
    private static bool Possible(string raw, int letter)
    {
        for (var i = letter; i < raw.Length;)
        {
            if (i + 1 < raw.Length && Sounds.ContainsKey(raw.AsSpan(i, 2).ToString())) { i += 2; continue; }
            if (!Sounds.ContainsKey(raw[i].ToString())) return false;
            i++;
        }
        return true;
    }

    /// <summary>かな kana が辞書の語のときの重み。語でなければ null。</summary>
    private static double? WordCost(ReadingLattice lattice, string kana) =>
        lattice.WordCost(kana) is var cost && !double.IsNaN(cost) ? cost : null;
}
