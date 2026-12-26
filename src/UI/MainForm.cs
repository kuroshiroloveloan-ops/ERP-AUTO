using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using DigiFlowErp.Core;

namespace DigiFlowErp.UI
{
    public class MainForm : Form
    {
        private readonly AppConfig _config;
        private readonly string _configPath;
        private readonly string _auditLogDir;
        private readonly IList<IErpModule> _modules;
        private Panel _headerPanel;
        private TabControl _tabControl;
        private TextBox _txtLog;
        private Button _btnCheckUpdate;
        private volatile bool _isCheckingUpdate = false;

        public int ModuleTabCount
        {
            get { return _tabControl != null ? _tabControl.TabPages.Count : 0; }
        }

        public int HeaderActionButtonsCount
        {
            get
            {
                if (_headerPanel == null) return 0;
                int count = 0;
                foreach (Control c in _headerPanel.Controls)
                {
                    if (c is Button) count++;
                }
                return count;
            }
        }

        public MainForm(AppConfig config, string configPath, string auditLogDir, IList<IErpModule> modules)
        {
            _config = config ?? new AppConfig();
            _configPath = configPath;
            _auditLogDir = auditLogDir;
            _modules = modules;

            Text = "DigiFlow ERP Automator — Tự động nhập liệu Digiwin Workflow ERP iGP";
            Size = new Size(1150, 690);
            MinimumSize = new Size(1020, 580);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(241, 245, 249);
            AppIconHelper.Apply(this);

            FormClosing += OnMainFormClosing;

            BuildShell(modules);
            AppendLog("Sẵn sàng! Hướng dẫn nhanh: (1) Đăng nhập ERP & mở sẵn màn hình COPI06 ở chế độ xem (Browse) -> (2) Chọn file Excel đơn hàng -> (3) Bấm 'BẮT ĐẦU NHẬP VÀO COPI06'. Nhấn ESC hoặc F12 để dừng bất cứ lúc nào.");
        }

        private void OnMainFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_modules == null) return;
            foreach (IErpModule mod in _modules)
            {
                var copi06 = mod as DigiFlowErp.Modules.Copi06.Copi06Module;
                if (copi06 != null && copi06.ActiveView != null && copi06.ActiveView.IsAutomationRunning)
                {
                    copi06.ActiveView.RequestCancellation();
                }
            }
        }

        private void BuildShell(IList<IErpModule> modules)
        {
            // Top header banner
            _headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(14, 0, 14, 0)
            };
            var header = _headerPanel;

            string verDisplay = GitHubAutoUpdater.FormatShortVersion(GitHubAutoUpdater.GetCurrentAppVersion());
            var lblBrand = new Label
            {
                Text = "DIGIFLOW ERP AUTOMATOR v" + verDisplay + "   |   Workflow ERP iGP (Chạy độc lập Offline)",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.75f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(14, 12)
            };

            _btnCheckUpdate = new Button
            {
                Text = "Cập nhật bản mới",
                Size = new Size(158, 28),
                Location = new Point(758, 9),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            _btnCheckUpdate.FlatAppearance.BorderColor = Color.FromArgb(147, 197, 253);
            _btnCheckUpdate.Click += delegate { CheckAndApplyGitHubUpdateAsync(); };

            var btnHistory = new Button
            {
                Text = "Lịch sử đơn đã nhập (CSV)",
                Size = new Size(174, 28),
                Location = new Point(924, 9),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnHistory.FlatAppearance.BorderColor = Color.FromArgb(100, 116, 139);
            btnHistory.Click += delegate { OpenHistoryFolder(); };

            header.Width = 1110;
            header.Controls.Add(lblBrand);
            header.Controls.Add(_btnCheckUpdate);
            header.Controls.Add(btnHistory);

            // Resizable SplitContainer between Module Tabs (top) and Log Console (bottom)
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 475,
                Panel1MinSize = 300,
                Panel2MinSize = 95
            };

            _tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Padding = new Point(14, 5)
            };

            if (modules != null)
            {
                foreach (IErpModule mod in modules)
                {
                    var page = new TabPage(mod.DisplayName);
                    Control view = mod.CreateView(_config, _configPath, AppendLog);
                    view.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
                    page.Controls.Add(view);
                    _tabControl.TabPages.Add(page);
                }
            }
            split.Panel1.Controls.Add(_tabControl);

            // Log console panel
            var logPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 2, 8, 6) };
            var lblLog = new Label
            {
                Text = "Nhật ký thực thi & đối soát số liệu:",
                UseMnemonic = false,
                Dock = DockStyle.Top,
                Height = 20,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            _txtLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.FromArgb(226, 232, 240),
                Font = new Font("Consolas", 9f),
                BorderStyle = BorderStyle.FixedSingle
            };

            logPanel.Controls.Add(_txtLog);
            logPanel.Controls.Add(lblLog);
            split.Panel2.Controls.Add(logPanel);

            Controls.Add(split);
            Controls.Add(header);
        }

        public void AppendLog(string message)
        {
            if (IsDisposed || _txtLog == null) return;
            string line = string.Format("[{0:HH:mm:ss}] {1}\r\n", DateTime.Now, message);
            if (_txtLog.InvokeRequired)
            {
                try { _txtLog.BeginInvoke(new Action(delegate { _txtLog.AppendText(line); })); } catch { }
            }
            else
            {
                _txtLog.AppendText(line);
            }
        }

        private bool IsAnyAutomationRunning()
        {
            if (_modules == null) return false;
            foreach (IErpModule mod in _modules)
            {
                var copi06 = mod as DigiFlowErp.Modules.Copi06.Copi06Module;
                if (copi06 != null && copi06.ActiveView != null && copi06.ActiveView.IsAutomationRunning)
                {
                    return true;
                }
            }
            return false;
        }

        private void CheckAndApplyGitHubUpdateAsync()
        {
            if (_isCheckingUpdate) return;
            if (IsAnyAutomationRunning())
            {
                MessageBox.Show(this, "Phần mềm đang trong quá trình nhập liệu lên ERP. Vui lòng chờ chạy xong trước khi cập nhật!",
                    "Đang chạy nhập liệu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _isCheckingUpdate = true;
            _btnCheckUpdate.Enabled = false;
            _btnCheckUpdate.Text = "Đang kiểm tra...";
            Version currentVer = GitHubAutoUpdater.GetCurrentAppVersion();
            string curShort = GitHubAutoUpdater.FormatShortVersion(currentVer);

            var worker = new Thread(delegate()
            {
                GitHubReleaseInfo latest = null;
                Exception fetchErr = null;
                try
                {
                    latest = GitHubAutoUpdater.FetchLatestRelease(GitHubAutoUpdater.DefaultRepositorySlug);
                }
                catch (Exception ex)
                {
                    fetchErr = ex;
                }

                if (IsDisposed) return;
                BeginInvoke(new Action(delegate
                {
                    if (fetchErr != null || latest == null)
                    {
                        _isCheckingUpdate = false;
                        _btnCheckUpdate.Enabled = true;
                        _btnCheckUpdate.Text = "Cập nhật bản mới";
                        AppendLog("[CẬP NHẬT] Không kết nối được tới GitHub Releases: " + (fetchErr != null ? fetchErr.Message : "Không rõ lỗi"));
                        MessageBox.Show(this,
                            "Không kiểm tra được phiên bản mới trên GitHub (vui lòng kiểm tra kết nối mạng Internet):\r\n" +
                            (fetchErr != null ? fetchErr.Message : ""),
                            "Kiểm tra cập nhật",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }

                    if (!GitHubAutoUpdater.IsNewerVersionAvailable(currentVer, latest.TagName))
                    {
                        _isCheckingUpdate = false;
                        _btnCheckUpdate.Enabled = true;
                        _btnCheckUpdate.Text = "Cập nhật bản mới";
                        AppendLog(string.Format("[CẬP NHẬT] Máy bạn đang ở phiên bản mới nhất (hiện tại: v{0}, trên GitHub: {1}).", curShort, latest.TagName));
                        MessageBox.Show(this,
                            string.Format("Bạn đang sử dụng phiên bản mới nhất (v{0})!\r\n(Phiên bản mới nhất trên GitHub hiện tại là {1}).", curShort, latest.TagName),
                            "Đã ở phiên bản mới nhất",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                        return;
                    }

                    string downloadUrl = latest.GetPreferredInPlaceUpdateUrl();
                    DialogResult dr = MessageBox.Show(this,
                        string.Format("Đã có phiên bản mới [{0}] trên GitHub!\r\n(Phiên bản hiện tại trên máy bạn: v{1})\r\n\r\n" +
                                      "Bạn có muốn tự động tải về, nâng cấp và khởi động lại ngay bây giờ không?\r\n" +
                                      "• Giữ nguyên 100% lịch sử đơn hàng và cấu hình trên máy bạn.\r\n" +
                                      "• Tự động bổ sung các tính năng và quy tắc Mã SP mới.",
                            latest.TagName, curShort),
                        "Phát hiện bản cập nhật mới " + latest.TagName,
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (dr != DialogResult.Yes)
                    {
                        _isCheckingUpdate = false;
                        _btnCheckUpdate.Enabled = true;
                        _btnCheckUpdate.Text = "Cập nhật bản mới";
                        return;
                    }

                    _btnCheckUpdate.Text = "Đang tải về...";
                    AppendLog("[CẬP NHẬT] Đang tải bản cập nhật " + latest.TagName + " từ GitHub Releases...");

                    var dlThread = new Thread(delegate()
                    {
                        string downloadedPath = null;
                        Exception dlErr = null;
                        try
                        {
                            downloadedPath = GitHubAutoUpdater.DownloadVerifiedExecutable(downloadUrl);
                        }
                        catch (Exception ex)
                        {
                            dlErr = ex;
                        }

                        if (IsDisposed) return;
                        BeginInvoke(new Action(delegate
                        {
                            if (dlErr != null || string.IsNullOrEmpty(downloadedPath))
                            {
                                _isCheckingUpdate = false;
                                _btnCheckUpdate.Enabled = true;
                                _btnCheckUpdate.Text = "Cập nhật bản mới";
                                AppendLog("[LỖI CẬP NHẬT] " + (dlErr != null ? dlErr.Message : "Không tải được file."));
                                MessageBox.Show(this, "Lỗi khi tải bản cập nhật:\r\n" + (dlErr != null ? dlErr.Message : ""),
                                    "Lỗi tải cập nhật", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                return;
                            }

                            try
                            {
                                string curExe = Assembly.GetExecutingAssembly().Location;
                                GitHubAutoUpdater.ScheduleInPlaceSwapAndRestart(curExe, downloadedPath);
                                Application.Exit();
                            }
                            catch (Exception swapEx)
                            {
                                _isCheckingUpdate = false;
                                _btnCheckUpdate.Enabled = true;
                                _btnCheckUpdate.Text = "Cập nhật bản mới";
                                MessageBox.Show(this, "Không thể áp dụng bản cập nhật tự động:\r\n" + swapEx.Message,
                                    "Lỗi cập nhật", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }));
                    });
                    dlThread.IsBackground = true;
                    dlThread.Start();
                }));
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void OpenHistoryFolder()
        {
            try
            {
                if (!Directory.Exists(_auditLogDir)) Directory.CreateDirectory(_auditLogDir);
                Process.Start("explorer.exe", _auditLogDir);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không mở được thư mục lịch sử:\r\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
