using System;
using System.Collections.Generic;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// MOT dong cua bang quan ly profile in = MOT layout cua ban ve hien hanh + cau hinh in (page setup)
 /// DOC TU CAD. Do PrintProfileCommands dien khi quet layout; bang chi hien thi nen day la POCO
 /// thuan (khong API CAD) — vay service so sanh duoc va test console kiem duoc.
 ///
 /// Dong nay phai nguyen van ca 3 host (namespace Tgirrr.CadLisp), nen o rieng file
 /// src\ribbon\PrintProfileRows.cs (nhom MappedFromRibbon) — khong dat o file RawFromShared.
 /// </summary>
 internal sealed class PrintLayoutRow {
  /// <summary>Ten layout (hien thi) — cot "Layout".</summary>
  internal string LayoutName = "";
  /// <summary>Thu tu tab cua layout; null khi khong doc duoc (host khong cho mo doi tuong Layout).</summary>
  internal int? TabOrder;
  /// <summary>Ten may in / cau hinh in hien hanh (PlotConfigurationName).</summary>
  internal string Device = "";
  /// <summary>Ten media (kho giay) hien hanh cua may in (CanonicalMediaName).</summary>
  internal string Media = "";
  /// <summary>Kieu vung in hien hanh (PlotType).</summary>
  internal PrintPlotType PlotType = PrintPlotType.Layout;
  /// <summary>Don vi giay in hien hanh.</summary>
  internal PrintPaperUnits PaperUnits = PrintPaperUnits.Millimet;
  /// <summary>true = layout dang dung ty le chuan.</summary>
  internal bool UseStandardScale = true;
  /// <summary>So chia ty le hien hanh (0.01 = 1:100); 0 = khong doc duoc / ty le tu chon.</summary>
  internal double StdScale;
  /// <summary>Goc xoay giay in hien hanh (0/90/180/270).</summary>
  internal int PlotRotationDeg;
  /// <summary>Kieu in theo mau hien hanh (.ctb/.stb), rong = khong co / khong doc duoc.</summary>
  internal string StyleSheet = "";
  internal bool PlotCentered = true;
  /// <summary>true = doc duoc doi tuong Layout va it nhat mot thuoc tinh page setup.</summary>
  internal bool HasSetup;
  /// <summary>Ly do KHONG doc duoc page setup (host tu choi / layout hong) — rong = doc binh thuong.</summary>
  internal string SetupError = "";
  /// <summary>Cac thuoc tinh doc loi (host khong cho doc) — hien de nguoi dung biet du lieu khong day du.</summary>
  internal readonly List<string> FailedFields = new List<string>();

  internal PrintLayoutRow() { }

  internal PrintLayoutRow(string layoutName) {
   LayoutName = layoutName ?? "";
  }

  /// <summary>Ty le hien hanh dang chuoi ("1:100", "1:1"); "?" khi khong doc duoc.</summary>
  internal string ScaleText() {
   if (StdScale > 0.0) return PrintProfileService.FormatRatio(StdScale);
   return UseStandardScale ? "?" : "tự chọn";
  }

  /// <summary>Kho giay hien thi: media chuan cua may in; rong thi ghi chu.</summary>
  internal string MediaText() {
   if (!PrintProfileService.IsBlank(Media)) return Media;
   return PrintProfileService.IsBlank(Device) ? "" : "(giữ khổ)";
  }

  /// <summary>Kieu in theo mau hien thi: "None" theo CAD la "khong in theo mau".</summary>
  internal string StyleText() {
   if (PrintProfileService.IsBlank(StyleSheet)) return "";
   if (string.Equals(StyleSheet.Trim(), "None", StringComparison.OrdinalIgnoreCase)) return "(không)";
   return StyleSheet.Trim();
  }

  /// <summary>Nhan trang thai cua dong cho bang: "Đã cài" / "Chưa cài" / "Không đọc được".</summary>
  internal string StatusText() {
   if (!PrintProfileService.IsBlank(SetupError)) return "Không đọc được";
   return HasSetup ? "Đã cài" : "Chưa cài";
  }

  /// <summary>Copy cau hinh hien hanh cua layout thanh profile in (Luu profile tu layout).</summary>
  internal PrintProfile ToProfile(string name) {
   var profile = new PrintProfile {
    Name = name ?? "",
    PlotConfigurationName = Device ?? "",
    CanonicalMediaName = Media ?? "",
    PlotType = PlotType,
    PaperUnits = PaperUnits,
    UseStandardScale = UseStandardScale,
    StdScaleRatio = StdScale > 0.0 ? PrintProfileService.FormatRatio(StdScale) : "1:1",
    PlotRotationDeg = PlotRotationDeg,
    StyleSheet = PrintProfileService.IsBlank(StyleSheet)
     || string.Equals(StyleSheet.Trim(), "None", StringComparison.OrdinalIgnoreCase) ? "" : StyleSheet.Trim(),
    PlotCentered = PlotCentered
   };
   return profile;
  }
 }

 /// <summary>
 /// THUAN (khong API CAD): so sanh / xep hang / gop loi cho bang quan ly profile in.
 /// Nam cung file voi PrintLayoutRow (cung nhom port MappedFromRibbon).
 /// </summary>
 internal static class PrintLayoutRows {
  /// <summary>
  /// So sanh 2 dong: theo TabOrder khi ca hai deu biet (dong khong biet xuong cuoi), roi theo
  /// ten kieu TU NHIEN (Layout2 &lt; Layout10), cuoi cung theo thu tu chuoi de xac dinh.
  /// </summary>
  internal static int Compare(PrintLayoutRow a, PrintLayoutRow b) {
   if (a == null && b == null) return 0;
   if (a == null) return -1;
   if (b == null) return 1;
   bool hasA = a.TabOrder.HasValue, hasB = b.TabOrder.HasValue;
   if (hasA && hasB) {
    int byTab = a.TabOrder.Value.CompareTo(b.TabOrder.Value);
    if (byTab != 0) return byTab;
   } else if (hasA != hasB) {
    return hasA ? -1 : 1;
   }
   int byName = CompareNatural(a.LayoutName, b.LayoutName);
   if (byName != 0) return byName;
   return string.Compare(a.LayoutName ?? "", b.LayoutName ?? "", StringComparison.Ordinal);
  }

  /// <summary>
  /// So sanh ten kieu "natural": cum chu so so sanh theo GIA TRI (Layout2 &lt; Layout10), cum chu
  /// so sanh khong phan biet hoa thuong; so co it so 0 dung truoc hon dung truoc (Layout2 &lt; Layout02).
  /// </summary>
  internal static int CompareNatural(string a, string b) {
   if (string.IsNullOrEmpty(a)) return string.IsNullOrEmpty(b) ? 0 : -1;
   if (string.IsNullOrEmpty(b)) return 1;
   int i = 0, j = 0;
   while (i < a.Length && j < b.Length) {
    if (char.IsDigit(a[i]) && char.IsDigit(b[j])) {
     int startI = i, startJ = j;
     while (i < a.Length - 1 && a[i] == '0' && char.IsDigit(a[i + 1])) i++;
     while (j < b.Length - 1 && b[j] == '0' && char.IsDigit(b[j + 1])) j++;
     int endI = i, endJ = j;
     while (endI < a.Length && char.IsDigit(a[endI])) endI++;
     while (endJ < b.Length && char.IsDigit(b[endJ])) endJ++;
     int lenI = endI - i, lenJ = endJ - j;
     if (lenI != lenJ) return lenI < lenJ ? -1 : 1;
     for (int k = 0; k < lenI; k++) {
      if (a[i + k] != b[j + k]) return a[i + k] < b[j + k] ? -1 : 1;
     }
     int zerosI = i - startI, zerosJ = j - startJ;
     if (zerosI != zerosJ) return zerosI < zerosJ ? -1 : 1;
     i = endI;
     j = endJ;
     continue;
    }
    char la = char.ToLowerInvariant(a[i]), lb = char.ToLowerInvariant(b[j]);
    if (la != lb) return la < lb ? -1 : 1;
    i++;
    j++;
   }
   return i < a.Length ? 1 : (j < b.Length ? -1 : 0);
  }

  /// <summary>Xep hang dong theo Compare (tra ve danh sach moi, khong sua dau vao).</summary>
  internal static List<PrintLayoutRow> Sort(IEnumerable<PrintLayoutRow> rows) {
   var list = new List<PrintLayoutRow>();
   if (rows != null) foreach (PrintLayoutRow row in rows) if (row != null) list.Add(row);
   list.Sort(Compare);
   return list;
  }

  /// <summary>Tim dong theo ten layout (khong phan biet hoa thuong), null khi khong co.</summary>
  internal static PrintLayoutRow Find(IEnumerable<PrintLayoutRow> rows, string layoutName) {
   if (rows == null || PrintProfileService.IsBlank(layoutName)) return null;
   string key = layoutName.Trim();
   foreach (PrintLayoutRow row in rows) {
    if (row == null || row.LayoutName == null) continue;
    if (string.Equals(row.LayoutName.Trim(), key, StringComparison.OrdinalIgnoreCase)) return row;
   }
   return null;
  }

  /// <summary>Danh sach ten layout cua cac dong (giu thu tu) — de dien combo chon layout.</summary>
  internal static List<string> Names(IEnumerable<PrintLayoutRow> rows) {
   var names = new List<string>();
   if (rows != null) {
    foreach (PrintLayoutRow row in rows) if (row != null) names.Add(PrintLayoutRowName(row));
   }
   return names;
  }

  /// <summary>
  /// "Khop" giua cau hinh hien hanh va profile: true khi cac truong profile MUON DOI deu da dung.
  /// Truong profile de trong = giu nguyen layout nen khong tinh la khong khop.
  /// </summary>
  internal static bool Matches(PrintLayoutRow row, PrintProfile profile) {
   if (row == null || profile == null) return false;
   if (!PrintProfileService.IsBlank(profile.PlotConfigurationName)
    && !Same(profile.PlotConfigurationName, row.Device)) return false;
   if (!PrintProfileService.IsBlank(profile.CanonicalMediaName)
    && !Same(profile.CanonicalMediaName, row.Media)) return false;
   if (!PrintProfileService.IsBlank(profile.StyleSheet) && !Same(profile.StyleSheet, row.StyleSheet)) return false;
   if (profile.PlotType != row.PlotType) return false;
   if (profile.PlotRotationDeg != row.PlotRotationDeg) return false;
   double scale;
   if (PrintProfileService.TryParseRatio(profile.StdScaleRatio, out scale)) {
    if (!(row.StdScale > 0.0) || Math.Abs(row.StdScale - scale) > 1e-6) return false;
   }
   return true;
  }

  /// <summary>
  /// Danh sach thay doi phong do khi ap profile cho layout (tieng Viet, moi muc mot dong) —
  /// de nguoi dung xem truoc truoc khi bam "Áp cho TẤT CẢ layout".
  /// </summary>
  internal static List<string> Changes(PrintLayoutRow row, PrintProfile profile) {
   var changes = new List<string>();
   if (row == null || profile == null) return changes;
   if (!PrintProfileService.IsBlank(profile.PlotConfigurationName)
    && !Same(profile.PlotConfigurationName, row.Device)) {
    changes.Add("Máy in: \"" + Show(row.Device) + "\" -> \"" + profile.PlotConfigurationName.Trim() + "\"");
   }
   if (!PrintProfileService.IsBlank(profile.CanonicalMediaName)
    && !Same(profile.CanonicalMediaName, row.Media)) {
    changes.Add("Khổ giấy: \"" + Show(row.Media) + "\" -> \"" + profile.CanonicalMediaName.Trim() + "\"");
   }
   if (profile.PlotType != row.PlotType) {
    changes.Add("Vùng in: " + PrintProfileService.PlotTypeLabel(row.PlotType)
     + " -> " + PrintProfileService.PlotTypeLabel(profile.PlotType));
   }
   double scale;
   if (PrintProfileService.TryParseRatio(profile.StdScaleRatio, out scale)
    && (!(row.StdScale > 0.0) || Math.Abs(row.StdScale - scale) > 1e-6)) {
    changes.Add("Tỷ lệ: " + row.ScaleText() + " -> " + PrintProfileService.FormatRatio(scale));
   }
   if (profile.PlotRotationDeg != row.PlotRotationDeg) {
    changes.Add("Xoay: " + row.PlotRotationDeg + "° -> " + profile.PlotRotationDeg + "°");
   }
   if (!PrintProfileService.IsBlank(profile.StyleSheet) && !Same(profile.StyleSheet, row.StyleSheet)) {
    changes.Add("Kiểu in theo màu: \"" + Show(row.StyleSheet) + "\" -> \"" + profile.StyleSheet.Trim() + "\"");
   }
   if (profile.PlotCentered != row.PlotCentered) {
    changes.Add("Canh giữa: " + (row.PlotCentered ? "có" : "không") + " -> " + (profile.PlotCentered ? "có" : "không"));
   }
   return changes;
  }

  /// <summary>true khi ap profile se thay doi it nhat mot thuoc tinh.</summary>
  internal static bool Differs(PrintLayoutRow row, PrintProfile profile) {
   return Changes(row, profile).Count > 0;
  }

  /// <summary>Tong ket mot lan ap: "Đã áp profile \"X\" cho n layout" (+ so layout loi).</summary>
  internal static string ApplySummary(string profileName, int applied, int failed) {
   string text = "Đã áp profile \"" + (profileName ?? "") + "\" cho "
    + applied.ToString(System.Globalization.CultureInfo.InvariantCulture) + " layout";
   if (failed > 0) {
    text += ", " + failed.ToString(System.Globalization.CultureInfo.InvariantCulture) + " layout lỗi";
   }
   return text + ".";
  }

  static string PrintLayoutRowName(PrintLayoutRow row) {
   return row.LayoutName ?? "";
  }

  static bool Same(string a, string b) {
   return string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
  }

  static string Show(string value) {
   return PrintProfileService.IsBlank(value) ? "(trống)" : value.Trim();
  }
 }
}
