using System;
using System.Drawing;
using System.Windows.Forms;
using DigiFlowErp.Core;

namespace DigiFlowErp.UI
{
    public class QuickSpecialItemDialog : Form
    {
        private readonly AppConfig _config;
        private TextBox _txtRawCode;
        private TextBox _txtTargetErpCode;
        private RadioButton _rbAllCustomers;
        private RadioButton _rbSpecificCustomer;
        private TextBox _txtCustomer;
        private TextBox _txtNote;
        private Label _lblPreview;

        public QuickSpecialItemDialog(AppConfig config, string initialRawCode, string initialCustomer, string suggestedErpCode)
        {
            _config = config ?? new AppConfig();

            Text = "Thêm / Cập nhật Mã SP Đặc biệt (1-đổi-1)";
            Size = new Size(500, 340);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;
            AppIconHelper.Apply(this);

            BuildUi(initialRawCode, initialCustomer, suggestedErpCode);
            UpdateLivePreview();
        }

        private void BuildUi(string initialRawCode, string initialCustomer, string suggestedErpCode)
        {
            var lblHeader = new Label
            {
                Text = "Khi gặp đúng Mã Liệu Excel này, phần mềm sẽ luôn điền theo Mã SP ERP bên dưới:",
                Location = new Point(18, 14),
                Size = new Size(455, 22),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            };

            var lblRaw = new Label { Text = "Mã Liệu trên Excel:", Location = new Point(18, 48), AutoSize = true };
            _txtRawCode = new TextBox { Location = new Point(165, 45), Width = 295, Text = (initialRawCode ?? "").Trim() };
            _txtRawCode.TextChanged += delegate { UpdateLivePreview(); };

            var lblTarget = new Label { Text = "Mã SP nhập vào ERP:", Location = new Point(18, 84), AutoSize = true };
            string defaultTarget = !string.IsNullOrEmpty(suggestedErpCode)
                ? suggestedErpCode.Trim()
                : ItemCodeRuleEngine.Transform(initialRawCode ?? "", initialCustomer ?? "", _config).ErpItemCode;
            _txtTargetErpCode = new TextBox { Location = new Point(165, 81), Width = 295, Text = defaultTarget };
            _txtTargetErpCode.TextChanged += delegate { UpdateLivePreview(); };

            _rbAllCustomers = new RadioButton
            {
                Text = "Áp dụng cho TẤT CẢ khách hàng",
                Location = new Point(18, 120),
                AutoSize = true,
                Checked = string.IsNullOrEmpty((initialCustomer ?? "").Trim())
            };

            _rbSpecificCustomer = new RadioButton
            {
                Text = "Chỉ áp dụng cho khách hàng chứa tên:",
                Location = new Point(18, 148),
                AutoSize = true,
                Checked = !string.IsNullOrEmpty((initialCustomer ?? "").Trim())
            };

            _txtCustomer = new TextBox
            {
                Location = new Point(265, 146),
                Width = 195,
                Text = (initialCustomer ?? "").Trim(),
                Enabled = _rbSpecificCustomer.Checked
            };
            _rbSpecificCustomer.CheckedChanged += delegate { _txtCustomer.Enabled = _rbSpecificCustomer.Checked; };

            var lblNote = new Label { Text = "Ghi chú (tùy chọn):", Location = new Point(18, 184), AutoSize = true };
            _txtNote = new TextBox { Location = new Point(165, 181), Width = 295 };

            _lblPreview = new Label
            {
                Location = new Point(18, 218),
                Size = new Size(445, 24),
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = Color.FromArgb(21, 128, 61),
                UseMnemonic = false
            };

            var btnSave = new Button
            {
                Text = "Lưu Mã đặc biệt",
                Location = new Point(245, 254),
                Size = new Size(130, 32),
                BackColor = Color.FromArgb(22, 163, 74),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            btnSave.Click += OnSaveClicked;

            var btnCancel = new Button
            {
                Text = "Hủy",
                Location = new Point(382, 254),
                Size = new Size(78, 32),
                DialogResult = DialogResult.Cancel
            };

            AcceptButton = btnSave;
            CancelButton = btnCancel;

            Controls.AddRange(new Control[]
            {
                lblHeader, lblRaw, _txtRawCode, lblTarget, _txtTargetErpCode,
                _rbAllCustomers, _rbSpecificCustomer, _txtCustomer,
                lblNote, _txtNote, _lblPreview, btnSave, btnCancel
            });
        }

        private void UpdateLivePreview()
        {
            string raw = (_txtRawCode.Text ?? "").Trim();
            string finalErp = ItemCodeRuleEngine.EnsurePrefix((_txtTargetErpCode.Text ?? "").Trim(), _config.ItemPrefix ?? "4-");
            if (string.IsNullOrEmpty(raw) || string.IsNullOrEmpty(finalErp))
            {
                _lblPreview.Text = "Nhập Mã Liệu Excel và Mã SP ERP cần gán.";
                return;
            }
            _lblPreview.Text = string.Format("Sẽ lưu:  [{0}]  -->  [{1}]", raw, finalErp);
        }

        private void OnSaveClicked(object sender, EventArgs e)
        {
            string raw = (_txtRawCode.Text ?? "").Trim();
            string target = (_txtTargetErpCode.Text ?? "").Trim();
            if (string.IsNullOrEmpty(raw) || string.IsNullOrEmpty(target))
            {
                MessageBox.Show(this, "Vui lòng nhập đầy đủ Mã Liệu Excel và Mã SP ERP!", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string custPat = _rbSpecificCustomer.Checked ? (_txtCustomer.Text ?? "").Trim() : "";
            ItemCodeRuleEngine.UpsertSpecialItem(_config, custPat, raw, target, (_txtNote.Text ?? "").Trim());
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
