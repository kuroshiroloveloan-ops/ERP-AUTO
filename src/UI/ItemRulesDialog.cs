using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using DigiFlowErp.Core;

namespace DigiFlowErp.UI
{
    public class ItemRulesDialog : Form
    {
        private class ModeChoice
        {
            public string Code { get; set; }
            public string Label { get; set; }
            public string Hint { get; set; }
            public override string ToString() { return Label; }
        }

        private static readonly ModeChoice[] AllModes = new ModeChoice[]
        {
            new ModeChoice { Code = CustomerRuleModes.KeepOriginal,      Label = "1. Giữ nguyên mã gốc (chỉ ghép 4-)",                         Hint = "VD: 608642 -> 4-608642; 10202A0589 -> 4-10202A0589" },
            new ModeChoice { Code = CustomerRuleModes.LongestDigits,     Label = "2. Chỉ lấy CỤM SỐ CHÍNH (dãy số dài nhất)",                  Hint = "VD: EVS/EVP C12-769311 -> 4-769311; C02-759058-LS -> 4-759058" },
            new ModeChoice { Code = CustomerRuleModes.AllDigits,         Label = "3. Chỉ lấy TẤT CẢ chữ số 0-9 (bỏ hết chữ cái & dấu)",        Hint = "VD: 1607001201A -> 4-1607001201; AB-12-34 -> 4-1234" },
            new ModeChoice { Code = CustomerRuleModes.BeforeDelimiter,   Label = "4. Lấy phần TRƯỚC ký tự phân cách (cắt bỏ phần sau)",        Hint = "VD: Ký tự '/' -> TYF7482-A/VI thành 4-TYF7482-A" },
            new ModeChoice { Code = CustomerRuleModes.AfterDelimiter,    Label = "5. Lấy phần SAU ký tự phân cách (cắt bỏ phần đầu)",          Hint = "VD: Ký tự '-' -> PB-R1696B12 thành 4-R1696B12" },
            new ModeChoice { Code = CustomerRuleModes.BetweenDelimiters, Label = "6. Lấy phần ở GIỮA 2 ký tự (lấy cả chữ + số ở giữa)",        Hint = "VD: Giữa '-' và '-' -> PA-R1411L12-V thành 4-R1411L12" },
            new ModeChoice { Code = CustomerRuleModes.SegmentByDelimiter,Label = "7. Tách theo dấu phân cách, lấy phần thứ K (1, 2, 3...)",    Hint = "VD: Dấu '-', lấy phần thứ 2 -> C12-769311 ra 4-769311" },
            new ModeChoice { Code = CustomerRuleModes.TrimChars,         Label = "8. Cắt bỏ N ký tự đầu và/hoặc M ký tự cuối",                 Hint = "VD: Bỏ 3 đầu, 2 cuối -> PA-R1411L12-V thành 4-R1411L12" },
            new ModeChoice { Code = CustomerRuleModes.Substring,         Label = "9. Lấy theo vị trí cố định (từ ký tự thứ X, lấy Y ký tự)",   Hint = "VD: Từ vị trí 5, lấy 6 ký tự -> C12-769311 thành 4-769311" },
            new ModeChoice { Code = CustomerRuleModes.RegexExtract,      Label = "10. Lấy theo mẫu biểu thức nâng cao (Regex)",                Hint = "VD: [A-Z]+\\d+[A-Z]+\\d+ -> lấy cụm chữ+số bất kỳ" }
        };

        private readonly AppConfig _targetConfig;
        private readonly List<CustomerItemRule> _draftCustomerRules = new List<CustomerItemRule>();

        private DataGridView _gridCustomerRules;
        private Panel _editorCard;
        private CheckBox _chkRuleEnabled;
        private TextBox _txtCustomerPattern;
        private ComboBox _cmbRuleMode;
        private Label _lblModeHint;

        private Label _lblParam1;
        private TextBox _txtParam1;
        private Label _lblParam2;
        private TextBox _txtParam2;

        private TextBox _txtReplaceSrc;
        private TextBox _txtReplaceDst;
        private TextBox _txtRuleNote;

        private DataGridView _gridSpecialItems;
        private TextBox _txtTestCustomer;
        private TextBox _txtTestRawCode;
        private Label _lblTestOutput;

        private bool _loadingEditor = false;
        private int _selectedRuleIndex = -1;

        public string CurrentSandboxErpCode { get; private set; }

        public ItemRulesDialog(AppConfig config)
        {
            _targetConfig = config ?? new AppConfig();
            CurrentSandboxErpCode = "";

            if (_targetConfig.CustomerRules != null)
            {
                foreach (CustomerItemRule r in _targetConfig.CustomerRules)
                {
                    if (r != null)
                    {
                        CustomerItemRule copy = r.Clone();
                        copy.NormalizeLegacyFields();
                        _draftCustomerRules.Add(copy);
                    }
                }
            }

            Text = "Cấu hình Quy tắc Mã SP theo Khách hàng & Mã đặc biệt";
            Size = new Size(960, 635);
            MinimumSize = new Size(880, 580);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(248, 250, 252);
            AppIconHelper.Apply(this);

            BuildLayout();
            RefreshCustomerRulesGrid(0);
            PopulateSpecialItemsGrid();
            RefreshSandboxPreview();
        }

        public void SetSandboxInputs(string customerName, string rawItemCode)
        {
            _txtTestCustomer.Text = customerName ?? "";
            _txtTestRawCode.Text = rawItemCode ?? "";
            RefreshSandboxPreview();
        }

        private void BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(10)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));

            var tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold)
            };

            var tabCust = new TabPage("1. Quy tắc theo Khách hàng (Linh hoạt 10 kiểu tách mã)");
            tabCust.Controls.Add(BuildCustomerRulesTab());

            var tabSpec = new TabPage("2. Danh sách Mã đặc biệt 1-đổi-1 (Ưu tiên số 1)");
            tabSpec.Controls.Add(BuildSpecialItemsTab());

            tabs.TabPages.Add(tabCust);
            tabs.TabPages.Add(tabSpec);
            root.Controls.Add(tabs, 0, 0);

            // Sandbox live tester panel
            var testBox = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(240, 253, 244),
                BorderStyle = BorderStyle.FixedSingle
            };

            var lblTry = new Label
            {
                Text = "Gõ thử kiểm tra:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 101, 52),
                Location = new Point(10, 16),
                AutoSize = true
            };

            var lblCust = new Label { Text = "Khách hàng:", Font = new Font("Segoe UI", 9f), Location = new Point(120, 16), AutoSize = true };
            _txtTestCustomer = new TextBox { Location = new Point(195, 13), Width = 125, Font = new Font("Segoe UI", 9f), Text = "ESTEC EVP" };
            _txtTestCustomer.TextChanged += delegate { RefreshSandboxPreview(); };

            var lblRaw = new Label { Text = "Mã Liệu Excel:", Font = new Font("Segoe UI", 9f), Location = new Point(330, 16), AutoSize = true };
            _txtTestRawCode = new TextBox { Location = new Point(418, 13), Width = 140, Font = new Font("Segoe UI", 9f), Text = "C12-769311" };
            _txtTestRawCode.TextChanged += delegate { RefreshSandboxPreview(); };

            _lblTestOutput = new Label
            {
                Location = new Point(568, 9),
                Size = new Size(350, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(21, 128, 61),
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            testBox.Controls.AddRange(new Control[] { lblTry, lblCust, _txtTestCustomer, lblRaw, _txtTestRawCode, _lblTestOutput });
            root.Controls.Add(testBox, 0, 1);

            // Bottom save / cancel bar + Export/Import backup buttons
            var bottomBar = new Panel { Dock = DockStyle.Fill };
            var btnExport = new Button
            {
                Text = "Xuất file sao lưu (.json)",
                UseMnemonic = false,
                Size = new Size(165, 30),
                Location = new Point(2, 6)
            };
            btnExport.Click += delegate { ExportRulesToFile(); };

            var btnImport = new Button
            {
                Text = "Nhập file quy tắc (.json)",
                UseMnemonic = false,
                Size = new Size(168, 30),
                Location = new Point(174, 6)
            };
            btnImport.Click += delegate { ImportRulesFromFile(); };

            var lblHint = new Label
            {
                Text = "Mọi mã đều tự ghép tiền tố '" + (_targetConfig.ItemPrefix ?? "4-") + "'.",
                Location = new Point(352, 12),
                AutoSize = true,
                ForeColor = Color.FromArgb(71, 85, 105),
                UseMnemonic = false
            };

            var btnSave = new Button
            {
                Text = "Lưu & Áp dụng ngay",
                UseMnemonic = false,
                Size = new Size(168, 32),
                Location = new Point(665, 5),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(22, 163, 74),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold)
            };
            btnSave.Click += OnSaveAndApplyClicked;

            var btnCancel = new Button
            {
                Text = "Đóng",
                UseMnemonic = false,
                Size = new Size(88, 32),
                Location = new Point(840, 5),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                DialogResult = DialogResult.Cancel
            };

            bottomBar.Width = 930;
            bottomBar.Controls.AddRange(new Control[] { btnExport, btnImport, lblHint, btnSave, btnCancel });
            root.Controls.Add(bottomBar, 0, 2);

            Controls.Add(root);
        }

        private Control BuildCustomerRulesTab()
        {
            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(6),
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 198f));

            // Top list of rules
            _gridCustomerRules = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                ReadOnly = true,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersHeight = 28
            };
            _gridCustomerRules.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Enabled", HeaderText = "Bật", Width = 44 });
            _gridCustomerRules.Columns.Add(new DataGridViewTextBoxColumn { Name = "CustomerPattern", HeaderText = "Từ khóa Khách hàng (cách dấu phẩy)", Width = 190 });
            _gridCustomerRules.Columns.Add(new DataGridViewTextBoxColumn { Name = "RuleSummary", HeaderText = "Quy tắc tách mã đang áp dụng", Width = 310 });
            _gridCustomerRules.Columns.Add(new DataGridViewTextBoxColumn { Name = "Note", HeaderText = "Ghi chú", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

            _gridCustomerRules.SelectionChanged += delegate
            {
                if (_loadingEditor) return;
                if (_gridCustomerRules.CurrentRow != null)
                {
                    LoadRuleIntoEditor(_gridCustomerRules.CurrentRow.Index);
                }
            };
            panel.Controls.Add(_gridCustomerRules, 0, 0);

            // Middle action buttons
            var toolBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 3, 0, 0) };
            var btnAdd = new Button { Text = "+ Thêm quy tắc Khách hàng mới", Width = 205, Height = 28, UseMnemonic = false, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            btnAdd.Click += delegate
            {
                var newRule = new CustomerItemRule
                {
                    Enabled = true,
                    CustomerPattern = "",
                    RuleMode = CustomerRuleModes.KeepOriginal
                };
                _draftCustomerRules.Add(newRule);
                RefreshCustomerRulesGrid(_draftCustomerRules.Count - 1);
                _txtCustomerPattern.Focus();
            };

            var btnDel = new Button { Text = "Xóa quy tắc đang chọn", Width = 160, Height = 28, UseMnemonic = false };
            btnDel.Click += delegate
            {
                if (_selectedRuleIndex >= 0 && _selectedRuleIndex < _draftCustomerRules.Count)
                {
                    _draftCustomerRules.RemoveAt(_selectedRuleIndex);
                    int nextIdx = Math.Min(_selectedRuleIndex, _draftCustomerRules.Count - 1);
                    RefreshCustomerRulesGrid(nextIdx);
                    RefreshSandboxPreview();
                }
            };

            var btnResetDefaults = new Button { Text = "Khôi phục mặc định (Pioneer & ESTEC/EVS/EVP)", Width = 285, Height = 28, UseMnemonic = false };
            btnResetDefaults.Click += delegate
            {
                EnsureBuiltInDefaultRulesInDraft();
                RefreshCustomerRulesGrid(0);
                RefreshSandboxPreview();
            };

            toolBar.Controls.AddRange(new Control[] { btnAdd, btnDel, btnResetDefaults });
            panel.Controls.Add(toolBar, 0, 1);

            // Bottom visual detail editor card
            _editorCard = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(241, 245, 249),
                BorderStyle = BorderStyle.FixedSingle
            };

            var lblCardTitle = new Label
            {
                Text = "Thiết lập chi tiết cho quy tắc đang chọn:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(10, 8),
                AutoSize = true
            };

            _chkRuleEnabled = new CheckBox { Text = "Đang bật áp dụng", Location = new Point(265, 7), AutoSize = true, Checked = true };
            _chkRuleEnabled.CheckedChanged += delegate { CommitEditorChangesToSelectedRule(); };

            var lblPat = new Label { Text = "Từ khóa Khách hàng:", Location = new Point(10, 36), AutoSize = true };
            _txtCustomerPattern = new TextBox { Location = new Point(145, 33), Width = 250 };
            _txtCustomerPattern.TextChanged += delegate
            {
                CommitEditorChangesToSelectedRule();
                if (!string.IsNullOrEmpty(_txtCustomerPattern.Text.Trim()))
                {
                    string firstTok = _txtCustomerPattern.Text.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
                    if (!string.IsNullOrEmpty(firstTok)) _txtTestCustomer.Text = firstTok;
                }
            };

            var lblPatHelp = new Label
            {
                Text = "(Nhập 1 hoặc nhiều từ khóa cách dấu phẩy, VD: ESTEC, EVS, EVP)",
                Location = new Point(402, 36),
                AutoSize = true,
                ForeColor = Color.FromArgb(100, 116, 139)
            };

            var lblMode = new Label { Text = "Kiểu lấy mã:", Location = new Point(10, 68), AutoSize = true };
            _cmbRuleMode = new ComboBox { Location = new Point(145, 65), Width = 365, DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (ModeChoice mc in AllModes) _cmbRuleMode.Items.Add(mc);
            _cmbRuleMode.SelectedIndexChanged += delegate
            {
                UpdateDynamicParameterControlsVisibility();
                CommitEditorChangesToSelectedRule();
            };

            _lblModeHint = new Label
            {
                Location = new Point(518, 68),
                Size = new Size(375, 22),
                ForeColor = Color.FromArgb(3, 105, 161),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
                UseMnemonic = false
            };

            // Dynamic parameter inputs row (y = 100)
            _lblParam1 = new Label { Text = "Tham số 1:", Location = new Point(10, 102), AutoSize = true, UseMnemonic = false };
            _txtParam1 = new TextBox { Location = new Point(185, 99), Width = 140 };
            _txtParam1.TextChanged += delegate { CommitEditorChangesToSelectedRule(); };

            _lblParam2 = new Label { Text = "Tham số 2:", Location = new Point(345, 102), AutoSize = true, UseMnemonic = false };
            _txtParam2 = new TextBox { Location = new Point(510, 99), Width = 120 };
            _txtParam2.TextChanged += delegate { CommitEditorChangesToSelectedRule(); };

            // Extra optional replace & note row (y = 133 & 163)
            var lblRep = new Label { Text = "Xóa/Thay thêm (tùy chọn):", Location = new Point(10, 135), AutoSize = true, UseMnemonic = false };
            var lblFind = new Label { Text = "Tìm:", Location = new Point(182, 135), AutoSize = true };
            _txtReplaceSrc = new TextBox { Location = new Point(214, 132), Width = 105 };
            _txtReplaceSrc.TextChanged += delegate { CommitEditorChangesToSelectedRule(); };

            var lblReplWith = new Label { Text = "Thay bằng:", Location = new Point(330, 135), AutoSize = true };
            _txtReplaceDst = new TextBox { Location = new Point(402, 132), Width = 105 };
            _txtReplaceDst.TextChanged += delegate { CommitEditorChangesToSelectedRule(); };

            var lblNote = new Label { Text = "Ghi chú:", Location = new Point(10, 166), AutoSize = true };
            _txtRuleNote = new TextBox { Location = new Point(145, 163), Width = 740, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _txtRuleNote.TextChanged += delegate { CommitEditorChangesToSelectedRule(); };

            _editorCard.Width = 900;
            _editorCard.Controls.AddRange(new Control[]
            {
                lblCardTitle, _chkRuleEnabled,
                lblPat, _txtCustomerPattern, lblPatHelp,
                lblMode, _cmbRuleMode, _lblModeHint,
                _lblParam1, _txtParam1, _lblParam2, _txtParam2,
                lblRep, lblFind, _txtReplaceSrc, lblReplWith, _txtReplaceDst,
                lblNote, _txtRuleNote
            });
            panel.Controls.Add(_editorCard, 0, 2);

            return panel;
        }

        private void RefreshCustomerRulesGrid(int selectIndex)
        {
            _loadingEditor = true;
            _gridCustomerRules.Rows.Clear();
            for (int i = 0; i < _draftCustomerRules.Count; i++)
            {
                CustomerItemRule r = _draftCustomerRules[i];
                _gridCustomerRules.Rows.Add(
                    r.Enabled,
                    r.CustomerPattern ?? "",
                    r.BuildSummaryDescription(),
                    r.Note ?? "");
            }
            _loadingEditor = false;

            if (_draftCustomerRules.Count > 0)
            {
                int idx = Math.Max(0, Math.Min(selectIndex, _draftCustomerRules.Count - 1));
                _gridCustomerRules.ClearSelection();
                _gridCustomerRules.Rows[idx].Selected = true;
                _gridCustomerRules.CurrentCell = _gridCustomerRules.Rows[idx].Cells[1];
                LoadRuleIntoEditor(idx);
                _editorCard.Enabled = true;
            }
            else
            {
                _selectedRuleIndex = -1;
                _editorCard.Enabled = false;
            }
        }

        private void LoadRuleIntoEditor(int index)
        {
            if (index < 0 || index >= _draftCustomerRules.Count)
            {
                _selectedRuleIndex = -1;
                _editorCard.Enabled = false;
                return;
            }

            _loadingEditor = true;
            _selectedRuleIndex = index;
            _editorCard.Enabled = true;
            CustomerItemRule r = _draftCustomerRules[index];
            r.NormalizeLegacyFields();

            _chkRuleEnabled.Checked = r.Enabled;
            _txtCustomerPattern.Text = r.CustomerPattern ?? "";

            int modeIdx = 0;
            for (int i = 0; i < AllModes.Length; i++)
            {
                if (AllModes[i].Code == r.RuleMode)
                {
                    modeIdx = i;
                    break;
                }
            }
            _cmbRuleMode.SelectedIndex = modeIdx;
            UpdateDynamicParameterControlsVisibility();

            switch (r.RuleMode)
            {
                case CustomerRuleModes.BeforeDelimiter:
                case CustomerRuleModes.AfterDelimiter:
                    _txtParam1.Text = !string.IsNullOrEmpty(r.Delimiter1) ? r.Delimiter1 : (r.CutFromDelimiter ?? "");
                    _txtParam2.Text = "";
                    break;
                case CustomerRuleModes.BetweenDelimiters:
                    _txtParam1.Text = r.Delimiter1 ?? "";
                    _txtParam2.Text = r.Delimiter2 ?? "";
                    break;
                case CustomerRuleModes.SegmentByDelimiter:
                    _txtParam1.Text = r.Delimiter1 ?? "-";
                    _txtParam2.Text = Math.Max(1, r.NumberParam1).ToString(CultureInfo.InvariantCulture);
                    break;
                case CustomerRuleModes.TrimChars:
                    _txtParam1.Text = Math.Max(0, r.TrimStartCount).ToString(CultureInfo.InvariantCulture);
                    _txtParam2.Text = Math.Max(0, r.TrimEndCount).ToString(CultureInfo.InvariantCulture);
                    break;
                case CustomerRuleModes.Substring:
                    _txtParam1.Text = Math.Max(1, r.NumberParam1).ToString(CultureInfo.InvariantCulture);
                    _txtParam2.Text = Math.Max(1, r.NumberParam2).ToString(CultureInfo.InvariantCulture);
                    break;
                case CustomerRuleModes.RegexExtract:
                    _txtParam1.Text = r.RegexPattern ?? "";
                    _txtParam2.Text = "";
                    break;
                default:
                    _txtParam1.Text = "";
                    _txtParam2.Text = "";
                    break;
            }

            _txtReplaceSrc.Text = r.ReplaceSource ?? "";
            _txtReplaceDst.Text = r.ReplaceTarget ?? "";
            _txtRuleNote.Text = r.Note ?? "";
            _loadingEditor = false;
        }

        private void UpdateDynamicParameterControlsVisibility()
        {
            ModeChoice mc = _cmbRuleMode.SelectedItem as ModeChoice;
            string code = mc != null ? mc.Code : CustomerRuleModes.KeepOriginal;
            _lblModeHint.Text = mc != null ? mc.Hint : "";

            _lblParam1.Visible = false;
            _txtParam1.Visible = false;
            _lblParam2.Visible = false;
            _txtParam2.Visible = false;
            _txtParam1.Width = 140;

            switch (code)
            {
                case CustomerRuleModes.BeforeDelimiter:
                    _lblParam1.Text = "Cắt bỏ từ ký tự:";
                    _lblParam1.Visible = true;
                    _txtParam1.Visible = true;
                    break;
                case CustomerRuleModes.AfterDelimiter:
                    _lblParam1.Text = "Lấy phần sau ký tự:";
                    _lblParam1.Visible = true;
                    _txtParam1.Visible = true;
                    break;
                case CustomerRuleModes.BetweenDelimiters:
                    _lblParam1.Text = "Sau ký tự đầu:";
                    _lblParam2.Text = "Trước ký tự cuối:";
                    _lblParam1.Visible = _txtParam1.Visible = true;
                    _lblParam2.Visible = _txtParam2.Visible = true;
                    break;
                case CustomerRuleModes.SegmentByDelimiter:
                    _lblParam1.Text = "Dấu phân cách (VD '-' '/'):";
                    _lblParam2.Text = "Lấy phần thứ (1, 2, 3...):";
                    _lblParam1.Visible = _txtParam1.Visible = true;
                    _lblParam2.Visible = _txtParam2.Visible = true;
                    break;
                case CustomerRuleModes.TrimChars:
                    _lblParam1.Text = "Bỏ N ký tự ĐẦU:";
                    _lblParam2.Text = "Bỏ M ký tự CUỐI:";
                    _lblParam1.Visible = _txtParam1.Visible = true;
                    _lblParam2.Visible = _txtParam2.Visible = true;
                    break;
                case CustomerRuleModes.Substring:
                    _lblParam1.Text = "Từ ký tự thứ (đếm từ 1):";
                    _lblParam2.Text = "Số ký tự cần lấy:";
                    _lblParam1.Visible = _txtParam1.Visible = true;
                    _lblParam2.Visible = _txtParam2.Visible = true;
                    break;
                case CustomerRuleModes.RegexExtract:
                    _lblParam1.Text = "Mẫu Regex cần lấy:";
                    _txtParam1.Width = 380;
                    _lblParam1.Visible = _txtParam1.Visible = true;
                    break;
            }
        }

        private void CommitEditorChangesToSelectedRule()
        {
            if (_loadingEditor || _selectedRuleIndex < 0 || _selectedRuleIndex >= _draftCustomerRules.Count) return;

            CustomerItemRule r = _draftCustomerRules[_selectedRuleIndex];
            ModeChoice mc = _cmbRuleMode.SelectedItem as ModeChoice;
            string mode = mc != null ? mc.Code : CustomerRuleModes.KeepOriginal;

            r.Enabled = _chkRuleEnabled.Checked;
            r.CustomerPattern = (_txtCustomerPattern.Text ?? "").Trim();
            r.RuleMode = mode;
            r.CutFromDelimiter = "";
            r.Delimiter1 = "";
            r.Delimiter2 = "";
            r.NumberParam1 = 1;
            r.NumberParam2 = 0;
            r.TrimStartCount = 0;
            r.TrimEndCount = 0;
            r.RegexPattern = "";

            int n1, n2;
            switch (mode)
            {
                case CustomerRuleModes.BeforeDelimiter:
                    r.Delimiter1 = _txtParam1.Text ?? "";
                    r.CutFromDelimiter = r.Delimiter1;
                    break;
                case CustomerRuleModes.AfterDelimiter:
                    r.Delimiter1 = _txtParam1.Text ?? "";
                    break;
                case CustomerRuleModes.BetweenDelimiters:
                    r.Delimiter1 = _txtParam1.Text ?? "";
                    r.Delimiter2 = _txtParam2.Text ?? "";
                    break;
                case CustomerRuleModes.SegmentByDelimiter:
                    r.Delimiter1 = _txtParam1.Text ?? "";
                    if (int.TryParse((_txtParam2.Text ?? "1").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n1))
                        r.NumberParam1 = Math.Max(1, n1);
                    break;
                case CustomerRuleModes.TrimChars:
                    if (int.TryParse((_txtParam1.Text ?? "0").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n1))
                        r.TrimStartCount = Math.Max(0, n1);
                    if (int.TryParse((_txtParam2.Text ?? "0").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n2))
                        r.TrimEndCount = Math.Max(0, n2);
                    break;
                case CustomerRuleModes.Substring:
                    if (int.TryParse((_txtParam1.Text ?? "1").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n1))
                        r.NumberParam1 = Math.Max(1, n1);
                    if (int.TryParse((_txtParam2.Text ?? "1").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n2))
                        r.NumberParam2 = Math.Max(0, n2);
                    break;
                case CustomerRuleModes.RegexExtract:
                    r.RegexPattern = (_txtParam1.Text ?? "").Trim();
                    break;
            }

            r.ReplaceSource = _txtReplaceSrc.Text ?? "";
            r.ReplaceTarget = _txtReplaceDst.Text ?? "";
            r.Note = (_txtRuleNote.Text ?? "").Trim();

            if (_selectedRuleIndex < _gridCustomerRules.Rows.Count)
            {
                DataGridViewRow row = _gridCustomerRules.Rows[_selectedRuleIndex];
                row.Cells[0].Value = r.Enabled;
                row.Cells[1].Value = r.CustomerPattern;
                row.Cells[2].Value = r.BuildSummaryDescription();
                row.Cells[3].Value = r.Note;
            }

            RefreshSandboxPreview();
        }

        private void EnsureBuiltInDefaultRulesInDraft()
        {
            List<CustomerItemRule> defaults = ItemCodeRuleEngine.CreateDefaultCustomerRules();
            foreach (CustomerItemRule def in defaults)
            {
                bool found = false;
                foreach (CustomerItemRule existing in _draftCustomerRules)
                {
                    if (string.Equals(existing.CustomerPattern, def.CustomerPattern, StringComparison.OrdinalIgnoreCase))
                    {
                        existing.Enabled = true;
                        existing.RuleMode = def.RuleMode;
                        existing.Delimiter1 = def.Delimiter1;
                        existing.CutFromDelimiter = def.CutFromDelimiter;
                        found = true;
                        break;
                    }
                }
                if (!found) _draftCustomerRules.Add(def);
            }
        }

        private Control BuildSpecialItemsTab()
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(6), Font = new Font("Segoe UI", 9f, FontStyle.Regular) };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            var lblInfo = new Label
            {
                Text = "Bảng Mã đặc biệt (1-đổi-1) được ưu tiên cao nhất (đè lên cả quy tắc khách hàng). Để trống cột 'Khách hàng' nếu áp dụng cho mọi khách:",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false
            };
            panel.Controls.Add(lblInfo, 0, 0);

            _gridSpecialItems = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersHeight = 30
            };
            _gridSpecialItems.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Enabled", HeaderText = "Bật", Width = 44 });
            _gridSpecialItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "CustomerPattern", HeaderText = "Khách hàng (trống = Tất cả)", Width = 185 });
            _gridSpecialItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "RawItemCode", HeaderText = "Mã Liệu trên Excel", Width = 185 });
            _gridSpecialItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "TargetErpCode", HeaderText = "Mã SP nhập vào ERP", Width = 185 });
            _gridSpecialItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Note", HeaderText = "Ghi chú", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

            _gridSpecialItems.CurrentCellDirtyStateChanged += delegate
            {
                if (_gridSpecialItems.IsCurrentCellDirty) _gridSpecialItems.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            _gridSpecialItems.CellValueChanged += delegate { RefreshSandboxPreview(); };
            _gridSpecialItems.CellEndEdit += delegate { RefreshSandboxPreview(); };
            panel.Controls.Add(_gridSpecialItems, 0, 1);

            var toolBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            var btnAdd = new Button { Text = "+ Thêm Mã đặc biệt", Width = 165, Height = 28, UseMnemonic = false };
            btnAdd.Click += delegate
            {
                int idx = _gridSpecialItems.Rows.Add(true, "", "", "4-", "");
                _gridSpecialItems.CurrentCell = _gridSpecialItems.Rows[idx].Cells[2];
                _gridSpecialItems.BeginEdit(true);
            };

            var btnDel = new Button { Text = "Xóa dòng đang chọn", Width = 150, Height = 28, UseMnemonic = false };
            btnDel.Click += delegate
            {
                if (_gridSpecialItems.SelectedRows.Count > 0)
                {
                    foreach (DataGridViewRow r in _gridSpecialItems.SelectedRows)
                        if (!r.IsNewRow) _gridSpecialItems.Rows.Remove(r);
                }
                else if (_gridSpecialItems.CurrentRow != null && !_gridSpecialItems.CurrentRow.IsNewRow)
                {
                    _gridSpecialItems.Rows.Remove(_gridSpecialItems.CurrentRow);
                }
                RefreshSandboxPreview();
            };

            toolBar.Controls.AddRange(new Control[] { btnAdd, btnDel });
            panel.Controls.Add(toolBar, 0, 2);
            return panel;
        }

        private void PopulateSpecialItemsGrid()
        {
            _gridSpecialItems.Rows.Clear();
            if (_targetConfig.SpecialItems != null)
            {
                foreach (SpecialItemMapping s in _targetConfig.SpecialItems)
                {
                    if (s == null) continue;
                    _gridSpecialItems.Rows.Add(
                        s.Enabled,
                        s.CustomerPattern ?? "",
                        s.RawItemCode ?? "",
                        s.TargetErpCode ?? "",
                        s.Note ?? "");
                }
            }
        }

        private AppConfig BuildDraftConfig()
        {
            var draft = new AppConfig
            {
                ItemPrefix = _targetConfig.ItemPrefix ?? "4-",
                CustomerRules = new List<CustomerItemRule>(),
                SpecialItems = new List<SpecialItemMapping>()
            };

            foreach (CustomerItemRule r in _draftCustomerRules)
            {
                if (r == null || string.IsNullOrEmpty((r.CustomerPattern ?? "").Trim())) continue;
                draft.CustomerRules.Add(r.Clone());
            }

            if (_gridSpecialItems != null)
            {
                foreach (DataGridViewRow row in _gridSpecialItems.Rows)
                {
                    string raw = Convert.ToString(row.Cells[2].Value ?? "").Trim();
                    string target = Convert.ToString(row.Cells[3].Value ?? "").Trim();
                    if (string.IsNullOrEmpty(raw) || string.IsNullOrEmpty(target) || target == "4-") continue;

                    draft.SpecialItems.Add(new SpecialItemMapping
                    {
                        Enabled = row.Cells[0].Value is bool ? (bool)row.Cells[0].Value : true,
                        CustomerPattern = Convert.ToString(row.Cells[1].Value ?? "").Trim(),
                        RawItemCode = raw,
                        TargetErpCode = ItemCodeRuleEngine.EnsurePrefix(target, draft.ItemPrefix),
                        Note = Convert.ToString(row.Cells[4].Value ?? "").Trim()
                    });
                }
            }

            return draft;
        }

        private void RefreshSandboxPreview()
        {
            if (_txtTestCustomer == null || _txtTestRawCode == null || _lblTestOutput == null) return;
            AppConfig draft = BuildDraftConfig();
            ItemCodeTransformResult res = ItemCodeRuleEngine.Transform(_txtTestRawCode.Text, _txtTestCustomer.Text, draft);
            CurrentSandboxErpCode = res.ErpItemCode;
            _lblTestOutput.Text = string.IsNullOrEmpty(res.AppliedRuleNote)
                ? ("-> Mã SP ERP:  " + res.ErpItemCode)
                : string.Format("-> Mã SP ERP:  {0}  ({1})", res.ErpItemCode, res.AppliedRuleNote);
        }

        private void ExportRulesToFile()
        {
            _gridSpecialItems.EndEdit();
            AppConfig draft = BuildDraftConfig();
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Xuất file sao lưu Quy tắc Khách hàng & Mã đặc biệt";
                sfd.Filter = "JSON Rules (*.json)|*.json";
                sfd.FileName = string.Format("DigiFlow_QuyTacMaSP_{0:yyyyMMdd}.json", DateTime.Now);
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    File.WriteAllText(sfd.FileName, ItemCodeRuleEngine.ExportRulesJson(draft), Encoding.UTF8);
                    MessageBox.Show(this, "Đã xuất file sao lưu quy tắc thành công!\r\nBạn có thể lưu trữ hoặc gửi file này sang máy đồng nghiệp để nạp vào.",
                        "Xuất quy tắc thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void ImportRulesFromFile()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file Quy tắc Khách hàng & Mã đặc biệt (.json)";
                ofd.Filter = "JSON Rules (*.json)|*.json";
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        string json = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                        var tempCfg = new AppConfig { ItemPrefix = _targetConfig.ItemPrefix ?? "4-" };
                        ItemCodeRuleEngine.ImportRulesJson(tempCfg, json);

                        _draftCustomerRules.Clear();
                        if (tempCfg.CustomerRules != null)
                        {
                            foreach (CustomerItemRule r in tempCfg.CustomerRules)
                                if (r != null) _draftCustomerRules.Add(r.Clone());
                        }
                        _targetConfig.SpecialItems = tempCfg.SpecialItems ?? new List<SpecialItemMapping>();

                        RefreshCustomerRulesGrid(0);
                        PopulateSpecialItemsGrid();
                        RefreshSandboxPreview();
                        MessageBox.Show(this, "Đã nạp bộ quy tắc từ file thành công! Hãy kiểm tra và bấm 'Lưu & Áp dụng ngay'.",
                            "Nhập quy tắc thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Không đọc được file quy tắc:\r\n" + ex.Message, "Lỗi file", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnSaveAndApplyClicked(object sender, EventArgs e)
        {
            _gridSpecialItems.EndEdit();
            AppConfig draft = BuildDraftConfig();
            _targetConfig.CustomerRules = draft.CustomerRules;
            _targetConfig.SpecialItems = draft.SpecialItems;
            _targetConfig.RulesInitialized = true;
            _targetConfig.RuleSchemaVersion = 2;

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
