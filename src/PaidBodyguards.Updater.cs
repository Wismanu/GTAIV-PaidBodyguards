using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using GTA;

namespace PaidBodyguardsMod {

    public partial class PaidBodyguards {

        // Version interna del mod (actualizar antes de cada nuevo Release en GitHub)
        private const string ModVersion = "2.4.0";
        private const string UpdateRepoOwner = "Wismanu";
        private const string UpdateRepoName = "GTAIV-PaidBodyguards";

        private enum UpdateCheckState {
            Idle,
            Checking,
            UpToDate,
            UpdateAvailable,
            Downloading,
            ArmedOnExit,
            Failed
        }

        private readonly object updateLock = new object();
        private bool enableUpdateCheck = true;
        private UpdateCheckState updateState = UpdateCheckState.Idle;
        private string latestVersionTag = "";
        private string latestReleaseName = "";
        private string latestReleaseUrl = "";
        private string latestDllUrl = "";
        private string latestIniUrl = "";
        private string latestReleaseNotesShort = "";
        private string updateErrorText = "";
        private bool latestHasIniAsset = false;
        private string updatePendingToast = "";
        private int updatePendingToastMs = 0;
        private bool updateMenuDirty = false;
        private bool startupUpdateNoticeShown = false;
        private double startupUpdateDelayMs = 0.0;
        private bool postUpdateConfirmChecked = false;
        private string updatesMenuReturnView = "ajustes";

        private static string GetUpdateTempDir() {
            return Path.Combine(Path.GetTempPath(), "PaidBodyguards_Update");
        }

        private bool IsUpdateAvailableOrArmed() {
            lock (updateLock) {
                return updateState == UpdateCheckState.UpdateAvailable
                    || updateState == UpdateCheckState.Downloading
                    || updateState == UpdateCheckState.ArmedOnExit;
            }
        }

        private string GetUpdateShortBadge() {
            lock (updateLock) {
                if (updateState == UpdateCheckState.ArmedOnExit) return L(" [LISTA AL SALIR]", " [READY ON EXIT]");
                if (updateState == UpdateCheckState.Downloading) return L(" [DESCARGANDO...]", " [DOWNLOADING...]");
                if (updateState == UpdateCheckState.UpdateAvailable && !string.IsNullOrEmpty(latestVersionTag)) return " [" + latestVersionTag + "!]";
                return "";
            }
        }

        private void StartUpdateCheckAsync(bool manual) {
            lock (updateLock) {
                if (updateState == UpdateCheckState.Checking || updateState == UpdateCheckState.Downloading) {
                    if (manual) {
                        QueueUpdateToast(L("Ya hay una comprobacion o descarga en curso...", "An update check or download is already running..."), 2500);
                    }
                    return;
                }
                if (updateState == UpdateCheckState.ArmedOnExit) {
                    if (manual) {
                        QueueUpdateToast(L("La actualizacion " + latestVersionTag + " ya esta lista para aplicarse al cerrar GTA IV.", "Update " + latestVersionTag + " is already ready to apply when GTA IV exits."), 3500);
                    }
                    return;
                }
                updateState = UpdateCheckState.Checking;
                updateErrorText = "";
                updateMenuDirty = true;
            }

            if (manual) {
                ShowMessage(L("Comprobando actualizaciones en GitHub...", "Checking GitHub for updates..."), 2500);
            }

            Thread t = new Thread(() => RunUpdateCheckWorker(manual));
            t.IsBackground = true;
            t.Start();
        }

        private void QueueUpdateToast(string msg, int durationMs) {
            lock (updateLock) {
                updatePendingToast = msg;
                updatePendingToastMs = durationMs;
                updateMenuDirty = true;
            }
        }

        private static void EnableTls12ForNet40() {
            try {
                // 3072 = SecurityProtocolType.Tls12 (compatible con .NET 4.0 en Windows 10/11)
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
            } catch {
                try { ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls; } catch { }
            }
        }

        private static bool TryParseModVersion(string raw, out Version parsed) {
            parsed = null;
            if (string.IsNullOrEmpty(raw)) return false;
            string s = raw.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dashIdx = s.IndexOf('-');
            if (dashIdx >= 0) s = s.Substring(0, dashIdx);
            int plusIdx = s.IndexOf('+');
            if (plusIdx >= 0) s = s.Substring(0, plusIdx);
            s = s.Trim();
            if (s.Length == 0) return false;
            string[] parts = s.Split('.');
            if (parts.Length == 1) s = s + ".0.0";
            else if (parts.Length == 2) s = s + ".0";
            try {
                parsed = new Version(s);
                return true;
            } catch {
                return false;
            }
        }

        private static bool IsAllowedGitHubUrl(string url) {
            if (string.IsNullOrEmpty(url)) return false;
            string u = url.Trim();
            return u.StartsWith("https://github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/", StringComparison.OrdinalIgnoreCase)
                || u.StartsWith("https://objects.githubusercontent.com/", StringComparison.OrdinalIgnoreCase)
                || u.StartsWith("https://release-assets.githubusercontent.com/", StringComparison.OrdinalIgnoreCase)
                || u.StartsWith("https://github-releases.githubusercontent.com/", StringComparison.OrdinalIgnoreCase);
        }

        private static string UnescapeJsonString(string raw) {
            if (string.IsNullOrEmpty(raw)) return "";
            StringBuilder sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++) {
                char ch = raw[i];
                if (ch == '\\' && i + 1 < raw.Length) {
                    char next = raw[++i];
                    if (next == 'n') sb.Append('\n');
                    else if (next == 'r') { }
                    else if (next == 't') sb.Append(' ');
                    else if (next == '"' || next == '\\' || next == '/') sb.Append(next);
                    else if (next == 'u' && i + 4 < raw.Length) {
                        string hex = raw.Substring(i + 1, 4);
                        int code;
                        if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out code)) {
                            sb.Append((char)code);
                            i += 4;
                        }
                    } else {
                        sb.Append(next);
                    }
                } else {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }

        private static string ExtractJsonStringField(string json, string fieldName) {
            if (string.IsNullOrEmpty(json)) return "";
            Match m = Regex.Match(json, "\"" + Regex.Escape(fieldName) + "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
            if (!m.Success) return "";
            return UnescapeJsonString(m.Groups[1].Value);
        }

        private static string CondenseReleaseNotes(string body) {
            if (string.IsNullOrEmpty(body)) return "";
            string[] lines = body.Split('\n');
            List<string> clean = new List<string>();
            for (int i = 0; i < lines.Length && clean.Count < 8; i++) {
                string ln = lines[i].Trim();
                if (ln.Length == 0 || ln == "---") continue;
                if (ln.StartsWith("## Instalaci", StringComparison.OrdinalIgnoreCase)) break;
                ln = ln.Replace("### ", "").Replace("## ", "").Replace("**", "").Replace("`", "");
                if (ln.Length > 88) ln = ln.Substring(0, 85) + "...";
                clean.Add(ln);
            }
            string res = string.Join("\n", clean.ToArray());
            if (res.Length > 460) res = res.Substring(0, 457) + "...";
            return res;
        }

        private bool TryFetchLatestReleaseFromApi(out string tag, out string name, out string htmlUrl, out string dllUrl, out string iniUrl, out string notes, out string err) {
            tag = ""; name = ""; htmlUrl = ""; dllUrl = ""; iniUrl = ""; notes = ""; err = "";
            try {
                string apiUrl = "https://api.github.com/repos/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases/latest";
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.Method = "GET";
                req.UserAgent = "PaidBodyguards-GTAIV/" + ModVersion;
                req.Accept = "application/vnd.github+json";
                req.Timeout = 6000;
                req.ReadWriteTimeout = 8000;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream st = resp.GetResponseStream())
                using (StreamReader sr = new StreamReader(st, Encoding.UTF8)) {
                    string json = sr.ReadToEnd();
                    tag = ExtractJsonStringField(json, "tag_name");
                    name = ExtractJsonStringField(json, "name");
                    htmlUrl = ExtractJsonStringField(json, "html_url");
                    notes = CondenseReleaseNotes(ExtractJsonStringField(json, "body"));

                    MatchCollection urls = Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
                    for (int i = 0; i < urls.Count; i++) {
                        string u = UnescapeJsonString(urls[i].Groups[1].Value);
                        if (!IsAllowedGitHubUrl(u)) continue;
                        if (u.EndsWith("/PaidBodyguards.net.dll", StringComparison.OrdinalIgnoreCase)) dllUrl = u;
                        else if (u.EndsWith("/PaidBodyguards.ini", StringComparison.OrdinalIgnoreCase)) iniUrl = u;
                    }
                    return !string.IsNullOrEmpty(tag);
                }
            } catch (Exception ex) {
                err = ex.Message;
                return false;
            }
        }

        private bool TryFetchLatestReleaseViaRedirect(out string tag, out string name, out string htmlUrl, out string dllUrl, out string iniUrl, out string notes) {
            tag = ""; name = ""; htmlUrl = ""; dllUrl = ""; iniUrl = ""; notes = "";
            try {
                string url = "https://github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases/latest";
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "HEAD";
                req.UserAgent = "PaidBodyguards-GTAIV/" + ModVersion;
                req.AllowAutoRedirect = true;
                req.Timeout = 6000;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse()) {
                    string finalUrl = (resp.ResponseUri != null) ? resp.ResponseUri.AbsoluteUri : "";
                    Match m = Regex.Match(finalUrl, "/releases/tag/([^/?#]+)", RegexOptions.IgnoreCase);
                    if (!m.Success) return false;
                    tag = m.Groups[1].Value.Trim();
                    name = "PaidBodyguards " + tag;
                    htmlUrl = "https://github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases/tag/" + tag;
                    dllUrl = "https://github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases/download/" + tag + "/PaidBodyguards.net.dll";
                    iniUrl = "https://github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases/download/" + tag + "/PaidBodyguards.ini";
                    return true;
                }
            } catch {
                return false;
            }
        }

        private void RunUpdateCheckWorker(bool manual) {
            EnableTls12ForNet40();

            string tag, name, htmlUrl, dllUrl, iniUrl, notes, err;
            bool ok = TryFetchLatestReleaseFromApi(out tag, out name, out htmlUrl, out dllUrl, out iniUrl, out notes, out err);
            if (!ok) {
                ok = TryFetchLatestReleaseViaRedirect(out tag, out name, out htmlUrl, out dllUrl, out iniUrl, out notes);
            }

            if (!ok || string.IsNullOrEmpty(tag)) {
                lock (updateLock) {
                    updateState = UpdateCheckState.Failed;
                    updateErrorText = string.IsNullOrEmpty(err) ? L("Sin conexion con GitHub.", "Could not reach GitHub.") : err;
                    updateMenuDirty = true;
                }
                if (manual) {
                    QueueUpdateToast(L("No se pudo comprobar actualizaciones (sin conexion o limite de GitHub).", "Update check failed (offline or GitHub unreachable)."), 3500);
                }
                return;
            }

            Version localVer, remoteVer;
            bool isNewer = TryParseModVersion(ModVersion, out localVer)
                && TryParseModVersion(tag, out remoteVer)
                && (remoteVer.CompareTo(localVer) > 0);

            if (string.IsNullOrEmpty(htmlUrl)) {
                htmlUrl = "https://github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases/tag/" + tag;
            }

            lock (updateLock) {
                latestVersionTag = tag;
                latestReleaseName = string.IsNullOrEmpty(name) ? ("PaidBodyguards " + tag) : name;
                latestReleaseUrl = htmlUrl;
                latestDllUrl = dllUrl;
                latestIniUrl = iniUrl;
                latestHasIniAsset = !string.IsNullOrEmpty(iniUrl);
                latestReleaseNotesShort = notes;
                updateErrorText = "";
                updateState = isNewer ? UpdateCheckState.UpdateAvailable : UpdateCheckState.UpToDate;
                updateMenuDirty = true;
            }

            if (manual) {
                if (isNewer) {
                    QueueUpdateToast(L("Nueva version disponible: " + tag + " (tienes v" + ModVersion + ")!", "New version available: " + tag + " (you have v" + ModVersion + ")!"), 4500);
                } else {
                    QueueUpdateToast(L("Tienes la ultima version instalada (v" + ModVersion + ").", "You already have the latest version (v" + ModVersion + ")."), 3200);
                }
            }
        }

        private static bool DownloadFileValidated(string url, string destPath, int minBytes, int maxBytes) {
            if (!IsAllowedGitHubUrl(url)) return false;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = "PaidBodyguards-GTAIV/" + ModVersion;
            req.AllowAutoRedirect = true;
            req.Timeout = 15000;
            req.ReadWriteTimeout = 20000;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse()) {
                if (resp.StatusCode != HttpStatusCode.OK) return false;
                if (resp.ResponseUri != null && !IsAllowedGitHubUrl(resp.ResponseUri.AbsoluteUri)) return false;
                using (Stream st = resp.GetResponseStream())
                using (FileStream fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None)) {
                    byte[] buf = new byte[16384];
                    int total = 0;
                    int read;
                    while ((read = st.Read(buf, 0, buf.Length)) > 0) {
                        total += read;
                        if (total > maxBytes) return false;
                        fs.Write(buf, 0, read);
                    }
                    return total >= minBytes;
                }
            }
        }

        private static bool IsValidPeDllFile(string path) {
            try {
                if (!File.Exists(path)) return false;
                byte[] hdr = new byte[2];
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                    if (fs.Length < 50000) return false;
                    if (fs.Read(hdr, 0, 2) != 2) return false;
                }
                return hdr[0] == 0x4D && hdr[1] == 0x5A; // "MZ"
            } catch {
                return false;
            }
        }

        private static bool IsValidModIniFile(string path) {
            try {
                if (!File.Exists(path)) return false;
                string txt = File.ReadAllText(path, Encoding.UTF8);
                return txt.IndexOf("[General]", StringComparison.OrdinalIgnoreCase) >= 0
                    || txt.IndexOf("[Teclas]", StringComparison.OrdinalIgnoreCase) >= 0;
            } catch {
                return false;
            }
        }

        private static string EscapePsSingleQuoted(string value) {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Replace("'", "''");
        }

        private void StartDownloadAndArmUpdateAsync() {
            string dllUrl;
            string iniUrl;
            string targetTag;
            string scriptsDir;

            lock (updateLock) {
                if (updateState != UpdateCheckState.UpdateAvailable) return;
                if (string.IsNullOrEmpty(latestDllUrl)) {
                    QueueUpdateToast(L("Este Release no incluye PaidBodyguards.net.dll. Abre el navegador.", "This Release has no PaidBodyguards.net.dll asset. Open browser instead."), 4000);
                    return;
                }
                dllUrl = latestDllUrl;
                iniUrl = latestIniUrl;
                targetTag = latestVersionTag;
                updateState = UpdateCheckState.Downloading;
                updateErrorText = "";
                updateMenuDirty = true;
            }

            try {
                scriptsDir = Path.Combine(Game.InstallFolder, "scripts");
            } catch {
                lock (updateLock) {
                    updateState = UpdateCheckState.UpdateAvailable;
                    updateMenuDirty = true;
                }
                ShowMessage(L("No se pudo localizar la carpeta scripts de GTA IV.", "Could not locate GTA IV scripts folder."), 3500);
                return;
            }

            ShowMessage(L("Descargando actualizacion " + targetTag + " en segundo plano...", "Downloading update " + targetTag + " in background..."), 3500);
            BuildMenuEntries();

            Thread t = new Thread(() => RunDownloadAndArmWorker(dllUrl, iniUrl, targetTag, scriptsDir));
            t.IsBackground = true;
            t.Start();
        }

        private void RunDownloadAndArmWorker(string dllUrl, string iniUrl, string targetTag, string scriptsDir) {
            EnableTls12ForNet40();
            string tempDir = GetUpdateTempDir();
            try {
                Directory.CreateDirectory(tempDir);
                string cancelFlag = Path.Combine(tempDir, "cancel.flag");
                try { if (File.Exists(cancelFlag)) File.Delete(cancelFlag); } catch { }

                string pendingDll = Path.Combine(tempDir, "PaidBodyguards.net.dll.pending");
                string pendingIni = Path.Combine(tempDir, "PaidBodyguards.ini.pending");
                try { if (File.Exists(pendingDll)) File.Delete(pendingDll); } catch { }
                try { if (File.Exists(pendingIni)) File.Delete(pendingIni); } catch { }

                if (!DownloadFileValidated(dllUrl, pendingDll, 50000, 20 * 1024 * 1024) || !IsValidPeDllFile(pendingDll)) {
                    throw new Exception(L("Archivo DLL descargado invalido o incompleto.", "Downloaded DLL file is invalid or incomplete."));
                }

                bool hasIni = false;
                if (!string.IsNullOrEmpty(iniUrl)) {
                    if (DownloadFileValidated(iniUrl, pendingIni, 500, 2 * 1024 * 1024) && IsValidModIniFile(pendingIni)) {
                        hasIni = true;
                    } else {
                        try { if (File.Exists(pendingIni)) File.Delete(pendingIni); } catch { }
                    }
                }

                if (!LaunchApplyOnExitHelper(tempDir, scriptsDir, pendingDll, hasIni ? pendingIni : "", targetTag)) {
                    throw new Exception(L("No se pudo programar el aplicador al cerrar GTA IV.", "Could not schedule the exit update helper."));
                }

                lock (updateLock) {
                    updateState = UpdateCheckState.ArmedOnExit;
                    updateMenuDirty = true;
                }
                QueueUpdateToast(
                    L("Actualizacion " + targetTag + " lista! Se aplicara al cerrar GTA IV (tu agenda y coche se conservan).",
                      "Update " + targetTag + " ready! It will apply when GTA IV closes (your roster & car stay intact)."),
                    6000);
            } catch (Exception ex) {
                lock (updateLock) {
                    updateState = UpdateCheckState.UpdateAvailable;
                    updateErrorText = ex.Message;
                    updateMenuDirty = true;
                }
                QueueUpdateToast(L("Error descargando actualizacion: ", "Update download error: ") + ex.Message, 4500);
            }
        }

        private bool LaunchApplyOnExitHelper(string tempDir, string scriptsDir, string pendingDll, string pendingIni, string targetTag) {
            try {
                int gtaPid = Process.GetCurrentProcess().Id;
                string copyScriptPath = Path.Combine(tempDir, "copy_files.ps1");
                string waiterScriptPath = Path.Combine(tempDir, "apply_update.ps1");
                string cancelFlag = Path.Combine(tempDir, "cancel.flag");
                string markerPath = Path.Combine(tempDir, "last_applied_version.txt");

                // Script 1: realiza la copia real de DLL e INI (con backup .prev). Nunca toca PaidBodyguards_Slots ni Roster.
                StringBuilder copySb = new StringBuilder();
                copySb.AppendLine("$ErrorActionPreference = 'Stop'");
                copySb.AppendLine("$scriptsDir = '" + EscapePsSingleQuoted(scriptsDir) + "'");
                copySb.AppendLine("$pendingDll = '" + EscapePsSingleQuoted(pendingDll) + "'");
                copySb.AppendLine("$pendingIni = '" + EscapePsSingleQuoted(pendingIni) + "'");
                copySb.AppendLine("$markerPath = '" + EscapePsSingleQuoted(markerPath) + "'");
                copySb.AppendLine("$targetTag = '" + EscapePsSingleQuoted(targetTag) + "'");
                copySb.AppendLine("$destDll = Join-Path $scriptsDir 'PaidBodyguards.net.dll'");
                copySb.AppendLine("$prevDll = Join-Path $scriptsDir 'PaidBodyguards.net.dll.prev'");
                copySb.AppendLine("if (Test-Path $destDll) { Copy-Item -LiteralPath $destDll -Destination $prevDll -Force }");
                copySb.AppendLine("Copy-Item -LiteralPath $pendingDll -Destination $destDll -Force");
                copySb.AppendLine("if ($pendingIni -ne '' -and (Test-Path $pendingIni)) {");
                copySb.AppendLine("    $destIni = Join-Path $scriptsDir 'PaidBodyguards.ini'");
                copySb.AppendLine("    $prevIni = Join-Path $scriptsDir 'PaidBodyguards.ini.prev'");
                copySb.AppendLine("    if (Test-Path $destIni) { Copy-Item -LiteralPath $destIni -Destination $prevIni -Force }");
                copySb.AppendLine("    Copy-Item -LiteralPath $pendingIni -Destination $destIni -Force");
                copySb.AppendLine("}");
                copySb.AppendLine("Set-Content -LiteralPath $markerPath -Value $targetTag -Encoding UTF8");
                copySb.AppendLine("Remove-Item -LiteralPath $pendingDll -Force -ErrorAction SilentlyContinue");
                copySb.AppendLine("if ($pendingIni -ne '') { Remove-Item -LiteralPath $pendingIni -Force -ErrorAction SilentlyContinue }");
                File.WriteAllText(copyScriptPath, copySb.ToString(), new UTF8Encoding(false));

                // Script 2: espera silenciosamente a que cierre GTAIV.exe, verifica cancelacion y eleva solo si Program Files lo requiere.
                StringBuilder waitSb = new StringBuilder();
                waitSb.AppendLine("$gtaPid = " + gtaPid);
                waitSb.AppendLine("$scriptsDir = '" + EscapePsSingleQuoted(scriptsDir) + "'");
                waitSb.AppendLine("$copyScript = '" + EscapePsSingleQuoted(copyScriptPath) + "'");
                waitSb.AppendLine("$cancelFlag = '" + EscapePsSingleQuoted(cancelFlag) + "'");
                waitSb.AppendLine("$pendingDll = '" + EscapePsSingleQuoted(pendingDll) + "'");
                waitSb.AppendLine("try { Wait-Process -Id $gtaPid -ErrorAction SilentlyContinue } catch { }");
                waitSb.AppendLine("Start-Sleep -Milliseconds 1500");
                waitSb.AppendLine("if ((Test-Path $cancelFlag) -or -not (Test-Path $pendingDll)) { exit 0 }");
                waitSb.AppendLine("$canWrite = $false");
                waitSb.AppendLine("try {");
                waitSb.AppendLine("    $probe = Join-Path $scriptsDir '_pb_update_probe.tmp'");
                waitSb.AppendLine("    Set-Content -LiteralPath $probe -Value 'ok' -ErrorAction Stop");
                waitSb.AppendLine("    Remove-Item -LiteralPath $probe -Force -ErrorAction SilentlyContinue");
                waitSb.AppendLine("    $canWrite = $true");
                waitSb.AppendLine("} catch { $canWrite = $false }");
                waitSb.AppendLine("if ($canWrite) {");
                waitSb.AppendLine("    & $copyScript");
                waitSb.AppendLine("} else {");
                waitSb.AppendLine("    Start-Process -FilePath 'powershell.exe' -Verb RunAs -WindowStyle Hidden -ArgumentList ('-NoProfile -ExecutionPolicy Bypass -File \"' + $copyScript + '\"') -Wait");
                waitSb.AppendLine("}");
                File.WriteAllText(waiterScriptPath, waitSb.ToString(), new UTF8Encoding(false));

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "powershell.exe";
                psi.Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + waiterScriptPath + "\"";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
                return true;
            } catch {
                return false;
            }
        }

        private void CancelArmedUpdate() {
            try {
                string tempDir = GetUpdateTempDir();
                Directory.CreateDirectory(tempDir);
                File.WriteAllText(Path.Combine(tempDir, "cancel.flag"), "cancel", Encoding.UTF8);
                string pendingDll = Path.Combine(tempDir, "PaidBodyguards.net.dll.pending");
                string pendingIni = Path.Combine(tempDir, "PaidBodyguards.ini.pending");
                try { if (File.Exists(pendingDll)) File.Delete(pendingDll); } catch { }
                try { if (File.Exists(pendingIni)) File.Delete(pendingIni); } catch { }
            } catch { }

            lock (updateLock) {
                if (updateState == UpdateCheckState.ArmedOnExit) {
                    updateState = UpdateCheckState.UpdateAvailable;
                }
                updateMenuDirty = true;
            }
            ShowMessage(L("Actualizacion pendiente cancelada.", "Pending update cancelled."), 2800);
            if (menuOpen && menuView == "updates") BuildMenuEntries();
        }

        private void OpenLatestReleaseInBrowser() {
            string url;
            lock (updateLock) {
                url = !string.IsNullOrEmpty(latestReleaseUrl)
                    ? latestReleaseUrl
                    : ("https://github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases/latest");
            }
            if (!IsAllowedGitHubUrl(url)) {
                url = "https://github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases/latest";
            }
            CloseMenu();
            try {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                ShowMessage(L("Abriendo pagina del Release en el navegador...", "Opening Release page in your browser..."), 3000);
            } catch {
                ShowMessage(L("No se pudo abrir el navegador. Visita github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases", "Could not open browser. Visit github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases"), 4500);
            }
        }

        private void ToggleAutoUpdateCheckSetting() {
            enableUpdateCheck = !enableUpdateCheck;
            SaveUpdateCheckSettingToIni();
            ShowMessage(L("Comprobar actualizaciones al iniciar: ", "Check for updates on startup: ") + (enableUpdateCheck ? "ON" : "OFF"), 2600);
            if (menuOpen && menuView == "updates") BuildMenuEntries();
        }

        private void SaveUpdateCheckSettingToIni() {
            try {
                string path = Path.Combine(Game.InstallFolder, "scripts\\PaidBodyguards.ini");
                if (!File.Exists(path)) return;
                string[] lines = File.ReadAllLines(path);
                List<string> outLines = new List<string>(lines.Length + 4);
                bool inSection = false;
                bool foundSection = false;
                bool writtenKey = false;
                string valLine = "ComprobarActualizaciones=" + (enableUpdateCheck ? "true" : "false");

                for (int i = 0; i < lines.Length; i++) {
                    string t = lines[i].Trim();
                    if (t.StartsWith("[") && t.EndsWith("]")) {
                        if (inSection && !writtenKey) {
                            outLines.Add(valLine);
                            writtenKey = true;
                        }
                        inSection = t.Equals("[Actualizaciones]", StringComparison.OrdinalIgnoreCase);
                        if (inSection) foundSection = true;
                        outLines.Add(lines[i]);
                        continue;
                    }
                    if (inSection && t.StartsWith("ComprobarActualizaciones=", StringComparison.OrdinalIgnoreCase)) {
                        outLines.Add(valLine);
                        writtenKey = true;
                    } else {
                        outLines.Add(lines[i]);
                    }
                }

                if (inSection && !writtenKey) {
                    outLines.Add(valLine);
                    writtenKey = true;
                }
                if (!foundSection) {
                    if (outLines.Count > 0 && outLines[outLines.Count - 1].Trim().Length > 0) outLines.Add("");
                    outLines.Add("[Actualizaciones]");
                    outLines.Add("; Comprobar automaticamente en GitHub si existe una nueva version al iniciar GTA IV (true / false)");
                    outLines.Add(valLine);
                }

                File.WriteAllLines(path, outLines.ToArray());
            } catch { }
        }

        private void UpdateAutoUpdaterTick(double deltaMs) {
            // 1) Confirmacion unica tras aplicar una actualizacion exitosa en el cierre anterior
            if (!postUpdateConfirmChecked && (!showStartupHelp || startupNoticeShown)) {
                startupUpdateDelayMs += deltaMs;
                if (startupUpdateDelayMs >= 6000.0) {
                    postUpdateConfirmChecked = true;
                    try {
                        string marker = Path.Combine(GetUpdateTempDir(), "last_applied_version.txt");
                        if (File.Exists(marker)) {
                            string applied = File.ReadAllText(marker, Encoding.UTF8).Trim();
                            try { File.Delete(marker); } catch { }
                            Version appliedV, curV;
                            if (TryParseModVersion(applied, out appliedV) && TryParseModVersion(ModVersion, out curV) && appliedV.CompareTo(curV) == 0) {
                                ShowMessage(L("PaidBodyguards actualizado a v" + ModVersion + "! Tu agenda y coche personal siguen intactos.", "PaidBodyguards updated to v" + ModVersion + "! Your roster and personal car are intact."), 6000);
                                startupUpdateNoticeShown = true;
                                return;
                            }
                        }
                    } catch { }
                }
            }

            // 2) Despachar mensajes/refrescos desde los hilos de red (siempre en el hilo principal del script)
            string toast = "";
            int toastMs = 0;
            bool refreshMenu = false;
            bool triggerStartupAlert = false;
            string availTag = "";

            lock (updateLock) {
                if (!string.IsNullOrEmpty(updatePendingToast)) {
                    toast = updatePendingToast;
                    toastMs = updatePendingToastMs;
                    updatePendingToast = "";
                    updatePendingToastMs = 0;
                }
                if (updateMenuDirty) {
                    refreshMenu = true;
                    updateMenuDirty = false;
                }
                if (!startupUpdateNoticeShown && postUpdateConfirmChecked && updateState == UpdateCheckState.UpdateAvailable && !string.IsNullOrEmpty(latestVersionTag)) {
                    startupUpdateNoticeShown = true;
                    triggerStartupAlert = true;
                    availTag = latestVersionTag;
                }
            }

            if (!string.IsNullOrEmpty(toast)) {
                ShowMessage(toast, toastMs > 0 ? toastMs : 3500);
            } else if (triggerStartupAlert) {
                ShowMessage(
                    L("Nueva version de PaidBodyguards disponible: " + availTag + " (tienes v" + ModVersion + "). Abre " + keyMenu + " > Actualizaciones.",
                      "New PaidBodyguards version available: " + availTag + " (you have v" + ModVersion + "). Open " + keyMenu + " > Updates."),
                    6000);
            }

            if (refreshMenu && menuOpen && (menuView == "updates" || menuView == "main" || menuView == "ajustes")) {
                BuildMenuEntries();
            }
        }

        private void BuildUpdatesMenuEntries() {
            string backView = string.IsNullOrEmpty(updatesMenuReturnView) ? "ajustes" : updatesMenuReturnView;
            AddMenuEntry(L("< Volver", "< Back"), L("Volver al menu anterior.", "Return to previous menu."), true, () => NavigateMenuTo(backView));

            UpdateCheckState st;
            string tag, relName, notes, err;
            bool hasDll, hasIni;
            lock (updateLock) {
                st = updateState;
                tag = latestVersionTag;
                relName = latestReleaseName;
                notes = latestReleaseNotesShort;
                err = updateErrorText;
                hasDll = !string.IsNullOrEmpty(latestDllUrl);
                hasIni = latestHasIniAsset;
            }

            string statusText;
            System.Drawing.Color statusCol = System.Drawing.Color.White;
            if (st == UpdateCheckState.Checking) {
                statusText = L("Comprobando en GitHub...", "Checking GitHub...");
                statusCol = System.Drawing.Color.FromArgb(255, 160, 235, 255);
            } else if (st == UpdateCheckState.UpdateAvailable) {
                statusText = L("Nueva version disponible: ", "New version available: ") + tag;
                statusCol = System.Drawing.Color.FromArgb(255, 255, 225, 110);
            } else if (st == UpdateCheckState.Downloading) {
                statusText = L("Descargando ", "Downloading ") + tag + "...";
                statusCol = System.Drawing.Color.FromArgb(255, 160, 235, 255);
            } else if (st == UpdateCheckState.ArmedOnExit) {
                statusText = L("Lista para aplicar al cerrar GTA IV (", "Ready to apply when GTA IV closes (") + tag + ")";
                statusCol = System.Drawing.Color.FromArgb(255, 130, 255, 155);
            } else if (st == UpdateCheckState.UpToDate) {
                statusText = L("Actualizado (ultima version)", "Up to date (latest version)");
                statusCol = System.Drawing.Color.FromArgb(255, 145, 255, 175);
            } else if (st == UpdateCheckState.Failed) {
                statusText = L("Sin conexion con GitHub", "Could not reach GitHub");
                statusCol = System.Drawing.Color.FromArgb(255, 255, 150, 140);
            } else {
                statusText = L("Sin comprobar aun", "Not checked yet");
            }

            string summaryInfo = L("Version instalada: v", "Installed version: v") + ModVersion
                + (!string.IsNullOrEmpty(tag) ? (L("\nUltima en GitHub: ", "\nLatest on GitHub: ") + tag) : "")
                + (!string.IsNullOrEmpty(relName) ? ("\n" + relName) : "")
                + (st == UpdateCheckState.Failed && !string.IsNullOrEmpty(err) ? (L("\nDetalle: ", "\nDetails: ") + err) : "")
                + (!string.IsNullOrEmpty(notes) ? (L("\n\nNovedades:\n", "\n\nChangelog:\n") + notes) : "");

            AddMenuEntry(L("Estado: ", "Status: ") + statusText, summaryInfo, false, null, statusCol);

            if (st == UpdateCheckState.UpdateAvailable && hasDll) {
                string filesInfo = hasIni
                    ? L("Reemplaza PaidBodyguards.net.dll y PaidBodyguards.ini (con backup .prev) para aplicar nuevos puntos de misiones, Reclutadores y mejoras.\n\nTu agenda de guardias, niveles, armas y vehiculo personal comprado se conservan INTACTOS.",
                        "Replaces PaidBodyguards.net.dll and PaidBodyguards.ini (with .prev backup) so updated mission spots, Recruiters, and tuning apply.\n\nYour guard roster, levels, weapons, and personal vehicle remain INTACT.")
                    : L("Reemplaza PaidBodyguards.net.dll (con backup .prev) al cerrar GTA IV.\n\nTu agenda de guardias y vehiculo personal se conservan INTACTOS.",
                        "Replaces PaidBodyguards.net.dll (with .prev backup) when GTA IV closes.\n\nYour guard roster and personal vehicle remain INTACT.");
                AddMenuEntry(
                    L("Descargar y aplicar al cerrar GTA IV", "Download & apply on GTA IV exit"),
                    L("Descarga ", "Downloads ") + tag + L(" desde GitHub y lo instala automaticamente en cuanto cierres el juego.\n\n", " from GitHub and installs it automatically as soon as you exit the game.\n\n") + filesInfo,
                    true,
                    StartDownloadAndArmUpdateAsync,
                    System.Drawing.Color.FromArgb(255, 130, 255, 155),
                    true);
            } else if (st == UpdateCheckState.ArmedOnExit) {
                AddMenuEntry(
                    L("Cancelar actualizacion pendiente", "Cancel pending update"),
                    L("Cancela la instalacion programada de " + tag + " al cerrar GTA IV y borra los archivos temporales.", "Cancels the scheduled " + tag + " install on GTA IV exit and cleans up temporary files."),
                    true,
                    CancelArmedUpdate,
                    System.Drawing.Color.FromArgb(255, 255, 185, 125));
            }

            AddMenuEntry(
                L("Abrir pagina del Release en navegador", "Open Release page in browser"),
                L("Cierra este menu y abre github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases en tu navegador para ver notas completas o descargar manualmente.", "Closes this menu and opens github.com/" + UpdateRepoOwner + "/" + UpdateRepoName + "/releases in your browser to view full notes or download manually."),
                true,
                OpenLatestReleaseInBrowser,
                System.Drawing.Color.FromArgb(255, 150, 235, 255));

            AddMenuEntry(
                L("Comprobar actualizaciones ahora", "Check for updates now"),
                L("Consulta en segundo plano si hay una nueva version publicada en GitHub.", "Checks GitHub in the background for a newer release."),
                true,
                () => StartUpdateCheckAsync(true));

            AddMenuEntry(
                L("Comprobar al iniciar: ", "Check on startup: ") + (enableUpdateCheck ? "ON" : "OFF"),
                L("Activa o desactiva la comprobacion automatica en segundo plano al abrir GTA IV (se guarda en [Actualizaciones] de PaidBodyguards.ini).", "Enables or disables automatic background update checks when starting GTA IV (saved under [Actualizaciones] in PaidBodyguards.ini)."),
                true,
                ToggleAutoUpdateCheckSetting);
        }
    }
}
