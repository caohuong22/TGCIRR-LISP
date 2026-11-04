using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Kieu vung in cua page setup. Gia tri so trung DXF group 70 cua PlotSettings
 /// (1 = Layout, 2 = Extents, 3 = Display, 4 = View, 5 = Window) de command chi can ep kieu
 /// (PlotType)Value khi goi PlotSettingsValidator.SetPlotType.
 /// </summary>
 internal enum PrintPlotType {
  /// <summary>In ca to giay (acLayout) — che do KHO dung.</summary>
  Layout = 1,
  /// <summary>In theo pham vi ban ve (acExtents).</summary>
  Extents = 2,
  /// <summary>In theo cua so hien hanh (acDisplay).</summary>
  Display = 3,
  /// <summary>In theo cua so tu chon (acWindow) — can toa do WindowMin/WindowMax.</summary>
  Window = 5
 }

 /// <summary>Don vi giay in. Gia tri so trung PlotPaperUnit (0 = inch, 1 = mm).</summary>
 internal enum PrintPaperUnits {
  Inch = 0,
  Millimet = 1
 }

 /// <summary>
 /// MOT profile in: bo cau hinh page setup luu san de ap nhanh cho layout (thay cho PAGE SETUP
 /// tung layout mot). Moi profile = nhung thuoc tinh nguoi dung dung that, rut ra tu
 /// TGIRR:TB-PAGESETUP cua KHO.lsp: kho giay (mm), vung in = Layout, ty le 1:1, xoay 0,
 /// kieu in theo mau (CTB/STB), canh giua.
 /// THUAN — khong API CAD (service thuoc RawFromShared, port nguyen van sang 3 host).
 /// </summary>
 internal sealed class PrintProfile {
  /// <summary>Ten profile (duy nhat, khong phan biet hoa thuong).</summary>
  internal string Name = "";
  /// <summary>Ten may in / cau hinh in (PlotConfigurationName), VD "DWG To PDF.pc3".</summary>
  internal string PlotConfigurationName = "";
  /// <summary>Ten media chuan cua may in, VD "ISO_A2_(594.00_x_420.00_MM)".</summary>
  internal string CanonicalMediaName = "";
  /// <summary>Kho giay hien thi (A4/A3/A2/A1...) — chi de doc cho nguoi dung, khong dua vao CAD.</summary>
  internal string PaperSize = "";
  /// <summary>Kich thuoc kho giay (mm) — dung khi profile chua biet ten media: command chon media
  /// gan nhat voi W x H cua may in dang co (SetClosestMediaName). 0 = khong biet.</summary>
  internal double PaperWidthMm, PaperHeightMm;
  internal PrintPlotType PlotType = PrintPlotType.Layout;
  internal PrintPaperUnits PaperUnits = PrintPaperUnits.Millimet;
  /// <summary>true = ty le chuan (StdScale); false = ty le tu chon (CustomPrintScale).</summary>
  internal bool UseStandardScale = true;
  /// <summary>Ty le dang "1:100" (hoac "0.01"). Luon ghi lai o dang "1:n".</summary>
  internal string StdScaleRatio = "1:1";
  /// <summary>Goc xoay giay in: 0 / 90 / 180 / 270.</summary>
  internal int PlotRotationDeg;
  /// <summary>Kieu in theo mau: file .ctb / .stb; rong = giu nguyen kieu in cua layout.</summary>
  internal string StyleSheet = "";
  internal bool PlotCentered = true;
  /// <summary>Vung in khi PlotType = Window (diem thu 1).</summary>
  internal double WindowMinX, WindowMinY;
  /// <summary>Vung in khi PlotType = Window (diem thu 2).</summary>
  internal double WindowMaxX, WindowMaxY;

  internal PrintProfile() { }

  internal PrintProfile Clone() {
   var copy = new PrintProfile();
   copy.CopyFrom(this);
   return copy;
  }

  /// <summary>Chep gia tri tu profile khac (giu nguyen tham chieu doi tuong hien hanh).</summary>
  internal void CopyFrom(PrintProfile other) {
   if (other == null) return;
   Name = other.Name ?? "";
   PlotConfigurationName = other.PlotConfigurationName ?? "";
   CanonicalMediaName = other.CanonicalMediaName ?? "";
   PaperSize = other.PaperSize ?? "";
   PaperWidthMm = other.PaperWidthMm;
   PaperHeightMm = other.PaperHeightMm;
   PlotType = other.PlotType;
   PaperUnits = other.PaperUnits;
   UseStandardScale = other.UseStandardScale;
   StdScaleRatio = other.StdScaleRatio ?? "1:1";
   PlotRotationDeg = other.PlotRotationDeg;
   StyleSheet = other.StyleSheet ?? "";
   PlotCentered = other.PlotCentered;
   WindowMinX = other.WindowMinX;
   WindowMinY = other.WindowMinY;
   WindowMaxX = other.WindowMaxX;
   WindowMaxY = other.WindowMaxY;
  }
 }

 /// <summary>Mot loi cua profile. Field = truong loi (rong = loi chung); Message = chuoi tieng Viet.</summary>
 internal sealed class PrintProfileIssue {
  internal string Field = "";
  internal string Message = "";
  internal bool IsWarning;
  internal PrintProfileIssue(string field, string message, bool isWarning) {
   Field = field ?? "";
   Message = message ?? "";
   IsWarning = isWarning;
  }
 }

 /// <summary>
 /// THUAN (khong API CAD): parse/serialize/validate profile, tinh ti le in, sinh profile mau,
 /// tach loi ket qua ap profile va so sanh cau hinh layout hien hanh voi profile.
 ///
 /// Ranh gioi port: ham ap CAD (PlotSettingsValidator) thuoc nhom MappedFromShared nen nam o
 /// command (src\ribbon\PrintProfileCommands.cs); dong layout PrintLayoutRow + ham So sanh thuoc
 /// command nen nam o src\ribbon\PrintProfileRows.cs — moi file chi chua ham cua MOT nhom port
 /// (port-config.ps1 so sanh nguyen van, tranh mot file vua Raw vua Map).
 /// </summary>
 internal static class PrintProfileService {
  /// <summary>Dinh dang file luu profiles.</summary>
  internal const string StoreVersion = "v1";
  /// <summary>Ten file luu profiles trong %APPDATA%\TGIRR (dong dang key=value, giong TitleBlockData).</summary>
  internal const string StoreFileName = "print-profiles.txt";
  /// <summary>Khoa mo dau MOT profile: profile=&lt;ten&gt;, cac dong key=value theo sau.</summary>
  internal const string ProfileKey = "profile";
  /// <summary>So profile toi da — bang chi de dung lai cau hinh dung chung, khong phai kho lon.</summary>
  internal const int MaxProfiles = 200;
  /// <summary>Do dai toi da cua ten profile.</summary>
  internal const int MaxNameLength = 80;

  /// <summary>Duong dan mac dinh: %APPDATA%\TGIRR\print-profiles.txt.</summary>
  internal static string DefaultStorePath() {
   return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "TGIRR", StoreFileName);
  }

  // ---------------------------------------------------------------- ti le in

  /// <summary>
  /// Mau ty le chuan cua CAD (StdScaleType): 16 = 1:1, 17 = 1:2, 18 = 1:4, 19 = 1:8, 20 = 1:10,
  /// 21 = 1:16, 22 = 1:20, 23 = 1:30, 24 = 1:40 — lay dung danh sach LISP KHO dung.
  /// </summary>
  internal static readonly int[] StandardScaleTypes = new[] { 16, 17, 18, 19, 20, 21, 22, 23, 24 };
  /// <summary>Mau so tuong ung cua StandardScaleTypes.</summary>
  internal static readonly int[] StandardScaleDenominators = new[] { 1, 2, 4, 8, 10, 16, 20, 30, 40 };

  /// <summary>
  /// Doc ty le in thanh so CHIA (plot scale). Nhan: "1:100" (giay:tren-ban-ve), "1=100",
  /// "1/100", "2:1", "0.01". So chia = tu / mau: "1:100" = 0.01, "2:1" = 2.
  /// Tra ve false khi rong/khong doc duoc/so am hoac bang 0 — nguoi goi bao loi validate.
  /// </summary>
  internal static bool TryParseRatio(string text, out double scale) {
   scale = 0.0;
   if (string.IsNullOrEmpty(text)) return false;
   string s = text.Trim().Replace(',', '.');
   if (s.Length == 0) return false;
   double numerator, denominator;
   int sep = s.IndexOfAny(new[] { ':', '=', '/' });
   if (sep < 0) {
    // Mot so duy nhat = ti le da tinh san (VD 0.01, 0.5, 2).
    if (!TryNumber(s, out numerator)) return false;
    denominator = 1.0;
   } else {
    if (s.IndexOfAny(new[] { ':', '=', '/' }, sep + 1) >= 0) return false; // nhieu dau phan cach
    if (!TryNumber(s.Substring(0, sep), out numerator)) return false;
    if (!TryNumber(s.Substring(sep + 1), out denominator)) return false;
   }
   if (numerator <= 0.0 || denominator <= 0.0) return false;
   double value = numerator / denominator;
   if (double.IsNaN(value) || double.IsInfinity(value)) return false;
   if (value < 1e-6 || value > 1e6) return false;
   scale = value;
   return true;
  }

  /// <summary>Rut gon ti le thanh chuoi "1:n" / "n:1" / "1:1" — nhan tu so chia (0.01 -> "1:100").</summary>
  internal static string FormatRatio(double scale) {
   if (!(scale > 0.0) || double.IsNaN(scale) || double.IsInfinity(scale)) return "1:1";
   if (scale >= 1.0) {
    string right = NumberText(scale);
    return right == "1" ? "1:1" : right + ":1";
   }
   return "1:" + NumberText(1.0 / scale);
  }

  /// <summary>Chuan hoa chuoi ty le: doc duoc thi tra ve dang "1:n", khong thi tra lai chuoi goc (validate se bao loi).</summary>
  internal static string NormalizeRatio(string text) {
   double scale;
   if (TryParseRatio(text, out scale)) return FormatRatio(scale);
   return text == null ? "" : text.Trim();
  }

  /// <summary>Ma ty le chuan (StdScaleType) tuong ung, -1 khi khong co trong mau.</summary>
  internal static int StdScaleTypeOf(double scale) {
   if (!(scale > 0.0)) return -1;
   for (int i = 0; i < StandardScaleDenominators.Length; i++) {
    if (Math.Abs(scale - 1.0 / StandardScaleDenominators[i]) < 1e-9) return StandardScaleTypes[i];
   }
   return -1;
  }

  // ---------------------------------------------------------------- validate

  /// <summary>
  /// Kiem tra profile. Loi (IsWarning = false) chan viec ap profile; canh bao thi van ap duoc.
  /// Cho phep thieu may in (profile chi giu kho giay/ty le — layout giu may in hien hanh).
  /// </summary>
  internal static List<PrintProfileIssue> Validate(PrintProfile profile) {
   var issues = new List<PrintProfileIssue>();
   if (profile == null) {
    issues.Add(new PrintProfileIssue("", "Chưa có profile nào để kiểm tra.", false));
    return issues;
   }
   string name = profile.Name == null ? "" : profile.Name.Trim();
   if (name.Length == 0) issues.Add(new PrintProfileIssue("Name", "Chưa đặt tên profile.", false));
   else if (name.Length > MaxNameLength) {
    issues.Add(new PrintProfileIssue("Name", "Tên profile dài quá " + MaxNameLength + " ký tự.", false));
   } else if (name.IndexOfAny(new[] { '\r', '\n', '=' }) >= 0) {
    issues.Add(new PrintProfileIssue("Name", "Tên profile không được chứa dấu '=' hay xuống dòng.", false));
   }

   if (profile.PlotConfigurationName != null && profile.PlotConfigurationName.IndexOfAny(new[] { '\r', '\n' }) >= 0) {
    issues.Add(new PrintProfileIssue("PlotConfigurationName", "Tên máy in không hợp lệ.", false));
   }
   bool hasDevice = !IsBlank(profile.PlotConfigurationName);
   bool hasMedia = !IsBlank(profile.CanonicalMediaName);
   if (hasMedia && !hasDevice) {
    issues.Add(new PrintProfileIssue("PlotConfigurationName",
     "Đã chọn khổ giấy nhưng chưa chọn máy in — CAD cần cả hai để đặt page setup.", false));
   }
   if (hasDevice) {
    // "None" = khong in ra may nao: kho giay do CAD tu chon, chi giu ty le/vung in.
    bool printable = !string.Equals(profile.PlotConfigurationName.Trim(), "None", StringComparison.OrdinalIgnoreCase);
    if (!hasMedia && printable && !(profile.PaperWidthMm > 0.0)) {
     issues.Add(new PrintProfileIssue("CanonicalMediaName",
      "Chưa chọn khổ giấy (media) — CAD sẽ giữ khổ giấy hiện hành của layout.", true));
    }
   }

   if (profile.PlotType != PrintPlotType.Layout && profile.PlotType != PrintPlotType.Extents
    && profile.PlotType != PrintPlotType.Display && profile.PlotType != PrintPlotType.Window) {
    issues.Add(new PrintProfileIssue("PlotType", "Kiểu vùng in không hợp lệ.", false));
   }
   if (profile.PlotType == PrintPlotType.Window && !HasWindowArea(profile)) {
    issues.Add(new PrintProfileIssue("WindowArea",
     "Kiểu in theo cửa sổ nhưng chưa có tọa độ vùng in (WindowMin/WindowMax).", false));
   }
   if (profile.PaperUnits != PrintPaperUnits.Millimet && profile.PaperUnits != PrintPaperUnits.Inch) {
    issues.Add(new PrintProfileIssue("PaperUnits", "Đơn vị giấy in không hợp lệ.", false));
   }
   if (profile.PlotRotationDeg != 0 && profile.PlotRotationDeg != 90
    && profile.PlotRotationDeg != 180 && profile.PlotRotationDeg != 270) {
    issues.Add(new PrintProfileIssue("PlotRotation", "Góc xoay chỉ nhận 0 / 90 / 180 / 270 độ.", false));
   }
   double scale;
   if (!TryParseRatio(profile.StdScaleRatio, out scale)) {
    issues.Add(new PrintProfileIssue("StdScaleRatio",
     "Tỷ lệ in không đọc được: gõ \"1:100\", \"1=100\" hoặc số chia \"0.01\".", false));
   } else if (profile.UseStandardScale && StdScaleTypeOf(scale) < 0) {
    issues.Add(new PrintProfileIssue("StdScaleRatio",
     "Tỷ lệ " + FormatRatio(scale) + " không nằm trong bảng tỷ lệ chuẩn của CAD — hãy chọn"
     + " 1:1, 1:2, 1:4, 1:8, 1:10, 1:16, 1:20, 1:30, 1:40 hoặc bỏ \"dùng tỷ lệ chuẩn\".", false));
   }
   if (!IsBlank(profile.StyleSheet)) {
    string sheet = profile.StyleSheet.Trim();
    string ext = Path.GetExtension(sheet) ?? "";
    if (!string.Equals(ext, ".ctb", StringComparison.OrdinalIgnoreCase)
     && !string.Equals(ext, ".stb", StringComparison.OrdinalIgnoreCase)) {
     issues.Add(new PrintProfileIssue("StyleSheet",
      "Kiểu in theo màu phải là file .ctb (màu phụ thuộc) hoặc .stb (màu độc lập).", false));
    }
   }
   if (IsBlank(profile.CanonicalMediaName) && IsBlank(profile.PlotConfigurationName)
    && !(profile.PaperWidthMm > 0.0)) {
    issues.Add(new PrintProfileIssue("", "Profile chưa có thông tin in nào (máy in / khổ giấy).", true));
   }
   return issues;
  }

  /// <summary>true khi khong con loi (canh bao khong tinh).</summary>
  internal static bool IsValid(PrintProfile profile) {
   foreach (PrintProfileIssue issue in Validate(profile)) if (!issue.IsWarning) return false;
   return true;
  }

  /// <summary>Loi dau tien (uu tien loi chan, sau do canh bao) — chuoi "" khi profile hop le hoan toan.</summary>
  internal static string FirstMessage(PrintProfile profile) {
   string warning = "";
   foreach (PrintProfileIssue issue in Validate(profile)) {
    if (!issue.IsWarning) return issue.Message;
    if (warning.Length == 0) warning = issue.Message;
   }
   return warning;
  }

  // ---------------------------------------------------------------- parse / serialize

  /// <summary>
  /// Doc noi dung file profiles. Bo qua dong hong (khong co "=", khoa la) va profile hong
  /// (khong co ten); file cu khong co dong "v1" van doc duoc. Loai trung ten (giu profile dau).
  /// </summary>
  internal static List<PrintProfile> Parse(string text) {
   var list = new List<PrintProfile>();
   if (string.IsNullOrEmpty(text)) return list;
   PrintProfile current = null;
   foreach (string raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')) {
    string line = (raw ?? "").Trim().TrimStart('\uFEFF');
    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
    if (string.Equals(line, StoreVersion, StringComparison.OrdinalIgnoreCase)) continue;
    int eq = line.IndexOf('=');
    if (eq <= 0) continue;
    string key = line.Substring(0, eq).Trim();
    string value = Unescape(line.Substring(eq + 1));
    if (string.Equals(key, ProfileKey, StringComparison.OrdinalIgnoreCase)) {
     current = new PrintProfile { Name = value.Trim() };
     if (current.Name.Length > 0 && Find(list, current.Name) == null) list.Add(current);
     else current = null;
     continue;
    }
    if (current == null) continue;
    ApplyKey(current, key, value);
   }
   return list;
  }

  /// <summary>Chuoi file luu: dong "v1", roi moi profile mot khoi "profile=&lt;ten&gt;" + cac dong key=value.</summary>
  internal static string Serialize(IEnumerable<PrintProfile> profiles) {
   var sb = new StringBuilder();
   sb.Append(StoreVersion).Append("\r\n");
   if (profiles == null) return sb.ToString();
   foreach (PrintProfile profile in profiles) {
    if (profile == null || IsBlank(profile.Name)) continue;
    sb.Append(ProfileKey).Append('=').Append(Escape(profile.Name.Trim())).Append("\r\n");
    sb.Append("device=").Append(Escape(profile.PlotConfigurationName)).Append("\r\n");
    sb.Append("media=").Append(Escape(profile.CanonicalMediaName)).Append("\r\n");
    sb.Append("paper=").Append(Escape(profile.PaperSize)).Append("\r\n");
    if (profile.PaperWidthMm > 0.0) {
     sb.Append("paperwidthmm=").Append(NumberText(profile.PaperWidthMm)).Append("\r\n");
     sb.Append("paperheightmm=").Append(NumberText(profile.PaperHeightMm)).Append("\r\n");
    }
    sb.Append("plottype=").Append(((int)profile.PlotType).ToString(CultureInfo.InvariantCulture)).Append("\r\n");
    sb.Append("units=").Append(((int)profile.PaperUnits).ToString(CultureInfo.InvariantCulture)).Append("\r\n");
    sb.Append("stdscale=").Append(profile.UseStandardScale ? "1" : "0").Append("\r\n");
    sb.Append("ratio=").Append(Escape(profile.StdScaleRatio)).Append("\r\n");
    sb.Append("rotation=").Append(profile.PlotRotationDeg.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
    sb.Append("stylesheet=").Append(Escape(profile.StyleSheet)).Append("\r\n");
    sb.Append("centered=").Append(profile.PlotCentered ? "1" : "0").Append("\r\n");
    if (profile.PlotType == PrintPlotType.Window) {
     sb.Append("window=").Append(JoinPoint(profile.WindowMinX, profile.WindowMinY))
      .Append(';').Append(JoinPoint(profile.WindowMaxX, profile.WindowMaxY)).Append("\r\n");
    }
   }
   return sb.ToString();
  }

  /// <summary>Doc file; khong co file / khong doc duoc -> danh sach rong (KHONG tu sinh profile mau).</summary>
  internal static List<PrintProfile> LoadFromFile(string path) {
   try {
    if (string.IsNullOrEmpty(path) || !File.Exists(path)) return new List<PrintProfile>();
    return Parse(File.ReadAllText(path, Encoding.UTF8));
   } catch { return new List<PrintProfile>(); }
  }

  /// <summary>Ghi file (UTF-8 khong BOM + CRLF, cung quy uoc TitleBlockData). Tu tao thu muc.</summary>
  internal static void SaveToFile(string path, IEnumerable<PrintProfile> profiles) {
   if (string.IsNullOrEmpty(path)) throw new ArgumentException("Đường dẫn lưu profile in rỗng.", "path");
   string dir = Path.GetDirectoryName(path);
   if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
   File.WriteAllText(path, Serialize(profiles), new UTF8Encoding(false));
  }

  // ---------------------------------------------------------------- quan ly danh sach

  /// <summary>Tim profile theo ten (khong phan biet hoa thuong / khoang trang dau-cuoi), null khi khong co.</summary>
  internal static PrintProfile Find(IEnumerable<PrintProfile> profiles, string name) {
   if (profiles == null || IsBlank(name)) return null;
   string key = name.Trim();
   foreach (PrintProfile profile in profiles) {
    if (profile == null || profile.Name == null) continue;
    if (string.Equals(profile.Name.Trim(), key, StringComparison.OrdinalIgnoreCase)) return profile;
   }
   return null;
  }

  /// <summary>Bo profile co ten trung (khong phan biet hoa thuong), giu ban dau.</summary>
  internal static List<PrintProfile> Distinct(IEnumerable<PrintProfile> profiles) {
   var result = new List<PrintProfile>();
   if (profiles == null) return result;
   foreach (PrintProfile profile in profiles) {
    if (profile == null || IsBlank(profile.Name)) continue;
    if (Find(result, profile.Name) != null) continue;
    result.Add(profile);
   }
   return result;
  }

  /// <summary>
  /// Them hoac cap nhat profile theo ten. Tra ve true khi la CAP NHAT (profile cu bi ghi de),
  /// false khi la thao tac THEM MOI.
  /// </summary>
  internal static bool Upsert(List<PrintProfile> profiles, PrintProfile profile) {
   if (profiles == null || profile == null || IsBlank(profile.Name)) return false;
   PrintProfile existing = Find(profiles, profile.Name);
   if (existing != null) {
    existing.CopyFrom(profile);
    return true;
   }
   PrintProfile copy = profile.Clone();
   copy.Name = copy.Name.Trim();
   profiles.Add(copy);
   return false;
  }

  /// <summary>Xoa profile theo ten; tra ve true khi da xoa.</summary>
  internal static bool Remove(List<PrintProfile> profiles, string name) {
   PrintProfile existing = Find(profiles, name);
   if (existing == null) return false;
   profiles.Remove(existing);
   return true;
  }

  /// <summary>Ten moi cho ban sao: "Ten" -> "Ten (2)" -> "Ten (3)"..., khong dung ten da co.</summary>
  internal static string UniqueName(IEnumerable<PrintProfile> profiles, string baseName) {
   string stem = IsBlank(baseName) ? "Profile in" : baseName.Trim();
   string candidate = stem;
   int index = 2;
   while (Find(profiles, candidate) != null) {
    candidate = stem + " (" + index.ToString(CultureInfo.InvariantCulture) + ")";
    index++;
    if (index > MaxProfiles + 2) break;
   }
   return candidate;
  }

  /// <summary>Khoi tao kho: chua co profile nao -> them bo profile mau (migration don gian cho nguoi dung moi).</summary>
  internal static List<PrintProfile> EnsureStore(List<PrintProfile> profiles, IEnumerable<PrintProfile> seeds) {
   List<PrintProfile> result = Distinct(profiles);
   if (result.Count > 0) return result;
   if (seeds != null) {
    foreach (PrintProfile seed in seeds) if (seed != null) Upsert(result, seed);
   }
   return result;
  }

  /// <summary>
  /// Bo profile mau (dung khi kho rong). Khong biet ten may in cua tung may nen de TRONG may in
  /// (layout giu may in hien hanh), chi dinh kho giay theo mm + vung in + ty le: nguoi dung mo
  /// bang, chon may in + kho giay cho tung profile roi Luu.
  /// </summary>
  internal static List<PrintProfile> Seeds() {
   var list = new List<PrintProfile>();
   list.Add(Seed("A1 - Đúng khung 1:1", "A1", 841.0, 594.0));
   list.Add(Seed("A2 - Đúng khung 1:1", "A2", 594.0, 420.0));
   list.Add(Seed("A3 - Đúng khung 1:1", "A3", 420.0, 297.0));
   list.Add(Seed("A4 - Đúng khung 1:1", "A4", 297.0, 210.0));
   PrintProfile fit = Seed("Vừa khổ giấy (Fit)", "", 0.0, 0.0);
   fit.PlotType = PrintPlotType.Extents;
   fit.UseStandardScale = false;
   list.Add(fit);
   return list;
  }

  static PrintProfile Seed(string name, string paper, double widthMm, double heightMm) {
   return new PrintProfile {
    Name = name,
    PaperSize = paper,
    // De trong media: command tu chon media gan nhat voi kich thuoc W x H cua may in.
    CanonicalMediaName = "",
    PaperWidthMm = widthMm,
    PaperHeightMm = heightMm,
    PlotType = PrintPlotType.Layout,
    PaperUnits = PrintPaperUnits.Millimet,
    UseStandardScale = true,
    StdScaleRatio = "1:1",
    PlotRotationDeg = 0,
    PlotCentered = true
   };
  }

  // ---------------------------------------------------------------- tien ich

  /// <summary>true khi chuoi rong/toan khoang trang.</summary>
  internal static bool IsBlank(string text) {
   return text == null || text.Trim().Length == 0;
  }

  /// <summary>Co toa do vung in hop le (Window) hay khong: 2 goc khac nhau va deu huu han.</summary>
  internal static bool HasWindowArea(PrintProfile profile) {
   if (profile == null) return false;
   double[] values = new[] { profile.WindowMinX, profile.WindowMinY, profile.WindowMaxX, profile.WindowMaxY };
   foreach (double value in values) {
    if (double.IsNaN(value) || double.IsInfinity(value)) return false;
   }
   return Math.Abs(profile.WindowMaxX - profile.WindowMinX) > 1e-9
    || Math.Abs(profile.WindowMaxY - profile.WindowMinY) > 1e-9;
  }

  /// <summary>Mot dong mo ta profile cho danh sach / dong lenh.</summary>
  internal static string Describe(PrintProfile profile) {
   if (profile == null) return "";
   string device = IsBlank(profile.PlotConfigurationName) ? "(giữ máy in layout)" : profile.PlotConfigurationName.Trim();
   string media;
   if (!IsBlank(profile.CanonicalMediaName)) media = profile.CanonicalMediaName.Trim();
   else if (profile.PaperWidthMm > 0.0) media = "khổ ~" + FormatMm(profile.PaperWidthMm) + "x" + FormatMm(profile.PaperHeightMm);
   else media = "(giữ khổ giấy)";
   return device + " | " + media + " | " + PlotTypeLabel(profile.PlotType)
    + " | " + (profile.UseStandardScale ? profile.StdScaleRatio : "tự chọn " + profile.StdScaleRatio)
    + " | xoay " + profile.PlotRotationDeg.ToString(CultureInfo.InvariantCulture) + "°";
  }

  /// <summary>Nhan tieng Viet cua kieu vung in.</summary>
  internal static string PlotTypeLabel(PrintPlotType type) {
   switch (type) {
    case PrintPlotType.Layout: return "Cả tờ giấy";
    case PrintPlotType.Extents: return "Phạm vi bản vẽ";
    case PrintPlotType.Display: return "Cửa sổ hiện hành";
    case PrintPlotType.Window: return "Cửa sổ chọn";
    default: return type.ToString();
   }
  }

  /// <summary>Nhan tieng Viet cua don vi giay in.</summary>
  internal static string UnitsLabel(PrintPaperUnits units) {
   return units == PrintPaperUnits.Inch ? "Inch" : "mm";
  }

  /// <summary>So mm gon: 841 -> "841", 420.5 -> "420.5".</summary>
  internal static string FormatMm(double value) {
   return value.ToString("0.##", CultureInfo.InvariantCulture);
  }

  /// <summary>Ten layout de hien thi: layout khong ten thi hien chu giai thay vi o trong.</summary>
  internal static string LayoutLabel(string layoutName) {
   return IsBlank(layoutName) ? "(layout không tên)" : layoutName;
  }

  static bool TryNumber(string text, out double value) {
   value = 0.0;
   if (text == null) return false;
   string s = text.Trim();
   if (s.Length == 0) return false;
   double parsed;
   if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)) {
    value = parsed;
    return true;
   }
   return false;
  }

  static string NumberText(double value) {
   string text = value.ToString("0.####", CultureInfo.InvariantCulture);
   return text.Length == 0 ? "0" : text;
  }

  static string JoinPoint(double x, double y) {
   return NumberText(x) + "," + NumberText(y);
  }

  static void ApplyKey(PrintProfile profile, string key, string value) {
   string v = value ?? "";
   switch (key.ToLowerInvariant()) {
    case "device":
    case "plotconfigurationname": profile.PlotConfigurationName = v.Trim(); break;
    case "media":
    case "canonicalmedianame": profile.CanonicalMediaName = v.Trim(); break;
    case "paper":
    case "papersize": profile.PaperSize = v.Trim(); break;
    case "paperwidthmm": profile.PaperWidthMm = ParseDouble(v, 0.0); break;
    case "paperheightmm": profile.PaperHeightMm = ParseDouble(v, 0.0); break;
    case "plottype": profile.PlotType = ParsePlotType(v); break;
    case "units":
    case "paperunits": profile.PaperUnits = ParseUnits(v); break;
    case "stdscale":
    case "usestandardscale": profile.UseStandardScale = ParseBool(v, true); break;
    case "ratio":
    case "stdscaleratio": profile.StdScaleRatio = NormalizeRatio(v); break;
    case "rotation":
    case "plotrotation": profile.PlotRotationDeg = ParseRotation(v); break;
    case "stylesheet":
    case "currentstylesheet": profile.StyleSheet = v.Trim(); break;
    case "centered":
    case "plotcentered": profile.PlotCentered = ParseBool(v, true); break;
    case "window":
    case "windowarea": ReadWindow(profile, v); break;
   }
  }

  static void ReadWindow(PrintProfile profile, string text) {
   if (IsBlank(text)) return;
   string[] parts = text.Split(';');
   if (parts.Length != 2) return;
   double minX, minY, maxX, maxY;
   if (!TryPoint(parts[0], out minX, out minY)) return;
   if (!TryPoint(parts[1], out maxX, out maxY)) return;
   profile.WindowMinX = minX;
   profile.WindowMinY = minY;
   profile.WindowMaxX = maxX;
   profile.WindowMaxY = maxY;
  }

  static bool TryPoint(string text, out double x, out double y) {
   x = 0.0;
   y = 0.0;
   if (IsBlank(text)) return false;
   string[] parts = text.Split(',');
   if (parts.Length != 2) return false;
   if (!TryNumber(parts[0], out x)) return false;
   return TryNumber(parts[1], out y);
  }

  static PrintPlotType ParsePlotType(string text) {
   int number;
   if (int.TryParse((text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) {
    if (number == 1) return PrintPlotType.Layout;
    if (number == 2) return PrintPlotType.Extents;
    if (number == 3) return PrintPlotType.Display;
    if (number == 5) return PrintPlotType.Window;
    return PrintPlotType.Layout;
   }
   switch ((text ?? "").Trim().ToLowerInvariant()) {
    case "extents": return PrintPlotType.Extents;
    case "display": return PrintPlotType.Display;
    case "window": return PrintPlotType.Window;
    default: return PrintPlotType.Layout;
   }
  }

  static PrintPaperUnits ParseUnits(string text) {
   int number;
   if (int.TryParse((text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) {
    return number == 0 ? PrintPaperUnits.Inch : PrintPaperUnits.Millimet;
   }
   string v = (text ?? "").Trim().ToLowerInvariant();
   return v == "inch" || v == "in" ? PrintPaperUnits.Inch : PrintPaperUnits.Millimet;
  }

  static int ParseRotation(string text) {
   double value = ParseDouble(text, 0.0);
   int deg = (int)Math.Round(value);
   int normalized = ((deg % 360) + 360) % 360;
   if (normalized == 90 || normalized == 180 || normalized == 270) return normalized;
   return 0;
  }

  static double ParseDouble(string text, double fallback) {
   double value;
   if (TryNumber(text, out value)) return value;
   return fallback;
  }

  static bool ParseBool(string text, bool fallback) {
   string v = (text ?? "").Trim().ToLowerInvariant();
   if (v.Length == 0) return fallback;
   if (v == "1" || v == "true" || v == "yes" || v == "y" || v == "co" || v == "có") return true;
   if (v == "0" || v == "false" || v == "no" || v == "n" || v == "khong" || v == "không") return false;
   return fallback;
  }

  /// <summary>Escape giong TitleBlockData: "\\" -> "\\\\", xuong dong -> "\n".</summary>
  static string Escape(string value) {
   if (value == null) return "";
   return value.Replace("\\", "\\\\").Replace("\r\n", "\\n").Replace("\n", "\\n").Replace("\r", "\\n");
  }

  static string Unescape(string value) {
   if (string.IsNullOrEmpty(value)) return "";
   var sb = new StringBuilder(value.Length);
   for (int i = 0; i < value.Length; i++) {
    char c = value[i];
    if (c == '\\' && i + 1 < value.Length) {
     char next = value[++i];
     if (next == 'n') sb.Append('\n');
     else sb.Append(next);
    } else sb.Append(c);
   }
   return sb.ToString();
  }
 }
}
