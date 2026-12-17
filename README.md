# MC Mod Tool — Đổi tên & icon mod Fabric

Công cụ Windows dạng **1 file `MCModTool.exe`**, không cần cài đặt thêm gì (chỉ cần .NET Framework 4.8 có sẵn trên Windows 10/11).

> **Muốn gửi cho khách:** chỉ gửi file `dist/MCModTool.zip` (bên trong gồm `MCModTool.exe` + `HUONG-DAN.txt`) hoặc gửi thẳng `dist/MCModTool.exe`. Không cần gửi các file source/build/test.

## Cách dùng

1. Mở `MCModTool.exe`.
2. **Kéo thả file mod `.jar` (Fabric)** vào cửa sổ (hoặc bấm “Mở file .jar…”). Có thể kéo thẳng file `.jar` thả lên biểu tượng `MCModTool.exe`.
3. Chọn item/block ở danh sách bên trái:
   - Sửa **tên hiển thị** trong ô “Tên hiển thị mới”.
   - Bấm **“Chọn ảnh icon (PNG)…”** hoặc kéo ảnh `.png` thả vào khung ảnh bên phải.
4. Icon, tên, mô tả và ID của **bản thân mod** (không phải item):
   - Bấm **“Lấy tên + icon từ Modrinth…”** — hộp thoại mở sẵn **danh sách mod Fabric phổ biến** (Sodium, Lithium, Iris…) kèm ô tìm kiếm; chọn mod bất kỳ rồi bấm “Dùng tên + icon này”. Tool điền luôn **tên mod, icon mod, mô tả mod**; nếu tích “Đổi luôn ID mod (slug + đuôi riêng)” thì điền thêm **ID mod (modid)** dạng `slug-xxx` (vd. `fancymenu-k7q`), không bao giờ trùng ID của mod thật.
   - Mod hiện tại được tự nhận diện và đưa lên đầu danh sách.
   - Hoặc tự sửa các ô “Tên mod hiển thị”, “Mô tả mod”, “ID mod (modid)” và bấm **“Đổi icon mod (PNG)…”**.
5. Bấm **“Lưu mod (.jar)…”**, chọn nơi lưu (mặc định ra `<tên gốc>_edited.jar`).

## Nó làm được gì

| Việc | Cách làm |
|---|---|
| Đổi tên hiển thị item/block | Sửa mọi file `assets/<ns>/lang/*.json` có key `item.<ns>.<path>` / `block.<ns>.<path>` |
| Đổi icon item/block | Dò model item → model cha → texture PNG, thay file PNG trong `assets/<ns>/textures/...` |
| Đổi tên mod trong danh sách mod | Sửa trường `"name"` trong `fabric.mod.json`, giữ nguyên phần còn lại của file |
| Đổi icon mod trong danh sách mod | Thay file PNG mà `fabric.mod.json` trỏ tới qua trường `"icon"`; nếu chưa có thì thêm `"icon": "assets/<modid>/icon.png"` |
| Chọn tên + icon mod từ Modrinth | Hộp thoại có danh sách mod Fabric phổ biến (theo lượt tải) + tìm kiếm tự do; icon được chuẩn hoá thành PNG 128×128 |
| Đổi mô tả mod | Sửa trường `"description"` trong `fabric.mod.json` |
| Đổi ID mod (modid) | Sửa `fabric.mod.json`, đổi tên `assets/<id>` + `data/<id>`, đổi key lang, tham chiếu namespace trong JSON, **shader** (`.fsh/.vsh/.glsl`: `#moj_import <id:...>`), `.mcmeta`/`.properties`, chuỗi modid và key ngôn ngữ trong `.class` (giữ nguyên tên class/package) |
| An toàn | Mọi file `.class` được băm SHA-256 trước/sau và kiểm tra lại — không bao giờ bị sửa |
| Ghi đè file gốc | Tự tạo bản sao lưu `<tên>.jar.bak` |

## Nó KHÔNG làm (cố ý)

- **Không đổi ID đăng ký của từng item/block** (`modid:item_id`); chỉ đổi được **modid** ở cấp mod.
- Đổi modid **có sửa chuỗi trong file `.class`** (không đổi tên class/package). Nên test mod trong game sau khi đổi ID.
- **Không dùng nguyên ID của mod thật** (vd. `fancymenu`): nếu khách cài thêm mod đó, Fabric báo trùng ID và không mở game, hoặc hai mod đè assets (shader, texture) của nhau, gây màn hình đen. Tool tự thêm đuôi riêng khi lấy ID từ Modrinth, và khi lưu sẽ hỏi Modrinth: nếu ID đang thuộc một mod thật thì đề nghị ID an toàn.
- Không đổi được tên/icon của item dùng renderer/model đặc biệt mà không có texture PNG thường (tool sẽ báo “Không tìm thấy texture”).
- **Mod không có item/block nào** (mod tối ưu hoá, thư viện…): danh sách sẽ trống, nhưng vẫn đổi được tên/icon/mô tả/ID mod như bình thường.
- Modrinth chỉ có tên, icon, mô tả ở cấp **mod**, không có tên/icon từng item — nên nút Modrinth chỉ điền tên/icon/mô tả mod.
- Chỉ hỗ trợ **mod Fabric** (có `fabric.mod.json`). Mod Forge/NeoForge sẽ bị từ chối.
- Item nhiều lớp texture (giáp, trứng spawn, v.v.): toàn bộ texture các lớp của item đó sẽ được thay bằng cùng 1 ảnh.
- Tên hiển thị do code tự đặt (component/translation key lạ) có thể không đổi được bằng file lang.

## Lưu ý

- Ảnh PNG nên là **16×16** (32×32, 64×64… vẫn chạy). Ảnh quá lớn có thể làm sai hiển thị.
- Chỉ sửa các mod mà bạn có quyền chỉnh sửa; tôn trọng giấy phép của tác giả mod và không phát tán lại mod đã sửa khi chưa được phép.
- Giữ lại file `.jar` gốc để khôi phục nếu cần.

## Build lại từ source

Chạy `build.bat` (dùng `csc.exe` của .NET Framework 4.x):

- `MCModTool.exe` — bản GUI.
- `ModCoreTests.exe` — bộ test (92 kiểm tra: đổi tên, đổi icon, đổi mô tả, đổi modid, giữ nguyên class khi không đổi ID, đọc lại file đã lưu, v.v.).

Source:

- `ModCore.cs` — xử lý jar: đọc lang, model, texture, sửa, xuất jar.
- `MiniJson.cs` — đọc/ghi JSON không cần thư viện ngoài.
- `MainForm.cs` — giao diện kéo-thả.
- `Program.cs` — điểm vào.
- `Tests.cs` — test.
- `sample/sample-mod-1.0.0.jar` — mod mẫu để thử.
