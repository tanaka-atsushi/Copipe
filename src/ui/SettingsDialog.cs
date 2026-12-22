using System;
using System.Drawing;
using System.Windows.Forms;
using Copipe.Services;

namespace Copipe.UI
{
    /// <summary>
    /// 設定画面。ホットキー・小窓の出し方・モードキー・貼り付けの操作・履歴の件数・スタートアップへの登録などを変える。
    /// キーは押されたキーをその場で取り込む。表示している間、呼び出し側は今のホットキーを
    /// 解除しておくこと (解除しないと、今のキーを押してもここには届かない)。
    /// </summary>
    internal sealed class SettingsDialog : Form
    {
        private static string GuideNote
        {
            get
            {
                return Lang.T("キーの欄を選んでキーを押すと変わります。Enter で確定、Esc で取り消します。",
                                                           "Select a key box and press a key to change it. Enter saves, Esc cancels.");
            }
        }

        private static string ConfirmNote
        {
            get { return Lang.T("このキーでよければ Enter か OK で確定します。", "Press Enter or OK to use this key."); }
        }
        private static readonly Color ErrorColor = Color.FromArgb(0xC0, 0x30, 0x00);

        private readonly Button _hotkeyBox;
        private readonly Button _modeKeyBox;
        private readonly Label _note;
        private readonly RadioButton _toggle;
        private readonly RadioButton _singleClick;
        private readonly ComboBox _language;
        private readonly NumericUpDown _historyCount;
        private readonly CheckBox _startWithWindows;
        private readonly Button _ok;
        private Keys _selected;
        private Keys _selectedModeKey;
        private bool _pending;

        public SettingsDialog(Keys currentHotkey, HotkeyStyle currentStyle, Keys currentModeKey,
                              InsertClick currentInsertClick, UiLanguage currentLanguage)
        {
            _selected = currentHotkey;
            _selectedModeKey = currentModeKey;

            Text = Lang.T("設定", "Settings");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            TopMost = true;
            // IME にキーを横取りされると、無変換キーなどを取り込めない
            ImeMode = ImeMode.Disable;
            KeyPreview = true;
            Font = SystemFonts.MessageBoxFont;
            BackColor = SystemColors.Window;
            ClientSize = new Size(Scaled(380), Scaled(534));

            Label hotkeyLabel = new Label();
            hotkeyLabel.Text = Lang.T("ホットキー (小窓を出すキー)", "Hotkey (shows the popup)");
            hotkeyLabel.AutoSize = true;
            hotkeyLabel.Location = new Point(Scaled(16), Scaled(14));
            Controls.Add(hotkeyLabel);

            _hotkeyBox = new Button();
            _hotkeyBox.Text = HotkeyText.Display(currentHotkey);
            _hotkeyBox.Font = new Font(Font.FontFamily, Font.SizeInPoints * 1.5f, FontStyle.Bold);
            _hotkeyBox.Bounds = new Rectangle(Scaled(16), Scaled(38), Scaled(348), Scaled(50));
            _hotkeyBox.UseMnemonic = false;
            Controls.Add(_hotkeyBox);

            Label modeKeyLabel = new Label();
            modeKeyLabel.Text = Lang.T("モードキー (小窓で履歴と定型文の側を切り替える)", "Mode key (switches between history / snippets)");
            modeKeyLabel.AutoSize = true;
            modeKeyLabel.Location = new Point(Scaled(16), Scaled(100));
            Controls.Add(modeKeyLabel);

            _modeKeyBox = new Button();
            _modeKeyBox.Text = HotkeyText.Display(currentModeKey);
            _modeKeyBox.Font = new Font(Font.FontFamily, Font.SizeInPoints * 1.2f, FontStyle.Bold);
            _modeKeyBox.Bounds = new Rectangle(Scaled(16), Scaled(124), Scaled(348), Scaled(40));
            _modeKeyBox.UseMnemonic = false;
            Controls.Add(_modeKeyBox);

            _note = new Label();
            _note.Text = GuideNote;
            // 長い説明が右端で切れないよう、幅を決めて折り返す (4 行まで入る高さにする。CapsLock などの注意が 4 行になる)
            _note.AutoSize = false;
            _note.UseMnemonic = false;
            _note.ForeColor = SystemColors.GrayText;
            _note.Bounds = new Rectangle(Scaled(16), Scaled(172), Scaled(348), Scaled(68));
            Controls.Add(_note);


            Label styleLabel = new Label();
            styleLabel.Text = Lang.T("小窓の出し方", "Show popup");
            styleLabel.AutoSize = true;
            styleLabel.Location = new Point(Scaled(16), Scaled(250));
            Controls.Add(styleLabel);

            // 同じ入れ物のラジオボタンは 1 つしか選べないので、貼り付けの操作とは別の入れ物に入れる
            Panel stylePanel = new Panel();
            stylePanel.Bounds = new Rectangle(Scaled(120), Scaled(246), Scaled(244), Scaled(24));
            Controls.Add(stylePanel);

            RadioButton hold = new RadioButton();
            hold.Text = Lang.T("押している間", "While held");
            hold.AutoSize = true;
            hold.Location = new Point(0, Scaled(2));
            stylePanel.Controls.Add(hold);

            // 項目を使う・Esc・もう一度ホットキーを押すと消える
            _toggle = new RadioButton();
            _toggle.Text = Lang.T("押したら出したまま", "Until used");
            _toggle.AutoSize = true;
            _toggle.Location = new Point(Scaled(116), Scaled(2));
            stylePanel.Controls.Add(_toggle);

            hold.Checked = (currentStyle != HotkeyStyle.Toggle);
            _toggle.Checked = (currentStyle == HotkeyStyle.Toggle);

            Label clickLabel = new Label();
            clickLabel.Text = Lang.T("貼り付けの操作", "Paste with");
            clickLabel.AutoSize = true;
            clickLabel.Location = new Point(Scaled(16), Scaled(288));
            Controls.Add(clickLabel);

            RadioButton doubleClick = new RadioButton();
            doubleClick.Text = Lang.T("ダブルクリック", "Double-click");
            doubleClick.AutoSize = true;
            doubleClick.Location = new Point(Scaled(120), Scaled(286));
            Controls.Add(doubleClick);

            _singleClick = new RadioButton();
            _singleClick.Text = Lang.T("シングルクリック", "Single-click");
            _singleClick.AutoSize = true;
            _singleClick.Location = new Point(Scaled(236), Scaled(286));
            Controls.Add(_singleClick);

            doubleClick.Checked = (currentInsertClick != InsertClick.Single);
            _singleClick.Checked = (currentInsertClick == InsertClick.Single);

            Label historyLabel = new Label();
            historyLabel.Text = Lang.T("履歴の件数", "History size");
            historyLabel.AutoSize = true;
            historyLabel.Location = new Point(Scaled(16), Scaled(326));
            Controls.Add(historyLabel);

            // 残すクリップボード履歴の件数 (ピン止めは数えない)。値は HistoryCount で入れる・読む
            _historyCount = new NumericUpDown();
            _historyCount.Name = "historyCountBox";
            _historyCount.Minimum = ClipboardHistory.MinItems;
            _historyCount.Maximum = ClipboardHistory.MaxItems;
            _historyCount.Value = ClipboardHistory.DefaultItems;
            _historyCount.Bounds = new Rectangle(Scaled(120), Scaled(322), Scaled(80), Scaled(24));
            Controls.Add(_historyCount);

            Label historyUnit = new Label();
            historyUnit.Text = Lang.T("件 (ピン止めは数えない)", "items (excl. pinned)");
            historyUnit.AutoSize = true;
            historyUnit.Location = new Point(Scaled(206), Scaled(326));
            Controls.Add(historyUnit);

            // 欄の名前はいつも Language、言語の名前はその言語で出す (読めない言語になっても戻せるように)
            Label languageLabel = new Label();
            languageLabel.Text = "Language";
            languageLabel.AutoSize = true;
            languageLabel.Location = new Point(Scaled(16), Scaled(364));
            Controls.Add(languageLabel);

            _language = new ComboBox();
            _language.Name = "languageBox";
            _language.DropDownStyle = ComboBoxStyle.DropDownList;
            _language.Items.AddRange(new object[] { Lang.T("自動 (Windows に合わせる)", "Auto (follow Windows)"), "日本語", "English" });
            _language.SelectedIndex = (int)currentLanguage;
            _language.Bounds = new Rectangle(Scaled(120), Scaled(360), Scaled(244), Scaled(24));
            Controls.Add(_language);

            // スタートアップへの登録。値は StartWithWindows で入れる・読む
            _startWithWindows = new CheckBox();
            _startWithWindows.Name = "startupBox";
            _startWithWindows.Text = Lang.T("Windows の起動時に Copipe を起動する", "Start Copipe when Windows starts");
            _startWithWindows.AutoSize = true;
            _startWithWindows.Location = new Point(Scaled(18), Scaled(398));
            Controls.Add(_startWithWindows);

            Label phrasesLabel = new Label();
            phrasesLabel.Text = Lang.T("定型文", "Snippets");
            phrasesLabel.AutoSize = true;
            phrasesLabel.Location = new Point(Scaled(16), Scaled(438));
            Controls.Add(phrasesLabel);

            // 定型文の一括登録・一括編集の画面を開く (開くのは CopipeApp。BulkEditRequested で頼む)
            Button bulk = new Button();
            bulk.Name = "bulkEditButton";
            bulk.Text = Lang.T("まとめて編集...", "Edit in bulk...");
            bulk.Bounds = new Rectangle(Scaled(120), Scaled(432), Scaled(160), Scaled(30));
            bulk.Click += delegate
            {
                Action<IWin32Window> handler = BulkEditRequested;
                if (handler != null)
                {
                    handler(this);
                }
            };
            Controls.Add(bulk);

            // 設定画面からもバージョンなどを見られるように (トレイのメニューの「Copipe について」と同じ画面)
            Button about = new Button();
            about.Name = "aboutButton";
            about.Text = "About...";
            about.Bounds = new Rectangle(Scaled(16), Scaled(484), Scaled(84), Scaled(30));
            about.Click += delegate
            {
                using (AboutDialog dialog = new AboutDialog())
                {
                    dialog.ShowDialog(this);
                }
            };
            Controls.Add(about);

            _ok = new Button();
            _ok.Text = "OK";
            _ok.DialogResult = DialogResult.OK;
            _ok.Bounds = new Rectangle(Scaled(188), Scaled(484), Scaled(84), Scaled(30));
            Controls.Add(_ok);

            Button cancel = new Button();
            cancel.Text = Lang.T("キャンセル", "Cancel");
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Bounds = new Rectangle(Scaled(280), Scaled(484), Scaled(84), Scaled(30));
            Controls.Add(cancel);

            AcceptButton = _ok;
            CancelButton = cancel;
            UpdateState();
        }

        /// <summary>「まとめて編集...」が押されたとき。引数は、開く画面の持ち主 (この設定画面)。</summary>
        public event Action<IWin32Window> BulkEditRequested;

        /// <summary>OK で閉じたときに選ばれたホットキー。</summary>
        public Keys SelectedHotkey
        {
            get { return _selected; }
        }

        /// <summary>OK で閉じたときに選ばれた小窓の出し方。</summary>
        public HotkeyStyle SelectedHotkeyStyle
        {
            get { return _toggle.Checked ? HotkeyStyle.Toggle : HotkeyStyle.Hold; }
        }

        /// <summary>OK で閉じたときに選ばれたモードキー。</summary>
        public Keys SelectedModeKey
        {
            get { return _selectedModeKey; }
        }


        /// <summary>OK で閉じたときに選ばれた貼り付けの操作。</summary>
        public InsertClick SelectedInsertClick
        {
            get { return _singleClick.Checked ? InsertClick.Single : InsertClick.Double; }
        }

        /// <summary>残すクリップボード履歴の件数。開く前に今の値を入れ、OK で閉じたら選ばれた値を読む。</summary>
        public int HistoryCount
        {
            get { return (int)_historyCount.Value; }
            set { _historyCount.Value = Math.Max(ClipboardHistory.MinItems, Math.Min(ClipboardHistory.MaxItems, value)); }
        }

        /// <summary>Windows の起動時に起動するか。開く前に今の値を入れ、OK で閉じたら選ばれた値を読む。</summary>
        public bool StartWithWindows
        {
            get { return _startWithWindows.Checked; }
            set { _startWithWindows.Checked = value; }
        }

        /// <summary>OK で閉じたときに選ばれた言語。</summary>
        public UiLanguage SelectedLanguage
        {
            get { return (UiLanguage)_language.SelectedIndex; }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 開いた直後はキーを取り込める状態にしておく
            _hotkeyBox.Focus();
        }

        /// <summary>
        /// キーの欄にいる間は、押されたキーをすべて取り込む。
        /// こうしないと F1・Tab・Alt・Enter などが取り込めない。
        /// </summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            const int WM_KEYDOWN = 0x0100;
            const int WM_SYSKEYDOWN = 0x0104;

            if (msg.Msg == WM_KEYDOWN || msg.Msg == WM_SYSKEYDOWN)
            {
                Keys code = keyData & Keys.KeyCode;

                if (code == Keys.Escape)
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                    return true;
                }

                if (ActiveControl == _hotkeyBox || ActiveControl == _modeKeyBox)
                {
                    // Enter は「確定」に使う。ホットキーにしてしまうと、どのアプリでも
                    // Enter が Copipe に奪われて文字入力ができなくなる
                    if (code == Keys.Enter)
                    {
                        if (_ok.Enabled)
                        {
                            DialogResult = DialogResult.OK;
                            Close();
                        }
                        return true;
                    }

                    if (ActiveControl == _hotkeyBox)
                    {
                        CaptureHotkey(keyData);
                    }
                    else
                    {
                        CaptureModeKey(keyData);
                    }
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>
        /// 使えないキーを押して離したときは、選ばれているキーの表示に戻す
        /// (使えないキーが出たまま OK を押せてしまい、表示と実際の設定が食い違うのを防ぐ)。
        /// </summary>
        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (_pending)
            {
                _pending = false;
                _hotkeyBox.Text = HotkeyText.Display(_selected);
                _modeKeyBox.Text = HotkeyText.Display(_selectedModeKey);
                ShowNote(GuideNote, false);
                UpdateState();
            }
        }

        private void CaptureHotkey(Keys keys)
        {
            CaptureKey(keys, _hotkeyBox, HotkeyText.IsValid, delegate(Keys code) { _selected = code; });
        }

        private void CaptureModeKey(Keys keys)
        {
            CaptureKey(keys, _modeKeyBox, HotkeyText.IsValidModeKey, delegate(Keys code) { _selectedModeKey = code; });
        }

        /// <summary>
        /// ホットキーとモードキーの取り込み (ほぼ同じ決まり。違いは isValid で渡す)。修飾キーは付けずに、キーだけを取る。
        /// Ctrl などを押したままキーを押しても、キーだけになる。Ctrl や Shift だけを押したときは何もしない。
        /// 使えるキーなら select で選んだことにし、使えないキーなら理由を出して、離すまで OK を押させない。
        /// </summary>
        private void CaptureKey(Keys keys, Button box, Func<Keys, bool> isValid, Action<Keys> select)
        {
            Keys code = keys & Keys.KeyCode;
            if (isValid(code))
            {
                _pending = false;
                // 先に選んだことにしてから確かめる (ホットキーとモードキーの重なりを、新しいキーで判定するため)
                select(code);
                box.Text = HotkeyText.Display(code);
                // CapsLock をホットキーにすると、そのキー本来の働きが無くなることを知らせる
                string hookNote = (box == _hotkeyBox) ? HotkeyText.HookKeyNote(code) : null;
                if (hookNote != null)
                {
                    ShowNote(hookNote, true);
                }
                else
                {
                    ShowNote(ConfirmNote, false);
                }
                UpdateState();
                return;
            }

            if (!HotkeyText.CannotDetectRelease(code))
            {
                // Ctrl や Shift だけ。キーを押す途中なので、何もしない
                return;
            }

            // 使えないキーは、_pending のままにして OK を押させない
            _pending = true;
            box.Text = HotkeyText.Display(code);
            // 英数・カタカナ ひらがな・半角/全角。押して離しても「押されたまま」に見えるので、
            // 小窓が出たまま消えなくなる
            ShowNote(Lang.T("このキーは、離したことを判定できないため使えません。別のキーを押してください。",
                            "This key cannot be used because its release cannot be detected. Please press another key."), true);
            UpdateState();
        }

        private void ShowNote(string text, bool error)
        {
            _note.Text = text;
            _note.ForeColor = error ? ErrorColor : SystemColors.GrayText;
        }

        private void UpdateState()
        {
            bool conflict = HotkeyText.ConflictsWithHotkey(_selected, _selectedModeKey);
            // 使えないキーを表示している間は、実際に確定されるキーと食い違うので押させない
            _ok.Enabled = !_pending && !conflict && HotkeyText.IsValid(_selected) && HotkeyText.IsValidModeKey(_selectedModeKey);
            if (_pending)
            {
                return;
            }
            if (conflict)
            {
                ShowNote(Lang.T("ホットキーとモードキーに同じキーは使えません。どちらかを別のキーにしてください。",
                                "The hotkey and the mode key cannot be the same. Please change one of them."), true);
            }
        }

        private int Scaled(int value)
        {
            return (int)Math.Round(value * DeviceDpi / 96.0);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // 自分で作った大きめのフォントを片づける
                if (_hotkeyBox != null && _hotkeyBox.Font != null)
                {
                    _hotkeyBox.Font.Dispose();
                }
                if (_modeKeyBox != null && _modeKeyBox.Font != null)
                {
                    _modeKeyBox.Font.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}
