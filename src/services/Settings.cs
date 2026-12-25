using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Copipe.UI;

namespace Copipe.Services
{
    /// <summary>履歴の項目を貼り付ける操作。</summary>
    public enum InsertClick
    {
        /// <summary>ダブルクリックで貼り付ける (既定)。シングルクリックでは何もしない。</summary>
        Double,
        /// <summary>クリック 1 回で貼り付ける。</summary>
        Single
    }

    /// <summary>小窓の出し方。出し方ごとに専用のホットキーがある。</summary>
    public enum HotkeyStyle
    {
        /// <summary>押している間だけ出す。離すと消える。</summary>
        Hold,
        /// <summary>押したら出したままにする。項目を使う・Esc・もう一度ホットキーを押すと消える。</summary>
        Toggle
    }

    /// <summary>
    /// 設定の読み書き。中身は「項目名=値」の行が並ぶだけのテキストで、メモ帳でも直せる。
    /// 読めない値は既定に戻す (設定が壊れていても起動できるようにする)。
    /// </summary>
    public sealed class Settings
    {
        /// <summary>設定ファイルが無いときの、押している間だけ出すホットキー (CapsLock 本来の切り替えはしなくなる)。もう片方は「なし」。</summary>
        public const Keys DefaultHotkey = Keys.Capital;

        /// <summary>設定ファイルが無いときのモードキー (ホットキーを押したまま押して、数字キーが効く側を切り替える)。</summary>
        public const Keys DefaultModeKey = Keys.Tab;

        private const string HoldHotkeyName = "HoldHotkey";
        private const string ToggleHotkeyName = "ToggleHotkey";
        // ホットキーが 1 つだった版 (1.1.22 まで) の項目。読むだけで、書かない
        private const string OldHotkeyName = "Hotkey";
        private const string OldHotkeyStyleName = "HotkeyStyle";
        private const string InsertClickName = "InsertClick";
        private const string ModeKeyName = "ModeKey";
        private const string LanguageName = "Language";
        private const string HistoryCountName = "HistoryCount";
        private const string PopupWidthName = "PopupWidth";
        private const string PopupHeightName = "PopupHeight";
        private const string PhraseDialogWidthName = "PhraseDialogWidth";
        private const string PhraseDialogHeightName = "PhraseDialogHeight";

        /// <summary>小窓・定型文の画面の大きさとして読む値の範囲 (96 DPI)。外れた値は 0 (変えていない) にする。</summary>
        private const int MinPopupSide = 100;
        private const int MaxPopupSide = 10000;

        public Settings()
        {
            HoldHotkey = DefaultHotkey;
            ToggleHotkey = Keys.None;
            InsertClick = InsertClick.Double;
            ModeKey = DefaultModeKey;
            Language = UiLanguage.Auto;
            HistoryCount = ClipboardHistory.DefaultItems;
        }

        /// <summary>残すクリップボード履歴の件数 (ピン止めは数えない。ClipboardHistory.MinItems〜MaxItems)。</summary>
        public int HistoryCount { get; set; }

        /// <summary>押している間だけ小窓を出すホットキー。None なら使わない (両方が None にはならない)。</summary>
        public Keys HoldHotkey { get; set; }

        /// <summary>押したら小窓を出したままにするホットキー。None なら使わない (両方が None にはならない)。</summary>
        public Keys ToggleHotkey { get; set; }

        /// <summary>端をつかんで変えた小窓の幅・高さ (96 DPI)。0 なら行数に合わせる (変えていない)。</summary>
        public int PopupWidth { get; set; }
        public int PopupHeight { get; set; }

        /// <summary>端をつかんで変えた、定型文の登録・編集の画面の幅・高さ (96 DPI)。0 なら元の大きさ (変えていない)。</summary>
        public int PhraseDialogWidth { get; set; }
        public int PhraseDialogHeight { get; set; }

        /// <summary>履歴の項目を貼り付ける操作 (ダブルクリック / シングルクリック)。</summary>
        public InsertClick InsertClick { get; set; }

        /// <summary>
        /// 小窓を出している間に押して、数字キーが効く側 (クリップボード履歴 / 定型文) を切り替えるキー。修飾キーは付けない
        /// (ホットキーに Ctrl などが付いていれば、押したままなので自動で同じ修飾キー付きで受け取る)。
        /// </summary>
        public Keys ModeKey { get; set; }

        /// <summary>画面の言葉 (Windows に合わせる / 日本語 / 英語)。</summary>
        public UiLanguage Language { get; set; }

        /// <summary>%LOCALAPPDATA%\Copipe\settings.ini</summary>
        public static string DefaultPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Copipe");
                return Path.Combine(dir, "settings.ini");
            }
        }

        /// <summary>読み込む。ファイルが無い・壊れている・使えないキーなら既定を返す (例外は投げない)。</summary>
        public static Settings Load(string path)
        {
            Settings settings = new Settings();
            try
            {
                if (!File.Exists(path))
                {
                    return settings;
                }

                bool newKeysFound = false;
                Keys holdHotkey = Keys.None;
                Keys toggleHotkey = Keys.None;
                Keys oldHotkey = DefaultHotkey;
                bool oldKeyFound = false;
                bool oldStyleFound = false;
                HotkeyStyle oldStyle = HotkeyStyle.Hold;
                foreach (string line in File.ReadAllLines(path))
                {
                    string trimmed = line.Trim();
                    if (trimmed.Length == 0 || trimmed[0] == '#')
                    {
                        continue;
                    }

                    int separator = trimmed.IndexOf('=');
                    if (separator <= 0)
                    {
                        continue;
                    }

                    string name = trimmed.Substring(0, separator).Trim();
                    string value = trimmed.Substring(separator + 1).Trim();
                    if (string.Equals(name, HoldHotkeyName, StringComparison.OrdinalIgnoreCase))
                    {
                        // None (使わない) も読めない値も「なし」にする。知らないキーを勝手に使い始めないように
                        newKeysFound = true;
                        HotkeyText.TryParse(value, out holdHotkey);
                    }
                    else if (string.Equals(name, ToggleHotkeyName, StringComparison.OrdinalIgnoreCase))
                    {
                        newKeysFound = true;
                        HotkeyText.TryParse(value, out toggleHotkey);
                    }
                    else if (string.Equals(name, OldHotkeyName, StringComparison.OrdinalIgnoreCase))
                    {
                        oldKeyFound = true;
                        Keys keys;
                        // None (使わない) は読まずに既定のままにする。ホットキーが無いと小窓を出せないため
                        // (もっと前の版はダブルタップだけで使えたので None を書いていた)
                        if (HotkeyText.TryParse(value, out keys))
                        {
                            oldHotkey = keys;
                        }
                    }
                    else if (string.Equals(name, OldHotkeyStyleName, StringComparison.OrdinalIgnoreCase))
                    {
                        oldStyleFound = true;
                        // 読めない値は、その版の既定 (Hold) にする
                        oldStyle = string.Equals(value, "Toggle", StringComparison.OrdinalIgnoreCase)
                            ? HotkeyStyle.Toggle : HotkeyStyle.Hold;
                    }
                    else if (string.Equals(name, ModeKeyName, StringComparison.OrdinalIgnoreCase))
                    {
                        Keys keys;
                        if (HotkeyText.TryParse(value, out keys) && HotkeyText.IsValidModeKey(keys))
                        {
                            settings.ModeKey = keys;
                        }
                    }
                    else if (string.Equals(name, LanguageName, StringComparison.OrdinalIgnoreCase))
                    {
                        // 名前だけを受け付ける (Enum.Parse だと "1" のような数字まで読めてしまう)
                        foreach (UiLanguage language in new[] { UiLanguage.Auto, UiLanguage.Japanese, UiLanguage.English })
                        {
                            if (string.Equals(value, language.ToString(), StringComparison.OrdinalIgnoreCase))
                            {
                                settings.Language = language;
                            }
                        }
                    }
                    else if (string.Equals(name, HistoryCountName, StringComparison.OrdinalIgnoreCase))
                    {
                        int count;
                        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out count) &&
                            count >= ClipboardHistory.MinItems && count <= ClipboardHistory.MaxItems)
                        {
                            settings.HistoryCount = count;
                        }
                    }
                    else if (string.Equals(name, PopupWidthName, StringComparison.OrdinalIgnoreCase))
                    {
                        settings.PopupWidth = ParseSide(value);
                    }
                    else if (string.Equals(name, PopupHeightName, StringComparison.OrdinalIgnoreCase))
                    {
                        settings.PopupHeight = ParseSide(value);
                    }
                    else if (string.Equals(name, PhraseDialogWidthName, StringComparison.OrdinalIgnoreCase))
                    {
                        settings.PhraseDialogWidth = ParseSide(value);
                    }
                    else if (string.Equals(name, PhraseDialogHeightName, StringComparison.OrdinalIgnoreCase))
                    {
                        settings.PhraseDialogHeight = ParseSide(value);
                    }
                    else if (string.Equals(name, InsertClickName, StringComparison.OrdinalIgnoreCase))
                    {
                        // 名前だけを受け付ける (Enum.Parse だと "1" のような数字まで読めてしまう)
                        if (string.Equals(value, "Single", StringComparison.OrdinalIgnoreCase))
                        {
                            settings.InsertClick = InsertClick.Single;
                        }
                        else if (string.Equals(value, "Double", StringComparison.OrdinalIgnoreCase))
                        {
                            settings.InsertClick = InsertClick.Double;
                        }
                    }
                }
                if (!newKeysFound)
                {
                    // Hotkey の行だけで HotkeyStyle の行が無い設定ファイルは、押したら出したままだけの版 (1.1.12) が書いたもの。今までの動きのままにする
                    if (oldKeyFound && !oldStyleFound)
                    {
                        oldStyle = HotkeyStyle.Toggle;
                    }
                    // 前の版の設定。キーは今までの出し方の側に引き継ぎ、もう片方は「なし」にする
                    holdHotkey = oldStyle == HotkeyStyle.Hold ? oldHotkey : Keys.None;
                    toggleHotkey = oldStyle == HotkeyStyle.Toggle ? oldHotkey : Keys.None;
                }
                if (toggleHotkey == holdHotkey)
                {
                    // 同じキーは 2 つの出し方に使えない。両方「なし」なら、小窓を出せなくならないよう既定に戻す
                    toggleHotkey = Keys.None;
                    if (holdHotkey == Keys.None)
                    {
                        holdHotkey = DefaultHotkey;
                    }
                }
                settings.HoldHotkey = holdHotkey;
                settings.ToggleHotkey = toggleHotkey;
                // 幅と高さは組で使う。片方だけなら変えていないことにする
                if (settings.PopupWidth == 0 || settings.PopupHeight == 0)
                {
                    settings.PopupWidth = 0;
                    settings.PopupHeight = 0;
                }
                if (settings.PhraseDialogWidth == 0 || settings.PhraseDialogHeight == 0)
                {
                    settings.PhraseDialogWidth = 0;
                    settings.PhraseDialogHeight = 0;
                }
            }
            catch (Exception)
            {
                // 壊れたファイル・読み取り権限が無いなど。設定より起動を優先する
                return new Settings();
            }
            return settings;
        }

        private static int ParseSide(string value)
        {
            int side;
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out side) &&
                   side >= MinPopupSide && side <= MaxPopupSide ? side : 0;
        }

        /// <summary>保存する。フォルダーが無ければ作る。失敗したら例外を投げる (呼び出し側で知らせる)。</summary>
        public void Save(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Lang.T("# Copipe の設定 (メモ帳で編集できます)", "# Copipe settings (you can edit this file in Notepad)"));
            sb.AppendLine(Lang.T("# HoldHotkey: 押している間だけ小窓を出すキー。修飾キー (Ctrl など) は付けられない。None なら使わない。例: F1、Pause、IMENonconvert (無変換)",
                                 "# HoldHotkey: key that shows the popup while held. No modifiers (Ctrl etc.). None = not used. e.g. F1, Pause"));
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture, "{0}={1}", HoldHotkeyName, HotkeyText.ToSetting(HoldHotkey)));
            sb.AppendLine(Lang.T("# ToggleHotkey: 押したら小窓を出したままにするキー (項目を使う・Esc・もう一度押すと消える)。None なら使わない。両方を None にはできない",
                                 "# ToggleHotkey: key that opens the popup until you use an item, press Esc or press the key again. None = not used. At least one of the two keys is required"));
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture, "{0}={1}", ToggleHotkeyName, HotkeyText.ToSetting(ToggleHotkey)));
            sb.AppendLine(Lang.T("# InsertClick: 履歴の項目を貼り付ける操作。Double (ダブルクリック) か Single (シングルクリック)",
                                 "# InsertClick: click to paste an item. Double or Single"));
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture, "{0}={1}", InsertClickName, InsertClick));
            sb.AppendLine(Lang.T("# ModeKey: 小窓を出している間に押して、数字キーが効く側 (クリップボード履歴 / 定型文) を切り替えるキー。例: Tab、F2",
                                 "# ModeKey: key that switches the number keys between clipboard history and snippets in the popup. e.g. Tab, F2"));
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture, "{0}={1}", ModeKeyName, HotkeyText.ToSetting(ModeKey)));
            sb.AppendLine(Lang.T("# Language: 画面の言葉。Auto (Windows の表示言語に合わせる)、Japanese、English",
                                 "# Language: display language. Auto (follow Windows), Japanese or English"));
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture, "{0}={1}", LanguageName, Language));
            sb.AppendLine(Lang.T("# HistoryCount: 残すクリップボード履歴の件数 (ピン止めは数えない)。" + ClipboardHistory.MinItems + "〜" + ClipboardHistory.MaxItems,
                                 "# HistoryCount: number of clipboard history items to keep (pinned items not counted). " +
                                 ClipboardHistory.MinItems + "-" + ClipboardHistory.MaxItems));
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture, "{0}={1}", HistoryCountName, HistoryCount));
            sb.AppendLine(Lang.T("# PopupWidth / PopupHeight: 小窓の端をつかんで変えた大きさ (拡大率 100% のときのピクセル)。0 なら行数に合わせる",
                                 "# PopupWidth / PopupHeight: popup size set by dragging its edges (pixels at 100% scaling). 0 = fit to the rows"));
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture, "{0}={1}", PopupWidthName, PopupWidth));
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture, "{0}={1}", PopupHeightName, PopupHeight));
            sb.AppendLine(Lang.T("# PhraseDialogWidth / PhraseDialogHeight: 定型文の登録・編集の画面の端をつかんで変えた大きさ (拡大率 100% のときのピクセル)。0 なら元の大きさ",
                                 "# PhraseDialogWidth / PhraseDialogHeight: snippet dialog size set by dragging its edges (pixels at 100% scaling). 0 = default size"));
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture, "{0}={1}", PhraseDialogWidthName, PhraseDialogWidth));
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture, "{0}={1}", PhraseDialogHeightName, PhraseDialogHeight));

            // 日本語のコメントが化けないよう BOM 付きの UTF-8 で書く
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }
    }
}
