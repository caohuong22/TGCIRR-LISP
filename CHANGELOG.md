# Lịch sử thay đổi

Phiên bản bundle AutoCAD đọc ở `bundle/TGIRR_CAD_LISP.bundle/PackageContents.xml`
(`AppVersion`). Mỗi mục dưới đây là một commit trên `main`.

## Chưa phát hành

### Thay đổi

- **`scripts\CAI_DAT_TGIRR.bat` thành trung tâm cài đặt có vòng lặp**: hiện trạng thái cài đặt
  (AutoCAD người dùng/mọi người, ZWCAD, GstarCAD), chạy xong mỗi thao tác thì **quay lại menu**
  thay vì thoát — không phải mở lại file. Có thêm: cài theo từng CAD hoặc cả 3, chỉ đóng gói lại,
  đồng bộ bundle sang bản đã cài (không build), gỡ cài đặt theo từng CAD, kiểm tra môi trường.
  Gõ tắt được: `CAI_DAT_TGIRR.bat acad|zwcad|gscad|all|doctor`.

### Thêm mới

- **`TDL` — dim theo tuyến ống**: chọn tuyến (`LINE`/`ARC`/`LWPOLYLINE`, nhiều đối tượng được,
  tool tự nối theo điểm đầu/cuối), nhập khoảng lệch dim, chọn cách dim cung tròn (dây cung /
  bán kính / bỏ qua) và chọn phía đặt dim (trái / phải / click điểm). Dim thẳng hàng đặt trên
  layer `TG-DIM`, có XData `TGIRR_DIM` nên chạy lại cùng tuyến sẽ thay dim cũ, không nhân bản.
  Cài đặt nhớ ở `%APPDATA%\TGIRR\dim-route.txt`. Tên đầy đủ: `TGIRRDIMROUTE`.
- **`QLD` — quản lý dim của TGIRR** (AutoLISP, `QLDIM.lsp`): bảng riêng cho dim do `TDL` tạo —
  đếm theo tuyến, chọn hết, bật/tắt layer `TG-DIM`, chạy lại dim cho tuyến (`[R]e-dim`), xoá dim
  của một tuyến, dọn dim mồ côi, xoá tất cả. Kèm `QLDX` (xoá hết) và `QLDH` (ẩn/hiện layer).
  Nhận diện bằng XData `TGIRR_DIM` nên không đụng dim khác trong bản vẽ.
- **`TDL` nhận tập chọn trước**: chọn tuyến rồi gõ `TDL` là chạy luôn, không hỏi chọn lại.
- **`TENBV` — hộp thoại thông tin dự án/bản vẽ**: 18 trường (dự án, địa điểm, chủ đầu tư,
  đơn vị tư vấn, TVGS, nhà thầu, hạng mục, tên bản vẽ, ký hiệu, loại bản vẽ, khổ giấy, tỷ lệ,
  ngày, người vẽ, kiểm tra, chủ trì, phiên bản, số tờ); hồ sơ dùng chung ở `%APPDATA%\TGIRR`
  (mỗi dự án một file), có **Nhập/Xuất hồ sơ .txt**.
- **`TENBVCAL`**: hiệu chỉnh vị trí từng ô chữ một lần bằng click; lưu `title-map.txt` theo
  toạ độ chuẩn hoá của khung nên dùng được cho mọi khổ giấy. `TENBV` điền MText vào khung
  theo bản đồ này (MText có XData `TGIRR_TB`, lần sau tự xoá và ghi lại).
- **`KHO`**: khổ giấy mặc định lấy từ hồ sơ `TENBV` (vẫn hỏi lại để đổi nếu cần).

### Sửa lỗi

- **`CVPL` (Convert sang Polyline) — 5 lỗi chuyển đổi**:
  (1) `POLYLINE` 3D bị **mất cao độ Z** (LWPOLYLINE mới luôn nằm ở Z=0) — nay giữ Z của đỉnh đầu tiên;
  (2) `REGION` tròn explode ra `CIRCLE` bị bỏ sót (không chuyển đổi, để lại đối tượng thừa) — nay nhận
  cả CIRCLE và chuyển chính xác bằng bulge;
  (3) thuật toán nối đường biên REGION chỉ nối một chiều, phụ thuộc thứ tự mảnh explode — nay nối
  **hai phía** (prepend/append, tự đảo chiều), mảnh rời luôn được ghép tối đa;
  (4) `POLYLINE` 2D có bề rộng nét (`ConstantWidth`) bị mất bề rộng — nay giữ lại;
  (5) ARC đầy đủ 360° sinh bulge tan(π/2) khổng lồ — nay chuyển thành vòng tròn 4 điểm như CIRCLE.
  Đồng thời bỏ mảnh degenerate 2 đỉnh trùng nhau khi nối. Thêm 7 test hồi quy (48 test CVPL).
- **ZWCAD/GstarCAD tự mở palette khi nạp loader** (trái tài liệu "palette chỉ mở khi gõ
  `TGIRRPALETTE`"): bỏ `TGIRR:ZW-QUEUE-PALETTE` trong `TGIRRLoaderZ.lsp` và lời gọi
  `(command "TGIRRPALETTE")` trong `TGIRRLoaderG.lsp`; thay bằng dòng hướng dẫn gõ lệnh.
  Hai test regression palette tương ứng đã xanh lại.
- **Bảng lệnh trong `docs/COMMANDS.md` bị mojibake** (`NhÃ³m`, `CÃ³`…): `scripts/gen-catalog.ps1`
  là UTF-8 **không BOM** nên Windows PowerShell 5.1 đọc sai các literal tiếng Việt khi sinh bảng
  (CI dùng `pwsh` thì đúng → lệch nhau). Đã thêm BOM cho script và sinh lại bảng đúng tiếng Việt.
- **Tài liệu `CVPL` lỗi thời** trong `docs/COMMANDS.md`: bỏ biến LISP `*CVPL:samples*` không còn tồn
  tại (bản .NET dùng hằng số `SampleCount = 128`), sửa mô tả REGION (explode + join trong
  `PolylineGeometry.cs`, không dùng `HBD.lsp`), ghi rõ chiếu phẳng POLYLINE 3D và giữ ConstantWidth.
- **`TL`, `TGL`, `TGN`, `CVPL`, `CPLUS`, `VDNG`, `TNET`, `TDL`… mất hẳn sau khi cài bản mới**: file
  sinh `TGIRRCOMMANDS.lsp` có **dấu nháy đơn thừa** trong `(boundp '*TGIRR:STRINGS*')`, làm cả file
  không nạp được trên GstarCAD (`LOAD failed`) nên toàn bộ tên lệnh `c:<CMD>` không được tạo — chỉ các
  lệnh AutoLISP nạp riêng (`SBS`, `HBD`, `DOITEXT`…) còn chạy. Đã sửa trong
  `scripts/gen-catalog.ps1` và sinh lại `TGIRRCOMMANDS.lsp`. Script sinh nay **kiểm tra LISP**
  (100% ASCII, cân bằng ngoặc, chặn dấu nháy đơn thừa trước `)`) nên build/CI dừng ngay nếu tái phát.
- **Tiếng Việt bị vỡ (dạng `Tá»•ng chiá»u dÃ i`) trên GstarCAD/ZWCAD**: bản cũ luôn ghép `\U+xxxx`
  thành 3 byte UTF-8, nhưng engine AutoLISP của GstarCAD/ZWCAD dùng **Unicode code point**
  (`(chr 787)` = "ổ"), nên bị mã hoá hai lần. Nay `TGIRR:DECODE-U` tự dò engine: Unicode thì dùng
  `(chr mã)`, engine ANSI cũ mới ghép byte UTF-8; `TGIRR:STR` được định nghĩa **trước** bước giải mã
  nên lỗi giải mã không thể làm mất phần tra cứu chuỗi.
- **Đường dẫn dự phòng sai** trong `TGIRR:ENSURE-STRINGS`: `"\TGIRRSTRINGS.lsp"` (thiếu `\`) → đổi
  thành `"\\TGIRRSTRINGS.lsp"`.
- **`QLD`/`QLDX`/`QLDH` hiện tên khoá thô** (`QLD_NCHUA_CO_LAYER`…): bổ sung 30 chuỗi tiếng Việt còn
  thiếu vào `TGIRRSTRINGS.lsp`.
- **`TGIRRBAR` và `TGIRR_CAD.mnl` gọi `TGIRRLOAD` lồng trong lúc đang chạy lệnh/MENULOAD** nên
  `NETLOAD` và palette có thể thất bại: bỏ lần gọi trùng (loader đã tự chạy `TGIRRLOAD` ở cuối file).
- **Khắc phục triệt để lỗi Mojibake (vỡ font tiếng Việt) trên AutoCAD 2020 và các bản CAD cũ**: tập hợp
  toàn bộ 229 chuỗi tiếng Việt có dấu vào file tài nguyên trung tâm `TGIRRSTRINGS.lsp` sử dụng chuẩn mã hoá
  Unicode escape (`\U+xxxx`). Toàn bộ 38 file AutoLISP trong dự án và các bundle đạt 100% 7-bit ASCII,
  loại bỏ hoàn toàn xung đột bảng mã ANSI/MBCS; lệnh `TL` và các hộp thoại hiển thị tiếng Việt có dấu
  chuẩn xác trên mọi phiên bản AutoCAD, ZWCAD, GstarCAD. Cập nhật `PackageContents.xml` hạ
  `SeriesMin="R23.0"` cho khối AutoLISP để AutoCAD 2020 tự nạp bundle.
- **`TL` bỏ mất pickset**: chọn đối tượng trước rồi gõ `TL`/bấm nút thì lệnh coi như chưa
  chọn gì và hỏi chọn lại. Pickset không truyền được sang lệnh .NET gọi từ LISP (`SelectImplied`
  bên .NET không thấy), nên nay `c:TL` tự cộng chiều dài ngay trong LISP khi đang có pickset
  (`TGIRR:TL-SUM-PRESELECT`), chỉ gọi `TGIRRTL` khi chưa chọn gì. `CVPL` vẫn chạy lệnh .NET
  ngay khi có pickset (`TGIRR:RUN-KEEP-SELECTION`) nhưng còn tuỳ CAD có cho lệnh lồng nhau
  thấy pickset hay không.
- **Menu/thanh công cụ native (ZWCAD/GstarCAD) xoá pickset trước khi chạy lệnh**: macro của các
  lệnh "chọn trước rồi bấm nút" (`HBD`, `JH`, `CVPL`, `TL`) không còn gửi `^C^C`; các lệnh
  khác vẫn giữ `^C^C` để huỷ lệnh đang chạy.
- **Ribbon không cập nhật sau khi đổi `TGIRRSETTINGS`**: đóng hộp thoại là Ribbon dựng lại ngay,
  nút của lệnh vừa tắt/bật hiện/ẩn đúng (không cần khởi động lại CAD).
- **Tab TGIRR bị bật lại sau khi người dùng ẩn**: chỉ tạo tab khi chưa có, không đụng tới tab
  đang có (trước đây mỗi lần Ribbon khởi tạo lại item là tab bị bật hiện).
- **`TL` bật hộp thoại cả khi người dùng Esc**: nay chỉ in `TL: Đã huỷ.` ra dòng lệnh.
- **`KHO` đặt vùng in sai (`acWindow` thay vì `acLayout`)**: `vla-put-PlotType` truyền `5` là
  `acWindow` nên tờ giấy bị thu về một góc thay vì in cả layout. Nay truyền `6` = `acLayout`
  (thứ tự `ePlotType`: `acDisplay`=1, `acExtents`=2, `acLimits`=3, `acView`=4, `acWindow`=5,
  `acLayout`=6) — đúng như README mô tả "vùng in = Layout".
- **`KHO` không khớp được khổ giấy khi `LUNITS` khác 2**: tên media dựng bằng `(rtos w 2 2)` nên
  khi `LUNITS` không phải thập phân thì ra `"420_X_297"` sai chỗ; nay thêm `TGIRR:TB-NUM-TEXT`
  chuẩn hoá số (bỏ `0` thừa và dấu `.` cuối) và `TGIRR:TB-MEDIA-MATCH` thử cả hai dạng
  `420.00_X_297.00` rồi `420_X_297`, nên độc lập `LUNITS`.
- **Lệnh `IN` không nạp khi `%APPDATA%\TGIRR\load-settings.txt` có dạng lạ**: loader cũ bỏ 2 ký tự
  đầu rồi tìm `disabled=` ở bất kỳ đâu trong dòng (kể cả tên thư mục, chú thích) nên sinh token
  rác và gỡ mất lệnh (`IN`/`DANHMUC` không nạp). Nay chỉ đọc đúng tiền tố `v1 ` rồi `disabled=`
  ở đầu dòng còn lại; dòng khác hoặc file rỗng thì coi như bật tất cả.
- **Chữ khung tên bị nền che (in ra không đọc được)**: không chỗ nào trong bộ đặt draw order, nên
  bất kỳ đối tượng có nền đặc (hatch/solid/wipeout) nằm sau đều vẽ đè lên chữ. Nay `TENBV` (C#)
  tạo `Wipeout` phủ đúng vùng khung, đẩy wipeout xuống đáy `DrawOrderTable`
  (`MoveToBottom`) rồi nâng chữ lên trên (`MoveAbove`), xoá nền cũ bằng XData `TGIRR_TB`;
  `KHO` gọi `TEXTTOFRONT` trên paper space và cảnh báo khi chữ/khung nằm trên layer bị tắt.
  Mọi bước bọc `vl-catch-all-apply`/`try` nên CAD không có wipeout chỉ giữ hành vi cũ, không lỗi.

### Thay đổi

- **Ribbon không còn tự bật tab `TGIRR CAD LISP` mỗi lần mở CAD**: tab vẫn được tạo và hiển thị,
  nhưng CAD giữ nguyên tab người dùng đang dùng. Cần nhảy về tab TGIRR thì gõ
  `TGIRRRIBBON` (hoặc `TGIRR_RIBBON`).
- **ZWCAD/GstarCAD không tự mở palette khi `TGIRRLOAD`**: palette chỉ mở khi gõ
  `TGIRRPALETTE` (hoặc bấm nút trên menu/thanh công cụ) cho gọn màn hình.
- **Vẽ lại bộ icon cho rõ và đúng chức năng**: nét đậm hơn (đọc được ở cỡ 16 px của thanh
  công cụ native), tách các cặp dễ nhầm — `DOITEXT`/`DOIMTEXT` (đoạn văn ⇄ các dòng rời),
  `HBD` (vùng hatch + đường bao nét đứt) / `SCH` (ô hatch + bảng màu), `CVPL` (circle + line →
  polyline) / `SP2PL` (spline → polyline), `KHO` (tờ giấy trống + ô tên) / `TENBV` (ô tên đã
  điền + mũi tên), `TGIRRBAR` (thanh công cụ, bỏ ngôi sao trùng Quick Tools).

## 1.6.0 — 28/10/2026

### Thêm mới

- **`KHO`** (nhóm IN ẤN & KHUNG TÊN): chèn khung bản vẽ **trống** `TGIRR_TB_A2.dwg`
  (chỉ nét khung + hệ ô, không logo/chữ/attribute); **tự đặt Page Setup** đúng khổ giấy,
  vùng in = Layout, tỷ lệ 1:1. Chọn khổ A1/A2/A3/A4; scale theo bề rộng giấy
  (`(paperW-20)/463.162`). Thiếu file mẫu thì tự quay về khung 180×70 mm.
- **`TENBV`**: điền/đồng bộ 12 trường cho khung đơn giản dự phòng (khung trống không có
  attribute — tự thêm text). Dữ liệu lưu trong dictionary `TGIRR_PROJECT`.
- Nhóm giao diện **IN ẤN & KHUNG TÊN** trên Ribbon (panel `KHUNG TÊN`), palette, menu
  và thanh công cụ native; icon mới `title-block`, `title-sync`.

### Sửa lỗi

- **`entmake` BLOCK/LWPOLYLINE thiếu marker lớp con** (`AcDbEntity`, `AcDbBlockBegin`,
  `AcDbPolyline`) làm AutoCAD 2025 bỏ qua block: khung không hiện hoặc các nét rơi ra
  paper space. Đã thêm đủ marker, kiểm tra block tồn tại sau khi tạo và xác minh INSERT.
- **`vl-catch-all-apply 'command`** gây lỗi `bad order function: COMMAND` khi tạo layer;
  đã thay bằng `entmod` cho layer và gọi `command` trực tiếp.
- **Khung dẫn xuất từ file mẫu còn nét logo** (logo vẽ bằng LINE/LWPOLYLINE, không phải
  OLE/hatch). Đã lọc bỏ toàn bộ logo/chữ/hatch/OLE, chỉ giữ nét khung + hệ ô (24 entity),
  không còn thông tin công trình/công ty trong asset.
- **Page Setup chọn nhầm khổ portrait** (A3 297×420 thay vì 420×297) nên Print/Preview
  không ra chỗ khung. Đã khớp media theo đúng kích thước ngang × dọc, đặt vùng in = Layout,
  tỷ lệ 1:1.
- **Đóng gói thiếu asset `.dwg`**: `package-config.ps1` và `install-bundle.ps1` đã copy
  thêm `*.dwg` để khung đi kèm cả 3 bundle.

### Ghi chú

- Block dùng layer `TG-KHUNG` và text style `TG-TITLE` (font `arial.ttf`).
- Chưa có bảng danh mục bản vẽ từ layout và in hàng loạt — dự kiến `MBAN`, `INLO`.

## 1.5.0 — 28/10/2026

Bản này gom 5 commit: giao diện icon, bật/tắt nạp lệnh, tách file giao diện,
sửa hộp thoại cài đặt và làm lại quy trình build/install.

### Thêm mới

- **Bộ icon dùng chung** `src/shared/ToolIcons.cs`: 19 hình vector, không vẽ chữ.
  `scripts/gen-icons.ps1` rasterize chính bộ này ra BMP 16/32 cho thanh công cụ native,
  nên Ribbon / palette / toolbar luôn giống nhau.
- **`TGIRRSETTINGS`** (+ nút ⚙ trên palette, panel GIAO DIỆN trên Ribbon): bật/tắt nạp
  **từng lệnh** — 9 lệnh AutoLISP (theo file) và 8 lệnh .NET. Lưu ngay mỗi lần tick vào
  `%APPDATA%\TGIRR\load-settings.txt`; đóng bằng X/Esc không mất thay đổi.
- **`TGIRRLOAD` / `TGIRRRELOAD`**: nạp lại LISP theo cài đặt, không cần khởi động lại CAD.
- **`TGIRRDROP`**: gỡ ngay các lệnh vừa tắt khỏi phiên hiện tại (AutoCAD không tự gỡ lệnh).
- **`TGIRRSTATUS`**: in thư mục LISP, số lệnh đang tắt và trạng thái `SBS`/`HBD`/`TL`.
- **`scripts/doctor.ps1`**: kiểm tra .NET SDK, DLL tham chiếu `Reference\`, bundle đã đóng gói,
  bản đã cài, `load-settings.txt`, CAD đang chạy; cảnh báo khi cài trùng 2 nơi.
- **`scripts/package-config.ps1`**: danh sách file LISP đóng gói suy ra từ
  `tools.json → loadUnits` (trước đây khai báo lặp ở 3 script).
- **CI** `.github/workflows/ci.yml`: `gen-catalog -Check` + `port-verify` + toàn bộ regression.

### Thay đổi

- **Giao diện chỉ có icon**: bỏ chữ trên nút ở Ribbon, palette, Quick Tools và thanh công cụ
  native; hover hiện tên lệnh + cách dùng ngắn.
- **Lệnh .NET đổi sang tên nội bộ** `TGIRR<CMD>` (`TGIRRTL`, `TGIRRCPLUS`, …).
  `TGIRRCOMMANDS.lsp` (sinh tự động) tạo lại tên quen thuộc `c:TL`, `c:TGL`… **chỉ khi lệnh còn bật**
  — nhờ vậy tắt `TL` là LISP `TL` của người dùng chạy được.
- **`TL`**: nếu chưa có pickset thì hỏi chọn đối tượng; kết quả in cả ra dòng lệnh lẫn hộp thoại.
- **Tách `PaletteContent.cs`** (623 dòng) thành `PaletteTheme.cs`, `ToolChip.cs`,
  `PaletteContent.cs`, `QuickToolsContent.cs` — chỉ di chuyển code, không đổi hành vi.
- **`install-bundle.ps1`**: `-Scope User|Machine` (mặc định `User`, không cần admin),
  `-Uninstall`, `-SupportDir`, tự tìm thư mục Support ZWCAD/GstarCAD (bỏ hard-code năm và
  đường dẫn `D:\LispCAD`), tự xóa bản trùng ở nơi còn lại.
- **`package.ps1`**: preflight (dotnet SDK, DLL tham chiếu theo từng TFM, CAD đang chạy) với
  thông báo lỗi kèm cách xử lý; thêm `-AllowRunningCad`.
- **`build.bat`, `scripts\CAI_DAT_TGIRR.bat`**: thành menu (kiểm tra môi trường / build /
  cài từng CAD / gỡ cài đặt).
- **`scripts/test-palette.ps1`**: chạy **mọi** project trong `tests/` (tự liệt kê) thay vì 2/7;
  build solution khi có `Reference\`.
- `tests/Palette.Regression` được thêm vào `TGIRR.slnx` (trước đây build solution bỏ sót).
- `.gitattributes`: tắt tự đổi LF/CRLF (`port-verify` so sánh byte nên đổi dòng gây drift giả).

### Sửa lỗi

- **Không lệnh nào chạy sau khi bật hết**: loader dùng `read` + `eval` động nên một lệnh lỗi làm
  dừng cả quá trình nạp. Nay mọi thao tác gỡ lệnh viết literal và mỗi bước bọc
  `vl-catch-all-apply`.
- **Loader chọn sai thư mục**: dùng `cons` nên thứ tự bị đảo, `ROAMABLEROOTPREFIX` (luôn tồn tại)
  được chọn trước bundle → không tìm thấy file `.lsp`. Nay ưu tiên
  `findfile → APPDATA → PROGRAMDATA → ROAMABLEROOTPREFIX` (append).
- **Manifest khai báo sai lệnh**: `PackageContents.xml` liệt kê lệnh AutoLISP (`SBSE`, `DOITEXT`,
  `M2T`) trong `ComponentEntry` .NET và thiếu `TGIRRTL`. Nay khối `<Commands>` được sinh từ chính
  `[CommandMethod]` trong mã nguồn.
- **AutoCAD không nạp gì khi manifest chỉ trỏ loader**: nay manifest nạp trực tiếp 5 file LISP
  (`SBS`, `HBD`, `DOITEXT`, `TGIRRBAR`, `TGIRRCOMMANDS`); loader chạy sau để áp dụng cài đặt.
- **Scan lệnh / Quick Tools rỗng**: `TGIRRQUICK` mở palette kể cả khi chưa ghim lệnh nào
  (trước đây chỉ in một dòng rồi thoát).
- **Hộp thoại cài đặt bị chìm chữ**: `CheckBox` ăn theo theme native (chữ đậm trên nền tối).
  Nay tự vẽ `ControlTemplate` cho CheckBox và Button, tô nền tường minh.
- **`Trigger` có `TargetName` đặt trong `Style.Triggers`** gây `InvalidOperationException`;
  chuyển vào `ControlTemplate.Triggers`.
- **Cài trùng 2 nơi**: bundle ở cả `%APPDATA%` và `%ProgramData%` có thể bị AutoCAD nạp 2 lần.
  `install-bundle.ps1` chỉ cài 1 nơi, `doctor.ps1` cảnh báo nếu phát hiện.
- **`sync-bundle.ps1`** im lặng khi DLL bị khóa bởi CAD đang chạy → nay bỏ qua rõ ràng kèm chỉ dẫn.

### Dọn dẹp

- Bỏ member chết trong `ToolCatalog.generated.cs` (`Badge`, `TipHeadline`) và
  `LoadSettingsStore.Disabled`.
- Chuyển 4 script một lần `inspect-zwcad*.ps1` vào `scripts/dev/`.
- README / `docs/INSTALL.md` / `docs/COMMANDS.md` cập nhật theo giao diện icon, lệnh cài đặt mới
  và các lệnh `TGIRRSETTINGS` / `TGIRRLOAD` / `TGIRRDROP` / `TGIRRSTATUS`.

### Nâng cấp từ 1.4.0

1. Chạy `scripts\install-bundle.ps1 -Platform AutoCAD` (tự build + cài, tự xóa bản trùng).
2. Mở AutoCAD. Nếu trước đó lệnh không chạy: gõ `TGIRRSTATUS` để xem trạng thái, `TGIRRLOAD` để
   nạp lại.
3. Muốn nhường tên lệnh cho LISP khác: `TGIRRSETTINGS` → bỏ tick lệnh đó → `TGIRRDROP`.

## 1.4.0

- Giao diện Palette + Quick Tools, ghim lệnh bằng ★, menu/toolbar native cho ZWCAD & GstarCAD.
- Danh mục lệnh một nguồn duy nhất: `src/catalog/tools.json` sinh menu, tooltip, Ribbon, docs.
- Port tự động `src/ribbon` + `src/shared` → `src/zwcad`, `src/gscad`.
