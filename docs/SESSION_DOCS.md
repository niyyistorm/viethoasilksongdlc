## Phiên làm việc 2026-12-12 — Việt hóa DLC Hollow Knight: Silksong - Sea of Sorrow

### Mục tiêu phiên làm việc
- Kiểm tra và thống kê toàn bộ dữ liệu text mới của DLC **Sea of Sorrow** trong game `Hollow Knight: Silksong`.
- Dịch toàn bộ 990 entry có nội dung thuộc DLC sang tiếng Việt dễ hiểu (xưng hô `ngươi - ta`, giữ nguyên tên riêng nhân vật/địa danh/quái vật/thành tựu, dịch trang bị/vật phẩm mới).
- Đóng gói dưới dạng **BepInEx 5 (x64 Mono)** + plugin C# để người dùng chỉ cần copy-paste vào thư mục gốc game mà **không chỉnh sửa bất kỳ file gốc nào**.

### Nguyên nhân gốc & Chẩn đoán kỹ thuật
- Dữ liệu text của game nằm trong `Hollow Knight Silksong_Data\resources.assets` dưới dạng 37 `TextAsset` (`EN_*`), mã hóa **AES-256-ECB (PKCS7)** + Base64 (key `UKu52ePUBwetZ9wNX88o54dnfKRu0T1l` trong `TeamCherry.SharedUtils.dll`).
- Game chạy trên **Unity Mono** (`MonoBleedingEdge`) và dùng `TeamCherry.Localization.Language.Get(string key, string sheetTitle)` / `Language.Get(string key)` để tra text theo ngôn ngữ hiện tại (`LanguageCode.EN`).
- Để không đụng dữ liệu gốc và đảm bảo hiển thị đầy đủ dấu tiếng Việt (`ă, â, đ, ê, ô, ơ, ư...`), giải pháp tối ưu là dùng **BepInEx 5.4.23.6 (x64)** kết hợp Harmony Postfix patch vào `Language.Get` và tự động nạp `TMP_FontAsset` fallback từ font hệ thống (`Georgia` / `Times New Roman` / `Segoe UI` / `Arial`).

### Chi tiết thay đổi (File đã sửa, logic mới, tính năng bổ sung)
- Trích xuất dữ liệu DLC gốc: [`data/dlc_en.json`](../data/dlc_en.json) (990 entry có nội dung trên 11 sheet: `Bay`, `Song`, `Titles`, `Journal`, `Fast Travel`, `Achievements`, `MainMenu`, `Map Zones`, `Wanderers`, `Belltown`, `AutoSaveNames`).
- Dịch hoàn chỉnh sang tiếng Việt: [`data/dlc_vi.json`](../data/dlc_vi.json) và bản đóng gói [`release/BepInEx/plugins/SilksongSeaOfSorrowVi/dlc_vi.json`](../release/BepInEx/plugins/SilksongSeaOfSorrowVi/dlc_vi.json).
- Mã nguồn plugin BepInEx 5:
  - [`src/SilksongSeaOfSorrowVi/SilksongSeaOfSorrowVi.csproj`](../src/SilksongSeaOfSorrowVi/SilksongSeaOfSorrowVi.csproj)
  - [`src/SilksongSeaOfSorrowVi/Plugin.cs`](../src/SilksongSeaOfSorrowVi/Plugin.cs)
- Gói cài đặt sẵn (copy-paste vào thư mục gốc game): [`release/`](../release/) gồm `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `BepInEx/core/*`, `BepInEx/plugins/SilksongSeaOfSorrowVi/SilksongSeaOfSorrowVi.dll` và `dlc_vi.json`.

### Lệnh build & Kết quả kiểm chứng thực tế
- `dotnet build "d:\project\viethoasilksongdlc\src\SilksongSeaOfSorrowVi\SilksongSeaOfSorrowVi.csproj" -c Release -o "d:\project\viethoasilksongdlc\release\BepInEx\plugins\SilksongSeaOfSorrowVi"` -> **Build succeeded (0 Warning(s), 0 Error(s))**.
- Kiểm chứng Python đối chiếu `dlc_en.json` và `dlc_vi.json`: **Verified 990 entries across 11 sheets. Missing: 0, Empty: 0, Tag diffs: 0.**

## Phiên sửa lỗi 2026-12-12 — Sửa lỗi ô vuông (□) ở font fallback tiếng Việt

### Mục tiêu phiên làm việc
- Khắc phục lỗi hiển thị ô vuông (`□`) đối với các ký tự tiếng Việt mở rộng (`ư, ơ, ộ, ấ, ế, ữ, ồ...`) trong hộp thoại game.

### Nguyên nhân gốc & Chẩn đoán kỹ thuật
- Danh sách font fallback ban đầu đặt `"Georgia"` lên đầu; trên Windows, font `Georgia` không có đầy đủ glyph tiếng Việt thuộc khối Latin Extended-B / Latin Extended Additional (`ư, ơ, ộ, ấ...`), nên Unity TextMeshPro hiển thị `□` cho các ký tự này.

### Chi tiết thay đổi
- Cập nhật [`src/SilksongSeaOfSorrowVi/Plugin.cs`](../src/SilksongSeaOfSorrowVi/Plugin.cs): ưu tiên `"Times New Roman"`, `"Palatino Linotype"`, `"Cambria"`, `"Segoe UI"`, `"Arial"`, `"Tahoma"` và kiểm tra trực tiếp `HasCharacter(..., false, true)` với bộ ký tự mẫu (`ư, ơ, ộ, ấ, đ`) trước khi chọn làm `TMP_FontAsset` fallback.

### Lệnh build & Kết quả kiểm chứng thực tế
- `dotnet build "d:\project\viethoasilksongdlc\src\SilksongSeaOfSorrowVi\SilksongSeaOfSorrowVi.csproj" -c Release -o "d:\project\viethoasilksongdlc\release\BepInEx\plugins\SilksongSeaOfSorrowVi"` -> **Build succeeded (0 Warning(s), 0 Error(s))**.

## Phiên sửa lỗi 2026-12-12 (lần 2) — Khắc phục triệt để font TTF & chuẩn hóa xưng hô `cô - ta` / `ngươi - ta`

### Mục tiêu phiên làm việc
- Khắc phục hoàn toàn lỗi font fallback không được nạp từ tên font hệ thống.
- Chuẩn hóa lại toàn bộ cách xưng hô trong hội thoại để tự nhiên, không trộn `thưa cô / cô nương` với `ngươi` trong cùng một lượt lời.

### Nguyên nhân gốc & Chẩn đoán kỹ thuật
- Kiểm tra `BepInEx\LogOutput.log` cho thấy `TMP_FontAsset.CreateFontAsset(familyName, "Regular", 48)` không nạp được font hệ thống (không ghi log khởi tạo fallback), nên các ký tự `ư, ơ, ộ, ấ...` vẫn bị `□` (trong khi `đ` hiển thị được vì font gốc game có sẵn `U+0111`).
- Ngoài ra, 42 phân đoạn hội thoại bị trộn `cô nương / thưa cô` với `ngươi` do dịch sát từ `"miss"` + `"you"`.

### Chi tiết thay đổi
- Cập nhật [`src/SilksongSeaOfSorrowVi/Plugin.cs`](../src/SilksongSeaOfSorrowVi/Plugin.cs): nạp trực tiếp file TTF từ `Environment.SpecialFolder.Fonts` (`times.ttf`, `pala.ttf`, `segoeui.ttf`, `arial.ttf`, `tahoma.ttf`) bằng `TMP_FontAsset.CreateFontAsset(fontPath, 0, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024)`, đặt `AtlasPopulationMode.Dynamic`, fallback sang `Font.CreateDynamicFontFromOSFont` nếu cần, và ghi log rõ ràng khi nạp/lỗi.
- Cập nhật [`src/SilksongSeaOfSorrowVi/SilksongSeaOfSorrowVi.csproj`](../src/SilksongSeaOfSorrowVi/SilksongSeaOfSorrowVi.csproj): tham chiếu `UnityEngine.TextCoreFontEngineModule.dll`.
- Chuẩn hóa xưng hô trong [`data/dlc_vi.json`](../data/dlc_vi.json) và [`release/BepInEx/plugins/SilksongSeaOfSorrowVi/dlc_vi.json`](../release/BepInEx/plugins/SilksongSeaOfSorrowVi/dlc_vi.json): dùng nhất quán `cô - ta` (khi nhân vật gọi Hornet là `cô` / `cô nương` / `thưa cô`), `ngài - ta` / `ông - ta` / `bà - ta` khi kính trọng, và `ngươi - ta` cho các trường hợp còn lại.

### Lệnh build & Kết quả kiểm chứng thực tế
- `dotnet build "d:\project\viethoasilksongdlc\src\SilksongSeaOfSorrowVi\SilksongSeaOfSorrowVi.csproj" -c Release -o "d:\project\viethoasilksongdlc\release\BepInEx\plugins\SilksongSeaOfSorrowVi"` -> **Build succeeded (0 Warning(s), 0 Error(s))**.
- Kiểm chứng Python: **Remaining same-segment clashes: 0**.

## Phiên sửa lỗi 2026-12-12 (lần 3) — Khắc phục triệt để font bằng SDF Atlas riêng cho `TMProOld`

### Mục tiêu phiên làm việc
- Giải quyết triệt để lỗi hiển thị ô vuông (`□`) ở hộp thoại và UI trong game.

### Nguyên nhân gốc & Chẩn đoán kỹ thuật
- Phân tích `Assembly-CSharp.dll` bằng `Mono.Cecil` và `Player.log` / `BepInEx\LogOutput.log` phát hiện hai nguyên nhân cốt lõi:
  1. Hệ thống hộp thoại (`DialogueBox`), đổi font (`ChangeFontByLanguage`), fallback (`TextMeshProFontFallback`) của game dùng **`TMProOld.*`** nhúng trong `Assembly-CSharp.dll` (chỉ hỗ trợ atlas tĩnh `FontAssetTypes.SDF`), **không dùng** `TMPro.*` của `Unity.TextMeshPro.dll`.
  2. `TextMeshProFontFallback.OnChangedLanguage` gọi `font.fallbackFontAssets.Clear()` khi đổi ngôn ngữ, và `AutoLocalizeTextUI` dùng `UnityEngine.UI.Text`.

### Chi tiết thay đổi
- Tạo bộ **SDF Font Atlas** (`1024x1024`, 4x supersampled EDT từ `times.ttf`, đủ 236 ký tự gồm toàn bộ bảng chữ cái tiếng Việt có dấu):
  - [`release/BepInEx/plugins/SilksongSeaOfSorrowVi/vi_font_atlas.png`](../release/BepInEx/plugins/SilksongSeaOfSorrowVi/vi_font_atlas.png)
  - [`release/BepInEx/plugins/SilksongSeaOfSorrowVi/vi_font_metrics.json`](../release/BepInEx/plugins/SilksongSeaOfSorrowVi/vi_font_metrics.json)
- Cập nhật [`src/SilksongSeaOfSorrowVi/Plugin.cs`](../src/SilksongSeaOfSorrowVi/Plugin.cs) (v1.0.3) và [`src/SilksongSeaOfSorrowVi/SilksongSeaOfSorrowVi.csproj`](../src/SilksongSeaOfSorrowVi/SilksongSeaOfSorrowVi.csproj):
  - Dựng `TMProOld.TMP_FontAsset` (`FontAssetTypes.SDF`) từ `vi_font_atlas.png` + `vi_font_metrics.json`, sao chép shader từ font gốc (`Perpetua`), tự động cân chỉnh `Scale` theo `CapHeight` và gắn vào `TMProOld.TMP_Settings.fallbackFontAssets` cùng mọi `TMProOld.TMP_FontAsset`.
  - Hook Harmony vào `TMProOld.TextMeshPro.LoadFontAsset`, `TMProOld.TextMeshProUGUI.LoadFontAsset`, `TextMeshProFontFallback.OnChangedLanguage`, `ChangeFontByLanguage.SetFont` để không bao giờ bị mất fallback.
  - Hook `AutoLocalizeTextUI.RefreshTextFromLocalization` để fallback sang OS dynamic font (`Times New Roman`) cho `UnityEngine.UI.Text` nếu thiếu ký tự tiếng Việt.

### Lệnh build & Kết quả kiểm chứng thực tế
- Sinh atlas: `python ...\build_sdf_atlas.py` -> **Generated SDF atlas 1024x1024 with 236 glyphs (used height: 896px), Missing in times.ttf: []**.
- Build plugin: `dotnet build "d:\project\viethoasilksongdlc\src\SilksongSeaOfSorrowVi\SilksongSeaOfSorrowVi.csproj" -c Release -o "d:\project\viethoasilksongdlc\release\BepInEx\plugins\SilksongSeaOfSorrowVi"` -> **Build succeeded (0 Warning(s), 0 Error(s))**.
