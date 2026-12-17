using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace MCModTool
{
    public class ModItem
    {
        public string Id;          // vi du: mymod:ruby
        public string Namespace;
        public string Path;
        public List<string> LangKeys = new List<string>();
        public List<string> Textures = new List<string>(); // duong dan entry .png trong jar
        public string Name;        // ten hien thi hien tai
        public string OriginalName;
    }

    public class ModRenameIdStats
    {
        public int EntriesRenamed;
        public int ClassFilesChanged;
        public int ClassStringsChanged;
        public int JsonFilesChanged;
        public int TextFilesChanged;
        public int LangKeysChanged;
        /// <summary>Jar kiểu Kynex: chỉ sửa "id" trong fabric.mod.json, không đụng class/assets.</summary>
        public bool MetadataOnly;
    }

    public class ModProject
    {
        public string SourcePath;
        public string ModId;
        /// <summary>Namespace thật của assets (assets/&lt;ns&gt;/...). Bằng ModId, trừ khi chỉ đổi id kiểu Kynex.</summary>
        public string AssetNamespace;
        public string ModName;
        public string ModVersion;
        public string ModDescription;
        public string ModIconEntry; // duong dan PNG icon cua mod (neu co)
        public List<ModItem> Items = new List<ModItem>();

        private Dictionary<string, byte[]> entries = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        private List<string> order = new List<string>();
        private Dictionary<string, DateTimeOffset> times = new Dictionary<string, DateTimeOffset>(StringComparer.Ordinal);
        private Dictionary<string, Dictionary<string, string>> langs = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        private HashSet<string> dirtyLangs = new HashSet<string>(StringComparer.Ordinal);
        private Dictionary<string, string> classHashes = new Dictionary<string, string>(StringComparer.Ordinal);
        private HashSet<string> namespaces = new HashSet<string>(StringComparer.Ordinal);
        private Dictionary<string, ModItem> itemMap = new Dictionary<string, ModItem>(StringComparer.Ordinal);

        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        public static ModProject Load(string path)
        {
            ModProject p = new ModProject();
            p.SourcePath = path;
            try
            {
                using (ZipArchive zip = ZipFile.OpenRead(path))
                {
                    foreach (ZipArchiveEntry e in zip.Entries)
                    {
                        string name = e.FullName.Replace('\\', '/');
                        p.order.Add(name);
                        p.times[name] = e.LastWriteTime;
                        if (name.EndsWith("/"))
                        {
                            p.entries[name] = new byte[0];
                            continue;
                        }
                        using (Stream s = e.Open())
                        using (MemoryStream ms = new MemoryStream())
                        {
                            s.CopyTo(ms);
                            p.entries[name] = ms.ToArray();
                        }
                        if (name.EndsWith(".class", StringComparison.OrdinalIgnoreCase))
                            p.classHashes[name] = Sha256Hex(p.entries[name]);
                    }
                }
            }
            catch (InvalidDataException)
            {
                throw new InvalidDataException("File này không phải file .jar/.zip hợp lệ.");
            }

            if (!p.entries.ContainsKey("fabric.mod.json"))
                throw new InvalidDataException("Không tìm thấy fabric.mod.json — tool chỉ hỗ trợ mod Fabric.");

            p.ParseMetadata();
            p.ParseLangs();
            p.DiscoverItems();
            return p;
        }

        private void ParseMetadata()
        {
            string text = GetText("fabric.mod.json");
            Dictionary<string, object> root = MiniJson.Parse(text) as Dictionary<string, object>;
            if (root == null) throw new InvalidDataException("fabric.mod.json không hợp lệ.");
            ModId = GetStringField(root, "id");
            if (string.IsNullOrEmpty(ModId)) throw new InvalidDataException("fabric.mod.json thiếu \"id\".");
            ModName = GetStringField(root, "name");
            if (string.IsNullOrEmpty(ModName)) ModName = ModId;
            ModVersion = GetStringField(root, "version");
            if (string.IsNullOrEmpty(ModVersion)) ModVersion = "?";
            ModDescription = GetStringField(root, "description");
            if (ModDescription == null) ModDescription = "";

            object iconObj;
            if (root.TryGetValue("icon", out iconObj))
            {
                string iconPath = iconObj as string;
                Dictionary<string, object> iconMap = iconObj as Dictionary<string, object>;
                if (iconPath == null && iconMap != null)
                {
                    // Icon dang object { "128": "assets/.../icon.png" } -> chon kich thuoc lon nhat.
                    int best = int.MinValue;
                    foreach (KeyValuePair<string, object> kv in iconMap)
                    {
                        string v = kv.Value as string;
                        if (string.IsNullOrEmpty(v)) continue;
                        int size;
                        if (!int.TryParse(kv.Key, out size)) size = 0;
                        if (size > best) { best = size; iconPath = v; }
                    }
                }
                if (!string.IsNullOrEmpty(iconPath)) ModIconEntry = iconPath.Replace('\\', '/');
            }

            AssetNamespace = FindAssetNamespace();
            namespaces.Add(AssetNamespace);
            foreach (string name in entries.Keys)
            {
                if (name.EndsWith("/")) continue;
                if (!name.StartsWith("assets/", StringComparison.Ordinal)) continue;
                int a = "assets/".Length;
                int b = name.IndexOf('/', a);
                if (b <= a) continue;
                string ns = name.Substring(a, b - a);
                if (ns != "minecraft") namespaces.Add(ns);
            }
        }

        private static string GetStringField(Dictionary<string, object> root, string key)
        {
            object v;
            if (!root.TryGetValue(key, out v) || v == null) return null;
            return v as string ?? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture);
        }

        private void ParseLangs()
        {
            foreach (string name in entries.Keys.ToList())
            {
                if (name.EndsWith("/")) continue;
                string ns, langCode;
                if (!TryParseLangPath(name, out ns, out langCode)) continue;
                if (!namespaces.Contains(ns)) continue;
                try
                {
                    object parsed = MiniJson.Parse(GetText(name));
                    Dictionary<string, object> obj = parsed as Dictionary<string, object>;
                    if (obj == null) continue;
                    Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (KeyValuePair<string, object> kv in obj)
                    {
                        if (kv.Value is string) map[kv.Key] = (string)kv.Value;
                    }
                    langs[name] = map;
                }
                catch (FormatException ex)
                {
                    throw new InvalidDataException("File ngôn ngữ bị lỗi JSON: " + name + " (" + ex.Message + ")");
                }
            }
        }

        private static bool TryParseLangPath(string path, out string ns, out string langCode)
        {
            ns = null; langCode = null;
            if (!path.StartsWith("assets/", StringComparison.Ordinal)) return false;
            string[] parts = path.Split('/');
            // assets / <ns> / lang / <code>.json
            if (parts.Length != 4 || parts[2] != "lang" || !parts[3].EndsWith(".json", StringComparison.Ordinal)) return false;
            ns = parts[1];
            langCode = parts[3].Substring(0, parts[3].Length - 5);
            return true;
        }

        private void DiscoverItems()
        {
            // 1) Tu cac key ngon ngu: item.<ns>.<path>, block.<ns>.<path>
            foreach (KeyValuePair<string, Dictionary<string, string>> lang in langs)
            {
                foreach (string key in lang.Value.Keys)
                {
                    string ns, path;
                    if (!TryParseItemLangKey(key, out ns, out path)) continue;
                    if (!namespaces.Contains(ns)) continue;
                    ModItem item = GetOrCreateItem(ns, path);
                    if (!item.LangKeys.Contains(key)) item.LangKeys.Add(key);
                }
            }
            // 2) Tu model item: assets/<ns>/models/item/<path>.json
            foreach (string name in entries.Keys)
            {
                if (name.EndsWith("/")) continue;
                const string prefix = "assets/";
                if (!name.StartsWith(prefix, StringComparison.Ordinal)) continue;
                int a = prefix.Length;
                int b = name.IndexOf('/', a);
                if (b <= a) continue;
                string ns = name.Substring(a, b - a);
                if (!namespaces.Contains(ns)) continue;
                string rest = name.Substring(b + 1);
                if (!rest.StartsWith("models/item/", StringComparison.Ordinal)) continue;
                if (!rest.EndsWith(".json", StringComparison.Ordinal)) continue;
                string path = rest.Substring("models/item/".Length, rest.Length - "models/item/".Length - ".json".Length);
                if (path.Length == 0) continue;
                ModItem item = GetOrCreateItem(ns, path);
                string key = "item." + ns + "." + path;
                if (!item.LangKeys.Contains(key)) item.LangKeys.Add(key);
            }

            string[] preferred = { "en_us", "en_gb", "vi_vn" };
            List<ModItem> list = new List<ModItem>(itemMap.Values);
            foreach (ModItem item in list)
            {
                item.Textures = ResolveTextures(item.Namespace, item.Path);
                item.Name = FindDisplayName(item, preferred);
                item.OriginalName = item.Name;
            }
            list.Sort(delegate(ModItem x, ModItem y) { return string.CompareOrdinal(x.Id, y.Id); });
            Items = list;
        }

        private ModItem GetOrCreateItem(string ns, string path)
        {
            string id = ns + ":" + path;
            ModItem item;
            if (!itemMap.TryGetValue(id, out item))
            {
                item = new ModItem();
                item.Id = id;
                item.Namespace = ns;
                item.Path = path;
                itemMap[id] = item;
            }
            return item;
        }

        private static bool TryParseItemLangKey(string key, out string ns, out string path)
        {
            ns = null; path = null;
            string prefix;
            if (key.StartsWith("item.", StringComparison.Ordinal)) prefix = "item.";
            else if (key.StartsWith("block.", StringComparison.Ordinal)) prefix = "block.";
            else return false;
            int dot = key.IndexOf('.', prefix.Length);
            if (dot < 0) return false;
            ns = key.Substring(prefix.Length, dot - prefix.Length);
            path = key.Substring(dot + 1);
            if (ns.Length == 0 || path.Length == 0) return false;
            return true;
        }

        private string FindDisplayName(ModItem item, string[] preferred)
        {
            foreach (string code in preferred)
            {
                foreach (KeyValuePair<string, Dictionary<string, string>> lang in langs)
                {
                    string ns, lc;
                    if (!TryParseLangPath(lang.Key, out ns, out lc)) continue;
                    if (lc != code) continue;
                    foreach (string key in item.LangKeys)
                    {
                        string val;
                        if (lang.Value.TryGetValue(key, out val) && !string.IsNullOrEmpty(val)) return val;
                    }
                }
            }
            foreach (string key in item.LangKeys)
            {
                foreach (KeyValuePair<string, Dictionary<string, string>> lang in langs)
                {
                    string val;
                    if (lang.Value.TryGetValue(key, out val) && !string.IsNullOrEmpty(val)) return val;
                }
            }
            return item.Id;
        }

        // ---------- Tim texture cua item/block ----------

        private class TexVal
        {
            public string Value;
            public string DefaultNs;
        }

        public List<string> ResolveTextures(string ns, string path)
        {
            List<string> result = new List<string>();
            string modelKey = "item/" + path;
            List<Dictionary<string, TexVal>> chain = new List<Dictionary<string, TexVal>>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            WalkModel(ns + ":" + modelKey, chain, seen);

            Dictionary<string, TexVal> merged = new Dictionary<string, TexVal>(StringComparer.Ordinal);
            foreach (Dictionary<string, TexVal> layer in chain)
            {
                foreach (KeyValuePair<string, TexVal> kv in layer) merged[kv.Key] = kv.Value;
            }

            List<string> orderKeys = new List<string>();
            List<string> layerKeys = new List<string>(merged.Keys.Where(delegate(string k) { return k.StartsWith("layer", StringComparison.Ordinal); }));
            layerKeys.Sort(delegate(string x, string y)
            {
                int nx = LayerNumber(x), ny = LayerNumber(y);
                return nx != ny ? nx.CompareTo(ny) : string.CompareOrdinal(x, y);
            });
            orderKeys.AddRange(layerKeys);
            if (merged.ContainsKey("texture") && !orderKeys.Contains("texture")) orderKeys.Add("texture");
            foreach (string k in merged.Keys)
            {
                if (k == "particle" || orderKeys.Contains(k)) continue;
                orderKeys.Add(k);
            }

            foreach (string key in orderKeys)
            {
                string refName = ResolveTexRef(merged, merged[key], 0);
                string tns, tpath;
                SplitId(refName, merged[key].DefaultNs, out tns, out tpath);
                if (tns == "minecraft") continue;
                string entry = "assets/" + tns + "/textures/" + tpath + ".png";
                if (entries.ContainsKey(entry) && !result.Contains(entry)) result.Add(entry);
            }

            if (result.Count == 0)
            {
                string fallbackItem = "assets/" + ns + "/textures/item/" + path + ".png";
                string fallbackBlock = "assets/" + ns + "/textures/block/" + path + ".png";
                if (entries.ContainsKey(fallbackItem)) result.Add(fallbackItem);
                else if (entries.ContainsKey(fallbackBlock)) result.Add(fallbackBlock);
            }
            return result;
        }

        private static int LayerNumber(string key)
        {
            int n;
            if (int.TryParse(key.Substring(5), out n)) return n;
            return int.MaxValue;
        }

        private static string ResolveTexRef(Dictionary<string, TexVal> merged, TexVal val, int depth)
        {
            if (val == null || val.Value == null) return "";
            string v = val.Value;
            if (!v.StartsWith("#", StringComparison.Ordinal)) return v;
            if (depth > 10) return "";
            TexVal next;
            if (!merged.TryGetValue(v.Substring(1), out next)) return "";
            return ResolveTexRef(merged, next, depth + 1);
        }

        private void WalkModel(string id, List<Dictionary<string, TexVal>> chain, HashSet<string> seen)
        {
            string ns, path;
            SplitId(id, AssetNamespace, out ns, out path);
            string entry = "assets/" + ns + "/models/" + path + ".json";
            if (!entries.ContainsKey(entry)) return;
            if (!seen.Add(entry)) return;

            Dictionary<string, object> model;
            try { model = MiniJson.Parse(GetText(entry)) as Dictionary<string, object>; }
            catch (FormatException) { return; }
            if (model == null) return;

            object parentObj;
            string parent = (model.TryGetValue("parent", out parentObj)) ? parentObj as string : null;
            if (!string.IsNullOrEmpty(parent))
            {
                string pns, ppath;
                SplitId(parent, ns, out pns, out ppath);
                WalkModel(pns + ":" + ppath, chain, seen);
            }

            object texObj;
            if (model.TryGetValue("textures", out texObj))
            {
                Dictionary<string, object> tex = texObj as Dictionary<string, object>;
                if (tex != null)
                {
                    Dictionary<string, TexVal> layer = new Dictionary<string, TexVal>(StringComparer.Ordinal);
                    foreach (KeyValuePair<string, object> kv in tex)
                    {
                        string val = kv.Value as string;
                        if (val == null) continue;
                        TexVal tv = new TexVal();
                        tv.Value = val;
                        tv.DefaultNs = ns;
                        layer[kv.Key] = tv;
                    }
                    chain.Add(layer);
                }
            }
        }

        private static void SplitId(string identifier, string defaultNs, out string ns, out string path)
        {
            int colon = identifier.IndexOf(':');
            if (colon >= 0)
            {
                ns = identifier.Substring(0, colon);
                path = identifier.Substring(colon + 1);
            }
            else
            {
                ns = defaultNs;
                path = identifier;
            }
        }

        // ---------- Sua doi ----------

        public int RenameItem(ModItem item, string newName)
        {
            if (item == null) throw new ArgumentNullException("item");
            if (string.IsNullOrEmpty(newName)) throw new ArgumentException("Tên không được để trống.");

            int changed = 0;
            foreach (KeyValuePair<string, Dictionary<string, string>> lang in langs)
            {
                Dictionary<string, string> map = lang.Value;
                bool hasAny = false;
                foreach (string key in item.LangKeys)
                {
                    if (map.ContainsKey(key)) { hasAny = true; break; }
                }
                if (!hasAny) continue;
                foreach (string key in item.LangKeys) map[key] = newName;
                dirtyLangs.Add(lang.Key);
                changed++;
            }

            if (changed == 0)
            {
                string langPath = "assets/" + AssetNamespace + "/lang/en_us.json";
                Dictionary<string, string> map;
                if (!langs.TryGetValue(langPath, out map))
                {
                    map = new Dictionary<string, string>(StringComparer.Ordinal);
                    langs[langPath] = map;
                    if (!entries.ContainsKey(langPath)) order.Add(langPath);
                    times[langPath] = DateTimeOffset.Now;
                }
                string itemKey = "item." + item.Namespace + "." + item.Path;
                map[itemKey] = newName;
                if (!item.LangKeys.Contains(itemKey)) item.LangKeys.Add(itemKey);
                dirtyLangs.Add(langPath);
                changed = 1;
            }

            item.Name = newName;
            return changed;
        }

        public List<string> ReplaceIcon(ModItem item, byte[] png)
        {
            if (item == null) throw new ArgumentNullException("item");
            ValidatePng(png);
            if (item.Textures.Count == 0)
                throw new InvalidOperationException("Không tìm thấy texture cho \"" + item.Id + "\" (item có thể dùng model/renderer đặc biệt).");

            List<string> replaced = new List<string>();
            foreach (string tex in item.Textures)
            {
                entries[tex] = png;
                replaced.Add(tex);
            }
            return replaced;
        }

        public void SetModName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Tên mod không được để trống.");
            string text = GetText("fabric.mod.json");
            text = MiniJson.ReplaceTopLevelString(text, "name", name);
            entries["fabric.mod.json"] = Utf8NoBom.GetBytes(text);

            // Mod Menu uu tien key dich nay neu mod co dat trong file ngon ngu.
            string modMenuKey = "modmenu.nameTranslation." + ModId;
            foreach (KeyValuePair<string, Dictionary<string, string>> lang in langs)
            {
                if (lang.Value.ContainsKey(modMenuKey))
                {
                    lang.Value[modMenuKey] = name;
                    dirtyLangs.Add(lang.Key);
                }
            }
            ModName = name;
        }

        public void SetModDescription(string description)
        {
            if (description == null) description = "";
            string text = GetText("fabric.mod.json");
            text = MiniJson.SetTopLevelString(text, "description", description);
            entries["fabric.mod.json"] = Utf8NoBom.GetBytes(text);
            ModDescription = description;
        }

        /// <summary>
        /// Thay icon cua mod. Neu fabric.mod.json da co "icon" thi thay tat ca cac file icon duoc tro toi,
        /// neu chua co thi them truong "icon": "assets/&lt;modid&gt;/icon.png".
        /// </summary>
        public void SetModIcon(byte[] png)
        {
            ValidatePng(png);

            Dictionary<string, object> root;
            try { root = MiniJson.Parse(GetText("fabric.mod.json")) as Dictionary<string, object>; }
            catch (FormatException ex) { throw new InvalidDataException("fabric.mod.json bị lỗi: " + ex.Message); }
            if (root == null) throw new InvalidDataException("fabric.mod.json không hợp lệ.");

            List<string> iconPaths = new List<string>();
            object iconObj;
            if (root.TryGetValue("icon", out iconObj))
            {
                string single = iconObj as string;
                if (single != null)
                {
                    iconPaths.Add(single.Replace('\\', '/'));
                }
                else
                {
                    Dictionary<string, object> iconMap = iconObj as Dictionary<string, object>;
                    if (iconMap != null)
                    {
                        foreach (KeyValuePair<string, object> kv in iconMap)
                        {
                            string v = kv.Value as string;
                            if (!string.IsNullOrEmpty(v)) iconPaths.Add(v.Replace('\\', '/'));
                        }
                    }
                }
            }

            if (iconPaths.Count == 0)
            {
                string defaultPath = "assets/" + AssetNamespace + "/icon.png";
                iconPaths.Add(defaultPath);
                string text = GetText("fabric.mod.json");
                text = MiniJson.SetTopLevelString(text, "icon", defaultPath);
                entries["fabric.mod.json"] = Utf8NoBom.GetBytes(text);
            }

            foreach (string p in iconPaths)
            {
                if (!entries.ContainsKey(p))
                {
                    order.Add(p);
                    times[p] = DateTimeOffset.Now;
                }
                entries[p] = png;
            }
            ModIconEntry = iconPaths[0];
        }

        public static void ValidatePng(byte[] data)
        {
            if (data == null || data.Length < 33)
                throw new InvalidDataException("File ảnh không hợp lệ (quá nhỏ).");
            byte[] sig = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            for (int i = 0; i < sig.Length; i++)
            {
                if (data[i] != sig[i]) throw new InvalidDataException("Ảnh phải là định dạng PNG.");
            }
            if (data[12] != 'I' || data[13] != 'H' || data[14] != 'D' || data[15] != 'R')
                throw new InvalidDataException("File PNG không hợp lệ (thiếu IHDR).");
            int w = ReadInt32BE(data, 16);
            int h = ReadInt32BE(data, 20);
            if (w <= 0 || h <= 0) throw new InvalidDataException("Kích thước ảnh không hợp lệ.");
            if (w > 4096 || h > 4096) throw new InvalidDataException("Ảnh quá lớn (tối đa 4096×4096).");
        }

        public static int[] GetPngSize(byte[] data)
        {
            ValidatePng(data);
            return new int[] { ReadInt32BE(data, 16), ReadInt32BE(data, 20) };
        }

        private static int ReadInt32BE(byte[] data, int offset)
        {
            return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
        }

        // ---------- Doi mod ID (modid) ----------

        public static bool IsValidModId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (id.Length < 2 || id.Length > 64) return false;
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (i == 0)
                {
                    if (c < 'a' || c > 'z') return false;
                }
                else
                {
                    bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                    if (!ok) return false;
                }
            }
            if (id == "minecraft" || id == "fabric" || id == "fabricloader" || id == "java" || id == "mixins")
                return false;
            return true;
        }

        /// <summary>
        /// Đổi mod id: sửa fabric.mod.json, đổi tên thư mục assets/&lt;id&gt; + data/&lt;id&gt;,
        /// đổi key ngôn ngữ, tham chiếu namespace trong JSON và chuỗi modid trong class.
        /// ĐÂY LÀ THAO TÁC CÓ SỬA FILE .CLASS.
        /// </summary>
        public ModRenameIdStats RenameModId(string newId)
        {
            if (!IsValidModId(newId))
                throw new ArgumentException("ID mod không hợp lệ. Chỉ dùng chữ thường a-z, số 0-9, dấu _ và -, bắt đầu bằng chữ cái (2–64 ký tự).");
            string oldId = ModId;
            ModRenameIdStats stats = new ModRenameIdStats();
            if (newId == oldId) return stats;

            // Jar kiểu Kynex: ảnh/font/shader nằm trong file đóng gói (kynex/assets.bin) dưới namespace cũ và một phần
            // chuỗi trong class đã bị mã hoá, nên tool không đổi theo được. Đổi namespace ở đây làm mod không tìm thấy
            // tài nguyên của chính nó (game tắt khi khởi động). Mod tự tìm container của nó, nên chỉ cần sửa "id".
            if (KeepsNamespace)
            {
                FlushDirtyLangs();
                string fabText = GetText("fabric.mod.json");
                entries["fabric.mod.json"] = Utf8NoBom.GetBytes(MiniJson.ReplaceTopLevelString(fabText, "id", newId));
                stats.MetadataOnly = true;
                ModId = newId;
                RebuildStateFromEntries();
                return stats;
            }

            string assetsOld = "assets/" + oldId + "/";
            string assetsNew = "assets/" + newId + "/";
            string dataOld = "data/" + oldId + "/";
            string dataNew = "data/" + newId + "/";
            foreach (string name in entries.Keys)
            {
                if (name.StartsWith(assetsNew, StringComparison.Ordinal) || name.StartsWith(dataNew, StringComparison.Ordinal))
                    throw new InvalidOperationException("Jar đã có sẵn namespace \"" + newId + "\", không thể đổi ID sang đó.");
            }

            FlushDirtyLangs();

            // 1) Doi ten cac entry assets/<old>/ va data/<old>/
            Dictionary<string, byte[]> newEntries = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            List<string> newOrder = new List<string>();
            Dictionary<string, DateTimeOffset> newTimes = new Dictionary<string, DateTimeOffset>(StringComparer.Ordinal);
            foreach (string name in order)
            {
                if (!entries.ContainsKey(name)) continue;
                string nn = name;
                if (name.StartsWith(assetsOld, StringComparison.Ordinal))
                    nn = assetsNew + name.Substring(assetsOld.Length);
                else if (name.StartsWith(dataOld, StringComparison.Ordinal))
                    nn = dataNew + name.Substring(dataOld.Length);
                if (nn != name) stats.EntriesRenamed++;
                if (newEntries.ContainsKey(nn))
                    throw new InvalidOperationException("Trùng đường dẫn sau khi đổi ID: " + nn);
                newEntries[nn] = entries[name];
                newTimes[nn] = times.ContainsKey(name) ? times[name] : DateTimeOffset.Now;
                newOrder.Add(nn);
            }
            foreach (string name in entries.Keys)
            {
                if (newEntries.ContainsKey(name) || order.Contains(name)) continue;
                newEntries[name] = entries[name];
                newTimes[name] = times.ContainsKey(name) ? times[name] : DateTimeOffset.Now;
                newOrder.Add(name);
            }
            entries = newEntries;
            order = newOrder;
            times = newTimes;

            // 2) fabric.mod.json
            string fab = GetText("fabric.mod.json");
            fab = MiniJson.ReplaceTopLevelString(fab, "id", newId);
            fab = fab.Replace(assetsOld, assetsNew);
            fab = fab.Replace(dataOld, dataNew);
            fab = fab.Replace(oldId + ":", newId + ":");
            entries["fabric.mod.json"] = Utf8NoBom.GetBytes(fab);

            // 3) JSON trong assets/ + data/: lang key va tham chieu namespace
            //    + file text khac (shader .fsh/.vsh/.glsl "#moj_import <id:...>", .mcmeta, .properties...)
            List<string> snapshot = new List<string>(entries.Keys);
            foreach (string name in snapshot)
            {
                if (name.EndsWith("/")) continue;
                bool inAssetsOrData = name.StartsWith("assets/", StringComparison.Ordinal) || name.StartsWith("data/", StringComparison.Ordinal);
                if (!inAssetsOrData) continue;
                if (IsNamespaceTextFile(name))
                {
                    string text0 = GetText(name);
                    string text1 = text0.Replace(oldId + ":", newId + ":").Replace(assetsOld, assetsNew).Replace(dataOld, dataNew);
                    if (text1 != text0)
                    {
                        entries[name] = Utf8NoBom.GetBytes(text1);
                        stats.TextFilesChanged++;
                    }
                    continue;
                }
                if (!name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
                string ns, code;
                if (TryParseLangPath(name, out ns, out code))
                {
                    string text = GetText(name);
                    Dictionary<string, object> root;
                    try { root = MiniJson.Parse(text) as Dictionary<string, object>; }
                    catch (FormatException) { continue; }
                    if (root == null) continue;
                    Dictionary<string, object> outObj = new Dictionary<string, object>(StringComparer.Ordinal);
                    foreach (KeyValuePair<string, object> kv in root)
                    {
                        string newKey = TransformLangKey(kv.Key, oldId, newId);
                        if (newKey != kv.Key) stats.LangKeysChanged++;
                        outObj[newKey] = kv.Value;
                    }
                    entries[name] = Utf8NoBom.GetBytes(MiniJson.Serialize(outObj, true) + "\n");
                    continue;
                }
                string body = GetText(name);
                string replaced = body.Replace(oldId + ":", newId + ":").Replace(assetsOld, assetsNew).Replace(dataOld, dataNew);
                if (replaced != body)
                {
                    entries[name] = Utf8NoBom.GetBytes(replaced);
                    stats.JsonFilesChanged++;
                }
            }

            // 4) Chuoi modid trong cac file .class (chi sua string constant, KHONG doi ten class/package)
            foreach (string name in new List<string>(entries.Keys))
            {
                if (!name.EndsWith(".class", StringComparison.OrdinalIgnoreCase)) continue;
                int changes;
                byte[] patched = RewriteClassConstantStrings(entries[name],
                    delegate(string s) { return TransformClassString(s, oldId, newId); }, out changes);
                if (changes > 0)
                {
                    entries[name] = patched;
                    stats.ClassFilesChanged++;
                    stats.ClassStringsChanged += changes;
                }
            }

            ModId = newId;
            AssetNamespace = newId;
            RebuildStateFromEntries();
            return stats;
        }

        /// <summary>
        /// Namespace assets thật: ModId, hoặc với jar giữ namespace (Kynex đã đổi id) thì namespace của icon trong
        /// fabric.mod.json / thư mục assets/&lt;ns&gt;/ có sẵn.
        /// </summary>
        private string FindAssetNamespace()
        {
            if (!KeepsNamespace) return ModId;
            string own = "assets/" + ModId + "/";
            foreach (string name in entries.Keys)
                if (name.StartsWith(own, StringComparison.Ordinal)) return ModId;
            string icon = ModIconEntry ?? "";
            if (icon.StartsWith("assets/", StringComparison.Ordinal))
            {
                int slash = icon.IndexOf('/', "assets/".Length);
                if (slash > "assets/".Length) return icon.Substring("assets/".Length, slash - "assets/".Length);
            }
            foreach (string name in entries.Keys)
            {
                if (!name.StartsWith("assets/", StringComparison.Ordinal) || name.StartsWith("assets/minecraft/", StringComparison.Ordinal)) continue;
                int slash = name.IndexOf('/', "assets/".Length);
                if (slash > "assets/".Length) return name.Substring("assets/".Length, slash - "assets/".Length);
            }
            return ModId;
        }

        /// <summary>
        /// Jar giữ nguyên namespace khi đổi id: Kynex (tài nguyên đóng gói trong kynex/assets.bin). Với các jar này
        /// RenameModId chỉ sửa "id" trong fabric.mod.json.
        /// </summary>
        public bool KeepsNamespace
        {
            get { return entries.ContainsKey("kynex/assets.bin"); }
        }

        private void RebuildStateFromEntries()
        {
            namespaces.Clear();
            itemMap.Clear();
            Items = new List<ModItem>();
            langs.Clear();
            dirtyLangs.Clear();
            classHashes.Clear();
            ParseMetadata();
            ParseLangs();
            DiscoverItems();
            foreach (KeyValuePair<string, byte[]> kv in entries)
            {
                if (kv.Key.EndsWith(".class", StringComparison.OrdinalIgnoreCase))
                    classHashes[kv.Key] = Sha256Hex(kv.Value);
            }
        }

        /// <summary>File text (khong phai JSON) co the chua namespace: shader, mcmeta, properties, function...</summary>
        private static readonly string[] NamespaceTextExtensions = {
            ".fsh", ".vsh", ".glsl", ".vert", ".frag", ".mcmeta", ".properties", ".mcfunction", ".json5", ".jem", ".jpm"
        };

        private static bool IsNamespaceTextFile(string name)
        {
            foreach (string ext in NamespaceTextExtensions)
                if (name.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>Tien to cua key ngon ngu: chuoi class bat dau bang cac tien to nay duoc doi giong key trong lang.</summary>
        private static readonly string[] LangKeyPrefixes = {
            "key.", "item.", "block.", "entity.", "itemGroup.", "itemgroup.", "category.", "effect.", "enchantment.",
            "subtitles.", "gui.", "config.", "text.", "message.", "modmenu.", "death.", "advancements.", "container.",
            "tooltip.", "command.", "stat.", "biome.", "painting.", "tag.", "screen.", "option.", "options.", "title."
        };

        private static bool LooksLikeLangKey(string s)
        {
            if (s.IndexOf('/') >= 0 || s.IndexOf(' ') >= 0 || s.IndexOf(':') >= 0) return false;
            foreach (string p in LangKeyPrefixes)
                if (s.StartsWith(p, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>
        /// ID de khong trung mod that: "fancymenu" -> "fancymenu-k7q". Neu khach cai them mod that, Fabric bao
        /// "trung mod id" va hai mod de len assets cua nhau; them hau to ngau nhien tranh ca hai loi.
        /// </summary>
        public static string UniqueModIdFrom(string baseId)
        {
            string b = (baseId ?? "").Trim().ToLowerInvariant();
            StringBuilder clean = new StringBuilder();
            foreach (char c in b)
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-') clean.Append(c);
            b = clean.ToString().TrimEnd('-', '_');
            while (b.Length > 0 && !(b[0] >= 'a' && b[0] <= 'z')) b = b.Substring(1);
            if (b.Length == 0) b = "mod";
            if (b.Length > 58) b = b.Substring(0, 58);
            const string chars = "abcdefghijklmnopqrstuvwxyz0123456789";
            byte[] rnd = new byte[3];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(rnd);
            StringBuilder sfx = new StringBuilder();
            foreach (byte x in rnd) sfx.Append(chars[x % chars.Length]);
            string id = b + "-" + sfx;
            return IsValidModId(id) ? id : "mod-" + sfx;
        }

        private static string TransformLangKey(string key, string oldId, string newId)
        {
            if (string.IsNullOrEmpty(key)) return key;
            string k = key;
            if (k == oldId) return newId;
            if (k.StartsWith(oldId + ".", StringComparison.Ordinal))
                k = newId + k.Substring(oldId.Length);
            k = k.Replace("." + oldId + ".", "." + newId + ".");
            if (k.EndsWith("." + oldId, StringComparison.Ordinal))
                k = k.Substring(0, k.Length - oldId.Length) + newId;
            return k;
        }

        private static string TransformClassString(string s, string oldId, string newId)
        {
            if (s == oldId) return newId;
            if (s.IndexOf(oldId, StringComparison.Ordinal) < 0) return s;
            string r = s;
            r = r.Replace("assets/" + oldId + "/", "assets/" + newId + "/");
            r = r.Replace("data/" + oldId + "/", "data/" + newId + "/");
            r = r.Replace(oldId + ":", newId + ":");
            // Key ngon ngu trong code ("key.<id>.", "item.<id>.x"): doi giong file lang, neu khong ten phim/item
            // trong game se hien key tho. Chi doi khi chuoi trong giong key (khong phai ten class/package).
            if (LooksLikeLangKey(r)) r = TransformLangKey(r, oldId, newId);
            return r;
        }

        private static byte[] RewriteClassConstantStrings(byte[] cls, Func<string, string> transform, out int changed)
        {
            changed = 0;
            if (cls == null || cls.Length < 10 || cls[0] != 0xCA || cls[1] != 0xFE || cls[2] != 0xBA || cls[3] != 0xBE)
                throw new InvalidDataException("File .class không hợp lệ.");
            int cpCount = (cls[8] << 8) | cls[9];
            MemoryStream outp = new MemoryStream(cls.Length + 64);
            outp.Write(cls, 0, 10);
            int i = 10;
            for (int idx = 1; idx < cpCount; idx++)
            {
                if (i >= cls.Length) throw new InvalidDataException("File .class bị cắt cụt.");
                byte tag = cls[i];
                int start = i;
                i++;
                if (tag == 1)
                {
                    if (i + 2 > cls.Length) throw new InvalidDataException("File .class bị cắt cụt.");
                    int len = (cls[i] << 8) | cls[i + 1];
                    i += 2;
                    if (i + len > cls.Length) throw new InvalidDataException("File .class bị cắt cụt.");
                    string s = DecodeMutf8(cls, i, len);
                    string ns = transform(s);
                    if (!string.Equals(ns, s, StringComparison.Ordinal))
                    {
                        byte[] enc = EncodeMutf8(ns);
                        outp.WriteByte(1);
                        outp.WriteByte((byte)(enc.Length >> 8));
                        outp.WriteByte((byte)(enc.Length & 0xFF));
                        outp.Write(enc, 0, enc.Length);
                        changed++;
                    }
                    else
                    {
                        outp.Write(cls, start, 3 + len);
                    }
                    i += len;
                    continue;
                }

                int body;
                switch (tag)
                {
                    case 3:
                    case 4:
                    case 9:
                    case 10:
                    case 11:
                    case 12:
                    case 17:
                    case 18: body = 4; break;
                    case 5:
                    case 6: body = 8; break;
                    case 7:
                    case 8:
                    case 16:
                    case 19:
                    case 20: body = 2; break;
                    case 15: body = 3; break;
                    default: throw new InvalidDataException("File .class có constant pool không hỗ trợ (tag " + tag + ").");
                }
                if (i + body > cls.Length) throw new InvalidDataException("File .class bị cắt cụt.");
                outp.Write(cls, start, 1 + body);
                i += body;
                if (tag == 5 || tag == 6) idx++;
            }
            outp.Write(cls, i, cls.Length - i);
            return outp.ToArray();
        }

        private static string DecodeMutf8(byte[] data, int offset, int length)
        {
            StringBuilder sb = new StringBuilder(length);
            int i = offset, end = offset + length;
            while (i < end)
            {
                int a = data[i++] & 0xFF;
                if (a < 0x80)
                {
                    sb.Append((char)a);
                }
                else if ((a & 0xE0) == 0xC0)
                {
                    if (i >= end) throw new InvalidDataException("MUTF-8 lỗi.");
                    int b = data[i++] & 0x3F;
                    sb.Append((char)(((a & 0x1F) << 6) | b));
                }
                else if ((a & 0xF0) == 0xE0)
                {
                    if (i + 1 >= end) throw new InvalidDataException("MUTF-8 lỗi.");
                    int b = data[i++] & 0x3F;
                    int c = data[i++] & 0x3F;
                    sb.Append((char)(((a & 0x0F) << 12) | (b << 6) | c));
                }
                else
                {
                    throw new InvalidDataException("MUTF-8 lỗi.");
                }
            }
            return sb.ToString();
        }

        private static byte[] EncodeMutf8(string s)
        {
            using (MemoryStream ms = new MemoryStream(s.Length + 8))
            {
                for (int i = 0; i < s.Length; i++)
                {
                    int c = s[i];
                    if (c >= 0x0001 && c <= 0x007F)
                    {
                        ms.WriteByte((byte)c);
                    }
                    else if (c <= 0x07FF)
                    {
                        ms.WriteByte((byte)(0xC0 | (c >> 6)));
                        ms.WriteByte((byte)(0x80 | (c & 0x3F)));
                    }
                    else
                    {
                        ms.WriteByte((byte)(0xE0 | (c >> 12)));
                        ms.WriteByte((byte)(0x80 | ((c >> 6) & 0x3F)));
                        ms.WriteByte((byte)(0x80 | (c & 0x3F)));
                    }
                }
                return ms.ToArray();
            }
        }

        // ---------- Xuat file ----------

        public byte[] BuildJar()
        {
            FlushDirtyLangs();

            // Kiem tra lai: moi file .class phai y nguyen nhu ban goc
            foreach (KeyValuePair<string, string> kv in classHashes)
            {
                byte[] cur;
                if (!entries.TryGetValue(kv.Key, out cur) || Sha256Hex(cur) != kv.Value)
                    throw new InvalidOperationException("Phát hiện file class bị thay đổi (" + kv.Key + "). Tool đã dừng để an toàn.");
            }

            using (MemoryStream ms = new MemoryStream())
            {
                using (ZipArchive zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
                {
                    HashSet<string> written = new HashSet<string>(StringComparer.Ordinal);
                    foreach (string name in order)
                    {
                        if (!entries.ContainsKey(name)) continue;
                        written.Add(name);
                        WriteZipEntry(zip, name, entries[name], times.ContainsKey(name) ? times[name] : DateTimeOffset.Now);
                    }
                    foreach (string name in entries.Keys)
                    {
                        if (written.Contains(name)) continue;
                        WriteZipEntry(zip, name, entries[name], times.ContainsKey(name) ? times[name] : DateTimeOffset.Now);
                    }
                }
                return ms.ToArray();
            }
        }

        private void FlushDirtyLangs()
        {
            foreach (string langPath in dirtyLangs)
            {
                Dictionary<string, string> map = langs[langPath];
                Dictionary<string, object> obj = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, string> kv in map) obj[kv.Key] = kv.Value;
                entries[langPath] = Utf8NoBom.GetBytes(MiniJson.Serialize(obj, true) + "\n");
            }
            dirtyLangs.Clear();
        }

        private static void WriteZipEntry(ZipArchive zip, string name, byte[] data, DateTimeOffset time)
        {
            if (name.EndsWith("/"))
            {
                ZipArchiveEntry dir = zip.CreateEntry(name);
                dir.LastWriteTime = time;
                return;
            }
            ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
            entry.LastWriteTime = time;
            using (Stream s = entry.Open()) s.Write(data, 0, data.Length);
        }

        public void Save(string outPath)
        {
            string fullOut = Path.GetFullPath(outPath);
            string fullSrc = Path.GetFullPath(SourcePath);
            byte[] data = BuildJar();

            if (string.Equals(fullOut, fullSrc, StringComparison.OrdinalIgnoreCase))
            {
                string backup = fullSrc + ".bak";
                File.Copy(fullSrc, backup, true);
            }
            string dir = Path.GetDirectoryName(fullOut);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(fullOut, data);
        }

        // ---------- Tien ich ----------

        public byte[] GetBytes(string entryName)
        {
            byte[] b;
            if (entries.TryGetValue(entryName, out b)) return b;
            return null;
        }

        private string GetText(string entryName)
        {
            byte[] b = GetBytes(entryName);
            if (b == null) throw new InvalidDataException("Thiếu file: " + entryName);
            string text = Utf8NoBom.GetString(b);
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            return text;
        }

        private static string Sha256Hex(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
