using System.Text.RegularExpressions;
using System.Windows.Forms;
using Copipe.Services;

namespace Copipe.UI
{
    /// <summary>
    /// 定型文の本文の欄。貼り付けるとき (Ctrl+V・右クリックの「貼り付け」・Shift+Insert。どれも WM_PASTE になる)、
    /// Outlook・Word からコピーした文なら、段落の字下げを行頭の全角スペースにして入れる (WordIndent)。
    /// 標準の TextBox は CRLF しか改行として表示しないので (ブラウザーなどからは LF だけの文が来る)、
    /// 貼り付ける文も最初に入れる文も、改行を CRLF にそろえる。
    /// </summary>
    internal sealed class IndentPasteTextBox : TextBox
    {
        private const int WM_PASTE = 0x0302;

        // CRLF・LF・垂直タブ・改ページ・CR (\n-\r) と、NEL・行区切り・段落区切り
        private static readonly Regex LineBreak = new Regex(@"\r\n|[\n-\r\u0085\u2028\u2029]");

        public override string Text
        {
            get { return base.Text; }
            set { base.Text = ToCrLf(value); }
        }

        private static string ToCrLf(string text)
        {
            return text == null ? null : LineBreak.Replace(text, "\r\n");
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_PASTE && !ReadOnly)
            {
                string text = ClipboardReader.ReadTextKeepingIndent(Handle);
                if (text != null)
                {
                    SelectedText = ToCrLf(text);
                    return;
                }
            }
            base.WndProc(ref m);
        }
    }
}
