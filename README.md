# Hollow Knight: Silksong — Việt hóa DLC Sea of Sorrow

Bản Việt hóa không xâm lấn (non-destructive) cho DLC **Sea of Sorrow** của tựa game *Hollow Knight: Silksong*, đóng gói bằng **BepInEx 5 (x64 Mono)**. Chỉ cần sao chép thư mục đóng gói vào thư mục gốc của game và mở game với ngôn ngữ **English (EN)**, không chỉnh sửa bất kỳ tệp gốc nào của trò chơi.

## Tính năng chính

- Dịch toàn bộ **990 mục nội dung** thuộc DLC **Sea of Sorrow** trên 11 bảng dữ liệu (`Bay`, `Song`, `Titles`, `Journal`, `Fast Travel`, `Achievements`, `MainMenu`, `Map Zones`, `Wanderers`, `Belltown`, `AutoSaveNames`).
- Giữ nguyên toàn bộ tên riêng (nhân vật, địa danh/map, tên quái vật, tên thành tựu) bằng tiếng Anh; xưng hô thống nhất `ngươi - ta` cho hầu hết các nhân vật.
- Dịch đầy đủ hội thoại cốt truyện, nhiệm vụ, trang bị/vật phẩm mới, lời hát Needolin và ghi chú Hunter's Journal.
- Tự động bổ sung `TMP_FontAsset` fallback (SDF Atlas `Times New Roman`) hỗ trợ đầy đủ dấu tiếng Việt khi game hiển thị văn bản.

## Lưu ý về bản dịch & Font chữ

- Bản dịch được dịch 100% bằng AI, được hoàn thiện nhanh chóng với mục đích để đọc và hiểu cốt truyện, còn rất nhiều thiếu sót về cách xưng hô, tuy nhiên sẽ không bị rối loạn như việc sử dụng Google Dịch — đối với mình như vậy là đủ.
- Đã sửa toàn bộ các lỗi font tiếng Việt; bản dịch sử dụng chắp vá nhiều loại font (ghép font fallback cho các ký tự có dấu) nên có thể khiến bạn cảm thấy hơi khó chịu về mặt đồng bộ thẩm mỹ.

## Yêu cầu hệ thống & Cài đặt

1. Mở thư mục [`release/`](release/) trong dự án này.
2. Sao chép toàn bộ các tệp và thư mục bên trong `release/` (`BepInEx/`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`) dán trực tiếp vào thư mục gốc của game (nơi chứa `Hollow Knight Silksong.exe`).
3. Khởi động game và chọn ngôn ngữ **English** — toàn bộ phần DLC **Sea of Sorrow** sẽ tự động hiển thị bằng tiếng Việt.
4. Để gỡ bỏ: xóa `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` và thư mục `BepInEx/` khỏi thư mục gốc game.

## Build từ mã nguồn

Yêu cầu **.NET SDK** (`dotnet`) và đường dẫn game tại `D:\SteamLibrary\steamapps\common\Hollow Knight Silksong`:

```powershell
dotnet build "src\SilksongSeaOfSorrowVi\SilksongSeaOfSorrowVi.csproj" -c Release -o "release\BepInEx\plugins\SilksongSeaOfSorrowVi"
```

## Cấu trúc thư mục

- [`data/dlc_en.json`](data/dlc_en.json): Dữ liệu text DLC tiếng Anh trích xuất từ `resources.assets`.
- [`data/dlc_vi.json`](data/dlc_vi.json): Bản dịch tiếng Việt hoàn chỉnh (990 mục).
- [`src/SilksongSeaOfSorrowVi/`](src/SilksongSeaOfSorrowVi/): Mã nguồn plugin C# (BepInEx 5 + Harmony + TMP font fallback).
- [`release/`](release/): Gói cài đặt hoàn chỉnh sẵn sàng sao chép vào thư mục gốc game.
- [`docs/SESSION_DOCS.md`](docs/SESSION_DOCS.md): Nhật ký kỹ thuật và kết quả kiểm chứng.
