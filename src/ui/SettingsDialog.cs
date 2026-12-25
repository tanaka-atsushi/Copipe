using System;
using System.Drawing;
using System.Windows.Forms;
using Copipe.Services;

namespace Copipe.UI
{
    /// <summary>
    /// 設定画面。ホットキー (出し方ごとに 1 つずつ)・モードキー・貼り付けの操作・履歴の件数・スタートアップへの登録などを変える。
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

        private readonly Button _holdBox;
        private readonly Button _toggleBox;
        private readonly Button _modeKeyBox;
        private readonly Label _note;
        private readonly RadioButton _singleClick;
        private readonly ComboBox _language;
        private readonly NumericUpDown _historyCount;
        private readonly CheckBox _startWithWindows;
        private readonly Button _ok;
        // None は「なし」(その出し方を使わない)
        private Keys _selectedHold;
        private Keys _selectedToggle;
        private Keys _selectedModeKey;
        private bool _pending;

        public SettingsDialog(Keys currentHold, Keys currentToggle, Keys currentModeKey,
                              InsertClick currentInsertClick, UiLanguage currentLanguage)
        {
            _selectedHold = currentHold;
            _selectedToggle = currentToggle;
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
            ClientSize = new Size(Scaled(380), Scaled(538));

            _holdBox = AddHotkeyRow(Lang.T("ホットキー: 押している間だけ小窓を出す", "Hotkey: show the popup while held"),
                                    14, "clearHoldButton", delegate { _selectedHold = Keys.None; });
            // 項目を使う・Esc・もう一度ホットキーを押すと消える
            _toggleBox = AddHotkeyRow(Lang.T("ホットキー: 押したら小窓を出したままにする", "Hotkey: keep the popup open until used"),
                                      90, "clearToggleButton", delegate { _selectedToggle = Keys.None; });

            Label modeKeyLabel = new Label();
            modeKeyLabel.Text = Lang.T("モードキー (小窓で履歴と定型文の側を切り替える)", "Mode key (switches between history / snippets)");
            modeKeyLabel.AutoSize = true;
            modeKeyLabel.Location = new Point(Scaled(16), Scaled(166));
            Controls.Add(modeKeyLabel);

            _modeKeyBox = new Button();
            _modeKeyBox.Font = new Font(Font.FontFamily, Font.SizeInPoints * 1.2f, FontStyle.Bold);
            _modeKeyBox.Bounds = new Rectangle(Scaled(16), Scaled(190), Scaled(348), Scaled(40));
            _modeKeyBox.UseMnemonic = false;
            Controls.Add(_modeKeyBox);

            _note = new Label();
            _note.Text = GuideNote;
            // 長い説明が右端で切れないよう、幅を決めて折り返す (2 行分の高さ。説明はどれも 2 行に収める。広く取ると、ふだんの説明の下に隙間が空く)
            _note.AutoSize = false;
            _note.UseMnemonic = false;
            _note.ForeColor = SystemColors.GrayText;
            _note.Bounds = new Rectangle(Scaled(16), Scaled(238), Scaled(348), Scaled(42));
            Controls.Add(_note);

            Label clickLabel = new Label();
            clickLabel.Text = Lang.T("貼り付けの操作", "Paste with");
            clickLabel.AutoSize = true;
            clickLabel.Location = new Point(Scaled(16), Scaled(292));
            Controls.Add(clickLabel);

            RadioButton doubleClick = new RadioButton();
            doubleClick.Text = Lang.T("ダブルクリック", "Double-click");
            doubleClick.AutoSize = true;
            doubleClick.Location = new Point(Scaled(120), Scaled(290));
            Controls.Add(doubleClick);

            _singleClick = new RadioButton();
            _singleClick.Text = Lang.T("シングルクリック", "Single-click");
            _singleClick.AutoSize = true;
            _singleClick.Location = new Point(Scaled(236), Scaled(290));
            Controls.Add(_singleClick);

            doubleClick.Checked = (currentInsertClick != InsertClick.Single);
            _singleClick.Checked = (currentInsertClick == InsertClick.Single);

            Label historyLabel = new Label();
            historyLabel.Text = Lang.T("履歴の件数", "History size");
            historyLabel.AutoSize = true;
            historyLabel.Location = new Point(Scaled(16), Scaled(330));
            Controls.Add(historyLabel);

            // 残すクリップボード履歴の件数 (ピン止めは数えない)。値は HistoryCount で入れる・読む
            _historyCount = new NumericUpDown();
            _historyCount.Name = "historyCountBox";
            _historyCount.Minimum = ClipboardHistory.MinItems;
            _historyCount.Maximum = ClipboardHistory.MaxItems;
            _historyCount.Value = ClipboardHistory.DefaultItems;
            _historyCount.Bounds = new Rectangle(Scaled(120), Scaled(326), Scaled(80), Scaled(24));
            Controls.Add(_historyCount);

            Label historyUnit = new Label();
            historyUnit.Text = Lang.T("件 (ピン止めは数えない)", "items (excl. pinned)");
            historyUnit.AutoSize = true;
            historyUnit.Location = new Point(Scaled(206), Scaled(330));
            Controls.Add(historyUnit);

            // 欄の名前はいつも Language、言語の名前はその言語で出す (読めない言語になっても戻せるように)
            Label languageLabel = new Label();
            languageLabel.Text = "Language";
            languageLabel.AutoSize = true;
            languageLabel.Location = new Point(Scaled(16), Scaled(368));
            Controls.Add(languageLabel);

            _language = new ComboBox();
            _language.Name = "languageBox";
            _language.DropDownStyle = ComboBoxStyle.DropDownList;
            _language.Items.AddRange(new object[] { Lang.T("自動 (Windows に合わせる)", "Auto (follow Windows)"), "日本語", "English" });
            _language.SelectedIndex = (int)currentLanguage;
            _language.Bounds = new Rectangle(Scaled(120), Scaled(364), Scaled(244), Scaled(24));
            Controls.Add(_language);

            // スタートアップへの登録。値は StartWithWindows で入れる・読む
            _startWithWindows = new CheckBox();
            _startWithWindows.Name = "startupBox";
            _startWithWindows.Text = Lang.T("Windows の起動時に Copipe を起動する", "Start Copipe when Windows starts");
            _startWithWindows.AutoSize = true;
            _startWithWindows.Location = new Point(Scaled(18), Scaled(402));
            Controls.Add(_startWithWindows);

            Label phrasesLabel = new Label();
            phrasesLabel.Text = Lang.T("定型文", "Snippets");
            phrasesLabel.AutoSize = true;
            phrasesLabel.Location = new Point(Scaled(16), Scaled(442));
            Controls.Add(phrasesLabel);

            // 定型文の一括登録・一括編集の画面を開く (開くのは CopipeApp。BulkEditRequested で頼む)
            Button bulk = new Button();
            bulk.Name = "bulkEditButton";
            bulk.Text = Lang.T("まとめて編集...", "Edit in bulk...");
            bulk.Bounds = new Rectangle(Scaled(120), Scaled(436), Scaled(160), Scaled(30));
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
            about.Bounds = new Rectangle(Scaled(16), Scaled(488), Scaled(84), Scaled(30));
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
            _ok.Bounds = new Rectangle(Scaled(188), Scaled(488), Scaled(84), Scaled(30));
            Controls.Add(_ok);

            Button cancel = new Button();
            cancel.Text = Lang.T("キャンセル", "Cancel");
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Bounds = new Rectangle(Scaled(280), Scaled(488), Scaled(84), Scaled(30));
            Controls.Add(cancel);

            AcceptButton = _ok;
            CancelButton = cancel;
            ShowSelectedKeys();
            UpdateState();
        }

        /// <summary>ホットキー 1 つ分の説明・キーの欄・「なしにする」ボタンを top の位置に置き、キーの欄を返す。</summary>
        private Button AddHotkeyRow(string text, int top, string clearName, Action clearKey)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Location = new Point(Scaled(16), Scaled(top));
            Controls.Add(label);

            Button box = new Button();
            box.Font = new Font(Font.FontFamily, Font.SizeInPoints * 1.2f, FontStyle.Bold);
            box.Bounds = new Rectangle(Scaled(16), Scaled(top + 24), Scaled(248), Scaled(40));
            box.UseMnemonic = false;
            Controls.Add(box);

            Button clear = new Button();
            clear.Name = clearName;
            clear.Text = Lang.T("なしにする", "Clear");
            clear.Bounds = new Rectangle(Scaled(272), Scaled(top + 24), Scaled(92), Scaled(40));
            clear.Click += delegate
            {
                clearKey();
                _pending = false;
                ShowSelectedKeys();
                ShowNote(GuideNote, false);
                UpdateState();
                // 続けてキーを押して選び直したり、Enter で確定したりできるように
                box.Focus();
            };
            Controls.Add(clear);
            return box;
        }

        /// <summary>キーの欄に、選ばれているキーを出す。</summary>
        private void ShowSelectedKeys()
        {
            _holdBox.Text = HotkeyText.Display(_selectedHold);
            _toggleBox.Text = HotkeyText.Display(_selectedToggle);
            _modeKeyBox.Text = HotkeyText.Display(_selectedModeKey);
        }

        /// <summary>「まとめて編集...」が押されたとき。引数は、開く画面の持ち主 (この設定画面)。</summary>
        public event Action<IWin32Window> BulkEditRequested;

        /// <summary>OK で閉じたときに選ばれた、押している間だけ出すホットキー (None なら使わない)。</summary>
        public Keys SelectedHoldHotkey
        {
            get { return _selectedHold; }
        }

        /// <summary>OK で閉じたときに選ばれた、押したら出したままにするホットキー (None なら使わない)。</summary>
        public Keys SelectedToggleHotkey
        {
            get { return _selectedToggle; }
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
            (_selectedHold != Keys.None ? _holdBox : _toggleBox).Focus();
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

                if (ActiveControl == _holdBox || ActiveControl == _toggleBox || ActiveControl == _modeKeyBox)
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

                    if (ActiveControl == _holdBox)
                    {
                        CaptureKey(keyData, _holdBox, HotkeyText.IsValid, delegate(Keys key) { _selectedHold = key; });
                    }
                    else if (ActiveControl == _toggleBox)
                    {
                        CaptureKey(keyData, _toggleBox, HotkeyText.IsValid, delegate(Keys key) { _selectedToggle = key; });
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
                ShowSelectedKeys();
                ShowNote(GuideNote, false);
                UpdateState();
            }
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
                // 先に選んだことにしてから確かめる (キーどうしの重なりを、新しいキーで判定するため)
                select(code);
                box.Text = HotkeyText.Display(code);
                // CapsLock をホットキーにすると、そのキー本来の働きが無くなることを知らせる
                string hookNote = (box != _modeKeyBox) ? HotkeyText.HookKeyNote(code) : null;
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
            string problem = KeyProblem();
            // 使えないキーを表示している間は、実際に確定されるキーと食い違うので押させない
            _ok.Enabled = !_pending && problem == null;
            if (_pending)
            {
                return;
            }
            if (problem != null)
            {
                ShowNote(problem, true);
            }
        }

        /// <summary>選ばれているキーの組み合わせでは確定できない理由。確定できるなら null。</summary>
        private string KeyProblem()
        {
            if (_selectedHold == Keys.None && _selectedToggle == Keys.None)
            {
                return Lang.T("ホットキーを両方「なし」にはできません。どちらかのキーを選んでください。",
                              "At least one hotkey is required. Please set one of them.");
            }
            if (_selectedHold == _selectedToggle)
            {
                return Lang.T("2 つのホットキーに同じキーは使えません。どちらかを別のキーにしてください。",
                              "The two hotkeys cannot be the same. Please change one of them.");
            }
            if (HotkeyText.ConflictsWithHotkey(_selectedHold, _selectedModeKey) ||
                HotkeyText.ConflictsWithHotkey(_selectedToggle, _selectedModeKey))
            {
                return Lang.T("ホットキーとモードキーに同じキーは使えません。どちらかを別のキーにしてください。",
                              "A hotkey and the mode key cannot be the same. Please change one of them.");
            }
            return null;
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
                foreach (Button box in new[] { _holdBox, _toggleBox, _modeKeyBox })
                {
                    if (box != null && box.Font != null)
                    {
                        box.Font.Dispose();
                    }
                }
            }
            base.Dispose(disposing);
        }
    }
}
