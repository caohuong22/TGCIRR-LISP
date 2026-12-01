# Kiến trúc & Cấu trúc mã nguồn TGIRR CAD LISP

Tài liệu này mô tả tổ chức thư mục, nguyên lý dùng chung mã nguồn cho 3 nền tảng CAD (**AutoCAD**, **ZWCAD**, **GstarCAD**), hệ thống giao diện/icon và quy trình đóng gói sau đợt tái cấu trúc.

## 1. Cấu trúc thư mục

```text
TGIRR_CAD_LISP/
├── src/
│   ├── catalog/
│   │   └── tools.json                 # NGUỒN THẬT DUY NHẤT cho danh mục lệnh, nhóm, tooltip, menu, Ribbon
│   ├── shared/                        # Thành phần dùng chung 3 host (UI WPF, Theme, Icon, State, Compat)
│   │   ├── CadCompat.cs               # global using + CadHost + CadCompat (khác biệt API 3 CAD)
│   │   ├── PaletteTheme.cs            # Design system dark + style chuẩn cho mọi cửa sổ WPF
│   │   ├── ToolIcons.cs               # Nguồn vector icon duy nhất (nền trong suốt WPF + rasterize BMP)
│   │   ├── PaletteContent.cs          # Nội dung PaletteSet + tìm kiếm + nút vector header
│   │   ├── PaletteCommands.cs         # Lệnh TGIRRPALETTE, TGIRRSETTINGS và PaletteGeometryKeeper
│   │   ├── PaletteState.cs            # Lưu vị trí/kích thước palette & cài đặt bật/tắt lệnh
│   │   ├── ToolChip.cs                # Nút icon + tooltip trên palette
│   │   ├── ToolCatalog.generated.cs   # File sinh tự động từ tools.json (không sửa tay)
│   │   ├── LoadSettingsWindow.cs      # Hộp thoại TGIRRSETTINGS
│   │   ├── TitleBlockData.cs          # Dữ liệu & lưu trữ khung tên
│   │   ├── TitleBlockWindow.cs        # Hộp thoại nhập hồ sơ TENBV
│   │   ├── TitleBlockIndexService.cs  # Trích xuất & xuất CSV danh mục bản vẽ
│   │   ├── TitleBlockIndexWindow.cs   # Hộp thoại xem trước DANHMUC
│   │   ├── PrintProfileService.cs     # Quản lý & chuẩn hóa profile in
│   │   ├── PrintProfileWindow.cs      # Hộp thoại chính TGIRRIN (kết hợp partial Grid/Editor)
│   │   ├── PrintProfileWindow.Grid.cs # Bảng layout + chỉnh sửa trực tiếp trên lưới
│   │   ├── PrintProfileWindow.Editor.cs # Form sửa/tạo/lưu profile in
│   │   └── HDPE.lin                   # Thư viện nét ống mẫu (nhúng EmbeddedResource)
│   ├── ribbon/                        # Mã nguồn nghiệp vụ CAD + Ribbon AutoCAD
│   │   ├── TGIRR.Ribbon.csproj        # Build AutoCAD (net48 / net8.0 / net10.0, DefineConstants: AUTOCAD)
│   │   ├── Plugin.cs                  # Entry Ribbon AutoCAD (chỉ biên dịch cho AutoCAD)
│   │   └── *.cs                       # Các lệnh & service xử lý hình học CAD (biên dịch chung 3 host)
│   ├── zwcad/
│   │   └── TGIRR.Zwcad.csproj         # Chỉ chứa .csproj (DefineConstants: ZWCAD, link ..\ribbon\ + ..\shared\)
│   ├── gscad/
│   │   └── TGIRR.Gscad.csproj         # Chỉ chứa .csproj (DefineConstants: GSTARCAD, link ..\ribbon\ + ..\shared\)
│   ├── lisp/                          # Bộ lệnh AutoLISP (100% 7-bit ASCII)
│   │   ├── TGIRRLoaderCore.lsp        # Lõi loader dùng chung (đọc cài đặt, TGIRR:SAFE, cảnh báo)
│   │   ├── TGIRRLoader.lsp            # Loader AutoCAD
│   │   ├── TGIRRLoaderZ.lsp           # Loader ZWCAD
│   │   ├── TGIRRLoaderG.lsp           # Loader GstarCAD
│   │   ├── TGIRRCOMMANDS.lsp          # Shim tạo lại tên lệnh .NET (sinh tự động từ tools.json)
│   │   ├── TGIRRSTRINGS.lsp           # Bảng chuỗi tiếng Việt \U+xxxx
│   │   └── *.lsp / TGIRR_TB_A2.dwg    # Các gói lệnh AutoLISP và khung tên mẫu
│   └── menu/
│       ├── TGIRR_CAD.mnu / .mnl       # Menu kéo xuống + Toolbar native (sinh từ tools.json)
│       └── icons/*.bmp                # Icon BMP 16x16 & 32x32 sinh bởi scripts/gen-icons.ps1
├── bundle/
│   ├── TGIRR_CAD_LISP.bundle/
│   │   └── PackageContents.xml        # Manifest AutoCAD (cập nhật tự động bởi gen-catalog.ps1)
│   ├── TGIRR_CAD_ZWCAD.bundle/        # Thư mục đích khi đóng gói (Contents/ bị gitignore)
│   └── TGIRR_CAD_GSTARCAD.bundle/     # Thư mục đích khi đóng gói (Contents/ bị gitignore)
├── tests/                             # 9 bộ regression test thuần C# (không phụ thuộc DLL CAD)
├── scripts/                           # Script sinh catalog, icon, build, đóng gói, cài đặt & kiểm thử
├── docs/                              # Tài liệu cài đặt, danh mục lệnh và cấu trúc
├── Reference/                         # DLL tham chiếu CAD (gitignored, ~155MB)
├── TGIRR.slnx                         # Solution tổng (3 project CAD + 9 project test)
└── build.bat                          # Menu build/cài đặt nhanh cho người dùng Windows
```

## 2. Nguyên lý dùng chung mã nguồn 3 nền tảng CAD

- **Không nhân bản file `.cs`:** `src/zwcad/` và `src/gscad/` không lưu bản sao mã nguồn. Cả `TGIRR.Zwcad.csproj` và `TGIRR.Gscad.csproj` đặt `<EnableDefaultCompileItems>false</EnableDefaultCompileItems>` và trỏ trực tiếp tới `..\ribbon\*.cs` (loại trừ `Plugin.cs`) và `..\shared\*.cs`.
- **Biên dịch có điều kiện (`#if`):**
  - `TGIRR.Ribbon.csproj` định nghĩa `AUTOCAD` (+ `AUTOCAD_NET48` cho `net48`).
  - `TGIRR.Zwcad.csproj` định nghĩa `ZWCAD`.
  - `TGIRR.Gscad.csproj` định nghĩa `GSTARCAD`.
- **`src/shared/CadCompat.cs`:** Khai báo `global using CadApp`, `CadDb`, `CadEd`, `CadGeo`, `CadRt`, `CadWin`, lớp `CadHost`, và các helper `CadCompat.NewLine`, `CadCompat.NewPolyline`, `CadCompat.NewPlane` để xử lý khác biệt constructor trên ZWCAD mà không cần tìm-thay-chuỗi khi build.
- **Kiểm tra chống lệch:** `scripts/port-verify.ps1` kiểm tra không tồn tại file `.cs` dư thừa trong `src/zwcad/` hoặc `src/gscad/`, mọi file dùng API CAD đều có đủ nhánh `#elif ZWCAD` / `#elif GSTARCAD`, và `DripLayout` đi qua `CadCompat`.

## 3. Giao diện (UI) & Hệ thống Icon

- **Design system thống nhất (`src/shared/PaletteTheme.cs`):** Mọi hộp thoại WPF (`TGIRRSETTINGS`, `TENBV`, `DANHMUC`, `TGIRRIN`, `VDNG`, `TGN`, `CPLUS`, `TNET`, `TGL`) đều gọi `PaletteTheme.ApplyDialogTheme(this)` để áp chung bảng màu dark, template `CheckBox`/`RadioButton`/`TextBox`/`ComboBox`/`TabControl`/`ListView`/`DataGrid`, tách biệt hoàn toàn khỏi theme sáng/tối của CAD host.
- **Không phụ thuộc font ký tự đặc biệt:** Các nút header (`Reload`, `Settings`), kính lúp tìm kiếm và mũi tên đóng/mở nhóm trong `PaletteContent.cs` vẽ bằng vector WPF (`PaletteTheme.MakeVectorPath`).
- **Icon đa bề mặt (`src/shared/ToolIcons.cs`):**
  - **WPF (AutoCAD Ribbon & Palette):** `ToolIcons.Art(key, accent, targetSize)` vẽ trên nền **trong suốt** và tự tăng độ dày nét ở kích thước `<= 20 px` (`2.35` thay vì `1.85`) để icon 16×16 trên Ribbon không bị nhòe.
  - **Native Toolbar (`.bmp`):** `scripts/gen-icons.ps1` rasterize từ cùng `ToolIcons.Art` lên nền `#1E2936` cho `src/menu/icons/<TAG>.bmp` (16×16) và `<TAG>_L.bmp` (32×32).

## 4. Kiến trúc AutoLISP & Đóng gói

- **Lõi Loader chung (`src/lisp/TGIRRLoaderCore.lsp`):** Chứa các hàm đọc `%APPDATA%\TGIRR\load-settings.txt`, phân tách token, kiểm tra thư mục/file an toàn, `TGIRR:SAFE` và cảnh báo tắt hết lệnh. Ba loader (`TGIRRLoader.lsp`, `TGIRRLoaderZ.lsp`, `TGIRRLoaderG.lsp`) chỉ giữ phần tìm đường dẫn và `NETLOAD` đặc thù của từng CAD.
- **Quản lý sản phẩm build trên Git:** Toàn bộ đầu ra lắp ghép trong `bundle/*/Contents/` và `bundle/*/README_*.txt` được khai báo trong `.gitignore`; Git chỉ lưu mã nguồn và `bundle/TGIRR_CAD_LISP.bundle/PackageContents.xml`. Chạy `build.bat` hoặc `scripts/package.ps1` để tạo lại đầy đủ 3 bundle từ mã nguồn.
