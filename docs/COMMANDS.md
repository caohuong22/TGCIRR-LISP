# Danh sách lệnh TGIRR CAD LISP

Toàn bộ lệnh **đang hoạt động** của TGIRR. Mỗi lệnh đều có nút trên cả hai bề mặt giao diện:

- **AutoCAD**: tab Ribbon **TGIRR CAD LISP** (`TGIRRRIBBON` để mở/active tab) chứa toàn bộ công cụ + panel **GIAO DIỆN** (`TGIRRPALETTE`, `TGIRRSETTINGS`), và/hoặc thanh công cụ icon native `TGIRRBAR`.
- **ZWCAD & GstarCAD**: thanh công cụ icon native **TGIRR CAD** (`TGIRRBAR`) chứa toàn bộ lệnh dưới dạng nút icon, bảng công cụ Palette **TGIRR CAD** (`TGIRRPALETTE`), và menu kéo xuống `TGIRR &CAD` (`MENULOAD` file `TGIRR_CAD.mnu`).

Nhập/nhan/tooltip của mọi lệnh khai báo **một lần** trong [`src/catalog/tools.json`](../src/catalog/tools.json); bảng dưới đây, menu và danh muc palette được sinh từ file đó bằng `scripts/gen-catalog.ps1` (chạy `scripts/test-palette.ps1` để bắt lệch).

<!-- BEGIN GENERATED COMMAND TABLE (source: src/catalog/tools.json) -->
| Nhóm (Panel) | Lệnh | Chức năng | Gõ trực tiếp? |
|---|---|---|---|
| RANH GIỚI | HBD | Vẽ đường bao Polyline (Boundary) quanh Hatch cỏ, tự gán Layer `TG-BOUND` | Có (`HBD`, `BH`, `TGBOUND`) |
| RANH GIỚI | JH | Gộp các Hatch phân mảnh giáp nhau thành 1 Hatch duy nhất + 1 Boundary chung | Có (`JH`, `MH`, `JOINHATCH`) |
| RANH GIỚI | SP2PL | Chuyển đổi nhanh các đối tượng Spline và Region thành Polyline khép kín | Có (`SP2PL`, `REG2PL`, `C2PL`) |
| RANH GIỚI | CVPL | Convert LINE, ARC, CIRCLE, ELLIPSE, SPLINE, POLYLINE kiểu cũ, REGION sang LWPOLYLINE (xóa nguồn); `CVPLG` giữ nguồn | Có (`CVPL`, `CVP`, `CVPLG`, `CV2PL`) |
| CHỌN | SBS | Chọn đối tượng giống mẫu nằm phần lớn trong Polyline kín | Có (`SBS`) |
| CHỌN | SBSE | Chọn chính xác theo mẫu trong Polyline kín (bắt buộc trùng nội dung chữ TEXT/MTEXT, tên Block) | Có (`SBSE`, `SBE`, `SE`) |
| CHỌN | SCH | Chọn nhanh Hatch cùng layer, màu và pattern theo Hatch mẫu | Có (`SCH`, `SH`) |
| TƯỚI | VDNG | Vẽ dây nhỏ giọt bên trong Boundary kín (tự tạo layer `TG-DRIP`) — chọn hướng dây thủ công, nối zigzag liên tục, ghi chú + thống kê chiều dài | Có (`VDNG`) |
| NÉT VẼ | TNET | Mở hộp thoại tạo/chỉnh sửa nét vẽ có chữ (file LIN); tự đo chiều dài vùng chữ trong CAD để căn chữ cân giữa hai đoạn gạch | Có (`TNET`) |
| LAYER | TGL | Tạo bộ Layer tiêu chuẩn và đặt `TG-DRIP` làm layer hiện hành | Có (`TGL`) |
| LAYER | TGLADD | Thêm hoặc cập nhật Layer tùy chỉnh trong kho Layer TGIRR | Có (`TGLADD`) |
| ĐO | TL | Cộng tổng chiều dài các đường đã chọn trước (hoặc chọn khi được hỏi) | Có (`TL`) |
| ĐO | TDL | Đặt dim thẳng hàng cho từng đoạn của tuyến ống (hỗ trợ cung tròn), layer `TG-DIM`, chạy lại tự thay dim cũ | Có (`TDL`) |
| ĐO | QLD | Quản lý dim riêng của TGIRR: đếm theo tuyến, chọn hết, bật/tắt layer, chạy lại, xoá theo tuyến / mồ côi / tất cả | Có (`QLD`, `QLDX`, `QLDH`) |
| ĐÁNH SỐ | TGN | Đánh số đối tượng / vùng tưới bằng nhãn tròn/ellipse | Có (`TGN`) |
| VĂN BẢN | CPLUS | Copy TEXT/MTEXT/Multileader/Attribute/Dimension Override theo số, chữ A–Z hoặc danh sách | Có (`CPLUS`) |
| VĂN BẢN | DOITEXT | Chuyển MText sang Text tại chỗ hoặc gom nhiều MText thành 1 danh sách cột thẳng hàng | Có (`DOITEXT`, `M2T`, `MTEXT2TEXT`) |
| VĂN BẢN | DOIMTEXT | Gộp nhiều TEXT thành 1 MTEXT nhiều đoạn, giữ layer/style/màu/chiều cao/góc xoay/điểm bám dính | Có (`DOIMTEXT`, `T2M`, `TEXT2MTEXT`) |
| IN ẤN | KHO | Chọn block hoặc đường bao kín làm vùng in Window, căn giữa và Fit; hoặc chèn khung trống vào Layout theo khổ A1/A2/A3/A4 | Có (`KHO`) |
| IN ẤN | TENBV | Nhập thông tin dự án/bản vẽ bằng hộp thoại và điền vào khung tên theo vị trí (hiệu chỉnh bằng `TENBVCAL`) | Có (`TENBV`) |
| IN ẤN | DANHMUC | Lập danh mục bản vẽ theo Layout từ thông tin khung tên (`TENBV`): chèn bảng `AcDbTable` vào layout chọn + xuất CSV (UTF-8 BOM) mở bằng Excel | Có (`DANHMUC`) |
| IN ẤN | IN | Bảng quản lý profile in theo Layout: đọc page setup hiện hành của mọi layout, áp profile in đã lưu (máy in, khổ giấy, vùng in, tỷ lệ, xoay, kiểu in màu) cho một hoặc tất cả layout bằng `PlotSettingsValidator` — không in thật | Có (`IN`, `TGIRRIN`) |
| IN ẤN | FIXLAYOUT | Làm sạch Layout lỗi giữa AutoCAD / GstarCAD / ZWCAD: tái tạo Layout qua ActiveX, tự dò máy in PDF & khổ giấy (A0–A4), giữ đối tượng + trạng thái Viewport + TabOrder | Có (`FIXLAYOUT`) |
| GIAO DIỆN | TGIRRPALETTE | Bật/tắt bảng công cụ Palette (AutoCAD, ZWCAD & GstarCAD) | Có (`TGIRRPALETTE`) |
| GIAO DIỆN | TGIRRSETTINGS | Bật/tắt nạp từng file AutoLISP (SBS, HBD, DOITEXT, TGIRRBAR) để tránh xung đột | Có (`TGIRRSETTINGS`) |
| GIAO DIỆN | TGIRRBAR | Bật thanh công cụ icon native (toolbar ***TOOLBARS trong TGIRR_CAD.mnu) | Có (`TGIRRBAR`, `TGIRRTB`) |
<!-- END GENERATED COMMAND TABLE -->

## Nguồn giao diện duy nhất (dành cho lập trình viên)

Tên nút, tooltip, nhóm, thứ tự mục menu và các dòng trong bảng trên **chỉ khai báo một lần**
trong [`src/catalog/tools.json`](../src/catalog/tools.json). Sửa file đó rồi chạy:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/gen-catalog.ps1   # sinh menu + ToolCatalog + bang lenh
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/port-zwcad.ps1     # dong bo ban port ZWCAD
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/port-gscad.ps1     # dong bo ban port GstarCAD
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/test-palette.ps1   # kiem tra lech + chay test
```

Dầu ra của `gen-catalog.ps1` (không sửa tay):

| File sinh ra | Dùng cho |
|---|---|
| `src/menu/TGIRR_CAD.mnu` (+ 2 bundle) | menu kéo xuống ZWCAD/GstarCAD |
| `src/shared/ToolCatalog.generated.cs` (+ 2 bản port, 1 bản link vào Ribbon) | palette, nút + tooltip Ribbon |
| bảng giữa 2 marker `GENERATED COMMAND TABLE` trong tài liệu này | tài liệu lệnh |

Mã nguồn palette thật nằm ở `src/shared/` (`PaletteCommands.cs`, `PaletteContent.cs`, `PaletteState.cs`);
`src/zwcad/` và `src/gscad/` là bản port tự động (thay namespace + tên host), nên **không sửa trực tiếp**
hai file `Palette*.cs` trong đó. `scripts/port-verify.ps1` và `tests/Palette.Regression` sẽ báo lỗi nếu
bản port hoặc menu/tài liệu bị lệch khỏi nguồn.

## Chi tiết lệnh VDNG (Rải dây nhỏ giọt trong Boundary)
- **Lệnh gọi**: `VDNG`.
- **Mục đích**: Rải các đường dây nhỏ giọt song song bên trong một hoặc nhiều Boundary kín (`LWPOLYLINE` hoặc `CIRCLE`), tất cả đặt trên Layer chuẩn `TG-DRIP` (màu 34, tự tạo nếu chưa có).
- **Tham số trong hộp thoại**:
  - **Khoảng lùi từ biên**: offset một đường bao phía trong (giữ lại trên bản vẽ để nối các đầu dây). Mặc định 0.1m.
  - **Khoảng cách giữa dây**: bước rải song song. Mặc định 0.33m.
  - **Đơn vị nhập**: tự động theo `INSUNITS` của bản vẽ hoặc chọn tay mm/cm/m.
- **Tùy chọn**:
  - **Chọn hướng dây trên bản vẽ (2 điểm)**: mặc định hướng dây lấy theo **trục dài của Boundary** (hàng dây thẳng chạy song song chiều dài ô); nếu tick chọn, sau khi bấm `RẢI DÂY` lệnh quay lại bản vẽ để chỉ 2 điểm xác định hướng rải (góc hiển thị trong hộp thoại khi mở lại). Hướng được **ghi nhớ giữa các lần chạy**; bấm nút **"XÓA HƯỚNG ĐÃ CHỌN"** để xóa hướng cũ khi sang ô/bồn khác có hướng khác (nút chỉ bật khi đang có hướng đã chọn).
  - **Offset từ cạnh chuẩn**: tick chọn rồi bấm `RẢI DÂY`, lệnh yêu cầu **pick 1 điểm trên cạnh của Boundary**:
    - Pick vào **cạnh thẳng** (kể cả cạnh nằm chéo/xiên): hướng dây lấy theo cạnh đó và các hàng dây **offset song song xuất phát từ chính cạnh chuẩn** với bước = khoảng cách dây, cắt gọn trong vùng lùi.
    - Pick vào **cung (cạnh cong)**: dây **bám cong song song theo cung** — mỗi hàng là một cung đồng tâm với cạnh chuẩn, cách nhau đúng khoảng cách dây, hai đầu được kéo dài cắt gọn vào biên vùng. Chế độ này tự tắt zigzag (dây cong vốn đã liên tục).
    - Nếu điểm pick không gần cạnh thẳng/cung nào — hoặc **bấm `Esc`/chuột phải để bỏ qua bước pick** — lệnh tự quay về hướng tự động (trục dài của Boundary) và báo trên command line, **không thoát lệnh**.
  - **Nối dây liên tục kiểu zigzag**: gom toàn bộ các đoạn dây của mỗi Boundary thành **1 Polyline duy nhất** đi kiểu "rắn bò" (hàng chẵn đi xuôi, hàng lẻ đi ngược, cuối hàng này nối thẳng sang đầu hàng kế) — đúng cách thả một cuộn dây thực tế, dễ đo tổng mét dây. Tắt thì mỗi hàng là các đoạn rời.
  - **Ghi chú thông số + tổng chiều dài dây**: mỗi vùng rải có **1 ghi chú TEXT nằm gọn bên trong bound** của vùng đó — canh giữa hàng dây dài nhất, xoay theo hướng dây, chiều cao chữ tự giới hạn theo khoảng cách dây để không tràn ra ngoài; nội dung ghi khoảng cách dây và chiều dài dây của vùng. Đồng thời in **tổng chiều dài toàn bộ** ra command line phục vụ bóc khối lượng.
- **Luôn rải hàng thẳng trong biên (mặc định)**: ô thẳng, ô chéo hay biên lượn sóng bất kỳ đều được rải bằng **các hàng dây THẲNG offset song song** (từ cạnh chuẩn do người dùng pick, hoặc theo hướng tự động = trục dài của Boundary), bước = khoảng cách dây, hai đầu cắt gọn trong vùng lùi. Lệnh **KHÔNG tự offset cả biên vào trong**. Chế độ **bám cong** kích hoạt khi người dùng chủ động **pick vào một cạnh cung** làm cạnh chuẩn, **hoặc TỰ ĐỘNG** với ô dải dài hẹp có biên cong (tỉ lệ dài/rộng ≥ 5): khi đó mỗi hàng là một cung đồng tâm song song cạnh dài nhất của biên, kéo dài cắt gọn vào biên vùng — dây lướt mượt theo độ cong của ô, không còn bị cắt chéo ở hai đầu ô hẹp. Số vùng bám cong được báo ở dòng tổng kết.
- **Hướng tự động = trục dài của Boundary**: hướng mặc định (không tick chọn hướng) được suy ra bằng **phân tích phương sai các điểm rời rạc hoá toàn biên** nên ô dài hẹp — kể cả khi biên vẽ bằng nhiều cạnh thẳng ngắn hoặc cung (ô cong, dải bám tuyến) — vẫn ra hàng dây thẳng chạy **song song chiều dài ô**, không bị nhặt theo một cạnh ngắn nào. Boundary không có cạnh thẳng (`CIRCLE`, bồn oval/bầu dục vẽ toàn cung hoặc bulge) cũng dùng chung cơ chế này: oval ra dây chạy dọc trục dài; hình tròn/gần tròn thì giữ hướng ngang như trước.
- **Xử lý thông minh**: Boundary hở ≥ 3 đỉnh được **tự đóng kín**; `CIRCLE` được tự quy về Polyline; biên có cung tròn (kể cả biên offset bo góc) được rời rạc hóa rồi rải bằng thuật toán scanline thuần túy (có 29 test hồi quy trong `tests/VDNG.Regression`).
- **Chẩn đoán**: nếu không tạo được dây nào, command line in cảnh báo kèm 3 nguyên nhân thường gặp (khoảng cách dây quá lớn so với bound, khoảng lùi quá lớn, sai đơn vị nhập).
- **Hoàn tác**: toàn bộ đối tượng tạo ra nằm trong 1 transaction → `UNDO` 1 bước.

## Chi tiết lệnh DOITEXT (Chuyển MText sang Text & Gom danh sách)

- **Lệnh gọi**: `DOITEXT`, `M2T` hoặc `MTEXT2TEXT`.
- **Mục đích**:
  1. Chuyển đổi các đối tượng `MTEXT` thành `TEXT` thông thường, bóc tách và làm sạch toàn bộ các mã định dạng nội bộ AutoCAD (`\f...;`, `\C...;`, `\H...;`, `\W...;`, `\p...;` paragraph, ngoặc `{...}`...), chuyển phân số/chỉ số `\S1^2;` về dạng `1/2`, bảo toàn ký hiệu Unicode/Symbol (`\U+xxxx`, `%%c`, `%%d`, `%%p`). Chỉ `\P` (chữ P hoa) mới được hiểu là xuống dòng — `\p` (chữ thường) là paragraph properties nên được bỏ, không sinh dòng rác.
  2. Hỗ trợ 2 chế độ linh hoạt:
     - **Gom danh sách (`List`)**: Quét chọn nhiều MText (hoặc cả Text), tự động sắp xếp theo thứ tự tọa độ từ trên xuống dưới (và từ trái sang phải), cho phép pick điểm chèn mới (hoặc bấm Enter để lấy điểm trên cùng làm gốc), nhập khoảng cách dòng (mặc định = 1.5 * chiều cao chữ). Tạo thành 1 cột danh sách các dòng Text thẳng hàng, đều đặn.
     - **Tại chỗ (`In-place`)**: Tách từng MText thành các dòng TEXT tại đúng vị trí, góc quay, layer, style, màu sắc (kể cả TrueColor), linetype, lineweight của MText gốc trên bản vẽ. Giữ đúng can le theo điểm bám dính của MText (mã 71: Top/Middle/Bottom × Left/Center/Right → TEXT 72/73 + điểm canh 11) nên chữ không bị xô lệch như khi đặt mặc định trái–baseline.
  3. Tùy chọn xóa hoặc giữ đối tượng MText gốc.
  4. Hỗ trợ `UNDO` 1 bước duy nhất.
  5. Tạo TEXT bằng `entmake` với thứ tự nhóm DXF chuẩn; nếu layer/text style của MText gốc không còn trong bản vẽ thì tự quay về layer hiện hành / text style hiện hành, và có đường dự phòng khi CAD từ chối nhóm can le. Số dòng tạo lỗi (nếu có) được báo ở dòng kết luận để kiểm tra.

## Chi tiết lệnh DOIMTEXT (Gộp nhiều Text thành 1 MText nhiều đoạn)

- **Lệnh gọi**: `DOIMTEXT`, `T2M` hoặc `TEXT2MTEXT`.
- **Mục đích**: Chiều ngược của `DOITEXT` — gộp các dòng `TEXT` đã chọn thành **một `MTEXT` nhiều đoạn** (mỗi TEXT là 1 đoạn, ngăn cách bằng `\P`) để có thể chèn thêm đoạn và `Enter` xuống dòng ngay trong cùng một đối tượng.
- **Cách chạy**:
  1. Chọn trước các `TEXT` cần gộp (hoặc chạy lệnh rồi quét chọn).
  2. Sắp xếp tự động từ trên xuống dưới, cùng hàng thì trái sang phải.
  3. Pick điểm chèn MTEXT — mặc định là **góc trên–trái của TEXT đầu tiên** (bấm `Enter` để nhận).
  4. Chọn xóa hoặc giữ các `TEXT` gốc.
- **Bảo toàn**: layer, text style, màu (kể cả TrueColor), linetype, lineweight, chiều cao chữ, góc xoay của TEXT đầu tiên; điểm bám dính của MTEXT là Top-Left.
- **Ký tự đặc biệt**: `\`, `{`, `}` trong nội dung TEXT được escape (`\\`, `\{`, `\}`) để MTEXT hiển thị nguyên văn.
- **Nội dung dài**: tự chia nội dung thành nhiều nhóm DXF 3 (250 ký tự) + nhóm 1, nên không bị giới hạn 255 ký tự.
- **Hoàn tác**: 1 bước `UNDO`.

## Chi tiết lệnh HBD (Vẽ đường bao cho Hatch cỏ)

- **Lệnh gọi**: `HBD`, `BH` hoặc `TGBOUND`.
- **Mục đích**: Tự động sinh đường bao Polyline khép kín cho các mảng Hatch cỏ (hoặc bất kỳ mảng Hatch nào), tự động gán vào Layer tiêu chuẩn `TG-BOUND` (màu 7, nét Continuous) để làm ranh giới rải dây nhỏ giọt (`VDNG`) hoặc bố trí béc tưới.
- **Đặc biệt (100% LWPOLYLINE)**: Tự động chuyển đổi toàn bộ các nét biên cong phức tạp kiểu `SPLINE` hoặc `REGION` thành `LWPOLYLINE` khép kín mượt mà, không bao giờ để lại nét Region hay Spline rác trên bản vẽ.
- **Cung tròn nằm liền trong Polyline (bulge)**: Với biên dạng Hatch cấu thành từ các đoạn `LINE`/`ARC`, lệnh **dựng trực tiếp một LWPOLYLINE khép kín kèm `bulge` cho từng cung tròn** — cung tròn nằm liền mạch trong polyline, **không còn tạo `LINE`/`ARC` rời rồi phải `JOIN`** (khắc phục tình trạng polyline không nối được với cung, nhất là trên AutoCAD khi lệnh `JOIN` không ghép cung vào polyline). Cung elip được rời rạc hóa, cung tròn được giữ chính xác bằng `bulge`.
- **Các chế độ chọn**:
  - **Chọn trước (PICKFIRST)**: Chọn trước các Hatch rồi gõ `HBD`, lệnh xử lý ngay lập tức.
  - **Quét chọn thông thường**: Quét chọn vùng, bộ lọc tự động nhận diện đúng các đối tượng HATCH.
  - **Tùy chọn `M` (Mẫu)**: Click 1 Hatch hoặc **quét chọn (window/crossing) nhiều Hatch mẫu** (dùng `ssget` nên quét chọn được nhiều đối tượng). Hatch phải trùng layer, tên pattern, màu và kiểu tô với ít nhất một mẫu. Với hatch có pattern, lệnh còn so sánh tỷ lệ và góc xoay.
  - **Xem trước trong `M`**: HBD tô sáng các Hatch khớp mẫu trong phạm vi quét. Bấm Hatch để bỏ hoặc chọn lại, Enter để tạo bound cho các Hatch đang giữ, Esc để hủy.
  - **Tùy chọn `V` (Vùng kín)**: Quét LINE, ARC, CIRCLE và LWPOLYLINE trên mặt phẳng song song XY (cung và polyline có pháp tuyến +Z). Các đoạn thẳng được chia ở giao điểm trước khi dò vòng. Với biên cong ghép từ nhiều nét, các cạnh phải gặp nhau tại đầu mút. Vòng trong đi cùng vùng ngoài để thể hiện lỗ. Viền xanh là vùng đang giữ, viền xám là vùng bỏ, dấu X đỏ đánh dấu đầu nét hở. Bấm viền để đổi lựa chọn. Enter xuất các viền đã giữ lên layer đích, Esc dọn hình xem trước. Chế độ này xuất từng vùng cùng các lỗ nhìn thấy trong bản xem trước.
  - **Tùy chọn `T` (Tất cả)**: Tự động tìm toàn bộ Hatch trong Model Space.
  - **Tùy chọn `J` (Hợp nhất)**: Bật/tắt chế độ tự động hợp nhất (UNION) các đường bao giáp nhau hoặc chồng lấn thành 1 đường bao lớn duy nhất, tự triệt tiêu các vách ngăn ranh giới ở giữa. **Mặc định TẮT** — mỗi Hatch giữ nguyên 100% đường bao gốc (không biến dạng, không mất nét); chỉ bật khi thực sự cần gộp ranh giáp. Ngoài ra các đường bao chỉ được "đóng kín" khi điểm đầu–cuối trùng nhau; đường hở được giữ nguyên thay vì nối tắt làm méo nét.
  - **Tùy chọn `D` (Đảo)**: Chuyển đổi giữa chế độ *Chỉ lấy đường bao ngoài* (tự động loại bỏ các lỗ khoét/đảo nhỏ bên trong nhưng bảo tồn 100% các thảm cỏ độc lập) hoặc *Lấy tất cả đường bao*.
  - **Tùy chọn `L` (Layer)**: Đổi layer đích theo ý muốn (mặc định: `TG-BOUND`).
- **Hoàn tác**: Hỗ trợ `UNDO` 1 bước duy nhất cho toàn bộ đối tượng vừa tạo.

## Chi tiết lệnh SP2PL (Chuyển Spline / Region sang Polyline)

- **Lệnh gọi**: `SP2PL`, `REG2PL` hoặc `C2PL`.
- **Mục đích**: Quét chọn bất kỳ đối tượng `SPLINE`, `REGION`, `ELLIPSE` có sẵn trên bản vẽ (hoặc do các lệnh cũ sinh ra), tự động rời rạc hóa và chuyển đổi thành `LWPOLYLINE` khép kín chuẩn trên đúng Layer và Màu sắc của đối tượng gốc.

## Chi tiết lệnh CVPL (Convert mọi loại đường sang Polyline)

- **Lệnh gọi**: `CVPL` hoặc `CVP` (convert + **xóa đối tượng nguồn**); `CVPLG` hoặc `CV2PL` (**giữ nguyên đối tượng nguồn**, chỉ tạo thêm polyline).
- **Mục đích**: Chuyển đổi hàng loạt các đối tượng dạng đường/cong sau thành `LWPOLYLINE`:
  - `LINE` → polyline 2 đỉnh.
  - `ARC` → polyline 1 đoạn **chính xác tuyệt đối** bằng bulge (không rời rạc hóa).
  - `CIRCLE` → polyline khép kín 4 đoạn bulge chính xác.
  - `ELLIPSE`, `SPLINE` → rời rạc hóa 128 điểm mẫu (hằng số `SampleCount` trong `PolylineGeometry.cs`), tự nhận khép kín nếu điểm đầu–cuối trùng.
  - `POLYLINE` kiểu cũ (2D/3D, entity `POLYLINE` + `VERTEX`) → dựng lại thành `LWPOLYLINE` giữ nguyên đỉnh + bulge + trạng thái khép kín + bề rộng nét (`ConstantWidth` của POLYLINE 2D). POLYLINE 3D chiếu về mặt phẳng Z của đỉnh đầu (LWPOLYLINE là 2D).
  - `REGION` → EXPLODE lấy đường biên (LINE/ARC/CIRCLE/ELLIPSE/SPLINE) rồi nối thành polyline kín bằng thuật toán join hai phía trong `PolylineGeometry.cs` (không dùng `HBD.lsp`).
- **Bảo toàn thuộc tính**: Layer, màu (ACI/ByLayer), kiểu nét (linetype), linetype scale, nét vẽ (lineweight), elevation của đối tượng nguồn và bề rộng nét (ConstantWidth) của POLYLINE cũ.
- **Chọn đối tượng**: hỗ trợ chọn trước (PICKFIRST) hoặc quét chọn; đối tượng đã là `LWPOLYLINE` được tự bỏ qua và đếm vào mục "bỏ qua".
- **Hoàn tác**: toàn bộ thao tác nằm trong 1 undo mark → `UNDO` 1 bước.
- **Khác biệt với SP2PL**: `SP2PL` chỉ nhận SPLINE/REGION/ELLIPSE và luôn giữ nguồn; `CVPL` nhận đủ LINE/ARC/CIRCLE/POLYLINE cũ và mặc định xóa nguồn cho gọn bản vẽ.

## Chi tiết lệnh JH (Gộp Hatch phân mảnh thành 1)

- **Lệnh gọi**: `JH`, `MH` hoặc `JOINHATCH`.
- **Mục đích**: Khi một thảm cỏ lớn bị chia cắt/phân mảnh thành nhiều Hatch con giáp ranh nhau:
  1. Quét chọn các Hatch cần gộp (hoặc chọn trước).
  2. Lisp tự động sinh boundary và dùng giải thuật **Region Union** để triệt tiêu toàn bộ các đường ranh giới tiếp giáp bên trong.
  3. Tạo 1 đối tượng **HATCH mới duy nhất** liền mạch bao trọn khu vực (giữ nguyên Pattern, Scale, Layer của mảng cỏ).
  4. Tạo 1 **đường bao Boundary Polyline chung duy nhất** đặt trên layer `TG-BOUND`.
  5. Xóa các Hatch con phân mảnh cũ, giúp bản vẽ gọn gàng, nhẹ và liền mạch.
- **Hoàn tác**: Hỗ trợ `UNDO` 1 bước duy nhất.

## Chi tiết lệnh TNET (Quản lý nét trong DWG)

- Gõ `TNET` để tìm kiểu nét, xem mẫu và các layer sử dụng. **Tra từ đối tượng** hiển thị nét gán trực tiếp hoặc nét theo layer. **Chọn đối tượng dùng trực tiếp** xét không gian Model hoặc Layout đang làm việc.
- **Thêm nét** và **Sửa / sao chép** mở trình sửa mẫu LIN. Có thể lưu phiên bản mới hoặc cập nhật cùng tên. Hộp thoại liệt kê các layer bị ảnh hưởng trước khi cập nhật. Chọn đúng file LIN nguồn nếu mẫu nằm ngoài thư viện mặc định.
- **Áp dụng khoảng cách đẹp** đo chữ theo Text Style hiện tại và căn khoảng hở cùng độ lệch đứng. Có thể xem trước và sửa lại thông số.
- **Gán cho layer** hoặc **Gán cho đối tượng** áp kiểu nét đang chọn. **Căn trên đối tượng** dùng nét hiệu lực của LINE hoặc LWPOLYLINE và tỷ lệ LTSCALE hiện tại để đề xuất số chu kỳ nguyên. Với polyline, mẫu chạy liên tục qua các đỉnh. Chọn Apply để nhận hoặc Huy để giữ nguyên.

## Chi tiết lệnh TGIRRBAR (Thanh công cụ icon native)

- **Lệnh gọi**: `TGIRRBAR` hoặc `TGIRRTB`.
- **Mục đích**: bật **thanh công cụ native của CAD** (không phải palette WPF) chứa toàn bộ lệnh dưới dạng nút icon — dock trái/phải/trên được, kéo thả tự do, đổi được icon nhỏ/lớn bằng chuột phải, vị trí được CAD tự nhớ trong workspace.
- **Cơ chế**: section `***TOOLBARS` trong [src/menu/TGIRR_CAD.mnu](../src/menu/TGIRR_CAD.mnu) — mỗi lệnh là một `_Button("Nhãn", "TAG.bmp", "TAG_L.bmp")`, tooltip lấy từ `***HELPSTRINGS` (dùng chung ID với menu kéo xuống).
- **Lệnh tự làm 3 việc**:
  1. Thêm thư mục chứa `.mnu` + icon BMP vào **Support File Search Path** (biến `ACAD`) nếu chưa có — nhờ vậy CAD tìm được ảnh nút.
  2. `MENULOAD` file `TGIRR_CAD.mnu` nếu menu group `TGIRR` chưa nạp (đã nạp thì bỏ qua, không nạp trùng).
  3. Bật thanh công cụ `TB_TGIRR` (`-TOOLBAR ... _Show`).
- **Tìm thư mục**: ưu tiên thư mục đã có trong Support Path; nếu không, dùng thư mục gốc mà loader đã lưu (`TGIRR:LISP-DIR`, `*TGIRR:G-ROOT*`, `*TGIRR:ZW-ROOT*`) và thư mục `\Lisp` của nó.
- **Icon**: sinh tự động bằng `scripts/gen-icons.ps1` → `src/menu/icons/<TAG>.bmp` (16×16) và `<TAG>_L.bmp` (32×32); nền tối, viền + chữ màu theo nhóm lệnh (Cyan/Green/Amber). Thêm/bớt lệnh chỉ cần sửa `tools.json` rồi chạy `gen-icons.ps1` + `gen-catalog.ps1`.
- **Nếu CAD không bật được toolbar** (một số bản chặn `-TOOLBAR`): lệnh in hướng dẫn gõ `TOOLBAR`, chọn thanh **TGIRR CAD** rồi bấm *Show*.

## Ghi chú về nền tảng
 
- **AutoCAD:** Toàn bộ công cụ hiển thị trên thanh Ribbon (tab **TGIRR CAD LISP**). Panel **GIAO DIỆN** có hai nút `TGIRRPALETTE` (mở bảng công cụ) và `TGIRRSETTINGS` (cài đặt nạp lệnh). Tab TGIRR **không tự bật** khi mở CAD (giữ tab đang dùng) — gõ `TGIRRRIBBON` để nhảy về tab.
- **ZWCAD & GstarCAD:** **KHÔNG DÙNG RIBBON** (do không hỗ trợ API Ribbon như AutoCAD). Thay vào đó, toàn bộ công cụ được hiển thị trên bảng công cụ neo **`TGIRRPALETTE`** (dockable WPF Palette — tự nhớ vị trí/kích thước/trạng thái neo giữa các phiên CAD, lưu ở `%APPDATA%\TGIRR\palette-state.txt`) và menu kéo xuống `TGIRR_CAD.mnu`. Palette **không tự mở** khi nạp LISP — gõ `TGIRRPALETTE` (hoặc bấm nút trên menu/thanh công cụ) khi cần.
- **SBS, HBD, JH, DOITEXT, DOIMTEXT, TGIRRBAR** được viết bằng AutoLISP; **CPLUS, VDNG, TNET, TL, TGL, CVPL, TGN** được viết bằng .NET.
- Các lệnh Lisp có thể nạp tự động qua loader tương ứng:
  - AutoCAD: `TGIRRLoader.lsp`
  - ZWCAD: `TGIRRLoaderZ.lsp` (gõ `TGIRRLOAD`)
  - GstarCAD: `TGIRRLoaderG.lsp` (gõ `TGIRRLOAD`)

Mỗi nút trên Ribbon / Palette đều có tooltip tiếng Việt chi tiết hướng dẫn cách sử dụng và cú pháp lệnh.

### Dim theo tuyến ống (`TDL`) và quản lý dim (`QLD`)

Gõ `TDL` (hoặc `TGIRRDIMROUTE`) rồi làm theo 4 bước:

1. **Chọn tuyến**: quét chọn các `LINE`, `ARC`, `LWPOLYLINE` của tuyến ống (nhiều đối tượng
   cũng được — tool tự nối theo điểm đầu/cuối gần nhau).
2. **Khoảng lệch dim**: nhập khoảng cách từ tuyến tới đường dim (mặc định 20, nhớ cho lần sau).
3. **Cung tròn**: `D` = dim dây cung, `B` = dim bán kính, `K` = bỏ qua cung.
4. **Phía đặt dim**: `T` trái / `P` phải theo hướng tuyến, hoặc `C` rồi click một điểm về phía
   muốn đặt — tool tự xác định phía từ điểm đó.

Kết quả: mỗi đoạn một dim thẳng hàng (cung tròn: dây cung hoặc bán kính), đặt trên layer
**`TG-DIM`** (màu 3). Dim do tool tạo có **XData `TGIRR_DIM`** ghi handle tuyến, nên chạy `TDL`
lần nữa cho cùng tuyến sẽ **thay dim cũ** thay vì nhân bản. Cài đặt lưu ở
`%APPDATA%\TGIRR\dim-route.txt`. `TDL` cũng nhận **tập chọn trước** (chọn tuyến rồi gõ `TDL`).

**`QLD` — quản lý dim của TGIRR** (chỉ đụng dim do TDL tạo, nhận diện bằng XData `TGIRR_DIM`):

- Mở bảng: tổng số dim, số tuyến, tổng số đo; liệt kê từng tuyến (handle) kèm số dim và đánh
  dấu `[tuyến đã bị xoá]` nếu tuyến nguồn không còn.
- `[L]iệt kê` · `[C]họn hết` · `[A]n-hiện layer TG-DIM` · `[R]e-dim tuyến` (chạy lại TDL cho
  tuyến của dim được chọn) · `[X]oá dim của tuyến` · `[O] xoá dim mồ côi` · `[D] xoá tất cả`.
- `QLDX`: xoá toàn bộ dim của TGIRR (có xác nhận). `QLDH`: bật/tắt nhanh layer `TG-DIM`.

### Khung tên & in ấn (`KHO`, `TENBV`)

- **`KHO`** mặc định cho chọn một block khung hoặc đường bao kín trong tab hiện hành; lệnh lấy biên đối tượng để đặt vùng in **Window**, bật căn giữa và Fit theo khổ giấy hiện tại. Kiểm tra máy in, khổ giấy và Preview trước khi in. Khung phải nằm trong Model hoặc paper space đang làm việc; thoát viewport trước khi chọn khung trên Layout. Fit không bảo toàn tỷ lệ bản vẽ.
- Chọn **`Chen`** trong `KHO` để chèn khung bản vẽ **trống** `TGIRR_TB_A2.dwg` vào Layout hiện hành:
  chỉ gồm nét khung + hệ ô, không logo/chữ/attribute;
  đồng thời tự đặt **Page Setup**: đúng khổ giấy (A1/A2/A3/A4), vùng in = Layout, tỷ lệ 1:1 —
  Ctrl+P là ra đúng tờ giấy có khung.
- Khung trống không có attribute: **`TENBV`** mở hộp thoại nhập thông tin dự án/bản vẽ
  (dự án, địa điểm, chủ đầu tư, đơn vị tư vấn, TVGS, nhà thầu, hạng mục, tên bản vẽ, ký hiệu,
  loại bản vẽ, khổ giấy, tỷ lệ, ngày, người vẽ, kiểm tra, chủ trì, phiên bản, số tờ) rồi tự
  điền MText vào các ô theo **vị trí đã hiệu chỉnh**.
  - **Bản đồ ô chữ theo từng Layout** (`%APPDATA%\TGIRR\title-map.txt`, format `v2`): mỗi
    Layout có bản đồ riêng nên hiệu chỉnh Layout B **không** ghi đè Layout A. Mỗi bản đồ neo
    vào **vùng khung tên** của chính khung INSERT trong Layout đó (không phải cả tờ giấy),
    kèm scale thực của khung — nên dời/di chuyển khung rồi điền lại vẫn đúng ô.
  - **Hiệu chỉnh (`TENBVCAL` hoặc nút "Hiệu chỉnh vị trí")** — chạy **một lần cho mỗi Layout**:
    1. Chọn khung tên `TGIRR_TB*` trong Layout (chỉ 1 khung thì tự chọn; nhiều khung thì gõ số).
    2. Click **2 góc đối diện của VÙNG KHUNG TÊN** (ô khung tên ở góc phải dưới, **không phải**
       mép cả tờ giấy) — vùng chọn được vẽ khung đỏ để kiểm tra.
    3. Click lần lượt vị trí đặt chữ của từng ô — `Enter` bỏ qua ô, `Esc` dừng sớm (giữ các ô đã click).
       Chiều cao chữ lấy theo scale thực của khung, nên chữ đúng cỡ ở mọi khổ giấy.
  - **Khi điền**, vị trí từng ô được tìm theo thứ tự: bản đồ đúng Layout → bản đồ của **cùng
    tên khung** ở Layout khác (template giống nhau dùng lại được) → dữ liệu `v1` cũ (dùng chung
    mọi Layout) → vị trí mặc định theo khung mẫu A2. Vì vậy Layout chưa hiệu chỉnh vẫn điền
    được, nhưng **nên `TENBVCAL` một lần cho từng Layout quan trọng** để chữ vào đúng ô.
  - File `title-map.txt` cũ (format `v1`) **vẫn đọc được**: tự nhận thành dữ liệu dự phòng
    dùng chung; lần lưu kế tiếp ghi sang `v2` và không mất dữ liệu đã hiệu chỉnh trước đây.
  - Chỉ chạy trong **Layout (paper space)**; đang ở Model sẽ báo chuyển sang tab Layout.
    Khung tên bị **xoay** thì `TGIRRTB` báo và không điền để tránh chữ lệch ô.
  - Hồ sơ dự án lưu ở `%APPDATA%\TGIRR\title-block.txt` và `%APPDATA%\TGIRR\projects\<tên dự án>.txt`;
    hộp thoại có **Nhập hồ sơ…/Xuất hồ sơ…** để dùng lại hoặc gửi đồng nghiệp.
  - Khổ giấy chọn trong hộp thoại được `KHO` dùng làm mặc định khi chèn khung.
- Đặt Page Setup của Layout đúng khổ giấy (1:1, đơn vị mm) trước khi in.

### Giao diện chỉ có icon

Mọi nút trên Ribbon, palette `TGIRRPALETTE` và thanh công cụ native `TGIRRBAR`
**chỉ hiển thị icon** (không có chữ trên nút). Hover vào nút sẽ hiện **tên lệnh** (ví dụ `HBD`)
và **cách dùng ngắn**. Icon được vẽ từ một nguồn duy nhất `src/shared/ToolIcons.cs`
(`scripts/gen-icons.ps1` rasterize ra BMP 16/32 cho toolbar native), nên mọi bề mặt luôn giống nhau.

### Bật/tắt nạp từng LISP — tránh xung đột

Khi bộ LISP khác trùng tên lệnh, dùng **`TGIRRSETTINGS`** (hoặc nút ⚙ trên palette) để bỏ nạp
**từng lệnh** AutoLISP của TGIRR:

- Nhóm theo file: `SBS.lsp` (SBS, SBSE, SCH), `HBD.lsp` (HBD, JH, SP2PL),
  `DOITEXT.lsp` (DOITEXT, DOIMTEXT), `KHO.lsp` (KHO, TENBV), `QLDIM.lsp` (QLD, QLDX, QLDH),
  `TGIRRBAR.lsp` (TGIRRBAR) — tổng 14 lệnh.
- Nhóm lệnh .NET: `TL`, `TGN`, `TNET`, `TGL`, `TGLADD`, `CPLUS`, `VDNG`, `CVPL`
  (kèm biệt danh `CVP`, `CVPLG`, `CV2PL`). Các lệnh này được đăng ký dưới **tên nội bộ**
  `TGIRR<CMD>` (ví dụ `TGIRRTL`), còn tên quen thuộc `TL` do shim LISP
  `src/lisp/TGIRRCOMMANDS.lsp` tạo lại — chỉ khi lệnh còn bật. Nhờ vậy tắt `TL` là LISP `TL`
  của anh nạp sau sẽ chạy được, không bị lệnh .NET chiếm tên.
- Tắt một lệnh: file vẫn nạp nhưng lệnh đó bị vô hiệu hoá; tắt hết lệnh của một file thì file
  không được nạp. Nút của lệnh đã tắt cũng tự ẩn khỏi Ribbon / palette.
- Hộp thoại **lưu ngay mỗi lần tick** (không cần bấm Lưu); đóng bằng X hay Esc đều không mất.
- Lưu tại `%APPDATA%\TGIRR\load-settings.txt` (`v1 disabled=ID,ID`).
- AutoCAD chỉ nạp `TGIRRLoader.lsp` khi khởi động; loader đọc file trên và bỏ qua lệnh đã tắt
  (ZWCAD/GstarCAD tương tự trong `TGIRRLOAD`).
- Không cần khởi động lại CAD: gõ `TGIRRRELOAD` (nạp lại theo cài đặt) và `TGIRRDROP`
  (gỡ ngay các lệnh vừa tắt khỏi phiên hiện tại để nhường tên cho LISP khác).
- Chẩn đoán: `TGIRRSTATUS` in ra thư mục LISP, số lệnh đang tắt và trạng thái `SBS`, `HBD`, `TL`.


### Quản lý layer bằng TGL

- Trong **Layer trong bản vẽ**, chọn layer và bấm **Lưu vào thư viện** để lưu tên, màu, kiểu nét và đường dẫn LIN.
- Trong **Thư viện của anh**, chọn mẫu rồi bấm **Tạo và dùng**. TGL nạp nét thiếu từ file LIN và chuyển layer thành hiện hành. Với layer trùng tên, bấm **Cập nhật theo mẫu** khi muốn áp màu và nét đã lưu.
- **Tạo cả bộ** tạo các layer còn thiếu từ bộ chuẩn và thư viện cá nhân. **TGLADD** tiếp tục hỗ trợ thêm mẫu bằng dòng lệnh.
