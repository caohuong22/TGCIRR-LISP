using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Tgirrr.CadLisp;

/// <summary>
/// Regression cho IN THEO LAYOUT (TGIRRIN): phan THUAN cua tinh nang —
///   1) doc/ghi ty le in ("1:100", "1=100", "0.01" -> so chia) + ma ty le chuan StdScaleType;
///   2) validate profile (ten, may in/media, ty le, xoay, kieu in CTB/STB, vung Window);
///   3) parse/serialize file %APPDATA%\TGIRR\print-profiles.txt (escape, dong hong, migration);
///   4) kho profile: Find/Distinct/Upsert/Remove/UniqueName/seed + roundtrip file that;
///   5) dong layout PrintLayoutRow: xep hang TabOrder -> ten tu nhien, so khop, liet ke thay doi;
///   6) luu profile tu layout (ToProfile).
/// KHONG cham API CAD (chi link src\shared\PrintProfileService.cs + src\ribbon\PrintProfileRows.cs).
/// </summary>
class PrintProfileTests {
 static int passed;
 static void Check(string name, bool ok) {
  if (!ok) throw new Exception("FAILED: " + name);
  Console.WriteLine("PASS: " + name);
  passed++;
 }
 static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-9; }

 static bool HasCode(List<PrintProfileIssue> issues, string field, bool warning) {
  foreach (PrintProfileIssue issue in issues) if (issue.Field == field && issue.IsWarning == warning) return true;
  return false;
 }

 /// <summary>Profile hop le toi thieu: co ten, khong truong nao sai.</summary>
 static PrintProfile Basic(string name) {
  return new PrintProfile { Name = name, PlotConfigurationName = "", CanonicalMediaName = "" };
 }

 static void Main() {
  Console.OutputEncoding = Encoding.UTF8;

  // ---------------------------------------------------------------- 1) ty le in
  double s;
  Check("ratio: \"1:100\" -> 0.01", PrintProfileService.TryParseRatio("1:100", out s) && Near(s, 0.01));
  Check("ratio: \"1=100\" -> 0.01", PrintProfileService.TryParseRatio("1=100", out s) && Near(s, 0.01));
  Check("ratio: \"1/100\" -> 0.01", PrintProfileService.TryParseRatio("1/100", out s) && Near(s, 0.01));
  Check("ratio: so da tinh \"0.01\" -> 0.01", PrintProfileService.TryParseRatio("0.01", out s) && Near(s, 0.01));
  Check("ratio: \"2:1\" (phong to) -> 2", PrintProfileService.TryParseRatio("2:1", out s) && Near(s, 2.0));
  Check("ratio: \"1:1\" -> 1", PrintProfileService.TryParseRatio("1:1", out s) && Near(s, 1.0));
  Check("ratio: khoang trang dau/cuoi", PrintProfileService.TryParseRatio("  1:200 ", out s) && Near(s, 0.005));
  Check("ratio: dau phay thap phan (kieu Viet) \"1,5:1\" -> 1.5",
   PrintProfileService.TryParseRatio("1,5:1", out s) && Near(s, 1.5));
  Check("ratio: rong -> false", !PrintProfileService.TryParseRatio("", out s));
  Check("ratio: null -> false", !PrintProfileService.TryParseRatio(null, out s));
  Check("ratio: chu -> false", !PrintProfileService.TryParseRatio("abc", out s));
  Check("ratio: \"1:0\" -> false (chia 0)", !PrintProfileService.TryParseRatio("1:0", out s));
  Check("ratio: \"0:1\" -> false (so chia 0)", !PrintProfileService.TryParseRatio("0:1", out s));
  Check("ratio: \"-1:100\" -> false (am)", !PrintProfileService.TryParseRatio("-1:100", out s));
  Check("ratio: \"1:100:2\" -> false (nhieu dau phan cach)", !PrintProfileService.TryParseRatio("1:100:2", out s));
  Check("ratio: \"1:\" -> false (thieu mau)", !PrintProfileService.TryParseRatio("1:", out s));
  Check("ratio: qua lon \"1:100000000\" -> false", !PrintProfileService.TryParseRatio("1:100000000", out s));

  Check("ratio format: 0.01 -> \"1:100\"", PrintProfileService.FormatRatio(0.01) == "1:100");
  Check("ratio format: 1 -> \"1:1\"", PrintProfileService.FormatRatio(1.0) == "1:1");
  Check("ratio format: 2 -> \"2:1\"", PrintProfileService.FormatRatio(2.0) == "2:1");
  Check("ratio format: 0.5 -> \"1:2\"", PrintProfileService.FormatRatio(0.5) == "1:2");
  Check("ratio format: 0.0025 -> \"1:400\"", PrintProfileService.FormatRatio(0.0025) == "1:400");
  Check("ratio format: 0 / am -> \"1:1\"",
   PrintProfileService.FormatRatio(0) == "1:1" && PrintProfileService.FormatRatio(-0.5) == "1:1");
  Check("ratio normalize: giu dang \"1:n\"", PrintProfileService.NormalizeRatio("1=100") == "1:100");
  Check("ratio normalize: chuoi hong giu nguyen", PrintProfileService.NormalizeRatio("  abc  ") == "abc");
  Check("ratio chuan: 1:1 -> ma 16", PrintProfileService.StdScaleTypeOf(1.0) == 16);
  Check("ratio chuan: 1:10 -> ma 20", PrintProfileService.StdScaleTypeOf(0.1) == 20);
  Check("ratio chuan: 1:40 -> ma 24", PrintProfileService.StdScaleTypeOf(0.025) == 24);
  Check("ratio chuan: 1:100 khong co trong bang -> -1", PrintProfileService.StdScaleTypeOf(0.01) == -1);
  Check("ratio chuan: danh sach ma/mau so cung do dai",
   PrintProfileService.StandardScaleTypes.Length == PrintProfileService.StandardScaleDenominators.Length);
  Check("ratio chuan: mau 1:1 = 1", PrintProfileService.StandardScaleDenominators[0] == 1
   && PrintProfileService.StandardScaleTypes[0] == 16);

  // ---------------------------------------------------------------- 2) validate
  var ok = new PrintProfile {
   Name = "A2 - 1:1",
   PlotConfigurationName = "DWG To PDF.pc3",
   CanonicalMediaName = "ISO_A2_(594.00_x_420.00_MM)",
   PaperSize = "A2",
   PlotType = PrintPlotType.Layout,
   StdScaleRatio = "1:1",
   StyleSheet = "monochrome.ctb"
  };
  Check("validate: profile du thong tin -> hop le", PrintProfileService.IsValid(ok));
  Check("validate: khong co loi nao", PrintProfileService.Validate(ok).Count == 0);
  Check("validate: FirstMessage rong khi hop le", PrintProfileService.FirstMessage(ok) == "");

  var noName = new PrintProfile { PlotConfigurationName = "DWG To PDF.pc3" };
  Check("validate: thieu ten -> loi Name", HasCode(PrintProfileService.Validate(noName), "Name", false));
  Check("validate: ten chi khoang trang -> loi", !PrintProfileService.IsValid(new PrintProfile { Name = "   " }));
  var longName = Basic(new string('x', PrintProfileService.MaxNameLength + 1));
  Check("validate: ten qua dai -> loi", !PrintProfileService.IsValid(longName));
  Check("validate: ten co dau '=' -> loi (hong file luu)", !PrintProfileService.IsValid(Basic("A=B")));
  Check("validate: ten co xuong dong -> loi", !PrintProfileService.IsValid(Basic("A\nB")));

  var mediaNoDevice = new PrintProfile { Name = "X", CanonicalMediaName = "ISO_A2" };
  Check("validate: co media nhung khong co may in -> loi", !PrintProfileService.IsValid(mediaNoDevice));
  var deviceNoMedia = new PrintProfile { Name = "X", PlotConfigurationName = "DWG To PDF.pc3" };
  Check("validate: co may in thieu media -> chi CANH BAO (van ap duoc)",
   PrintProfileService.IsValid(deviceNoMedia)
   && HasCode(PrintProfileService.Validate(deviceNoMedia), "CanonicalMediaName", true));
  var seedDevice = new PrintProfile { Name = "X", PlotConfigurationName = "None" };
  Check("validate: may in \"None\" thieu media -> khong canh bao",
   !HasCode(PrintProfileService.Validate(seedDevice), "CanonicalMediaName", true));

  var badScale = new PrintProfile { Name = "X", StdScaleRatio = "abc" };
  Check("validate: ty le hong -> loi", !PrintProfileService.IsValid(badScale));
  var badStd = new PrintProfile { Name = "X", UseStandardScale = true, StdScaleRatio = "1:100" };
  Check("validate: ty le ngoai bang chuan -> loi", !PrintProfileService.IsValid(badStd));
  var custom100 = new PrintProfile { Name = "X", UseStandardScale = false, StdScaleRatio = "1:100" };
  Check("validate: ty le tu chon 1:100 -> hop le", PrintProfileService.IsValid(custom100));

  var badRotation = new PrintProfile { Name = "X", PlotRotationDeg = 45 };
  Check("validate: xoay 45 do -> loi", !PrintProfileService.IsValid(badRotation));
  var windowNoArea = new PrintProfile { Name = "X", PlotType = PrintPlotType.Window };
  Check("validate: in theo cua so thieu toa do -> loi", !PrintProfileService.IsValid(windowNoArea));
  var windowArea = new PrintProfile {
   Name = "X", PlotType = PrintPlotType.Window,
   WindowMinX = 0, WindowMinY = 0, WindowMaxX = 100, WindowMaxY = 50
  };
  Check("validate: in theo cua so co toa do -> hop le", PrintProfileService.IsValid(windowArea));
  Check("validate HasWindowArea: 2 goc trung nhau -> false", !PrintProfileService.HasWindowArea(
   new PrintProfile { WindowMinX = 5, WindowMinY = 5, WindowMaxX = 5, WindowMaxY = 5 }));

  var badStyle = new PrintProfile { Name = "X", StyleSheet = "abc.dwg" };
  Check("validate: kieu in khong phai ctb/stb -> loi", !PrintProfileService.IsValid(badStyle));
  Check("validate: kieu in .STB (hoa) -> hop le",
   PrintProfileService.IsValid(new PrintProfile { Name = "X", StyleSheet = "MONO.STB" }));

  Check("validate: profile null -> loi", !PrintProfileService.IsValid(null));
  // FirstMessage: khi co ca loi chan va canh bao thi phai tra LOI CHAN (khong phai canh bao).
  var mixedCase = new PrintProfile { Name = "", PlotConfigurationName = "x.pc3", StdScaleRatio = "abc" };
  Check("validate: FirstMessage tra loi chan truoc canh bao",
   PrintProfileService.FirstMessage(mixedCase).Contains("Chưa đặt tên profile"));
  Check("validate: FirstMessage chi co canh bao khi khong co loi chan",
   PrintProfileService.FirstMessage(new PrintProfile { Name = "P", PlotConfigurationName = "x.pc3" })
    .Contains("khổ giấy"));

  // ---------------------------------------------------------------- 3) parse / serialize
  Check("serialize: dong dau la v1", PrintProfileService.Serialize(new List<PrintProfile>()).StartsWith("v1\r\n"));
  Check("serialize: null -> chi header", PrintProfileService.Serialize(null).Trim() == "v1");
  Check("serialize: ten rong bi bo", PrintProfileService.Serialize(new[] { new PrintProfile() }).Trim() == "v1");
  string text = PrintProfileService.Serialize(new[] { ok });
  Check("serialize: mo dau khoi bang profile=<ten>", text.Contains("\r\nprofile=A2 - 1:1\r\n"));
  Check("serialize: co dong device/media/plottype/ratio/rotation",
   text.Contains("device=DWG To PDF.pc3") && text.Contains("media=ISO_A2_(594.00_x_420.00_MM)")
   && text.Contains("plottype=1") && text.Contains("ratio=1:1") && text.Contains("rotation=0"));
  Check("serialize: luon dong dong CRLF", !text.Replace("\r\n", "").Contains("\n"));
  Check("serialize: plottype Window moi co dong window", !PrintProfileService.Serialize(new[] { ok }).Contains("window="));
  Check("serialize window: co toa do dang x,y;x,y",
   PrintProfileService.Serialize(new[] { windowArea }).Contains("window=0,0;100,50"));

  List<PrintProfile> back = PrintProfileService.Parse(text);
  Check("parse: doc lai dung 1 profile", back.Count == 1 && back[0].Name == "A2 - 1:1");
  Check("parse: giu may in + media", back[0].PlotConfigurationName == "DWG To PDF.pc3"
   && back[0].CanonicalMediaName == "ISO_A2_(594.00_x_420.00_MM)");
  Check("parse: giu ty le + kieu in", back[0].StdScaleRatio == "1:1" && back[0].StyleSheet == "monochrome.ctb");
  Check("parse: giu vung in + hinh thuc ty le",
   back[0].PlotType == PrintPlotType.Layout && back[0].UseStandardScale);
  Check("parse: khong BOM trong chuoi", PrintProfileService.Parse(text)[0].Name[0] != '\uFEFF');

  var round = new PrintProfile {
   Name = "Tên có dấu",
   PlotConfigurationName = "Máy in công ty.pc3",
   CanonicalMediaName = "ISO_A1_(841.00_x_594.00_MM)",
   PaperSize = "A1",
   PaperWidthMm = 841.0,
   PaperHeightMm = 594.0,
   PlotType = PrintPlotType.Window,
   PaperUnits = PrintPaperUnits.Inch,
   UseStandardScale = false,
   StdScaleRatio = "1:100",
   PlotRotationDeg = 270,
   StyleSheet = "MONO.STB",
   PlotCentered = false,
   WindowMinX = -12.5, WindowMinY = 0.25, WindowMaxX = 800, WindowMaxY = 500.5
  };
  PrintProfile parsed = PrintProfileService.Parse(PrintProfileService.Serialize(new[] { round }))[0];
  Check("roundtrip: ten tieng Viet", parsed.Name == "Tên có dấu");
  Check("roundtrip: may in co dau", parsed.PlotConfigurationName == "Máy in công ty.pc3");
  Check("roundtrip: kho giay mm", Near(parsed.PaperWidthMm, 841.0) && Near(parsed.PaperHeightMm, 594.0));
  Check("roundtrip: vung Window + toa do am/thap phan", parsed.PlotType == PrintPlotType.Window
   && Near(parsed.WindowMinX, -12.5) && Near(parsed.WindowMinY, 0.25)
   && Near(parsed.WindowMaxX, 800) && Near(parsed.WindowMaxY, 500.5));
  Check("roundtrip: don vi inch", parsed.PaperUnits == PrintPaperUnits.Inch);
  Check("roundtrip: ty le tu chon + xoay 270",
   !parsed.UseStandardScale && parsed.StdScaleRatio == "1:100" && parsed.PlotRotationDeg == 270);
  Check("roundtrip: canh giua = false", !parsed.PlotCentered);
  Check("roundtrip: kieu in hoa (giu nguyen)", parsed.StyleSheet == "MONO.STB");
  Check("roundtrip: CopyFrom chep du moi truong",
   PrintProfileService.Describe(round) == PrintProfileService.Describe(round.Clone()));

  Check("parse: chuoi rong -> danh sach rong", PrintProfileService.Parse("").Count == 0);
  Check("parse: chi khoang trang -> danh sach rong", PrintProfileService.Parse("   \r\n\r\n").Count == 0);
  Check("parse: file hong (dong khong co '=') bi bo qua",
   PrintProfileService.Parse("v1\r\nrac\r\n=abc\r\nprofile=A\r\nratio=1:2").Count == 1);
  Check("parse: dong key truoc profile dau bi bo qua",
   PrintProfileService.Parse("v1\r\ndevice=X.pc3\r\nprofile=A\r\n").Count == 1
   && PrintProfileService.Parse("v1\r\ndevice=X.pc3\r\nprofile=A\r\n")[0].PlotConfigurationName == "");
  Check("parse: profile khong ten bi bo qua", PrintProfileService.Parse("v1\r\nprofile=\r\nratio=1:2").Count == 0);
  Check("parse: trung ten (hoa thuong) giu ban dau",
   PrintProfileService.Parse("v1\r\nprofile=A\r\nratio=1:2\r\nprofile=a\r\nratio=1:10").Count == 1
   && PrintProfileService.Parse("v1\r\nprofile=A\r\nratio=1:2\r\nprofile=a\r\nratio=1:10")[0].StdScaleRatio == "1:2");
  Check("parse: dong chu thich '#' va ';' bi bo qua",
   PrintProfileService.Parse("v1\r\n# ghi chu\r\n; ghi chu\r\nprofile=A\r\n").Count == 1);
  Check("parse: FILE CU khong co dong v1 van doc duoc",
   PrintProfileService.Parse("profile=A\r\nratio=1:50").Count == 1);
  Check("parse: khoa khong la bi bo qua",
   PrintProfileService.Parse("v1\r\nprofile=A\r\nbimat=1\r\nratio=1:4")[0].StdScaleRatio == "1:4");
  Check("parse: ten co '\\' van doc dung (escape)",
   PrintProfileService.Parse(PrintProfileService.Serialize(new[] { new PrintProfile { Name = "A\\B" } }))[0].Name == "A\\B");
  Check("parse: xuong dong trong ten duoc escape roi doc lai",
   PrintProfileService.Parse(PrintProfileService.Serialize(new[] { new PrintProfile { Name = "A\nB" } }))[0].Name == "A\nB");
  Check("parse: plottype so -> enum",
   PrintProfileService.Parse("v1\r\nprofile=A\r\nplottype=2")[0].PlotType == PrintPlotType.Extents);
  Check("parse: plottype chu -> enum",
   PrintProfileService.Parse("v1\r\nprofile=A\r\nplottype=Window")[0].PlotType == PrintPlotType.Window);
  Check("parse: plottype la -> Layout (an toan)",
   PrintProfileService.Parse("v1\r\nprofile=A\r\nplottype=99")[0].PlotType == PrintPlotType.Layout);
  Check("parse: units 0 -> inch",
   PrintProfileService.Parse("v1\r\nprofile=A\r\nunits=0")[0].PaperUnits == PrintPaperUnits.Inch);
  Check("parse: xoay la -> 0",
   PrintProfileService.Parse("v1\r\nprofile=A\r\nrotation=45")[0].PlotRotationDeg == 0);
  Check("parse: xoay 450 -> 90 (chuan hoa vong)",
   PrintProfileService.Parse("v1\r\nprofile=A\r\nrotation=450")[0].PlotRotationDeg == 90);
  Check("parse: ty le ghi kieu '=' duoc chuan hoa lai '1:n'",
   PrintProfileService.Parse("v1\r\nprofile=A\r\nratio=1=100")[0].StdScaleRatio == "1:100");
  Check("parse: stdscale=0 -> ty le tu chon",
   !PrintProfileService.Parse("v1\r\nprofile=A\r\nstdscale=0")[0].UseStandardScale);

  // ---------------------------------------------------------------- 4) kho profile
  var store = new List<PrintProfile>();
  Check("kho: Upsert lan dau = them moi", !PrintProfileService.Upsert(store, ok) && store.Count == 1);
  var updated = ok.Clone();
  updated.StdScaleRatio = "1:2";
  Check("kho: Upsert lan hai (cung ten) = cap nhat", PrintProfileService.Upsert(store, updated) && store.Count == 1);
  Check("kho: cap nhat ghi de gia tri", store[0].StdScaleRatio == "1:2");
  Check("kho: Upsert ten rong bi bo qua", !PrintProfileService.Upsert(store, new PrintProfile()));
  Check("kho: Find khong phan biet hoa thuong", PrintProfileService.Find(store, "a2 - 1:1") != null);
  Check("kho: Find ten null -> null", PrintProfileService.Find(store, null) == null);
  Check("kho: Find ten la -> null", PrintProfileService.Find(store, "khong co") == null);
  Check("kho: Distinct bo trung, giu ban dau",
   PrintProfileService.Distinct(new[] { Basic("A"), Basic("a"), Basic("B") }).Count == 2);
  Check("kho: Distinct bo ten rong", PrintProfileService.Distinct(new[] { new PrintProfile(), Basic("A") }).Count == 1);
  Check("kho: UniqueName -> \"A (2)\"",
   PrintProfileService.UniqueName(new[] { Basic("A") }, "A") == "A (2)");
  Check("kho: UniqueName -> \"A (3)\" khi da co (2)",
   PrintProfileService.UniqueName(new[] { Basic("A"), Basic("A (2)") }, "A") == "A (3)");
  Check("kho: UniqueName ten rong dung \"Profile in\"", PrintProfileService.UniqueName(store, "  ") == "Profile in");
  Check("kho: Remove co tra true", PrintProfileService.Remove(store, "A2 - 1:1") && store.Count == 0);
  Check("kho: Remove lan hai tra false", !PrintProfileService.Remove(store, "A2 - 1:1"));

  List<PrintProfile> seeds = PrintProfileService.Seeds();
  Check("seed: co it nhat 3 profile mau", seeds.Count >= 3);
  Check("seed: co profile A1/A2/A3 dung khung 1:1",
   PrintProfileService.Find(seeds, "A1 - Đúng khung 1:1") != null
   && PrintProfileService.Find(seeds, "A2 - Đúng khung 1:1") != null
   && PrintProfileService.Find(seeds, "A3 - Đúng khung 1:1") != null);
  Check("seed: co profile Fit khong ty le chuan",
   PrintProfileService.Find(seeds, "Vừa khổ giấy (Fit)") != null
   && !PrintProfileService.Find(seeds, "Vừa khổ giấy (Fit)").UseStandardScale);
  bool allSeedsValid = true;
  foreach (PrintProfile seed in seeds) {
   // Seed chua biet may in cua tung may nen de trong device — KHONG duoc co loi chan ap.
   if (!PrintProfileService.IsValid(seed)) allSeedsValid = false;
  }
  Check("seed: moi profile mau deu hop le (mo duoc de ap ngay)", allSeedsValid);
  Check("seed: kho A2 giu dung kich thuoc mm",
   PrintProfileService.Find(seeds, "A2 - Đúng khung 1:1").PaperWidthMm == 594.0);
  Check("seed: kho A1 giu dung kich thuoc mm",
   PrintProfileService.Find(seeds, "A1 - Đúng khung 1:1").PaperHeightMm == 594.0);

  Check("migration: kho rong -> nap bo mau",
   PrintProfileService.EnsureStore(new List<PrintProfile>(), seeds).Count == seeds.Count);
  var existingStore = new List<PrintProfile> { Basic("Cua toi") };
  Check("migration: kho da co profile -> KHONG nap bo mau",
   PrintProfileService.EnsureStore(existingStore, seeds).Count == 1);
  Check("migration: danh sach null cung nap bo mau",
   PrintProfileService.EnsureStore(null, seeds).Count == seeds.Count);

  // ---------- roundtrip file thuc su
  string dir = Path.Combine(Path.GetTempPath(), "TGIRR_PRINTIN_" + Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  try {
   // KHONG dat ten thu muc "con": la ten thiet bi cua MS-DOS nen Path.GetDirectoryName tren .NET
   // Framework tra ve "C:\" -> file ghi nham noi. Dung ten thuong.
   string path = Path.Combine(dir, "thu-muc-moi", "print-profiles.txt");
   PrintProfileService.SaveToFile(path, seeds);
   Check("file: tu tao thu muc", File.Exists(path));
   byte[] bytes = File.ReadAllBytes(path);
   Check("file: UTF-8 KHONG BOM (giu quy uoc TitleBlockData)",
    !(bytes.Length > 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF));
   Check("file: co dong dong CRLF", File.ReadAllText(path).Contains("\r\n"));
   List<PrintProfile> loaded = PrintProfileService.LoadFromFile(path);
   Check("file: doc lai du so profile", loaded.Count == seeds.Count);
   Check("file: giu ten co dau", loaded[0].Name == seeds[0].Name);
   Check("file: giu kich thuoc mm", Near(loaded[1].PaperWidthMm, 594.0));
   Check("file: file khong ton tai -> danh sach rong",
    PrintProfileService.LoadFromFile(Path.Combine(dir, "khong-co.txt")).Count == 0);
   Check("file: duong dan rong -> danh sach rong", PrintProfileService.LoadFromFile("").Count == 0);
   File.WriteAllText(path, "day khong phai file profile", new UTF8Encoding(false));
   Check("file: noi dung hong -> danh sach rong (khong nem loi)",
    PrintProfileService.LoadFromFile(path).Count == 0);
   try {
    PrintProfileService.SaveToFile("", seeds);
    Check("file: duong dan rong khi luu phai nem loi", false);
   } catch (ArgumentException) {
    Check("file: duong dan rong khi luu phai nem loi", true);
   }
  } finally {
   try { Directory.Delete(dir, true); } catch (Exception) { }
  }
  string defaultPath = PrintProfileService.DefaultStorePath();
  Check("file: mac dinh nam trong %APPDATA%\\TGIRR",
   defaultPath.EndsWith(Path.Combine("TGIRR", PrintProfileService.StoreFileName))
   && defaultPath.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)));

  // ---------------------------------------------------------------- 5) dong layout
  var l1 = new PrintLayoutRow("Layout1") {
   TabOrder = 1, Device = "DWG To PDF.pc3", Media = "ISO_A2", PlotType = PrintPlotType.Layout,
   StdScale = 1.0, PlotRotationDeg = 0, StyleSheet = "mono.ctb", HasSetup = true
  };
  var l10 = new PrintLayoutRow("Layout10") { TabOrder = 10, HasSetup = true, StdScale = 0.01 };
  var l2 = new PrintLayoutRow("Layout2") { TabOrder = 2, HasSetup = true };
  Check("rows natural: Layout2 < Layout10", PrintLayoutRows.CompareNatural("Layout2", "Layout10") < 0);
  Check("rows natural: khong phan biet hoa thuong", PrintLayoutRows.CompareNatural("layout2", "LAYOUT10") < 0);
  Check("rows natural: chuoi rong dung truoc", PrintLayoutRows.CompareNatural("", "Layout1") < 0);
  Check("rows natural: null == null", PrintLayoutRows.CompareNatural(null, null) == 0);

  List<PrintLayoutRow> sorted = PrintLayoutRows.Sort(new[] { l10, l1, l2 });
  Check("rows sort: theo TabOrder", sorted[0].LayoutName == "Layout1" && sorted[1].LayoutName == "Layout2"
   && sorted[2].LayoutName == "Layout10");
  var noTabA = new PrintLayoutRow("Zeta");
  var noTabB = new PrintLayoutRow("Alpha");
  var withTab = new PrintLayoutRow("Beta") { TabOrder = 1 };
  List<PrintLayoutRow> mixed = PrintLayoutRows.Sort(new[] { noTabA, noTabB, withTab });
  Check("rows sort: co TabOrder truoc, con lai theo ten tu nhien",
   mixed[0].LayoutName == "Beta" && mixed[1].LayoutName == "Alpha" && mixed[2].LayoutName == "Zeta");
  Check("rows sort: bo qua null", PrintLayoutRows.Sort(new PrintLayoutRow[] { null, l1 }).Count == 1);
  Check("rows find: khong phan biet hoa thuong", PrintLayoutRows.Find(sorted, "layout2") == l2);
  Check("rows find: ten la -> null", PrintLayoutRows.Find(sorted, "khong co") == null);
  Check("rows names: giu thu tu", PrintLayoutRows.Names(sorted).SequenceEqual(new[] { "Layout1", "Layout2", "Layout10" }));

  Check("rows hien thi: kho giay rong khi khong co may in -> rong", new PrintLayoutRow("L").MediaText() == "");
  Check("rows hien thi: co may in nhung thieu media -> \"(giữ khổ)\"",
   new PrintLayoutRow("L") { Device = "x.pc3" }.MediaText() == "(giữ khổ)");
  Check("rows hien thi: ty le khong doc duoc -> \"?\"",
   new PrintLayoutRow("L") { StdScale = 0, UseStandardScale = true }.ScaleText() == "?");
  Check("rows hien thi: ty le tu chon 0 -> \"tự chọn\"",
   new PrintLayoutRow("L") { StdScale = 0, UseStandardScale = false }.ScaleText() == "tự chọn");
  Check("rows hien thi: ty le 0.01 -> \"1:100\"",
   new PrintLayoutRow("L") { StdScale = 0.01 }.ScaleText() == "1:100");
  Check("rows hien thi: StyleSheet \"None\" -> \"(không)\"",
   new PrintLayoutRow("L") { StyleSheet = "None" }.StyleText() == "(không)");
  Check("rows hien thi: StatusText theo SetupError/HasSetup",
   new PrintLayoutRow("L") { SetupError = "loi" }.StatusText() == "Không đọc được"
   && new PrintLayoutRow("L") { HasSetup = true }.StatusText() == "Đã cài"
   && new PrintLayoutRow("L").StatusText() == "Chưa cài");
  Check("rows hien thi: layout khong ten co chu giai",
   PrintProfileService.LayoutLabel("") == "(layout không tên)");

  var target = new PrintProfile {
   Name = "P", PlotConfigurationName = "DWG To PDF.pc3", CanonicalMediaName = "ISO_A2",
   PlotType = PrintPlotType.Layout, StdScaleRatio = "1:1", PlotRotationDeg = 0, StyleSheet = "mono.ctb"
  };
  Check("so khop: layout dung y profile -> true", PrintLayoutRows.Matches(l1, target));
  Check("so khop: khac may in -> false",
   !PrintLayoutRows.Matches(new PrintLayoutRow("L") { Device = "khac.pc3", StdScale = 1 }, target));
  Check("so khop: profile de trong may in -> khong tinh la khac",
   PrintLayoutRows.Matches(l1, new PrintProfile { Name = "P", StdScaleRatio = "1:1" }));
  Check("so khop: khac ty le -> false",
   !PrintLayoutRows.Matches(new PrintLayoutRow("L") { Device = "DWG To PDF.pc3", Media = "ISO_A2", StdScale = 0.5 }, target));
  Check("so khop: khac vung in -> false",
   !PrintLayoutRows.Matches(new PrintLayoutRow("L") {
    Device = "DWG To PDF.pc3", Media = "ISO_A2", StdScale = 1, PlotType = PrintPlotType.Extents
   }, target));
  Check("so khop: khac kieu in mau -> false",
   !PrintLayoutRows.Matches(new PrintLayoutRow("L") {
    Device = "DWG To PDF.pc3", Media = "ISO_A2", StdScale = 1, StyleSheet = "khac.ctb"
   }, target));
  Check("so khop: dong null -> false", !PrintLayoutRows.Matches(null, target));
  Check("so khop: profile null -> false", !PrintLayoutRows.Matches(l1, null));

  Check("thay doi: layout dung roi -> rong", PrintLayoutRows.Changes(l1, target).Count == 0);
  Check("thay doi: layout khac -> co thay doi", PrintLayoutRows.Differs(l10, target));
  List<string> changes = PrintLayoutRows.Changes(new PrintLayoutRow("L") { Device = "a.pc3", StdScale = 0.01 }, target);
  Check("thay doi: co dong may in", changes.Any(c => c.StartsWith("Máy in:")));
  Check("thay doi: co dong kho giay", changes.Any(c => c.StartsWith("Khổ giấy:")));
  Check("thay doi: co dong ty le (1:100 -> 1:1)", changes.Any(c => c.StartsWith("Tỷ lệ:")));
  Check("thay doi: co dong vung in khi doi kieu",
   PrintLayoutRows.Changes(new PrintLayoutRow("L") { PlotType = PrintPlotType.Extents }, target)
    .Any(c => c.StartsWith("Vùng in:")));
  Check("thay doi: co dong xoay khi doi goc",
   PrintLayoutRows.Changes(new PrintLayoutRow("L") { PlotRotationDeg = 90 }, target)
    .Any(c => c.StartsWith("Xoay:")));
  Check("tong ket ap: neu so layout + so loi",
   PrintLayoutRows.ApplySummary("A2", 3, 1) == "Đã áp profile \"A2\" cho 3 layout, 1 layout lỗi.");
  Check("tong ket ap: khong loi thi gon",
   PrintLayoutRows.ApplySummary("A2", 2, 0) == "Đã áp profile \"A2\" cho 2 layout.");

  // ---------------------------------------------------------------- 6) luu profile tu layout
  PrintProfile fromRow = l1.ToProfile("Tu Layout1");
  Check("tu layout: giu ten + may in + media",
   fromRow.Name == "Tu Layout1" && fromRow.PlotConfigurationName == "DWG To PDF.pc3"
   && fromRow.CanonicalMediaName == "ISO_A2");
  Check("tu layout: ty le chuan 1:1 -> chuoi \"1:1\"", fromRow.StdScaleRatio == "1:1");
  Check("tu layout: kieu in giu nguyen", fromRow.StyleSheet == "mono.ctb");
  Check("tu layout: profile tao ra hop le de ap lai ngay", PrintProfileService.IsValid(fromRow));
  Check("tu layout: StyleSheet \"None\" -> de trong",
   new PrintLayoutRow("L") { StyleSheet = "None" }.ToProfile("P").StyleSheet == "");
  Check("tu layout: ty le khong doc duoc -> 1:1",
   new PrintLayoutRow("L") { StdScale = 0 }.ToProfile("P").StdScaleRatio == "1:1");
  Check("tu layout: ten null -> rong",
   new PrintLayoutRow("L").ToProfile(null).Name == "");

  Console.WriteLine();
  Console.WriteLine("PrintProfile.Regression: " + passed + " tests passed.");
 }
}
