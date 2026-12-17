using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;

namespace MCModTool.Tests
{
    internal static class Tests
    {
        private static int failures = 0;
        private static int passed = 0;

        private static void Check(bool condition, string message)
        {
            if (condition) { passed++; return; }
            failures++;
            Console.WriteLine("[FAIL] " + message);
        }

        private static void CheckEqual(object actual, object expected, string message)
        {
            if (Equals(actual, expected)) { passed++; return; }
            failures++;
            Console.WriteLine("[FAIL] " + message + "  (thực tế: " + actual + ", mong đợi: " + expected + ")");
        }

        private static byte[] MakePng(int w, int h, Color color)
        {
            using (Bitmap bmp = new Bitmap(w, h))
            {
                using (Graphics g = Graphics.FromImage(bmp)) g.Clear(color);
                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    return ms.ToArray();
                }
            }
        }

        private static void AddEntry(ZipArchive zip, string name, byte[] data)
        {
            ZipArchiveEntry e = zip.CreateEntry(name, CompressionLevel.Optimal);
            if (data.Length > 0)
            {
                using (Stream s = e.Open()) s.Write(data, 0, data.Length);
            }
        }

        private static void AddText(ZipArchive zip, string name, string text)
        {
            AddEntry(zip, name, new UTF8Encoding(false).GetBytes(text));
        }

        private static void WriteUtf8Entry(MemoryStream ms, string s)
        {
            byte[] b = Encoding.UTF8.GetBytes(s);
            ms.WriteByte(1);
            ms.WriteByte((byte)(b.Length >> 8));
            ms.WriteByte((byte)(b.Length & 0xFF));
            ms.Write(b, 0, b.Length);
        }

        private static byte[] BuildClassWithStrings(string className, params string[] strings)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                ms.WriteByte(0xCA); ms.WriteByte(0xFE); ms.WriteByte(0xBA); ms.WriteByte(0xBE);
                ms.WriteByte(0); ms.WriteByte(0); ms.WriteByte(0); ms.WriteByte(52);
                int count = 3 + strings.Length; // cp_count = so entry + 1
                ms.WriteByte((byte)(count >> 8)); ms.WriteByte((byte)(count & 0xFF));
                WriteUtf8Entry(ms, className);
                ms.WriteByte(7); ms.WriteByte(0); ms.WriteByte(1); // Class #1
                foreach (string s in strings) WriteUtf8Entry(ms, s);
                ms.WriteByte(0); ms.WriteByte(0x21); // access_flags
                ms.WriteByte(0); ms.WriteByte(2);    // this_class
                ms.WriteByte(0); ms.WriteByte(0);    // super_class
                ms.WriteByte(0); ms.WriteByte(0);    // interfaces
                ms.WriteByte(0); ms.WriteByte(0);    // fields
                ms.WriteByte(0); ms.WriteByte(0);    // methods
                ms.WriteByte(0); ms.WriteByte(0);    // attributes
                return ms.ToArray();
            }
        }

        private static bool ContainsAscii(byte[] data, string text)
        {
            byte[] needle = Encoding.ASCII.GetBytes(text);
            for (int i = 0; i + needle.Length <= data.Length; i++)
            {
                bool ok = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    if (data[i + j] != needle[j]) { ok = false; break; }
                }
                if (ok) return true;
            }
            return false;
        }

        private static string CreateFixtureJar(string path, byte[] rubyPng, byte[] blockPng, byte[] newPng,
            out string fabricJson, out byte[] classBytes, out byte[] manifestBytes, out byte[] untouchedBytes)
        {
            fabricJson = "{\n  \"schemaVersion\": 1,\n  \"id\": \"testmod\",\n  \"version\": \"1.2.3\",\n  \"name\": \"Old Mod Name\",\n  \"description\": \"Old description\",\n  \"custom\": {\"name\": \"Nested Must Stay\"},\n  \"depends\": {\"fabricloader\": \">=0.15.0\"}\n}\n";
            classBytes = new byte[] { 0xCA, 0xFE, 0xBA, 0xBE, 1, 2, 3, 4, 5, 6, 7, 8 };
            manifestBytes = Encoding.ASCII.GetBytes("Manifest-Version: 1.0\r\n");
            untouchedBytes = MakePng(16, 16, Color.Blue);

            const string enUs = "{\n  \"item.testmod.ruby\": \"Ruby\",\n  \"block.testmod.ruby_block\": \"Ruby Block\",\n  \"item.testmod.ruby_block\": \"Ruby Block\",\n  \"item.testmod.gem\": \"Gem\",\n  \"item.testmod.fallback\": \"Fallback Item\",\n  \"modmenu.nameTranslation.testmod\": \"Old Menu Name\"\n}\n";
            const string viVn = "{\n  \"item.testmod.ruby\": \"Hồng ngọc\",\n  \"block.testmod.ruby_block\": \"Khối hồng ngọc\"\n}\n";

            using (ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                AddText(zip, "fabric.mod.json", fabricJson);
                AddEntry(zip, "META-INF/MANIFEST.MF", manifestBytes);
                AddEntry(zip, "net/testmod/Main.class", classBytes);

                AddText(zip, "assets/testmod/lang/en_us.json", enUs);
                AddText(zip, "assets/testmod/lang/vi_vn.json", viVn);

                AddText(zip, "assets/testmod/models/item/ruby.json", "{\"parent\":\"minecraft:item/generated\",\"textures\":{\"layer0\":\"testmod:item/ruby\"}}");
                AddEntry(zip, "assets/testmod/textures/item/ruby.png", rubyPng);

                AddText(zip, "assets/testmod/models/item/ruby_block.json", "{\"parent\":\"testmod:block/ruby_block\"}");
                AddText(zip, "assets/testmod/models/block/ruby_block.json", "{\"parent\":\"minecraft:block/cube_all\",\"textures\":{\"all\":\"testmod:block/ruby_block\",\"particle\":\"#all\"}}");
                AddEntry(zip, "assets/testmod/textures/block/ruby_block.png", blockPng);

                AddText(zip, "assets/testmod/models/item/fallback.json", "{\"parent\":\"minecraft:item/generated\"}");
                AddEntry(zip, "assets/testmod/textures/item/fallback.png", untouchedBytes);

                AddText(zip, "assets/testmod/models/item/nolang.json", "{\"parent\":\"minecraft:item/generated\",\"textures\":{\"layer0\":\"testmod:item/nolang\"}}");
                AddEntry(zip, "assets/testmod/textures/item/nolang.png", rubyPng);
            }
            return path;
        }

        public static int Main()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "mcmodtool_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            try
            {
                RunTests(tempDir);
            }
            catch (Exception ex)
            {
                failures++;
                Console.WriteLine("[FAIL] Ngoại lệ không mong đợi: " + ex);
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }

            Console.WriteLine();
            Console.WriteLine("Kết quả: " + passed + " kiểm tra đạt, " + failures + " lỗi.");
            return failures == 0 ? 0 : 1;
        }

        private static void RunTests(string tempDir)
        {
            byte[] rubyPng = MakePng(16, 16, Color.Red);
            byte[] blockPng = MakePng(16, 16, Color.Green);
            byte[] newPng = MakePng(32, 32, Color.Yellow);
            string src = Path.Combine(tempDir, "testmod-1.2.3.jar");
            string fabricJson, dummy1, dummy2, dummy3;
            byte[] classBytes, manifestBytes, untouchedBytes;
            CreateFixtureJar(src, rubyPng, blockPng, newPng, out fabricJson, out classBytes, out manifestBytes, out untouchedBytes);

            ModProject p = ModProject.Load(src);

            // --- Metadata & danh sach item ---
            CheckEqual(p.ModId, "testmod", "mod id");
            CheckEqual(p.ModName, "Old Mod Name", "tên mod ban đầu");
            CheckEqual(p.ModVersion, "1.2.3", "phiên bản mod");
            CheckEqual(p.Items.Count, 5, "số item/block phát hiện");

            ModItem ruby = p.Items.FirstOrDefault(x => x.Id == "testmod:ruby");
            ModItem rubyBlock = p.Items.FirstOrDefault(x => x.Id == "testmod:ruby_block");
            ModItem fallback = p.Items.FirstOrDefault(x => x.Id == "testmod:fallback");
            ModItem gem = p.Items.FirstOrDefault(x => x.Id == "testmod:gem");
            ModItem nolang = p.Items.FirstOrDefault(x => x.Id == "testmod:nolang");

            Check(ruby != null, "tìm thấy ruby");
            Check(rubyBlock != null, "tìm thấy ruby_block");
            Check(fallback != null, "tìm thấy fallback");
            Check(gem != null, "tìm thấy gem (chỉ có trong lang)");
            Check(nolang != null, "tìm thấy nolang (chỉ có model)");

            if (ruby != null)
            {
                CheckEqual(ruby.Name, "Ruby", "tên hiển thị ưu tiên en_us");
                CheckEqual(ruby.Textures.Count, 1, "ruby có 1 texture");
                CheckEqual(ruby.Textures[0], "assets/testmod/textures/item/ruby.png", "đường dẫn texture ruby");
            }
            if (rubyBlock != null)
            {
                CheckEqual(rubyBlock.Textures.Count, 1, "ruby_block có 1 texture");
                CheckEqual(rubyBlock.Textures[0], "assets/testmod/textures/block/ruby_block.png", "texture block qua model cha");
                Check(rubyBlock.LangKeys.Contains("item.testmod.ruby_block") && rubyBlock.LangKeys.Contains("block.testmod.ruby_block"), "ruby_block có cả key item và block");
            }
            if (fallback != null)
                CheckEqual(fallback.Textures.Count, 1, "fallback dùng texture mặc định");
            if (nolang != null)
                CheckEqual(nolang.Name, "testmod:nolang", "item không có lang lấy id làm tên");

            // --- Đổi tên item ---
            int langCount = p.RenameItem(ruby, "Hồng Ngọc");
            CheckEqual(langCount, 2, "rename ruby cập nhật 2 file ngôn ngữ");

            // --- Đổi tên block (cả key item + block) ---
            langCount = p.RenameItem(rubyBlock, "Khối Hồng Ngọc");
            CheckEqual(langCount, 2, "rename ruby_block cập nhật 2 file ngôn ngữ");

            // --- Đổi tên item không có key lang -> tự thêm vào en_us ---
            langCount = p.RenameItem(nolang, "Tên Mới");
            CheckEqual(langCount, 1, "rename item chưa có lang sẽ thêm key");

            // --- Đổi icon ---
            List<string> replaced = p.ReplaceIcon(ruby, newPng);
            CheckEqual(replaced.Count, 1, "replace icon ruby");
            List<string> replacedBlock = p.ReplaceIcon(rubyBlock, newPng);
            CheckEqual(replacedBlock.Count, 1, "replace icon ruby_block");

            // --- Đổi tên mod (giữ nguyên format phần còn lại) ---
            p.SetModName("Mod Mới \"Đẹp\"");
            p.SetModDescription("Mô tả mới cho mod");

            // --- Đổi icon mod khi fabric.mod.json chưa có trường icon ---
            p.SetModIcon(newPng);
            CheckEqual(p.ModIconEntry, "assets/testmod/icon.png", "icon mod mặc định đúng đường dẫn");

            // --- Lỗi ảnh không phải PNG ---
            bool threw = false;
            try { foreach (ModItem it in p.Items) p.ReplaceIcon(it, Encoding.ASCII.GetBytes("not a png")); }
            catch (InvalidDataException) { threw = true; }
            Check(threw, "ảnh không phải PNG bị từ chối");

            // --- Xuất jar ---
            string outPath = Path.Combine(tempDir, "out.jar");
            p.Save(outPath);

            // --- Kiểm chứng file xuất ---
            using (ZipArchive check = ZipFile.OpenRead(outPath))
            {
                Dictionary<string, byte[]> map = new Dictionary<string, byte[]>();
                foreach (ZipArchiveEntry e in check.Entries)
                {
                    if (e.FullName.EndsWith("/")) continue;
                    using (Stream s = e.Open())
                    using (MemoryStream ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        map[e.FullName] = ms.ToArray();
                    }
                }

                CheckEqual(map.Count, 15, "số entry sau khi lưu");
                Check(map.ContainsKey("assets/testmod/lang/en_us.json"), "có en_us.json");
                Check(map.ContainsKey("assets/testmod/lang/vi_vn.json"), "có vi_vn.json");

                // class và manifest phải y nguyên
                Check(map["net/testmod/Main.class"].SequenceEqual(classBytes), "file class giữ nguyên từng byte");
                Check(map["META-INF/MANIFEST.MF"].SequenceEqual(manifestBytes), "manifest giữ nguyên");
                // texture không bị đụng tới phải còn nguyên
                Check(map["assets/testmod/textures/item/fallback.png"].SequenceEqual(untouchedBytes), "texture không sửa giữ nguyên");
                // texture đã thay
                Check(map["assets/testmod/textures/item/ruby.png"].SequenceEqual(newPng), "icon ruby đã thay");
                Check(map["assets/testmod/textures/block/ruby_block.png"].SequenceEqual(newPng), "icon ruby_block đã thay");
                Check(map.ContainsKey("assets/testmod/icon.png") && map["assets/testmod/icon.png"].SequenceEqual(newPng), "icon mod mới được thêm vào jar");

                // fabric.mod.json: tên đổi, phần còn lại còn nguyên
                string fab = Encoding.UTF8.GetString(map["fabric.mod.json"]);
                Dictionary<string, object> root = MiniJson.Parse(fab) as Dictionary<string, object>;
                CheckEqual(root["name"], "Mod Mới \"Đẹp\"", "tên mod mới");
                CheckEqual(root["description"], "Mô tả mới cho mod", "mô tả mod mới");
                Check(fab.Contains("\"custom\": {\"name\": \"Nested Must Stay\"}"), "object lồng nhau giữ nguyên định dạng và nội dung");
                Check(fab.Contains("\"depends\": {\"fabricloader\": \">=0.15.0\"}"), "phần depends giữ nguyên");
                Check(fab.Contains("\"icon\": \"assets/testmod/icon.png\""), "đã thêm trường icon vào fabric.mod.json");
                CheckEqual(root["id"], "testmod", "id mod không đổi");
                CheckEqual(root["version"], "1.2.3", "version không đổi");

                // lang en_us
                Dictionary<string, object> en = MiniJson.Parse(Encoding.UTF8.GetString(map["assets/testmod/lang/en_us.json"])) as Dictionary<string, object>;
                CheckEqual(en["item.testmod.ruby"], "Hồng Ngọc", "en_us ruby đổi tên");
                CheckEqual(en["block.testmod.ruby_block"], "Khối Hồng Ngọc", "en_us block ruby_block đổi tên");
                CheckEqual(en["item.testmod.ruby_block"], "Khối Hồng Ngọc", "en_us item ruby_block đổi tên");
                CheckEqual(en["item.testmod.nolang"], "Tên Mới", "en_us thêm key cho nolang");
                CheckEqual(en["item.testmod.gem"], "Gem", "item không sửa giữ nguyên tên");
                CheckEqual(en["item.testmod.fallback"], "Fallback Item", "fallback giữ nguyên tên");
                CheckEqual(en["modmenu.nameTranslation.testmod"], "Mod Mới \"Đẹp\"", "tên mod trong Mod Menu translation cũng đổi");

                // lang vi_vn
                Dictionary<string, object> vi = MiniJson.Parse(Encoding.UTF8.GetString(map["assets/testmod/lang/vi_vn.json"])) as Dictionary<string, object>;
                CheckEqual(vi["item.testmod.ruby"], "Hồng Ngọc", "vi_vn ruby đổi tên");
                CheckEqual(vi["block.testmod.ruby_block"], "Khối Hồng Ngọc", "vi_vn block ruby_block đổi tên");
                Check(!vi.ContainsKey("item.testmod.nolang"), "không tự thêm key vào ngôn ngữ khác");
            }

            // --- Mở lại file đã lưu được ---
            ModProject reopened = ModProject.Load(outPath);
            ModItem ruby2 = reopened.Items.FirstOrDefault(x => x.Id == "testmod:ruby");
            Check(ruby2 != null && ruby2.Name == "Hồng Ngọc", "mở lại file đã lưu thấy tên mới");
            CheckEqual(reopened.ModName, "Mod Mới \"Đẹp\"", "mở lại thấy tên mod mới");
            CheckEqual(reopened.ModDescription, "Mô tả mới cho mod", "mở lại thấy mô tả mod mới");
            CheckEqual(reopened.ModIconEntry, "assets/testmod/icon.png", "mở lại thấy icon mod mới");

            // --- Ghi đè chính file gốc thì có backup .bak ---
            string copy = Path.Combine(tempDir, "copy.jar");
            File.Copy(src, copy, true);
            ModProject p2 = ModProject.Load(copy);
            p2.RenameItem(p2.Items.First(x => x.Id == "testmod:ruby"), "Đỏ");
            p2.Save(copy);
            Check(File.Exists(copy + ".bak"), "tạo backup .bak khi ghi đè file gốc");

            // --- File không phải mod Fabric ---
            string junk = Path.Combine(tempDir, "junk.jar");
            using (ZipArchive z = ZipFile.Open(junk, ZipArchiveMode.Create)) AddText(z, "hello.txt", "hi");
            bool rejected = false;
            try { ModProject.Load(junk); }
            catch (InvalidDataException) { rejected = true; }
            Check(rejected, "từ chối file jar không có fabric.mod.json");

            // --- Size PNG ---
            int[] size = ModProject.GetPngSize(newPng);
            Check(size[0] == 32 && size[1] == 32, "đọc kích thước PNG");

            // --- Icon mod: fabric.mod.json đã có sẵn icon (dạng chuỗi và dạng object) ---
            string withIcon = Path.Combine(tempDir, "withicon.jar");
            using (ZipArchive z = ZipFile.Open(withIcon, ZipArchiveMode.Create))
            {
                AddText(z, "fabric.mod.json", "{\"schemaVersion\":1,\"id\":\"testmod\",\"version\":\"1.0\",\"name\":\"Icon Test\",\"icon\":\"assets/testmod/icon.png\"}");
                AddEntry(z, "assets/testmod/icon.png", rubyPng);
            }
            ModProject pi = ModProject.Load(withIcon);
            CheckEqual(pi.ModIconEntry, "assets/testmod/icon.png", "đọc icon mod dạng chuỗi");
            pi.SetModIcon(newPng);
            Check(pi.GetBytes("assets/testmod/icon.png").SequenceEqual(newPng), "thay icon mod có sẵn");
            Dictionary<string, object> piRoot = MiniJson.Parse(Encoding.UTF8.GetString(pi.GetBytes("fabric.mod.json"))) as Dictionary<string, object>;
            CheckEqual(piRoot["icon"], "assets/testmod/icon.png", "không thêm trường icon trùng khi đã có");

            string withIconMap = Path.Combine(tempDir, "withiconmap.jar");
            using (ZipArchive z = ZipFile.Open(withIconMap, ZipArchiveMode.Create))
            {
                AddText(z, "fabric.mod.json", "{\"schemaVersion\":1,\"id\":\"testmod\",\"version\":\"1.0\",\"name\":\"Icon Map\",\"icon\":{\"64\":\"assets/testmod/icon64.png\",\"128\":\"assets/testmod/icon128.png\"}}");
                AddEntry(z, "assets/testmod/icon64.png", rubyPng);
                AddEntry(z, "assets/testmod/icon128.png", rubyPng);
            }
            ModProject pim = ModProject.Load(withIconMap);
            CheckEqual(pim.ModIconEntry, "assets/testmod/icon128.png", "đọc icon mod dạng object chọn ảnh lớn nhất");
            pim.SetModIcon(newPng);
            Check(pim.GetBytes("assets/testmod/icon64.png").SequenceEqual(newPng) && pim.GetBytes("assets/testmod/icon128.png").SequenceEqual(newPng),
                "thay tất cả icon mod dạng object");

            // --- Logic tìm kiếm Modrinth (không cần mạng) ---
            MethodInfo buildQueries = typeof(ModrinthClient).GetMethod("BuildSearchQueries", BindingFlags.NonPublic | BindingFlags.Static);
            List<string> queries = buildQueries.Invoke(null, new object[] { "packetfixer" }) as List<string>;
            Check(queries != null && queries.Contains("packetfixer") && queries.Contains("packet"), "tách modid packetfixer thành các query tìm kiếm");

            Dictionary<string, object> fakeHit = new Dictionary<string, object>();
            fakeHit["slug"] = "packet-fixer";
            fakeHit["title"] = "Packet Fixer";
            MethodInfo matchScore = typeof(ModrinthClient).GetMethod("MatchScore", BindingFlags.NonPublic | BindingFlags.Static);
            int score = (int)matchScore.Invoke(null, new object[] { fakeHit, "packetfixer" });
            CheckEqual(score, 100, "điểm khớp slug packet-fixer với packetfixer");

            // --- Đổi ID mod (modid) ---
            string idJar = Path.Combine(tempDir, "idold.jar");
            using (ZipArchive z = ZipFile.Open(idJar, ZipArchiveMode.Create))
            {
                AddText(z, "fabric.mod.json", "{\"schemaVersion\":1,\"id\":\"idold\",\"version\":\"1.0\",\"name\":\"ID Test\",\"icon\":\"assets/idold/icon.png\"}");
                AddEntry(z, "assets/idold/icon.png", rubyPng);
                AddText(z, "assets/idold/lang/en_us.json", "{\"item.idold.ruby\":\"Ruby\",\"modmenu.nameTranslation.idold\":\"ID Test\"}");
                AddText(z, "assets/idold/models/item/ruby.json", "{\"parent\":\"minecraft:item/generated\",\"textures\":{\"layer0\":\"idold:item/ruby\"}}");
                AddEntry(z, "assets/idold/textures/item/ruby.png", rubyPng);
                AddText(z, "data/idold/recipe/ruby.json", "{\"type\":\"minecraft:crafting_shapeless\",\"result\":{\"id\":\"idold:ruby\"}}");
                AddEntry(z, "idoldpkg.class", BuildClassWithStrings("net/idold/Main", "idold", "idold:ruby", "assets/idold/icon.png", "data/idold/x.json",
                    "key.idold.open", "com.idold.client.Helper"));
                AddText(z, "assets/idold/shaders/core/fill.fsh", "#version 150\n#moj_import <idold:effect/noise.glsl>\n#moj_import <minecraft:fog.glsl>\nvoid main() {}\n");
                AddText(z, "assets/idold/shaders/include/effect/noise.glsl", "float noise(vec2 p) { return 0.0; }\n");
            }
            ModProject pid = ModProject.Load(idJar);
            CheckEqual(pid.ModId, "idold", "modid ban đầu");
            Check(ModProject.IsValidModId("newmod") && ModProject.IsValidModId("new-mod_2"), "modid hợp lệ được chấp nhận");
            Check(!ModProject.IsValidModId("Bad") && !ModProject.IsValidModId("1abc") && !ModProject.IsValidModId("minecraft"), "modid không hợp lệ bị từ chối");

            ModRenameIdStats idStats = pid.RenameModId("newmod");
            CheckEqual(pid.ModId, "newmod", "modid sau khi đổi");
            CheckEqual(idStats.ClassFilesChanged, 1, "số file class bị sửa chuỗi");
            CheckEqual(idStats.ClassStringsChanged, 5, "số chuỗi modid trong class được đổi (cả key ngôn ngữ)");
            string idShader = Encoding.UTF8.GetString(pid.GetBytes("assets/newmod/shaders/core/fill.fsh"));
            Check(idShader.Contains("#moj_import <newmod:effect/noise.glsl>") && !idShader.Contains("idold:"), "import shader đổi namespace (lỗi màn hình đen)");
            Check(idShader.Contains("#moj_import <minecraft:fog.glsl>"), "import shader minecraft giữ nguyên");
            CheckEqual(idStats.TextFilesChanged, 1, "số file text (shader) được đổi");
            Check(pid.GetBytes("assets/idold/icon.png") == null && pid.GetBytes("assets/newmod/icon.png") != null, "đổi tên thư mục assets");
            Check(pid.GetBytes("data/idold/recipe/ruby.json") == null && pid.GetBytes("data/newmod/recipe/ruby.json") != null, "đổi tên thư mục data");
            Dictionary<string, object> idFab = MiniJson.Parse(Encoding.UTF8.GetString(pid.GetBytes("fabric.mod.json"))) as Dictionary<string, object>;
            CheckEqual(idFab["id"], "newmod", "fabric.mod.json id mới");
            CheckEqual(idFab["icon"], "assets/newmod/icon.png", "đường dẫn icon trong fabric.mod.json đổi theo");
            Dictionary<string, object> idLang = MiniJson.Parse(Encoding.UTF8.GetString(pid.GetBytes("assets/newmod/lang/en_us.json"))) as Dictionary<string, object>;
            Check(idLang.ContainsKey("item.newmod.ruby") && idLang.ContainsKey("modmenu.nameTranslation.newmod"), "lang key đổi namespace");
            Check(!idLang.ContainsKey("item.idold.ruby"), "lang key cũ đã bỏ");
            string idModel = Encoding.UTF8.GetString(pid.GetBytes("assets/newmod/models/item/ruby.json"));
            Check(idModel.Contains("newmod:item/ruby"), "tham chiếu namespace trong model đổi");
            string idRecipe = Encoding.UTF8.GetString(pid.GetBytes("data/newmod/recipe/ruby.json"));
            Check(idRecipe.Contains("newmod:ruby"), "tham chiếu namespace trong data JSON đổi");

            byte[] idCls = pid.GetBytes("idoldpkg.class");
            Check(ContainsAscii(idCls, "net/idold/Main"), "tên class/package không bị đổi");
            Check(ContainsAscii(idCls, "assets/newmod/icon.png") && ContainsAscii(idCls, "data/newmod/x.json"), "chuỗi đường dẫn resource trong class đổi");
            Check(!ContainsAscii(idCls, "idold:ruby"), "resource location cũ trong class đã đổi");
            Check(ContainsAscii(idCls, "key.newmod.open"), "key ngôn ngữ trong class đổi theo file lang");
            Check(ContainsAscii(idCls, "com.idold.client.Helper"), "tên class dạng chuỗi không bị đổi");

            string uid = ModProject.UniqueModIdFrom("fancymenu");
            Check(ModProject.IsValidModId(uid) && uid.StartsWith("fancymenu-") && uid != "fancymenu", "ID an toàn có đuôi riêng: " + uid);
            Check(ModProject.IsValidModId(ModProject.UniqueModIdFrom("123-Bad Name!")), "ID an toàn từ slug lạ vẫn hợp lệ");

            string idOut = Path.Combine(tempDir, "idnew.jar");
            pid.Save(idOut);
            ModProject pid2 = ModProject.Load(idOut);
            CheckEqual(pid2.ModId, "newmod", "mở lại jar sau khi đổi ID");
            ModItem pidItem = pid2.Items.FirstOrDefault(x => x.Id == "newmod:ruby");
            Check(pidItem != null && pidItem.Name == "Ruby", "item tìm thấy dưới namespace mới");
            Check(pidItem != null && pidItem.Textures.Count == 1 && pidItem.Textures[0] == "assets/newmod/textures/item/ruby.png", "texture item dưới namespace mới");
            bool idBad = false;
            try { ModProject.Load(idJar).RenameModId("Bad Id"); }
            catch (ArgumentException) { idBad = true; }
            Check(idBad, "đổi sang modid không hợp lệ bị chặn");

            // --- Jar kiểu Kynex (tài nguyên trong kynex/assets.bin): đổi ID chỉ sửa fabric.mod.json ---
            string kxJar = Path.Combine(tempDir, "kynexlike.jar");
            byte[] kxCls = BuildClassWithStrings("dev/kx/Brand", "kxold", "kxold:icons/material.png", "assets/kxold/icon.png");
            byte[] kxBin = new byte[] { 1, 2, 3, 4 };
            using (ZipArchive z = ZipFile.Open(kxJar, ZipArchiveMode.Create))
            {
                AddText(z, "fabric.mod.json", "{\"schemaVersion\":1,\"id\":\"kxold\",\"version\":\"1.0\",\"name\":\"Kx\",\"icon\":\"assets/kxold/icon.png\"}");
                AddEntry(z, "assets/kxold/icon.png", rubyPng);
                AddText(z, "assets/kxold/lang/en_us.json", "{\"kxold.title\":\"Kx\"}");
                AddEntry(z, "kynex/assets.bin", kxBin);
                AddEntry(z, "dev/kx/Brand.class", kxCls);
            }
            ModProject pkx = ModProject.Load(kxJar);
            Check(pkx.KeepsNamespace, "nhận ra jar Kynex (kynex/assets.bin)");
            ModRenameIdStats kxStats = pkx.RenameModId("simple-voice-chat-737");
            Check(kxStats.MetadataOnly, "jar Kynex: chỉ đổi metadata");
            CheckEqual(kxStats.ClassFilesChanged, 0, "jar Kynex: không sửa class");
            CheckEqual(kxStats.EntriesRenamed, 0, "jar Kynex: không đổi tên thư mục assets");
            Check(pkx.GetBytes("dev/kx/Brand.class").SequenceEqual(kxCls), "jar Kynex: class giữ nguyên từng byte");
            Check(pkx.GetBytes("assets/kxold/icon.png") != null && pkx.GetBytes("assets/simple-voice-chat-737/icon.png") == null, "jar Kynex: assets giữ namespace cũ");
            CheckEqual(pkx.AssetNamespace, "kxold", "jar Kynex: namespace assets vẫn là kxold");
            string kxOut = Path.Combine(tempDir, "kynexlike-new.jar");
            pkx.SetModIcon(rubyPng);
            pkx.Save(kxOut);
            ModProject pkx2 = ModProject.Load(kxOut);
            CheckEqual(pkx2.ModId, "simple-voice-chat-737", "jar Kynex: id mới sau khi mở lại");
            CheckEqual(pkx2.AssetNamespace, "kxold", "jar Kynex: mở lại vẫn nhận namespace kxold");
            Dictionary<string, object> kxFab = MiniJson.Parse(Encoding.UTF8.GetString(pkx2.GetBytes("fabric.mod.json"))) as Dictionary<string, object>;
            CheckEqual(kxFab["icon"], "assets/kxold/icon.png", "jar Kynex: icon trong fabric.mod.json giữ đường dẫn cũ");
            Check(pkx2.GetBytes("kynex/assets.bin").SequenceEqual(kxBin), "jar Kynex: assets.bin giữ nguyên");

            Console.WriteLine("Đã kiểm tra xong fixture " + Path.GetFileName(src));
        }
    }
}
