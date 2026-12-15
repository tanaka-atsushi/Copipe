using System;
using System.Collections.Generic;

namespace Copipe.Model
{
    /// <summary>
    /// 定型文モードの 1 つの枠の中身。定型文 (表示名と本文) かグループ (名前と枠の並び) のどちらか。
    /// 空きの枠は null で表す。
    /// </summary>
    public sealed class PhraseNode
    {
        private PhraseNode(bool isGroup, string name, string text, string path)
        {
            IsGroup = isGroup;
            Name = name ?? string.Empty;
            Text = text ?? string.Empty;
            Path = path ?? string.Empty;
            Slots = isGroup ? new List<PhraseNode> { null } : null;
        }

        /// <summary>グループを作る。枠は空きが 1 つだけ。</summary>
        public static PhraseNode CreateGroup(string name)
        {
            return new PhraseNode(true, name, null, null);
        }

        /// <summary>
        /// 定型文を作る。title は一覧に出す表示名 (空なら本文の最初の行かファイル名を出す)。
        /// path はファイル・フォルダーのパス (空なら普通の定型文)。
        /// </summary>
        public static PhraseNode CreatePhrase(string title, string text, string path)
        {
            return new PhraseNode(false, title, text, path);
        }

        /// <summary>グループなら true、定型文なら false。</summary>
        public bool IsGroup { get; private set; }

        /// <summary>グループの名前、または定型文の表示名 (空のこともある)。</summary>
        public string Name { get; set; }

        /// <summary>定型文の表示名 (Name と同じ。定型文として読むときの名前)。</summary>
        public string Title
        {
            get { return Name; }
        }

        /// <summary>定型文の本文。グループでは空。</summary>
        public string Text { get; set; }

        /// <summary>
        /// 起動するファイル・フォルダーのパス。空でなければ、選んだとき本文を入力せずこれを開く。
        /// グループでは空。
        /// </summary>
        public string Path { get; set; }

        /// <summary>グループの枠の並び (空きは null。数に上限は無く、末尾に空きが 1 つある)。定型文では null。</summary>
        public List<PhraseNode> Slots { get; private set; }

        /// <summary>
        /// 末尾の空きの枠をちょうど 1 つにする (そこから新しく登録できるように)。途中の空きは残す。
        /// 末尾の空きを足し引きするだけなので、中身のある枠の位置は変わらない。
        /// </summary>
        public void FitSlots()
        {
            int count = Slots.Count;
            while (count > 0 && Slots[count - 1] == null)
            {
                count--;
            }
            Slots.RemoveRange(count, Slots.Count - count);
            Slots.Add(null);
        }

        /// <summary>index 番目の枠の中身。空きの枠と、末尾より後ろは null。</summary>
        public PhraseNode SlotAt(int index)
        {
            return index < Slots.Count ? Slots[index] : null;
        }

        /// <summary>index 番目の枠に入れる。末尾より後ろなら、間を空きの枠で埋める。</summary>
        public void SetSlot(int index, PhraseNode node)
        {
            while (Slots.Count <= index)
            {
                Slots.Add(null);
            }
            Slots[index] = node;
        }

        /// <summary>一覧に出す名前。グループは名前、定型文は表示名か、無ければ本文の最初の空でない行。</summary>
        public string Label
        {
            get
            {
                if (IsGroup || Name.Trim().Length > 0)
                {
                    return Name;
                }
                foreach (string line in Text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None))
                {
                    string trimmed = line.Trim();
                    if (trimmed.Length > 0)
                    {
                        return trimmed;
                    }
                }
                if (Path.Trim().Length > 0)
                {
                    string trimmed = Path.Trim().TrimEnd('\\', '/');
                    int cut = trimmed.LastIndexOfAny(new[] { '\\', '/' });
                    return cut >= 0 ? trimmed.Substring(cut + 1) : trimmed;
                }
                return string.Empty;
            }
        }
    }
}
