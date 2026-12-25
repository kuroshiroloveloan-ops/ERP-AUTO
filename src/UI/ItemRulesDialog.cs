using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using VonmaxErp.Core;

namespace VonmaxErp.UI
{
    public class ItemRulesDialog : Form
    {
        private readonly AppConfig _targetConfig;
        private DataGridView _gridCustomerRules;
        private DataGridView _gridSpecialItems;
        private TextBox _txtTestCustomer;
        private TextBox _txtTestRawCode;
        private Label _lblTestOutput;

        public string CurrentSandboxErpCode { get; private set; }

        public ItemRulesDialog(AppConfig config)
        {
            _targetConfig = config ?? new AppConfig();
            CurrentSandboxErpCode = "";

            Text = "Cấu hình Quy tắc Mã SP theo Khách hàng & Mã đặc biệt";
            Size = new Size(920, 560);
            MinimumSize = new Size(820, 480);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(248, 250, 252);

            BuildLayout();
            PopulateGridsFromConfig();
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
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));

            var tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold)
            };

            var tabCust = new TabPage("1. Quy tắc theo Khách hàng (Mặc định & Mở rộng)");
            tabCust.Controls.Add(BuildCustomerRulesTab());

            var tabSpec = new TabPage("2. Danh sách Mã đặc biệt (Ưu tiên số 1)");
            tabSpec.Controls.Add(BuildSpecialItemsTab());

            tabs.TabPages.Add(tabCust);
            tabs.TabPages.Add(tabSpec);
            root.Controls.Add(tabs, 0, 0);

            // Sandbox live tester panel
            var testBox = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(240, 253, 244),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(10, 8, 10, 6)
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
            _txtTestCustomer = new TextBox { Location = new Point(195, 13), Width = 120, Font = new Font("Segoe UI", 9f), Text = "PIONEER TPV" };
            _txtTestCustomer.TextChanged += delegate { RefreshSandboxPreview(); };

            var lblRaw = new Label { Text = "Mã Liệu Excel:", Font = new Font("Segoe UI", 9f), Location = new Point(325, 16), AutoSize = true };
            _txtTestRawCode = new TextBox { Location = new Point(413, 13), Width = 135, Font = new Font("Segoe UI", 9f), Text = "TYF7482-A/VI" };
            _txtTestRawCode.TextChanged += delegate { RefreshSandboxPreview(); };

            _lblTestOutput = new Label
            {
                Location = new Point(558, 10),
                Size = new Size(320, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(21, 128, 61),
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };

            testBox.Controls.AddRange(new Control[] { lblTry, lblCust, _txtTestCustomer, lblRaw, _txtTestRawCode, _lblTestOutput });
            root.Controls.Add(testBox, 0, 1);

            // Bottom save / cancel bar
            var bottomBar = new Panel { Dock = DockStyle.Fill };
            var lblHint = new Label
            {
                Text = "Lưu ý: Mọi mã của các khách hàng đều tự động bắt đầu bằng tiền tố '" + (_targetConfig.ItemPrefix ?? "4-") + "'.",
                Location = new Point(4, 12),
                AutoSize = true,
                ForeColor = Color.FromArgb(71, 85, 105)
            };

            var btnSave = new Button
            {
                Text = "Lưu & Áp dụng ngay",
                UseMnemonic = false,
                Size = new Size(165, 32),
                Location = new Point(628, 6),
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
                Size = new Size(88, 32),
                Location = new Point(800, 6),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                DialogResult = DialogResult.Cancel
            };

            bottomBar.Width = 890;
            bottomBar.Controls.AddRange(new Control[] { lblHint, btnSave, btnCancel });
            root.Controls.Add(bottomBar, 0, 2);

            Controls.Add(root);
        }

        private Control BuildCustomerRulesTab()
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(6), Font = new Font("Segoe UI", 9f, FontStyle.Regular) };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            var lblInfo = new Label
            {
                Text = "Khi tên Khách hàng trên Excel chứa 'Từ khóa Khách hàng' (VD: PIONEER khớp cả PIONEER TPV & PIONEER TRD), phần mềm tự cắt/thay chuỗi rồi ghép '4-':",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false
            };
            panel.Controls.Add(lblInfo, 0, 0);

            _gridCustomerRules = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ColumnHeadersHeight = 30
            };
            _gridCustomerRules.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Enabled", HeaderText = "Bật", Width = 44 });
            _gridCustomerRules.Columns.Add(new DataGridViewTextBoxColumn { Name = "CustomerPattern", HeaderText = "Từ khóa Khách hàng", Width = 145 });
            _gridCustomerRules.Columns.Add(new DataGridViewTextBoxColumn { Name = "CutFromDelimiter", HeaderText = "Cắt sạch từ ký tự", Width = 115 });
            _gridCustomerRules.Columns.Add(new DataGridViewTextBoxColumn { Name = "ReplaceSource", HeaderText = "Tìm chuỗi", Width = 95 });
            _gridCustomerRules.Columns.Add(new DataGridViewTextBoxColumn { Name = "ReplaceTarget", HeaderText = "Thay bằng", Width = 95 });
            _gridCustomerRules.Columns.Add(new DataGridViewTextBoxColumn { Name = "TrimEndCount", HeaderText = "Bỏ N ký tự cuối", Width = 105 });
            _gridCustomerRules.Columns.Add(new DataGridViewTextBoxColumn { Name = "Note", HeaderText = "Ghi chú", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

            WireLivePreviewOnGrid(_gridCustomerRules);
            panel.Controls.Add(_gridCustomerRules, 0, 1);

            var toolBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            var btnAdd = new Button { Text = "+ Thêm quy tắc Khách hàng", Width = 185, Height = 28 };
            btnAdd.Click += delegate
            {
                int idx = _gridCustomerRules.Rows.Add(true, "", "/", "", "", "0", "");
                _gridCustomerRules.CurrentCell = _gridCustomerRules.Rows[idx].Cells[1];
                _gridCustomerRules.BeginEdit(true);
            };

            var btnDel = new Button { Text = "Xóa dòng đang chọn", Width = 150, Height = 28 };
            btnDel.Click += delegate { DeleteSelectedRows(_gridCustomerRules); RefreshSandboxPreview(); };

            var btnResetPioneer = new Button { Text = "Khôi phục quy tắc Pioneer mặc định", Width = 230, Height = 28 };
            btnResetPioneer.Click += delegate
            {
                bool hasPioneer = false;
                foreach (DataGridViewRow r in _gridCustomerRules.Rows)
                {
                    string pat = Convert.ToString(r.Cells[1].Value ?? "").Trim();
                    if (string.Equals(pat, "PIONEER", StringComparison.OrdinalIgnoreCase))
                    {
                        r.Cells[0].Value = true;
                        r.Cells[2].Value = "/";
                        hasPioneer = true;
                    }
                }
                if (!hasPioneer)
                {
                    _gridCustomerRules.Rows.Insert(0, true, "PIONEER", "/", "", "", "0", "Mặc định Pioneer (TPV/TRD): Cắt sạch từ dấu / trở đi + tiền tố 4-");
                }
                RefreshSandboxPreview();
            };

            toolBar.Controls.AddRange(new Control[] { btnAdd, btnDel, btnResetPioneer });
            panel.Controls.Add(toolBar, 0, 2);
            return panel;
        }

        private Control BuildSpecialItemsTab()
        {
            var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(6), Font = new Font("Segoe UI", 9f, FontStyle.Regular) };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            var lblInfo = new Label
            {
                Text = "Bảng Mã đặc biệt (1-đổi-1) được ưu tiên cao nhất. Để trống cột 'Khách hàng' nếu muốn áp dụng mã đặc biệt đó cho mọi khách hàng:",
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
            _gridSpecialItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "CustomerPattern", HeaderText = "Khách hàng (trống = Tất cả)", Width = 175 });
            _gridSpecialItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "RawItemCode", HeaderText = "Mã Liệu trên Excel", Width = 185 });
            _gridSpecialItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "TargetErpCode", HeaderText = "Mã SP nhập vào ERP", Width = 185 });
            _gridSpecialItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "Note", HeaderText = "Ghi chú", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });

            WireLivePreviewOnGrid(_gridSpecialItems);
            panel.Controls.Add(_gridSpecialItems, 0, 1);

            var toolBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            var btnAdd = new Button { Text = "+ Thêm Mã đặc biệt", Width = 165, Height = 28 };
            btnAdd.Click += delegate
            {
                int idx = _gridSpecialItems.Rows.Add(true, "", "", "4-", "");
                _gridSpecialItems.CurrentCell = _gridSpecialItems.Rows[idx].Cells[2];
                _gridSpecialItems.BeginEdit(true);
            };

            var btnDel = new Button { Text = "Xóa dòng đang chọn", Width = 150, Height = 28 };
            btnDel.Click += delegate { DeleteSelectedRows(_gridSpecialItems); RefreshSandboxPreview(); };

            toolBar.Controls.AddRange(new Control[] { btnAdd, btnDel });
            panel.Controls.Add(toolBar, 0, 2);
            return panel;
        }

        private void PopulateGridsFromConfig()
        {
            _gridCustomerRules.Rows.Clear();
            if (_targetConfig.CustomerRules != null)
            {
                foreach (CustomerItemRule r in _targetConfig.CustomerRules)
                {
                    if (r == null) continue;
                    _gridCustomerRules.Rows.Add(
                        r.Enabled,
                        r.CustomerPattern ?? "",
                        r.CutFromDelimiter ?? "",
                        r.ReplaceSource ?? "",
                        r.ReplaceTarget ?? "",
                        r.TrimEndCount.ToString(CultureInfo.InvariantCulture),
                        r.Note ?? "");
                }
            }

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

        private AppConfig BuildDraftConfigFromGrids()
        {
            var draft = new AppConfig
            {
                ItemPrefix = _targetConfig.ItemPrefix ?? "4-",
                CustomerRules = new List<CustomerItemRule>(),
                SpecialItems = new List<SpecialItemMapping>()
            };

            foreach (DataGridViewRow row in _gridCustomerRules.Rows)
            {
                string pat = Convert.ToString(row.Cells[1].Value ?? "").Trim();
                if (string.IsNullOrEmpty(pat)) continue;
                int trimEnd = 0;
                int.TryParse(Convert.ToString(row.Cells[5].Value ?? "0").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out trimEnd);
                if (trimEnd < 0) trimEnd = 0;

                draft.CustomerRules.Add(new CustomerItemRule
                {
                    Enabled = row.Cells[0].Value is bool ? (bool)row.Cells[0].Value : true,
                    CustomerPattern = pat,
                    CutFromDelimiter = Convert.ToString(row.Cells[2].Value ?? ""),
                    ReplaceSource = Convert.ToString(row.Cells[3].Value ?? ""),
                    ReplaceTarget = Convert.ToString(row.Cells[4].Value ?? ""),
                    TrimEndCount = trimEnd,
                    Note = Convert.ToString(row.Cells[6].Value ?? "").Trim()
                });
            }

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

            return draft;
        }

        private void RefreshSandboxPreview()
        {
            if (_txtTestCustomer == null || _txtTestRawCode == null || _lblTestOutput == null) return;
            AppConfig draft = BuildDraftConfigFromGrids();
            ItemCodeTransformResult res = ItemCodeRuleEngine.Transform(_txtTestRawCode.Text, _txtTestCustomer.Text, draft);
            CurrentSandboxErpCode = res.ErpItemCode;
            _lblTestOutput.Text = string.IsNullOrEmpty(res.AppliedRuleNote)
                ? ("-> Mã SP ERP:  " + res.ErpItemCode)
                : string.Format("-> Mã SP ERP:  {0}  ({1})", res.ErpItemCode, res.AppliedRuleNote);
        }

        private void OnSaveAndApplyClicked(object sender, EventArgs e)
        {
            _gridCustomerRules.EndEdit();
            _gridSpecialItems.EndEdit();

            AppConfig draft = BuildDraftConfigFromGrids();
            _targetConfig.CustomerRules = draft.CustomerRules;
            _targetConfig.SpecialItems = draft.SpecialItems;
            _targetConfig.RulesInitialized = true;

            DialogResult = DialogResult.OK;
            Close();
        }

        private void WireLivePreviewOnGrid(DataGridView grid)
        {
            grid.CurrentCellDirtyStateChanged += delegate
            {
                if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            grid.CellValueChanged += delegate { RefreshSandboxPreview(); };
            grid.CellEndEdit += delegate { RefreshSandboxPreview(); };
        }

        private static void DeleteSelectedRows(DataGridView grid)
        {
            if (grid.SelectedRows.Count > 0)
            {
                foreach (DataGridViewRow r in grid.SelectedRows)
                {
                    if (!r.IsNewRow) grid.Rows.Remove(r);
                }
            }
            else if (grid.CurrentRow != null && !grid.CurrentRow.IsNewRow)
            {
                grid.Rows.Remove(grid.CurrentRow);
            }
        }
    }
}
