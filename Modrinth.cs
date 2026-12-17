using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace MCModTool
{
    public class ModrinthInfo
    {
        public string Title;
        public string Slug;
        public string ProjectId;
        public string Description;
        public string IconUrl;
        public double Downloads;
        public byte[] IconPng;
    }

    /// <summary>
    /// Lấy tên + icon mod từ API công khai của Modrinth.
    /// </summary>
    public static class ModrinthClient
    {
        private static readonly HttpClient Http = CreateHttp();

        private static HttpClient CreateHttp()
        {
            try
            {
                // .NET Framework 4.8 mac dinh co the chua bat TLS 1.2.
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;
            }
            catch
            {
                // bo qua
            }
            HttpClient c = new HttpClient();
            c.Timeout = TimeSpan.FromSeconds(25);
            try { c.DefaultRequestHeaders.UserAgent.ParseAdd("MCModTool/1.0 (Fabric mod editor)"); }
            catch { }
            try { c.DefaultRequestHeaders.Accept.ParseAdd("application/json"); }
            catch { }
            return c;
        }

        public static async Task<ModrinthInfo> FetchAsync(string modId)
        {
            string query = (modId ?? "").Trim();
            if (query.Length == 0) return null;

            // 1) Thu truy van truc tiep theo modid (Modrinth chap nhan ca id lan slug).
            string projectJson = await TryGetStringAsync("https://api.modrinth.com/v2/project/" + Uri.EscapeDataString(query));
            if (projectJson == null)
            {
                string alt = query.Replace('_', '-');
                if (alt != query)
                    projectJson = await TryGetStringAsync("https://api.modrinth.com/v2/project/" + Uri.EscapeDataString(alt));
            }
            if (projectJson != null) return await ParseProjectAsync(projectJson);

            // 2) Khong khop -> tim kiem tren Modrinth.
            // Modrinth search khong hieu chuoi lien kieu "packetfixer" (tra ve 0 hit),
            // nen phai thu ca cac cach tach/tiem prefix (packet, packet fixer...).
            string targetNorm = NormalizeKey(query);
            Dictionary<string, object> chosen = null;
            int bestScore = 0;
            foreach (string candidate in BuildSearchQueries(query))
            {
                string searchJson = await TryGetStringAsync(
                    "https://api.modrinth.com/v2/search?limit=20&query=" + Uri.EscapeDataString(candidate));
                if (searchJson == null) continue;
                Dictionary<string, object> searchRoot;
                try { searchRoot = MiniJson.Parse(searchJson) as Dictionary<string, object>; }
                catch (FormatException) { continue; }
                if (searchRoot == null) continue;
                List<object> hits = searchRoot.ContainsKey("hits") ? searchRoot["hits"] as List<object> : null;
                if (hits == null || hits.Count == 0) continue;

                foreach (object o in hits)
                {
                    Dictionary<string, object> hit = o as Dictionary<string, object>;
                    if (hit == null) continue;
                    int score = MatchScore(hit, targetNorm);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        chosen = hit;
                    }
                }
                if (bestScore >= 100) break; // trung chinh xac slug/ten sau khi bo dau
            }
            if (chosen == null) return null;

            ModrinthInfo info = new ModrinthInfo();
            info.Title = GetString(chosen, "title");
            info.Slug = GetString(chosen, "slug");
            info.ProjectId = GetString(chosen, "project_id");
            info.Description = GetString(chosen, "description");
            if (string.IsNullOrEmpty(info.ProjectId)) info.ProjectId = GetString(chosen, "id");
            info.IconUrl = ChooseIconUrl(chosen, info.ProjectId);
            info.Downloads = GetDouble(chosen, "downloads");
            info.IconPng = await GetIconAsync(info.IconUrl);
            return info;
        }

        /// <summary>
        /// Tìm kiếm tự do trên Modrinth (trả về danh sách để người dùng tự chọn mod khác).
        /// </summary>
        public static async Task<List<ModrinthInfo>> SearchAsync(string query, int limit)
        {
            string q = (query ?? "").Trim();
            if (q.Length == 0) return new List<ModrinthInfo>();
            if (limit < 1) limit = 1;
            if (limit > 100) limit = 100;

            return await SearchUrlAsync(
                "https://api.modrinth.com/v2/search?limit=" + limit + "&query=" + Uri.EscapeDataString(q));
        }

        /// <summary>
        /// Danh sách mod Fabric phổ biến (xếp theo lượt tải) để người dùng chọn sẵn.
        /// </summary>
        public static async Task<List<ModrinthInfo>> PopularAsync(int limit)
        {
            if (limit < 1) limit = 1;
            if (limit > 100) limit = 100;
            string facets = "[[\"project_type:mod\"],[\"categories:fabric\"]]";
            return await SearchUrlAsync(
                "https://api.modrinth.com/v2/search?limit=" + limit + "&index=downloads&facets=" + Uri.EscapeDataString(facets));
        }

        private static async Task<List<ModrinthInfo>> SearchUrlAsync(string url)
        {
            List<ModrinthInfo> results = new List<ModrinthInfo>();
            string json = await TryGetStringAsync(url);
            if (json == null) return results;
            Dictionary<string, object> root;
            try { root = MiniJson.Parse(json) as Dictionary<string, object>; }
            catch (FormatException) { return results; }
            if (root == null) return results;
            List<object> hits = root.ContainsKey("hits") ? root["hits"] as List<object> : null;
            if (hits == null) return results;

            foreach (object o in hits)
            {
                Dictionary<string, object> hit = o as Dictionary<string, object>;
                if (hit == null) continue;
                ModrinthInfo info = new ModrinthInfo();
                info.Title = GetString(hit, "title");
                info.Slug = GetString(hit, "slug");
                info.ProjectId = GetString(hit, "project_id");
                info.Description = GetString(hit, "description");
                info.IconUrl = ChooseIconUrl(hit, info.ProjectId);
                info.Downloads = GetDouble(hit, "downloads");
                results.Add(info);
            }
            return results;
        }

        private static string NormalizeKey(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            foreach (char c in s.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        private static void AddUnique(List<string> list, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            foreach (string x in list)
                if (string.Equals(x, value, StringComparison.OrdinalIgnoreCase)) return;
            list.Add(value);
        }

        private static List<string> BuildSearchQueries(string query)
        {
            List<string> list = new List<string>();
            AddUnique(list, query.Trim());
            AddUnique(list, query.Replace('_', ' ').Replace('-', ' ').Trim());
            AddUnique(list, query.Replace('_', '-').Trim());

            string compact = query.Replace(" ", "");
            int n = compact.Length;
            // Tiêm prefix: "packetfixer" -> "packetfix", "packetfix", ..., "packet", ...
            for (int len = n - 1; len >= 4; len--)
                AddUnique(list, compact.Substring(0, len));
            if (n >= 6)
            {
                AddUnique(list, compact.Substring(0, Math.Max(4, n * 2 / 3)));
                AddUnique(list, compact.Substring(0, Math.Max(4, n / 2)));
            }
            return list;
        }

        private static int MatchScore(Dictionary<string, object> hit, string targetNorm)
        {
            if (targetNorm.Length == 0) return 0;
            int best = 0;
            string[] fields = { GetString(hit, "slug"), GetString(hit, "title") };
            foreach (string f in fields)
            {
                string n = NormalizeKey(f);
                if (n.Length == 0) continue;
                int score = 0;
                if (n == targetNorm) score = 100;
                else if (n.StartsWith(targetNorm, StringComparison.Ordinal))
                    score = 95 - Math.Min(4, n.Length - targetNorm.Length);
                else if (targetNorm.StartsWith(n, StringComparison.Ordinal))
                    score = 80 - Math.Min(4, targetNorm.Length - n.Length);
                if (score > best) best = score;
            }
            return best;
        }

        private static async Task<ModrinthInfo> ParseProjectAsync(string json)
        {
            Dictionary<string, object> root;
            try { root = MiniJson.Parse(json) as Dictionary<string, object>; }
            catch (FormatException) { return null; }
            if (root == null) return null;

            ModrinthInfo info = new ModrinthInfo();
            info.Title = GetString(root, "title");
            if (string.IsNullOrEmpty(info.Title)) info.Title = GetString(root, "name");
            info.Slug = GetString(root, "slug");
            info.ProjectId = GetString(root, "id");
            info.Description = GetString(root, "description");
            info.IconUrl = ChooseIconUrl(root, info.ProjectId);
            info.Downloads = GetDouble(root, "downloads");
            info.IconPng = await GetIconAsync(info.IconUrl);
            return info;
        }

        private static string GetString(Dictionary<string, object> obj, string key)
        {
            object v;
            if (!obj.TryGetValue(key, out v) || v == null) return null;
            return v as string;
        }

        private static double GetDouble(Dictionary<string, object> obj, string key)
        {
            object v;
            if (!obj.TryGetValue(key, out v) || v == null) return 0;
            if (v is double) return (double)v;
            double d;
            if (double.TryParse(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture),
                System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) return d;
            return 0;
        }

        /// <summary>
        /// Modrinth tra ve icon_url dang WebP (_96.webp) ma GDI+ cua Windows khong doc duoc.
        /// Uu tien raw_icon_url (PNG goc), sau do tu dung URL PNG theo project id.
        /// </summary>
        private static string ChooseIconUrl(Dictionary<string, object> obj, string projectId)
        {
            string raw = GetString(obj, "raw_icon_url");
            if (!string.IsNullOrEmpty(raw)) return raw;
            if (!string.IsNullOrEmpty(projectId))
                return "https://cdn.modrinth.com/data/" + projectId + "/icon.png";
            return GetString(obj, "icon_url");
        }

        public static async Task<byte[]> GetIconAsync(string iconUrl)
        {
            if (string.IsNullOrEmpty(iconUrl)) return null;
            try
            {
                if (iconUrl.StartsWith("//", StringComparison.Ordinal)) iconUrl = "https:" + iconUrl;
                else if (iconUrl.StartsWith("/", StringComparison.Ordinal)) iconUrl = "https://modrinth.com" + iconUrl;

                byte[] raw = await Http.GetByteArrayAsync(iconUrl);
                if (raw == null || raw.Length == 0) return null;
                // Chuan hoa ve PNG 128x128 de nhe va chac chan hop le.
                byte[] png = NormalizeToPng(raw, 128);
                if (png != null) return png;
                // Neu doc anh that bai, thu gui nguyen ban neu no da la PNG hop le.
                try { ModProject.ValidatePng(raw); return raw; }
                catch { return null; }
            }
            catch
            {
                return null;
            }
        }

        public static byte[] NormalizeToPng(byte[] imageData, int size)
        {
            try
            {
                using (MemoryStream ms = new MemoryStream(imageData))
                using (Image src = Image.FromStream(ms))
                using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.Clear(Color.Transparent);
                        float scale = Math.Min((float)size / src.Width, (float)size / src.Height);
                        int nw = Math.Max(1, (int)Math.Round(src.Width * scale));
                        int nh = Math.Max(1, (int)Math.Round(src.Height * scale));
                        int x = (size - nw) / 2;
                        int y = (size - nh) / 2;
                        g.DrawImage(src, new Rectangle(x, y, nw, nh));
                    }
                    using (MemoryStream outMs = new MemoryStream())
                    {
                        bmp.Save(outMs, ImageFormat.Png);
                        return outMs.ToArray();
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Lấy icon tốt nhất: ưu tiên PNG gốc. Nếu chỉ có URL WebP (search API) thì hỏi
        /// /v2/project/{id} để lấy raw_icon_url (PNG) vì GDI+ không đọc được WebP.
        /// </summary>
        public static async Task<byte[]> GetBestIconAsync(ModrinthInfo info)
        {
            if (info == null) return null;
            if (info.IconPng != null) return info.IconPng;

            string url = info.IconUrl;
            if (!string.IsNullOrEmpty(url) && !url.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
            {
                byte[] img = await GetIconAsync(url);
                if (img != null) { info.IconPng = img; return img; }
            }

            if (!string.IsNullOrEmpty(info.ProjectId))
            {
                string raw = await GetRawIconUrlAsync(info.ProjectId);
                if (!string.IsNullOrEmpty(raw) && raw != url)
                {
                    byte[] img = await GetIconAsync(raw);
                    if (img != null)
                    {
                        info.IconUrl = raw;
                        info.IconPng = img;
                        return img;
                    }
                }
            }
            return null;
        }

        private static async Task<string> GetRawIconUrlAsync(string projectId)
        {
            try
            {
                string json = await TryGetStringAsync("https://api.modrinth.com/v2/project/" + Uri.EscapeDataString(projectId));
                if (json == null) return null;
                Dictionary<string, object> root = MiniJson.Parse(json) as Dictionary<string, object>;
                if (root == null) return null;
                string raw = GetString(root, "raw_icon_url");
                if (!string.IsNullOrEmpty(raw)) return raw;
                return GetString(root, "icon_url");
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// True khi Modrinth co mod dung slug/ID nay (mod that, khach co the cai cung luc -> trung ID).
        /// False khi khong co. Null khi khong hoi duoc (mat mang, het gio).
        /// </summary>
        public static bool? IdTakenOnModrinth(string id, int timeoutMs)
        {
            try
            {
                Task<string> t = Task.Run(() => TryGetStringAsync("https://api.modrinth.com/v2/project/" + Uri.EscapeDataString(id)));
                if (!t.Wait(timeoutMs)) return null;
                return t.Result != null;
            }
            catch (Exception) { return null; }
        }

        private static async Task<string> TryGetStringAsync(string url)
        {
            try
            {
                using (HttpResponseMessage resp = await Http.GetAsync(url))
                {
                    if (resp.StatusCode == HttpStatusCode.NotFound) return null;
                    if (!resp.IsSuccessStatusCode)
                        throw new InvalidOperationException("Modrinth trả về lỗi HTTP " + (int)resp.StatusCode + ".");
                    return await resp.Content.ReadAsStringAsync();
                }
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException("Không kết nối được Modrinth. Kiểm tra mạng rồi thử lại. (" + ex.Message + ")");
            }
            catch (TaskCanceledException)
            {
                throw new InvalidOperationException("Kết nối Modrinth quá lâu, thử lại sau.");
            }
        }
    }
}
