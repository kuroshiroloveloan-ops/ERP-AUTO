using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Web.Script.Serialization;

namespace DigiFlowErp.Core
{
    public class GitHubReleaseInfo
    {
        public string TagName { get; set; }
        public string ReleaseTitle { get; set; }
        public string HtmlUrl { get; set; }
        public string Body { get; set; }
        public string PortableExeUrl { get; set; }
        public string SetupExeUrl { get; set; }

        public GitHubReleaseInfo()
        {
            TagName = "";
            ReleaseTitle = "";
            HtmlUrl = "";
            Body = "";
            PortableExeUrl = "";
            SetupExeUrl = "";
        }

        public string GetPreferredInPlaceUpdateUrl()
        {
            if (!string.IsNullOrEmpty(PortableExeUrl)) return PortableExeUrl;
            return SetupExeUrl ?? "";
        }
    }

    public static class GitHubAutoUpdater
    {
        public const string DefaultRepositorySlug = "kuroshiroloveloan-ops/ERP-AUTO";
        private const SecurityProtocolType Tls12Protocol = (SecurityProtocolType)3072;

        public static Version GetCurrentAppVersion()
        {
            Version v = Assembly.GetExecutingAssembly().GetName().Version;
            return NormalizeVersion(v ?? new Version(1, 0, 0, 0));
        }

        public static string FormatShortVersion(Version v)
        {
            if (v == null) return "1.0.0";
            int build = v.Build < 0 ? 0 : v.Build;
            int rev = v.Revision < 0 ? 0 : v.Revision;
            if (rev > 0)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}.{3}", v.Major, v.Minor, build, rev);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0}.{1}.{2}", v.Major, v.Minor, build);
        }

        public static bool TryParseTagVersion(string tagName, out Version version)
        {
            version = new Version(0, 0, 0, 0);
            if (string.IsNullOrEmpty(tagName)) return false;

            string cleaned = tagName.Trim();
            if (cleaned.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                cleaned = cleaned.Substring(1).Trim();
            }

            int dashIdx = cleaned.IndexOf('-');
            if (dashIdx > 0) cleaned = cleaned.Substring(0, dashIdx);

            string[] parts = cleaned.Split('.');
            if (parts.Length < 2 || parts.Length > 4) return false;

            int[] nums = new int[4];
            for (int i = 0; i < parts.Length; i++)
            {
                int val;
                if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out val) || val < 0)
                {
                    return false;
                }
                nums[i] = val;
            }

            version = new Version(nums[0], nums[1], nums[2], nums[3]);
            return true;
        }

        public static bool IsNewerVersionAvailable(Version currentVersion, string remoteTagName)
        {
            Version remote;
            if (!TryParseTagVersion(remoteTagName, out remote)) return false;
            Version cur = NormalizeVersion(currentVersion ?? new Version(1, 0, 0, 0));
            return remote.CompareTo(cur) > 0;
        }

        public static GitHubReleaseInfo ParseReleaseJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                throw new InvalidOperationException("Phản hồi từ GitHub Releases trống.");

            var ser = new JavaScriptSerializer();
            var root = ser.DeserializeObject(json) as IDictionary<string, object>;
            if (root == null)
                throw new InvalidOperationException("Không đọc được dữ liệu phiên bản từ GitHub Releases.");

            var info = new GitHubReleaseInfo
            {
                TagName = GetDictString(root, "tag_name"),
                ReleaseTitle = GetDictString(root, "name"),
                HtmlUrl = GetDictString(root, "html_url"),
                Body = GetDictString(root, "body")
            };

            object assetsObj;
            if (root.TryGetValue("assets", out assetsObj) && assetsObj is IEnumerable)
            {
                foreach (object item in (IEnumerable)assetsObj)
                {
                    var asset = item as IDictionary<string, object>;
                    if (asset == null) continue;
                    string name = GetDictString(asset, "name");
                    string url = GetDictString(asset, "browser_download_url");
                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(url)) continue;

                    if (name.IndexOf("Portable", StringComparison.OrdinalIgnoreCase) >= 0 &&
                        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        info.PortableExeUrl = url;
                    }
                    else if (name.IndexOf("Setup", StringComparison.OrdinalIgnoreCase) >= 0 &&
                             name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        info.SetupExeUrl = url;
                    }
                    else if (string.IsNullOrEmpty(info.PortableExeUrl) &&
                             name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        info.PortableExeUrl = url;
                    }
                }
            }

            return info;
        }

        public static GitHubReleaseInfo FetchLatestRelease(string repositorySlug)
        {
            string slug = string.IsNullOrEmpty(repositorySlug) ? DefaultRepositorySlug : repositorySlug.Trim();
            ServicePointManager.SecurityProtocol |= Tls12Protocol;

            string apiUrl = "https://api.github.com/repos/" + slug + "/releases/latest";
            var req = (HttpWebRequest)WebRequest.Create(apiUrl);
            req.Method = "GET";
            req.UserAgent = "DigiFlowErpAutomator-Updater";
            req.Accept = "application/vnd.github+json";
            req.Timeout = 12000;
            req.ReadWriteTimeout = 12000;

            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var stream = resp.GetResponseStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                string json = reader.ReadToEnd();
                return ParseReleaseJson(json);
            }
        }

        public static bool IsValidPeHeader(byte[] data, int minBytes)
        {
            if (data == null || data.Length < Math.Max(2, minBytes)) return false;
            return data[0] == 0x4D && data[1] == 0x5A; // 'M', 'Z'
        }

        public static string DownloadVerifiedExecutable(string downloadUrl)
        {
            if (string.IsNullOrEmpty(downloadUrl))
                throw new InvalidOperationException("Không tìm thấy đường dẫn file .exe trong bản phát hành GitHub.");

            ServicePointManager.SecurityProtocol |= Tls12Protocol;
            var req = (HttpWebRequest)WebRequest.Create(downloadUrl);
            req.Method = "GET";
            req.UserAgent = "DigiFlowErpAutomator-Updater";
            req.AllowAutoRedirect = true;
            req.Timeout = 30000;
            req.ReadWriteTimeout = 30000;

            byte[] payload;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var stream = resp.GetResponseStream())
            using (var ms = new MemoryStream())
            {
                stream.CopyTo(ms);
                payload = ms.ToArray();
            }

            if (!IsValidPeHeader(payload, 100000))
            {
                throw new InvalidOperationException("File tải về không hợp lệ hoặc bị gián đoạn mạng (không đúng định dạng thực thi Windows PE).");
            }

            string tempExe = Path.Combine(Path.GetTempPath(), "DigiFlowErpUpdate_" + Guid.NewGuid().ToString("N") + ".exe");
            File.WriteAllBytes(tempExe, payload);
            return tempExe;
        }

        public static void ScheduleInPlaceSwapAndRestart(string currentExePath, string downloadedExePath)
        {
            if (string.IsNullOrEmpty(currentExePath) || !File.Exists(currentExePath))
                throw new FileNotFoundException("Không xác định được đường dẫn ứng dụng hiện tại.");
            if (string.IsNullOrEmpty(downloadedExePath) || !File.Exists(downloadedExePath))
                throw new FileNotFoundException("Không tìm thấy bản cập nhật vừa tải.");

            int currentPid = Process.GetCurrentProcess().Id;
            string workDir = Path.GetDirectoryName(currentExePath) ?? "";
            string scriptPath = Path.Combine(Path.GetTempPath(), "DigiFlowSwap_" + Guid.NewGuid().ToString("N") + ".ps1");

            string escapedTarget = currentExePath.Replace("'", "''");
            string escapedSource = downloadedExePath.Replace("'", "''");
            string escapedWorkDir = workDir.Replace("'", "''");
            string escapedSelf = scriptPath.Replace("'", "''");

            string psScript = string.Join("\r\n", new string[]
            {
                "$ErrorActionPreference = 'SilentlyContinue'",
                string.Format(CultureInfo.InvariantCulture, "for ($i = 0; $i -lt 40; $i++) {{ if (-not (Get-Process -Id {0} -ErrorAction SilentlyContinue)) {{ break }}; Start-Sleep -Milliseconds 200 }}", currentPid),
                "for ($k = 0; $k -lt 15; $k++) {",
                "    Copy-Item -LiteralPath '" + escapedSource + "' -Destination '" + escapedTarget + "' -Force -ErrorAction SilentlyContinue",
                "    if ($?) { break }",
                "    Start-Sleep -Milliseconds 250",
                "}",
                "Remove-Item -LiteralPath '" + escapedSource + "' -Force -ErrorAction SilentlyContinue",
                "Start-Process -FilePath '" + escapedTarget + "' -WorkingDirectory '" + escapedWorkDir + "'",
                "Remove-Item -LiteralPath '" + escapedSelf + "' -Force -ErrorAction SilentlyContinue"
            });

            File.WriteAllText(scriptPath, psScript, new UTF8Encoding(true));

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File \"" + scriptPath + "\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            Process.Start(psi);
        }

        private static Version NormalizeVersion(Version v)
        {
            int major = Math.Max(0, v.Major);
            int minor = Math.Max(0, v.Minor);
            int build = v.Build < 0 ? 0 : v.Build;
            int rev = v.Revision < 0 ? 0 : v.Revision;
            return new Version(major, minor, build, rev);
        }

        private static string GetDictString(IDictionary<string, object> dict, string key)
        {
            object val;
            if (dict != null && dict.TryGetValue(key, out val) && val != null)
            {
                return Convert.ToString(val, CultureInfo.InvariantCulture) ?? "";
            }
            return "";
        }
    }
}
