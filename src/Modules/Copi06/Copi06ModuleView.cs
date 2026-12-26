using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using VonmaxErp.Core;
using VonmaxErp.Excel;
using VonmaxErp.UI;
using VonmaxErp.Win32;

namespace VonmaxErp.Modules.Copi06
{
    public class Copi06Module : IErpModule
    {
        private readonly string _auditLogDir;
        public Copi06ModuleView ActiveView { get; private set; }

        public Copi06Module(string auditLogDir)
        {
            _auditLogDir = auditLogDir;
        }

        public string ModuleCode { get { return "COPI06"; } }
        public string DisplayName { get { return "Đơn đặt hàng khách hàng (COPI06)"; } }
        public bool IsReady { get { return true; } }

        public Control CreateView(AppConfig config, string configFilePath, Action<string> logCallback)
        {
            ActiveView = new Copi06ModuleView(config, configFilePath, _auditLogDir, logCallback);
            ActiveView.Dock = DockStyle.Fill;
            return ActiveView;
        }
    }

    public class Copi06ModuleView : UserControl
    {
        private readonly AppConfig _config;
        private readonly string _configPath;
        private readonly string _auditLogDir;
        private readonly Action<string> _log;

        private const int HotkeyIdStopF12 = 0x564D;
        private Panel _fileBar;
        private FlowLayoutPanel _cfgBar;
        private Panel _selBar;
        private TextBox _txtFilePath;
        private ComboBox _cmbSheet;
        private TextBox _txtOrderType;
        private TextBox _txtCustomerCode;
        private TextBox _txtItemPrefix;
        private TextBox _txtUnit;
        private TextBox _txtPricingUnit;
        private ComboBox _cmbSpeed;
        private CheckBox _chkAutoConfirm;
        private ComboBox _cmbCustomerFilter;

        private Label _lblSummary;
        private DataGridView _grid;
        private Button _btnStart;
        private Button _btnStop;
        private Button _btnCopyClip;
        private Button _btnWriteExcel;
        private ProgressBar _progressBar;

        private List<Copi06OrderLine> _lines = new List<Copi06OrderLine>();
        private volatile bool _isRunning = false;
        private volatile bool _cancelRequested = false;
        private bool _suppressGridEvents = false;

        public int LoadedLineCount
        {
            get { return _lines != null ? _lines.Count : 0; }
        }

        public Copi06ModuleView(AppConfig config, string configPath, string auditLogDir, Action<string> logCallback)
        {
            _config = config ?? new AppConfig();
            _configPath = configPath;
            _auditLogDir = auditLogDir;
            _log = logCallback;

            AllowDrop = true;
            DragEnter += OnViewDragEnter;
            DragDrop += OnViewDragDrop;

            InitializeLayout();
            LoadConfigIntoControls();
        }

        private void InitializeLayout()
        {
            BackColor = Color.FromArgb(248, 250, 252);
            Font = new Font("Segoe UI", 9f);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(8, 6, 8, 6)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));

            // Row 0: File picker bar
            _fileBar = new Panel { Dock = DockStyle.Fill };
            var fileBar = _fileBar;
            var lblFile = new Label { Text = "File Excel:", AutoSize = true, Location = new Point(2, 9), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            _txtFilePath = new TextBox { Location = new Point(70, 6), Width = 420, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, ReadOnly = false };

            var btnBrowse = CreateButton("Chọn file...", new Point(498, 4), new Size(92, 28), Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowse.Click += delegate { BrowseExcelFile(); };

            var btnLatest = CreateButton("Mở file mới nhất", new Point(596, 4), new Size(126, 28), Color.FromArgb(224, 242, 254), Color.FromArgb(3, 105, 161));
            btnLatest.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnLatest.Click += delegate { OpenLatestDailyOrderFile(); };

            var btnReload = CreateButton("Tải lại", new Point(728, 4), new Size(64, 28), Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnReload.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnReload.Click += delegate { if (!string.IsNullOrEmpty(_txtFilePath.Text)) LoadExcelFile(_txtFilePath.Text.Trim()); };

            var lblSheet = new Label { Text = "Sheet:", AutoSize = true, Location = new Point(800, 9), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _cmbSheet = new ComboBox { Location = new Point(844, 5), Width = 115, DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _cmbSheet.SelectedIndexChanged += delegate
            {
                if (!_suppressGridEvents && File.Exists(_txtFilePath.Text.Trim()) && _cmbSheet.SelectedItem != null)
                {
                    LoadSheetData(_txtFilePath.Text.Trim(), _cmbSheet.SelectedItem.ToString());
                }
            };

            fileBar.Width = 970;
            fileBar.Controls.AddRange(new Control[] { lblFile, _txtFilePath, btnBrowse, btnLatest, btnReload, lblSheet, _cmbSheet });
            root.Controls.Add(fileBar, 0, 0);

            // Row 1: ERP settings + Check COPI06 button
            _cfgBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(4, 4, 4, 2)
            };
            var cfgBar = _cfgBar;

            _txtOrderType = new TextBox { Width = 36, Margin = new Padding(1, 2, 2, 0) };
            _txtCustomerCode = new TextBox { Width = 42, Margin = new Padding(1, 2, 2, 0) };
            _txtItemPrefix = new TextBox { Width = 28, Margin = new Padding(1, 2, 2, 0) };
            _txtUnit = new TextBox { Width = 36, Margin = new Padding(1, 2, 2, 0) };
            _txtPricingUnit = new TextBox { Width = 34, Margin = new Padding(1, 2, 2, 0) };
            _cmbSpeed = new ComboBox { Width = 62, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(1, 2, 2, 0) };
            _cmbSpeed.Items.AddRange(new object[] { "Chậm", "Chuẩn", "Nhanh" });

            _chkAutoConfirm = new CheckBox
            {
                Text = "Tự Xác nhận",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 83, 9),
                Margin = new Padding(3, 4, 2, 0)
            };

            EventHandler saveCfgHandler = delegate { SaveControlsIntoConfig(); };
            _txtOrderType.Leave += saveCfgHandler;
            _txtCustomerCode.Leave += saveCfgHandler;
            _txtItemPrefix.Leave += delegate
            {
                SaveControlsIntoConfig();
                ReapplyRulesAndRefreshGrid();
            };
            _txtUnit.Leave += saveCfgHandler;
            _txtPricingUnit.Leave += saveCfgHandler;
            _cmbSpeed.SelectedIndexChanged += saveCfgHandler;
            _chkAutoConfirm.CheckedChanged += saveCfgHandler;

            var btnRules = CreateButton("Quy tắc KH & Mã ĐB", Point.Empty, new Size(132, 25), Color.FromArgb(254, 243, 199), Color.FromArgb(146, 64, 14));
            btnRules.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            btnRules.Margin = new Padding(3, 0, 0, 0);
            btnRules.Click += delegate { OpenItemRulesManager(); };

            var btnAddSpecial = CreateButton("+ Mã đặc biệt", Point.Empty, new Size(88, 25), Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52));
            btnAddSpecial.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            btnAddSpecial.Margin = new Padding(3, 0, 0, 0);
            btnAddSpecial.Click += delegate { OpenQuickSpecialItemForSelectedOrBlank(); };

            var btnProbeErp = CreateButton("Kiểm tra COPI06", Point.Empty, new Size(104, 25), Color.FromArgb(238, 242, 255), Color.FromArgb(67, 56, 202));
            btnProbeErp.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            btnProbeErp.Margin = new Padding(3, 0, 0, 0);
            btnProbeErp.Click += delegate { RunProbeCopi06(); };

            cfgBar.Controls.Add(MakeInlineLabel("Loại:"));
            cfgBar.Controls.Add(_txtOrderType);
            cfgBar.Controls.Add(MakeInlineLabel("Mã KH:"));
            cfgBar.Controls.Add(_txtCustomerCode);
            cfgBar.Controls.Add(MakeInlineLabel("Tiền tố:"));
            cfgBar.Controls.Add(_txtItemPrefix);
            cfgBar.Controls.Add(MakeInlineLabel("ĐV:"));
            cfgBar.Controls.Add(_txtUnit);
            cfgBar.Controls.Add(MakeInlineLabel("ĐV giá:"));
            cfgBar.Controls.Add(_txtPricingUnit);
            cfgBar.Controls.Add(MakeInlineLabel("Tốc độ:"));
            cfgBar.Controls.Add(_cmbSpeed);
            cfgBar.Controls.Add(_chkAutoConfirm);
            cfgBar.Controls.Add(btnRules);
            cfgBar.Controls.Add(btnAddSpecial);
            cfgBar.Controls.Add(btnProbeErp);
            root.Controls.Add(cfgBar, 0, 1);

            // Row 2: Quick selection bar + Customer filter + Summary label
            _selBar = new Panel { Dock = DockStyle.Fill };
            var selBar = _selBar;
            var btnSelNew = CreateButton("Chọn đơn mới", new Point(0, 3), new Size(105, 26), Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnSelNew.Click += delegate { SelectLines(mode: "new"); };

            var btnSelAll = CreateButton("Chọn hết", new Point(110, 3), new Size(72, 26), Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnSelAll.Click += delegate { SelectLines(mode: "all"); };

            var btnSelNone = CreateButton("Bỏ hết", new Point(187, 3), new Size(64, 26), Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnSelNone.Click += delegate { SelectLines(mode: "none"); };

            var btnToggleHighlight = CreateButton("Chỉ tích dòng bôi đen", new Point(256, 3), new Size(146, 26), Color.FromArgb(241, 245, 249), Color.FromArgb(15, 23, 42));
            btnToggleHighlight.Click += delegate { SelectHighlightedRowsOnly(); };

            var lblFilterCust = new Label { Text = "Chọn riêng KH:", AutoSize = true, Location = new Point(410, 8), ForeColor = Color.FromArgb(51, 65, 85) };
            _cmbCustomerFilter = new ComboBox { Location = new Point(500, 4), Width = 135, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbCustomerFilter.Items.Add("-- Tất cả KH --");
            _cmbCustomerFilter.SelectedIndex = 0;
            _cmbCustomerFilter.SelectedIndexChanged += delegate
            {
                if (_suppressGridEvents || _isRunning || _cmbCustomerFilter.SelectedIndex <= 0) return;
                string targetCust = _cmbCustomerFilter.SelectedItem.ToString();
                foreach (Copi06OrderLine l in _lines)
                {
                    l.Selected = !l.HasBlockingError &&
                                 string.IsNullOrEmpty(l.GetEffectiveErpOrderNo()) &&
                                 string.Equals(l.CustomerName, targetCust, StringComparison.OrdinalIgnoreCase);
                }
                RefreshGridStatusOnly();
            };

            _lblSummary = new Label
            {
                Text = "Chưa nạp file Excel (có thể kéo-thả file .xlsx trực tiếp vào đây).",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(642, 4),
                Size = new Size(324, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 118, 110),
                UseMnemonic = false
            };

            selBar.Width = 970;
            selBar.Controls.AddRange(new Control[] { btnSelNew, btnSelAll, btnSelNone, btnToggleHighlight, lblFilterCust, _cmbCustomerFilter, _lblSummary });
            root.Controls.Add(selBar, 0, 2);

            // Row 3: DataGridView
            _grid = BuildGrid();
            root.Controls.Add(_grid, 0, 3);

            // Row 4: Action bar
            var actBar = new Panel { Dock = DockStyle.Fill };
            _btnStart = CreateButton("▶ BẮT ĐẦU NHẬP VÀO COPI06", new Point(0, 6), new Size(235, 34), Color.FromArgb(22, 163, 74), Color.White);
            _btnStart.Font = new Font("Segoe UI", 9.75f, FontStyle.Bold);
            _btnStart.Click += delegate { StartAutomationAsync(); };

            _btnStop = CreateButton("■ DỪNG (ESC / F12)", new Point(243, 6), new Size(150, 34), Color.FromArgb(220, 38, 38), Color.White);
            _btnStop.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _btnStop.Enabled = false;
            _btnStop.Click += delegate
            {
                _cancelRequested = true;
                AppendLog("Đang gửi tín hiệu dừng khẩn cấp...");
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(402, 11),
                Size = new Size(165, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _btnCopyClip = CreateButton("Copy cột Loại + Mã ĐĐH", new Point(576, 6), new Size(185, 34), Color.FromArgb(224, 242, 254), Color.FromArgb(3, 105, 161));
            _btnCopyClip.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnCopyClip.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _btnCopyClip.Click += delegate { CopyColumnsLMToClipboard(); };

            _btnWriteExcel = CreateButton("Ghi Mã ĐĐH vào file Excel", new Point(768, 6), new Size(200, 34), Color.FromArgb(30, 64, 175), Color.White);
            _btnWriteExcel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnWriteExcel.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _btnWriteExcel.Click += delegate { WriteAssignedOrderNosBackToExcel(); };

            actBar.Width = 970;
            actBar.Controls.AddRange(new Control[] { _btnStart, _btnStop, _progressBar, _btnCopyClip, _btnWriteExcel });
            root.Controls.Add(actBar, 0, 4);

            Controls.Add(root);
        }

        private DataGridView BuildGrid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                ColumnHeadersHeight = 30
            };

            // Enable DoubleBuffered to eliminate flicker on large sheets
            PropertyInfo dbProp = typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
            if (dbProp != null) dbProp.SetValue(g, true, null);

            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            g.EnableHeadersVisualStyles = false;

            g.Columns.Add(new DataGridViewCheckBoxColumn { Name = "Selected", HeaderText = "Nhập", Width = 44, ReadOnly = false });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "ExcelRow", HeaderText = "Dòng", Width = 46, ReadOnly = true });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "OrderDate", HeaderText = "Ngày CT", Width = 80, ReadOnly = true });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "CustomerPo", HeaderText = "Số ĐH của KH (PO)", Width = 132, ReadOnly = true });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "ErpItemCode", HeaderText = "Mã SP ERP", Width = 108, ReadOnly = true });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "CustomerName", HeaderText = "Khách hàng", Width = 96, ReadOnly = true });

            var colQty = new DataGridViewTextBoxColumn { Name = "QuantityPcs", HeaderText = "SL đặt (pcs)", Width = 86, ReadOnly = true };
            colQty.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            g.Columns.Add(colQty);

            var colKg = new DataGridViewTextBoxColumn { Name = "WeightKg", HeaderText = "TL (KG)", Width = 66, ReadOnly = true };
            colKg.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            g.Columns.Add(colKg);

            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "DeliveryDate", HeaderText = "Ngày giao", Width = 80, ReadOnly = true });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "ErpOrderNo", HeaderText = "Mã ĐĐH ERP", Width = 102, ReadOnly = true });
            g.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "Trạng thái / Kiểm tra", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 155, ReadOnly = true });

            g.CurrentCellDirtyStateChanged += delegate
            {
                if (g.IsCurrentCellDirty) g.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            g.CellValueChanged += OnGridCellValueChanged;

            var ctxMenu = new ContextMenuStrip();
            var miQuickSpec = new ToolStripMenuItem("Đặt Mã SP ERP đặc biệt cho mã đang chọn...");
            miQuickSpec.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            miQuickSpec.Click += delegate { OpenQuickSpecialItemForSelectedOrBlank(); };

            var miSet2202 = new ToolStripMenuItem("Đổi Loại ĐĐH -> 2202 (Đơn bù) cho dòng đang bôi đen");
            miSet2202.Click += delegate { SetOrderTypeForHighlightedRows("2202"); };

            var miSet2201 = new ToolStripMenuItem("Đổi Loại ĐĐH -> 2201 (Đơn thường) cho dòng đang bôi đen");
            miSet2201.Click += delegate { SetOrderTypeForHighlightedRows("2201"); };

            var miOpenRules = new ToolStripMenuItem("Mở bảng Quy tắc Khách hàng & Mã đặc biệt...");
            miOpenRules.Click += delegate { OpenItemRulesManager(); };

            ctxMenu.Items.Add(miQuickSpec);
            ctxMenu.Items.Add(new ToolStripSeparator());
            ctxMenu.Items.Add(miSet2202);
            ctxMenu.Items.Add(miSet2201);
            ctxMenu.Items.Add(new ToolStripSeparator());
            ctxMenu.Items.Add(miOpenRules);
            g.ContextMenuStrip = ctxMenu;

            g.CellMouseDown += delegate(object s, DataGridViewCellMouseEventArgs ev)
            {
                if (ev.Button == MouseButtons.Right && ev.RowIndex >= 0 && ev.RowIndex < g.Rows.Count)
                {
                    g.ClearSelection();
                    g.Rows[ev.RowIndex].Selected = true;
                    g.CurrentCell = g.Rows[ev.RowIndex].Cells[Math.Max(0, ev.ColumnIndex)];
                }
            };

            return g;
        }

        private void OnGridCellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_suppressGridEvents || e.RowIndex < 0 || e.RowIndex >= _lines.Count) return;
            if (e.ColumnIndex == 0)
            {
                object val = _grid.Rows[e.RowIndex].Cells[0].Value;
                bool isChecked = val is bool && (bool)val;
                if (_lines[e.RowIndex].HasBlockingError && isChecked)
                {
                    _suppressGridEvents = true;
                    _grid.Rows[e.RowIndex].Cells[0].Value = false;
                    _suppressGridEvents = false;
                    MessageBox.Show("Dòng này đang thiếu dữ liệu bắt buộc (" + _lines[e.RowIndex].ValidationWarning + ") nên không thể tích nhập.",
                        "Cảnh báo dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _lines[e.RowIndex].Selected = isChecked;
                UpdateSummaryLabel();
            }
        }

        public void LoadExcelFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                MessageBox.Show("Không tìm thấy file Excel:\r\n" + filePath, "Lỗi mở file", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                SaveControlsIntoConfig();
                _txtFilePath.Text = filePath;
                _config.LastOpenedExcelPath = filePath;
                _config.Save(_configPath);

                List<string> sheets = XlsxWorkbook.GetSheetNames(filePath);
                _suppressGridEvents = true;
                _cmbSheet.Items.Clear();
                foreach (string s in sheets) _cmbSheet.Items.Add(s);
                if (_cmbSheet.Items.Count > 0) _cmbSheet.SelectedIndex = 0;
                _suppressGridEvents = false;

                if (sheets.Count > 0)
                {
                    LoadSheetData(filePath, sheets[0]);
                }
            }
            catch (Exception ex)
            {
                AppendLog("[LỖI ĐỌC EXCEL] " + ex.Message);
                MessageBox.Show("Không đọc được file Excel:\r\n" + ex.Message, "Lỗi Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadSheetData(string filePath, string sheetName)
        {
            XlsxSheetData sheetData = XlsxWorkbook.ReadSheet(filePath, sheetName);
            _lines = Copi06OrderParser.ParseSheet(sheetData, _config, filePath);

            if (_cmbCustomerFilter != null)
            {
                _suppressGridEvents = true;
                _cmbCustomerFilter.Items.Clear();
                _cmbCustomerFilter.Items.Add("-- Tất cả KH --");
                foreach (string c in _lines.Select(l => l.CustomerName).Where(s => !string.IsNullOrEmpty(s)).Distinct())
                {
                    _cmbCustomerFilter.Items.Add(c);
                }
                _cmbCustomerFilter.SelectedIndex = 0;
                _suppressGridEvents = false;
            }

            PopulateGridFromLines();

            int newCount = _lines.Count(l => l.Selected);
            int existCount = _lines.Count(l => !string.IsNullOrEmpty(l.ExistingErpOrderNo));
            int compCount = _lines.Count(l => l.GetEffectiveOrderType(_config.DefaultOrderType) == "2202");
            string compNote = compCount > 0 ? string.Format(" [Phát hiện Đơn bù -> Loại ĐĐH 2202 cho {0} dòng]", compCount) : "";
            AppendLog(string.Format("Đã nạp file [{0}] (Sheet: {1}) -> Tổng {2} dòng ({3} dòng mới chờ nhập, {4} dòng đã có Mã ĐĐH).{5}",
                Path.GetFileName(filePath), sheetName, _lines.Count, newCount, existCount, compNote));
        }

        private void SetOrderTypeForHighlightedRows(string orderType)
        {
            if (_isRunning || _grid.SelectedRows.Count == 0) return;
            foreach (DataGridViewRow r in _grid.SelectedRows)
            {
                if (r.Index >= 0 && r.Index < _lines.Count)
                {
                    _lines[r.Index].ExistingOrderType = orderType;
                    if (string.IsNullOrEmpty(_lines[r.Index].AssignedErpOrderNo))
                    {
                        _lines[r.Index].RunStatus = "Chờ nhập (Loại ĐĐH: " + orderType + ")";
                    }
                }
            }
            RefreshGridStatusOnly();
        }

        private void PopulateGridFromLines()
        {
            _suppressGridEvents = true;
            _grid.Rows.Clear();

            for (int i = 0; i < _lines.Count; i++)
            {
                Copi06OrderLine l = _lines[i];
                int idx = _grid.Rows.Add(
                    l.Selected,
                    "#" + l.ExcelRow.ToString(CultureInfo.InvariantCulture),
                    l.OrderDateErp,
                    l.CustomerPo,
                    l.ErpItemCode,
                    l.CustomerName,
                    l.QuantityPcs.ToString("N0", CultureInfo.InvariantCulture),
                    l.ExpectedWeightKg.HasValue ? l.ExpectedWeightKg.Value.ToString("N1", CultureInfo.InvariantCulture) : "",
                    l.DeliveryDateErp,
                    l.GetEffectiveErpOrderNo(),
                    l.RunStatus
                );
                ApplyRowColor(_grid.Rows[idx], l);
            }

            _suppressGridEvents = false;
            UpdateSummaryLabel();
        }

        private void RefreshGridStatusOnly()
        {
            _suppressGridEvents = true;
            for (int i = 0; i < _lines.Count && i < _grid.Rows.Count; i++)
            {
                Copi06OrderLine l = _lines[i];
                DataGridViewRow row = _grid.Rows[i];
                row.Cells[0].Value = l.Selected;
                row.Cells[4].Value = l.ErpItemCode;
                row.Cells[9].Value = l.GetEffectiveErpOrderNo();
                row.Cells[10].Value = l.RunStatus;
                ApplyRowColor(row, l);
            }
            _suppressGridEvents = false;
            UpdateSummaryLabel();
        }

        private static void ApplyRowColor(DataGridViewRow row, Copi06OrderLine line)
        {
            if (line.HasBlockingError || (line.RunStatus != null && line.RunStatus.StartsWith("Lỗi")) || (line.RunStatus != null && line.RunStatus.StartsWith("Dừng:")))
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(153, 27, 27);
            }
            else if (!string.IsNullOrEmpty(line.AssignedErpOrderNo))
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(220, 252, 231);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(22, 101, 52);
            }
            else if (!string.IsNullOrEmpty(line.ExistingErpOrderNo))
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(100, 116, 139);
            }
            else if (!string.IsNullOrEmpty(line.ValidationWarning))
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(254, 249, 195);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(133, 77, 14);
            }
            else
            {
                row.DefaultCellStyle.BackColor = Color.White;
                row.DefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
            }
        }

        private void UpdateSummaryLabel()
        {
            List<Copi06OrderBatch> batches = Copi06OrderParser.BuildBatches(_lines, _config);
            int lineCount = batches.Sum(b => b.Lines.Count);
            decimal totalQty = batches.Sum(b => b.TotalQuantityPcs);
            List<string> custTurns = batches
                .Select(b => string.IsNullOrEmpty(b.CustomerName) ? "KH" : b.CustomerName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (custTurns.Count <= 1)
            {
                _lblSummary.Text = string.Format("Đang chọn: {0} đơn ERP ({1} dòng) — Tổng SL: {2:N0} pcs",
                    batches.Count, lineCount, totalQty);
            }
            else
            {
                string turnPreview = custTurns.Count <= 3
                    ? string.Join(" -> ", custTurns.ToArray())
                    : string.Format("{0} -> {1} (+{2} KH)", custTurns[0], custTurns[1], custTurns.Count - 2);
                _lblSummary.Text = string.Format("{0} KH ({1}) | {2} đơn ({3:N0} pcs)",
                    custTurns.Count, turnPreview, batches.Count, totalQty);
            }
        }

        private void SelectLines(string mode)
        {
            if (_isRunning) return;
            foreach (Copi06OrderLine l in _lines)
            {
                if (l.HasBlockingError)
                {
                    l.Selected = false;
                    continue;
                }
                if (mode == "all") l.Selected = true;
                else if (mode == "none") l.Selected = false;
                else if (mode == "new") l.Selected = string.IsNullOrEmpty(l.GetEffectiveErpOrderNo());
            }
            RefreshGridStatusOnly();
        }

        private void SelectHighlightedRowsOnly()
        {
            if (_isRunning || _grid.SelectedRows.Count == 0) return;
            var indices = new HashSet<int>();
            foreach (DataGridViewRow r in _grid.SelectedRows) indices.Add(r.Index);

            for (int i = 0; i < _lines.Count; i++)
            {
                _lines[i].Selected = !_lines[i].HasBlockingError && indices.Contains(i);
            }
            RefreshGridStatusOnly();
        }

        public bool IsConfigToolbarFullyVisible()
        {
            if (_cfgBar == null || _cfgBar.Controls.Count == 0) return false;
            PerformLayout();
            _cfgBar.PerformLayout();
            foreach (Control c in _cfgBar.Controls)
            {
                if (c.Right > _cfgBar.ClientSize.Width || c.Bottom > _cfgBar.ClientSize.Height)
                {
                    return false;
                }
            }
            return true;
        }

        public string GetDisplayedErpItemCode(int rowIndex)
        {
            if (_grid == null || rowIndex < 0 || rowIndex >= _grid.Rows.Count) return "";
            return Convert.ToString(_grid.Rows[rowIndex].Cells[4].Value ?? "");
        }

        public void ReapplyRulesAndRefreshGrid()
        {
            if (_lines == null || _lines.Count == 0) return;
            Copi06OrderParser.ReevaluateItemCodes(_lines, _config);
            RefreshGridStatusOnly();
        }

        private void OpenItemRulesManager()
        {
            if (_isRunning) return;
            SaveControlsIntoConfig();
            using (var dlg = new ItemRulesDialog(_config))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _config.Save(_configPath);
                    _config.SyncSharedDefaultRulesIfPresent(_configPath);
                    ReapplyRulesAndRefreshGrid();
                    AppendLog(string.Format("Đã cập nhật Quy tắc Mã SP ({0} quy tắc Khách hàng, {1} Mã đặc biệt).",
                        _config.CustomerRules != null ? _config.CustomerRules.Count : 0,
                        _config.SpecialItems != null ? _config.SpecialItems.Count : 0));
                }
            }
        }

        private void OpenQuickSpecialItemForSelectedOrBlank()
        {
            if (_isRunning) return;
            SaveControlsIntoConfig();

            string initRaw = "";
            string initCust = "";
            string initErp = "";
            if (_grid.CurrentRow != null && _grid.CurrentRow.Index >= 0 && _grid.CurrentRow.Index < _lines.Count)
            {
                Copi06OrderLine cur = _lines[_grid.CurrentRow.Index];
                initRaw = cur.RawItemCode;
                initCust = cur.CustomerName;
                initErp = cur.ErpItemCode;
            }

            using (var dlg = new QuickSpecialItemDialog(_config, initRaw, initCust, initErp))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _config.Save(_configPath);
                    _config.SyncSharedDefaultRulesIfPresent(_configPath);
                    ReapplyRulesAndRefreshGrid();
                    AppendLog("Đã lưu Mã đặc biệt mới và cập nhật lại bảng xem trước.");
                }
            }
        }

        private void BrowseExcelFile()
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file Excel Bảng sắp xếp đơn hàng kinh doanh (.xlsx)";
                ofd.Filter = "Excel Workbook (*.xlsx)|*.xlsx";
                if (!string.IsNullOrEmpty(_config.LastOpenedExcelPath) && Directory.Exists(Path.GetDirectoryName(_config.LastOpenedExcelPath)))
                {
                    ofd.InitialDirectory = Path.GetDirectoryName(_config.LastOpenedExcelPath);
                }
                else if (Directory.Exists(_config.DefaultOrdersFolder))
                {
                    ofd.InitialDirectory = _config.DefaultOrdersFolder;
                }

                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    LoadExcelFile(ofd.FileName);
                }
            }
        }

        private void OpenLatestDailyOrderFile()
        {
            try
            {
                string rootFolder = _config.DefaultOrdersFolder;
                if (string.IsNullOrEmpty(rootFolder) || !Directory.Exists(rootFolder))
                {
                    // Fallback 1: Directory of LastOpenedExcelPath on this colleague's PC
                    string lastDir = !string.IsNullOrEmpty(_config.LastOpenedExcelPath)
                        ? Path.GetDirectoryName(_config.LastOpenedExcelPath)
                        : "";
                    if (!string.IsNullOrEmpty(lastDir) && Directory.Exists(lastDir))
                    {
                        rootFolder = lastDir;
                    }
                    else
                    {
                        // Fallback 2: Let colleague choose their default orders folder once and save it
                        DialogResult pickDr = MessageBox.Show(this,
                            "Máy tính này chưa kết nối tới thư mục mạng mặc định:\r\n" + (_config.DefaultOrdersFolder ?? "(trống)") +
                            "\r\n\r\nBạn có muốn chọn thư mục chứa đơn hàng Excel trên máy bạn để làm mặc định cho nút 'Mở file mới nhất' không?",
                            "Chọn thư mục đơn hàng mặc định",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question);
                        if (pickDr != DialogResult.Yes) return;

                        using (var fbd = new FolderBrowserDialog())
                        {
                            fbd.Description = "Chọn thư mục chứa các file Excel đơn hàng hàng ngày (.xlsx)";
                            if (fbd.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(fbd.SelectedPath))
                                return;
                            _config.DefaultOrdersFolder = fbd.SelectedPath;
                            _config.Save(_configPath);
                            rootFolder = fbd.SelectedPath;
                        }
                    }
                }

                FileInfo newest = new DirectoryInfo(rootFolder)
                    .GetFiles("*.xlsx", SearchOption.AllDirectories)
                    .Where(f => !f.Name.StartsWith("~$"))
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .FirstOrDefault();

                if (newest == null)
                {
                    MessageBox.Show("Không tìm thấy file .xlsx nào trong:\r\n" + rootFolder, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                LoadExcelFile(newest.FullName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi tìm file mới nhất:\r\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RunProbeCopi06()
        {
            string msg = Copi06Win32Adapter.ProbeConnectionDiagnostic();
            AppendLog("[KIỂM TRA COPI06] " + msg.Replace("\r\n", " | "));
            MessageBox.Show(this, msg, "Kiểm tra kết nối cửa sổ COPI06", MessageBoxButtons.OK,
                msg.StartsWith("KẾT NỐI COPI06 THÀNH CÔNG") ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void StartAutomationAsync()
        {
            if (_isRunning) return;
            SaveControlsIntoConfig();

            List<Copi06OrderBatch> batches = Copi06OrderParser.BuildBatches(_lines, _config);
            if (batches.Count == 0)
            {
                MessageBox.Show(this,
                    "Chưa có dòng đơn hàng nào được tích chọn để nhập!\r\n(Lưu ý: Các dòng đã có sẵn Mã ĐĐH ở cột M được tự động bỏ tích để tránh nhập trùng — nếu bạn muốn chạy lại dòng nào hãy tích vào ô 'Nhập' của dòng đó).",
                    "Chưa chọn dòng nhập", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Warn if any selected line already had an ExistingErpOrderNo
            int alreadyHasCode = batches.Sum(b => b.Lines.Count(l => !string.IsNullOrEmpty(l.ExistingErpOrderNo)));
            if (alreadyHasCode > 0)
            {
                DialogResult dr = MessageBox.Show(this,
                    string.Format("Có {0} dòng bạn đang tích chọn ĐÃ CÓ SẴN Mã ĐĐH trong file Excel.\r\nBạn có chắc chắn muốn tạo đơn mới trên ERP cho các dòng này không?", alreadyHasCode),
                    "Xác nhận nhập lại dòng đã có mã", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (dr != DialogResult.Yes) return;
            }

            _isRunning = true;
            _cancelRequested = false;
            SetRunningUiState(true);
            _progressBar.Minimum = 0;
            _progressBar.Maximum = Math.Max(1, batches.Sum(b => b.Lines.Count));
            _progressBar.Value = 0;

            string srcFile = _txtFilePath.Text.Trim();
            string targetSheet = _cmbSheet.SelectedItem != null ? _cmbSheet.SelectedItem.ToString() : null;
            List<Copi06OrderLine> allLinesSnapshot = _lines;
            AppConfig runCfg = AppConfig.Load(_configPath);

            var worker = new Thread(delegate()
            {
                List<Copi06BatchResult> results = null;
                try
                {
                    var adapter = new Copi06Win32Adapter(runCfg, delegate { return _cancelRequested; });
                    var runner = new Copi06AutomationRunner(adapter, _auditLogDir);
                    results = runner.RunBatches(
                        batches,
                        runCfg,
                        srcFile,
                        delegate(string logLine) { SafeUiInvoke(delegate { AppendLog(logLine); RefreshGridStatusOnly(); }); },
                        delegate(int done, int total)
                        {
                            SafeUiInvoke(delegate
                            {
                                _progressBar.Maximum = Math.Max(1, total);
                                _progressBar.Value = Math.Min(done, _progressBar.Maximum);
                            });
                        },
                        targetSheet,
                        allLinesSnapshot);
                }
                finally
                {
                    SafeUiInvoke(delegate
                    {
                        _isRunning = false;
                        SetRunningUiState(false);
                        RefreshGridStatusOnly();
                        OnBatchesFinished(results, srcFile, targetSheet);
                    });
                }
            });
            worker.IsBackground = true;
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        }

        private void OnBatchesFinished(List<Copi06BatchResult> results, string srcFile, string targetSheet)
        {
            Form parentForm = FindForm();
            if (parentForm != null)
            {
                parentForm.Activate();
            }

            if (results == null || results.Count == 0) return;

            int okCount = results.Count(r => r.Success);
            int custCount = results.Where(r => r.Success && r.Batch != null)
                .Select(r => r.Batch.CustomerName ?? "")
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
            bool anyPendingExcelWrite = results.Any(r => r.Success && !r.WrittenToExcel);
            Copi06BatchResult failed = results.FirstOrDefault(r => !r.Success);

            // If WPS locked the original file during the run, offer an immediate Retry loop so closing WPS writes all orders at once
            while (anyPendingExcelWrite && !string.IsNullOrEmpty(srcFile) && File.Exists(srcFile))
            {
                Copi06BatchResult fbRes = results.FirstOrDefault(r => !string.IsNullOrEmpty(r.FallbackExcelPath));
                string fbNote = fbRes != null ? ("\r\n(Đã lưu sẵn bản dự phòng: " + Path.GetFileName(fbRes.FallbackExcelPath) + " & đã copy sẵn vào Clipboard)") : "";
                DialogResult retryDr = MessageBox.Show(this,
                    string.Format("Đã nhập xong {0} đơn ERP ({1} khách hàng), nhưng file Excel gốc hiện đang mở trên WPS Office nên chưa ghi đè trực tiếp được.{2}\r\n\r\n" +
                                  "• Hãy đóng file Excel trên WPS Office rồi bấm [Retry / Thử lại] để ghi toàn bộ Mã ĐĐH thẳng vào file gốc ngay.\r\n" +
                                  "• Hoặc bấm [Cancel] để sang WPS nhấn Ctrl+V dán trực tiếp.",
                        okCount, custCount, fbNote),
                    "Hoàn tất nhập ERP — Chờ ghi vào file Excel gốc",
                    MessageBoxButtons.RetryCancel,
                    MessageBoxIcon.Information);

                if (retryDr != DialogResult.Retry) break;

                try
                {
                    List<XlsxCellUpdate> allUpdates = Copi06OrderParser.BuildExcelWriteUpdates(_lines, _config.DefaultOrderType);
                    XlsxWorkbook.WriteCells(srcFile, targetSheet, allUpdates);
                    foreach (Copi06OrderLine l in _lines)
                    {
                        if (!string.IsNullOrEmpty(l.AssignedErpOrderNo))
                        {
                            l.ExistingOrderType = l.GetEffectiveOrderType(_config.DefaultOrderType);
                            l.ExistingErpOrderNo = l.AssignedErpOrderNo;
                            if (!l.RunStatus.EndsWith("(Đã ghi Excel)")) l.RunStatus += " (Đã ghi Excel)";
                        }
                    }
                    foreach (Copi06BatchResult r in results)
                    {
                        if (r.Success)
                        {
                            r.WrittenToExcel = true;
                            if (!string.IsNullOrEmpty(r.FallbackExcelPath) && File.Exists(r.FallbackExcelPath))
                            {
                                try { File.Delete(r.FallbackExcelPath); } catch { }
                            }
                        }
                    }
                    anyPendingExcelWrite = false;
                    RefreshGridStatusOnly();
                    AppendLog("Đã ghi toàn bộ Mã ĐĐH của các khách hàng vào file Excel gốc thành công!");
                }
                catch (IOException)
                {
                    // Still locked in WPS -> loop repeats cleanly
                }
            }

            if (failed == null)
            {
                SystemSounds.Asterisk.Play();
                var summaryLines = new List<string>();
                foreach (Copi06BatchResult r in results)
                {
                    string cName = (r.Batch != null && !string.IsNullOrEmpty(r.Batch.CustomerName)) ? r.Batch.CustomerName : "KH";
                    summaryLines.Add(string.Format("  • {0} (PO: {1}) -> Mã ĐĐH: {2}", cName, r.Batch != null ? r.Batch.CustomerPo : "", r.GeneratedErpOrderNo));
                }
                string writeStatus = !anyPendingExcelWrite
                    ? "Đã tự động ghi toàn bộ Loại ĐĐH & Mã ĐĐH vào file Excel!"
                    : "Đã copy sẵn cột Loại ĐĐH + Mã ĐĐH vào Clipboard để bạn Ctrl+V trên WPS!";

                MessageBox.Show(this,
                    string.Format("ĐÃ NHẬP HOÀN TẤT {0} KHÁCH HÀNG ({1} ĐƠN ERP)!\r\n\r\n{2}\r\n\r\n{3}",
                        Math.Max(1, custCount), okCount, string.Join("\r\n", summaryLines.ToArray()), writeStatus),
                    "Hoàn tất toàn bộ các khách hàng", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                SystemSounds.Exclamation.Play();
                string savedNote = okCount > 0
                    ? string.Format("({0} đơn của các khách hàng trước đó ĐÃ ĐƯỢC LƯU ERP & GHI MÃ ĐĐH VÀO EXCEL an toàn).\r\n\r\n", okCount)
                    : "";
                MessageBox.Show(this,
                    string.Format("Đã hoàn tất {0} đơn; tạm dừng tại KH [{1}] PO [{2}]:\r\n{3}{4}",
                        okCount,
                        failed.Batch != null ? failed.Batch.CustomerName : "",
                        failed.Batch != null ? failed.Batch.CustomerPo : "",
                        savedNote,
                        failed.ErrorMessage),
                    failed.Cancelled ? "Đã dừng theo yêu cầu" : "Tạm dừng an toàn để kiểm tra",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void CopyColumnsLMToClipboard()
        {
            if (_lines == null || _lines.Count == 0) return;
            if (!_lines.Any(l => !string.IsNullOrEmpty(l.GetEffectiveErpOrderNo())))
            {
                MessageBox.Show(this, "Hiện chưa có dòng nào có Mã ĐĐH ERP để copy!", "Chưa có Mã ĐĐH", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            SaveControlsIntoConfig();
            string clip = Copi06OrderParser.BuildColumnsLMClipboardText(_lines, _config.DefaultOrderType);
            if (string.IsNullOrEmpty(clip)) return;

            Clipboard.SetText(clip);
            int firstRow = _lines.Min(l => l.ExcelRow);
            AppendLog(string.Format("Đã copy cột L..M (từ dòng #{0}) vào Clipboard -> Mở WPS Office chọn ô L{0} và nhấn Ctrl+V để dán!", firstRow));
            MessageBox.Show(this,
                string.Format("Đã copy dữ liệu 2 cột [Loại ĐĐH | Mã ĐĐH] vào bộ nhớ tạm!\r\n\r\nBạn chỉ cần chuyển sang WPS Office, click vào ô L{0} và nhấn Ctrl+V.", firstRow),
                "Đã Copy Mã ĐĐH", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void WriteAssignedOrderNosBackToExcel()
        {
            string filePath = _txtFilePath.Text.Trim();
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return;

            SaveControlsIntoConfig();
            List<XlsxCellUpdate> updates = Copi06OrderParser.BuildExcelWriteUpdates(_lines, _config.DefaultOrderType);
            if (updates.Count == 0)
            {
                MessageBox.Show(this, "Chưa có Mã ĐĐH mới nào phát sinh trong phiên này để ghi vào file Excel.",
                    "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string sheetName = _cmbSheet.SelectedItem != null ? _cmbSheet.SelectedItem.ToString() : null;
            try
            {
                XlsxWorkbook.WriteCells(filePath, sheetName, updates);
                foreach (Copi06OrderLine l in _lines)
                {
                    if (!string.IsNullOrEmpty(l.AssignedErpOrderNo))
                    {
                        l.ExistingOrderType = l.GetEffectiveOrderType(_config.DefaultOrderType);
                        l.ExistingErpOrderNo = l.AssignedErpOrderNo;
                    }
                }
                AppendLog(string.Format("Đã ghi trực tiếp {0} ô (cột Loại ĐĐH & Mã ĐĐH) vào file [{1}] thành công!", updates.Count, Path.GetFileName(filePath)));
                MessageBox.Show(this, "Đã ghi cột Loại ĐĐH (cột L) và Mã ĐĐH (cột M) vào file Excel thành công!",
                    "Ghi Excel thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (IOException)
            {
                int firstRow = _lines.Count > 0 ? _lines.Min(l => l.ExcelRow) : 5;
                DialogResult dr = MessageBox.Show(this,
                    "File Excel hiện đang mở trên WPS Office / Excel nên Windows khóa quyền ghi trực tiếp.\r\n\r\n" +
                    string.Format("• Bấm [Yes] để Copy ngay 2 cột Loại ĐĐH + Mã ĐĐH rồi bạn sang WPS nhấn Ctrl+V tại ô L{0} (nhanh nhất, không cần đóng WPS).\r\n", firstRow) +
                    "• Hoặc đóng file trên WPS rồi bấm 'Ghi Mã ĐĐH vào file Excel' lại.",
                    "File đang mở trên WPS Office", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (dr == DialogResult.Yes)
                {
                    CopyColumnsLMToClipboard();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Lỗi khi ghi file Excel:\r\n" + ex.Message, "Lỗi ghi file", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public bool IsAutomationRunning
        {
            get { return _isRunning; }
        }

        public void RequestCancellation()
        {
            _cancelRequested = true;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == (int)NativeWin32.WM_HOTKEY && m.WParam.ToInt32() == HotkeyIdStopF12)
            {
                if (_isRunning)
                {
                    _cancelRequested = true;
                    AppendLog("Đã nhận phím nóng dừng khẩn cấp F12!");
                }
            }
            base.WndProc(ref m);
        }

        private void SetRunningUiState(bool running)
        {
            _btnStart.Enabled = !running;
            _btnStop.Enabled = running;
            _btnWriteExcel.Enabled = !running;
            _btnCopyClip.Enabled = !running;
            if (_fileBar != null) _fileBar.Enabled = !running;
            if (_cfgBar != null) _cfgBar.Enabled = !running;
            if (_selBar != null) _selBar.Enabled = !running;
            if (_grid != null && _grid.Columns.Count > 0) _grid.Columns[0].ReadOnly = running;

            try
            {
                if (IsHandleCreated)
                {
                    if (running)
                        NativeWin32.RegisterHotKey(Handle, HotkeyIdStopF12, 0, NativeWin32.VK_F12);
                    else
                        NativeWin32.UnregisterHotKey(Handle, HotkeyIdStopF12);
                }
            }
            catch { }
        }

        private void LoadConfigIntoControls()
        {
            _suppressGridEvents = true;
            _txtOrderType.Text = _config.DefaultOrderType;
            _txtCustomerCode.Text = _config.DefaultCustomerCode;
            _txtItemPrefix.Text = _config.ItemPrefix;
            _txtUnit.Text = _config.TargetUnit;
            _txtPricingUnit.Text = _config.TargetPricingUnit;
            _chkAutoConfirm.Checked = _config.AutoConfirmAfterSave;
            int idx = _cmbSpeed.Items.IndexOf(_config.SpeedProfile ?? "Chuẩn");
            _cmbSpeed.SelectedIndex = idx >= 0 ? idx : 1;
            if (!string.IsNullOrEmpty(_config.LastOpenedExcelPath))
            {
                _txtFilePath.Text = _config.LastOpenedExcelPath;
            }
            _suppressGridEvents = false;
        }

        private void SaveControlsIntoConfig()
        {
            if (_suppressGridEvents) return;
            _config.DefaultOrderType = string.IsNullOrEmpty(_txtOrderType.Text.Trim()) ? "2201" : _txtOrderType.Text.Trim();
            _config.DefaultCustomerCode = string.IsNullOrEmpty(_txtCustomerCode.Text.Trim()) ? "YW01" : _txtCustomerCode.Text.Trim();
            _config.ItemPrefix = _txtItemPrefix.Text.Trim();
            _config.TargetUnit = string.IsNullOrEmpty(_txtUnit.Text.Trim()) ? "PCS" : _txtUnit.Text.Trim();
            _config.TargetPricingUnit = string.IsNullOrEmpty(_txtPricingUnit.Text.Trim()) ? "KG" : _txtPricingUnit.Text.Trim();
            _config.AutoConfirmAfterSave = _chkAutoConfirm.Checked;
            if (_cmbSpeed.SelectedItem != null) _config.SpeedProfile = _cmbSpeed.SelectedItem.ToString();
            _config.Save(_configPath);
        }

        private void OnViewDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        }

        private void OnViewDragDrop(object sender, DragEventArgs e)
        {
            if (_isRunning || e.Data == null) return;
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0 && files[0].EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                LoadExcelFile(files[0]);
            }
        }

        private void SafeUiInvoke(Action action)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(action); } catch { }
            }
            else
            {
                action();
            }
        }

        private void AppendLog(string message)
        {
            if (_log != null) _log(message);
        }

        private static Label MakeInlineLabel(string text)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Margin = new Padding(2, 5, 0, 0),
                ForeColor = Color.FromArgb(51, 65, 85),
                UseMnemonic = false
            };
        }

        private static Button CreateButton(string text, Point location, Size size, Color backColor, Color foreColor)
        {
            var btn = new Button
            {
                Text = text,
                Location = location,
                Size = size,
                BackColor = backColor,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            return btn;
        }
    }
}
