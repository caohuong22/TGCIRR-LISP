using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Tgirrr.CadLisp;

/// <summary>
/// Regression cho ban do vi tri o chu khung ten (schema v2): parse/save, migration v1 -> v2,
/// fallback chain (layout -> cung block -> v1 -> mac dinh) va cac ham thuan lien quan toa do.
/// Hoan toan khong cham API CAD: chi link src/shared/TitleBlockData.cs.
/// </summary>
class Tests {
 static int passed;
 static void Check(string name, bool ok) { if (!ok) throw new Exception("FAILED: " + name); Console.WriteLine("PASS: " + name); passed++; }
 static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-6; }

 static void Main(string[] args) {
  // Chay kem tham so "index": bo test danh muc ban ve (IndexProgram.cs) — cung mot file exe.
  if (args != null && args.Length > 0 && string.Equals(args[0], "index", StringComparison.OrdinalIgnoreCase)) {
   IndexTests.Main();
   return;
  }
  string dir = Path.Combine(Path.GetTempPath(), "TGIRR_TBMAP_" + Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  try {
   // ---------- Default ----------
   var def = TitleBlockMap.Default();
   Check("map v2: seed mac dinh co entry global", def.Count >= 1 && def.Global() != null);
   Check("map v2: entry mac dinh la layout \"*\"", def.Global().LayoutName == TitleBlockEntry.GlobalLayout);
   Check("map v2: entry mac dinh chuan hoa theo VUNG khung ten 180x70",
    Near(def.Global().Region.MinX, 283.162) && Near(def.Global().Region.MinY, 0)
    && Near(def.Global().Region.MaxX, 463.162) && Near(def.Global().Region.MaxY, 70));
   Check("map v2: mac dinh co du 11 o (khong gom kho giay)", def.Global().Count >= 11 && def.Global().Get("TEN_BV") != null);
   Check("map v2: mac dinh u/v nam trong vung", def.Global().Items.Values.All(p => p.U > 0 && p.U < 1 && p.V > 0 && p.V < 1));
   Check("map v2: mac dinh co chieu cao default", Near(def.Global().Get("DU_AN").TextHeight, 4.2));
   Check("map v2: default khong co entry cua rieng layout nao",
    def.Entries.All(e => e.IsGlobal));

   // ---------- Roundtrip v2 ----------
   string path = Path.Combine(dir, "title-map.txt");
   var map = TitleBlockMap.Default();
   var region = new TitleBlockRegion(283.162, 0, 463.162, 70);
   TitleBlockEntry entry = map.EntryFor("Layout A", "TGIRR_TB_A2", region, 0.5, 2.0);
   entry.Set("DU_AN", 0.25, 0.75, 4.2, 150.0);
   entry.Set("TEN_BV", 0.5, 0.5, 3.6, 0.0);
   Check("map v2: tach rieng entry layout + entry global", map.Entries.Count == 2 && map.Find("Layout A", "TGIRR_TB_A2") != null);
   map.Save(path);
   string text = File.ReadAllText(path, Encoding.UTF8);
   Check("map v2: file bat dau bang header v2", text.StartsWith("v2" + Environment.NewLine));
   Check("map v2: header v2 duoc ghi lai (khong con v1 cu)", !text.Contains("v1"));
   Check("map v2: entry co anchor vung khung ten", text.Contains("|283.162,0,463.162,70|"));
   Check("map v2: file co dong ten roi (de nguoi dung doc)", text.Contains("minX,minY,maxX,maxY"));

   var back = TitleBlockMap.Load(path);
   TitleBlockEntry backEntry = back.Find("Layout A", "TGIRR_TB_A2");
   Check("map v2: roundtrip giu entry layout", backEntry != null);
   Check("map v2: roundtrip giu U/V", Near(backEntry.Get("DU_AN").U, 0.25) && Near(backEntry.Get("DU_AN").V, 0.75));
   Check("map v2: roundtrip giu chieu cao mm", Near(backEntry.Get("DU_AN").TextHeight, 4.2));
   Check("map v2: roundtrip giu be rong o", Near(backEntry.Get("DU_AN").CellWidth, 150));
   Check("map v2: roundtrip giu anchor vung khung ten",
    Near(backEntry.Region.MinX, 283.162) && Near(backEntry.Region.MaxY, 70));
   Check("map v2: roundtrip giu scale thuc", Near(backEntry.Scale, 0.5));
   Check("map v2: roundtrip giu unitHeight", Near(backEntry.UnitHeight, 2.0));
   Check("map v2: roundtrip giu entry global va o cua no", back.Global() != null);
   Check("map v2: giu ca o khong dat be rong (0)", Near(backEntry.Get("TEN_BV").CellWidth, 0));
   Check("map v2: giu ten layout co khoang trang", back.Find("Layout A", "TGIRR_TB_A2") != null);

   // ---------- Per-layout isolation (P3) ----------
   var layoutB = map.EntryFor("Layout B", "TGIRR_TB_A2", region, 0.4, 2.5);
   layoutB.Set("DU_AN", 0.1, 0.2, 3.0, 0.0);
   map.Save(path);
   var afterB = TitleBlockMap.Load(path);
   Check("map v2: hieu chinh layout B khong ghi de layout A",
    Near(afterB.Find("Layout A", "TGIRR_TB_A2").Get("DU_AN").U, 0.25)
    && Near(afterB.Find("Layout B", "TGIRR_TB_A2").Get("DU_AN").U, 0.1));
   Check("map v2: co 3 entry sau khi them layout B", afterB.Entries.Count == 3);

   // ---------- Ten layout/block co ky tu phan cach ----------
   var weird = TitleBlockMap.Default();
   var weirdEntry = weird.EntryFor("A|B,C", "TGIRR_TB_A2", region, 1.0, 1.0);
   weirdEntry.Set("TVGS", 0.33, 0.66, 3.1, 40.0);
   string weirdPath = Path.Combine(dir, "weird.txt");
   weird.Save(weirdPath);
   var weirdBack = TitleBlockMap.Load(weirdPath);
   Check("map v2: escape ky tu phan cach trong ten layout",
    weirdBack.Find("A|B,C", "TGIRR_TB_A2") != null && Near(weirdBack.Find("A|B,C", "TGIRR_TB_A2").Get("TVGS").U, 0.33));

   // ---------- Migration v1 (du lieu nguoi dung cu) ----------
   string v1Path = Path.Combine(dir, "legacy.txt");
   File.WriteAllLines(v1Path, new[] {
    "v1",
    "DU_AN=0.9000;4.2000;4.20",
    "TVGS=0.8000;0.5000;3.10",
    "TEN_BV=0.8700;0.1296;3.60"
   }, new UTF8Encoding(false));
   var legacy = TitleBlockMap.Load(v1Path);
   Check("migration v1: file v1 van doc duoc", legacy.Global() != null);
   Check("migration v1: v1 thanh entry global", legacy.Global().IsGlobal && legacy.Global().IsLegacy);
   Check("migration v1: giu vi tri U/V", Near(legacy.Global().Get("TVGS").U, 0.8) && Near(legacy.Global().Get("TVGS").V, 0.5));
   Check("migration v1: giu chieu cao", Near(legacy.Global().Get("TVGS").TextHeight, 3.1));
   Check("migration v1: entry v1 co anchor ca to giay 0..1",
    Near(legacy.Global().Region.MinX, 0) && Near(legacy.Global().Region.MaxX, 1));
   Check("migration v1: dat be rong o = 0", Near(legacy.Global().Get("TVGS").CellWidth, 0));

   string migratedPath = Path.Combine(dir, "migrated.txt");
   legacy.Save(migratedPath);
   Check("migration v1: Save luon ghi v2", File.ReadAllText(migratedPath).StartsWith("v2"));
   var migrated = TitleBlockMap.Load(migratedPath);
   Check("migration v1: du lieu cu khong mat sau khi luu lai",
    Near(migrated.Global().Get("TVGS").U, 0.8) && Near(migrated.Global().Get("TVGS").V, 0.5));
   Check("migration v1: sau khi luu, entry * la v1 nen van IsLegacy", migrated.Global().IsLegacy);

   // ---------- Fallback chain ----------
   map.Save(path);
   var chain = TitleBlockMap.Load(path);
   string source;
   TitleBlockPlacement p;

   p = chain.Get("DU_AN", "Layout A", "TGIRR_TB_A2", out source);
   Check("fallback 1: trung layout -> dung entry layout", Near(p.U, 0.25) && Near(p.V, 0.75) && source == "layout");

   p = chain.Get("DU_AN", "Layout C", "TGIRR_TB_A2", out source);
   Check("fallback 2: layout khac nhung cung block -> dung duoc", Near(p.U, 0.25) || Near(p.U, 0.1));
   Check("fallback 2: bao dung nguon \"block\"", source == "block");

   p = chain.Get("DU_AN", "Layout C", "TGIRR_TB_A1", out source);
   Check("fallback 3: block khac + layout chua hieu chinh -> seed", source == "seed" || source == "default");
   Check("fallback 3: van co vi tri de dien", p != null && p.U > 0 && p.U < 1);

   var legacyOnly = TitleBlockMap.Load(v1Path);
   p = legacyOnly.Get("TVGS", "Layout X", "TGIRR_TB_A2", out source);
   Check("fallback 4: chi co du lieu v1 -> dung v1", Near(p.U, 0.8) && source == "v1");
   Check("fallback 4: du lieu v1 cu van tra ve dung vi tri TVGS", Near(p.V, 0.5));

   var empty = TitleBlockMap.Default();
   p = empty.Get("KY_HIEU", "Layout X", "TGIRR_TB_A0", out source);
   Check("fallback 5: chua hieu chinh -> dung seed theo mau A2", p != null && Near(p.V, 0.2844));
   Check("fallback 5: nguon la seed (khong phai layout)", source == "seed");
   Check("fallback 6: truong kho giay khong co vi tri", empty.Get("KHO_GIAY", "L", "B", out source) == null);

   // ---------- Cac ham tinh toa do thuan ----------
   var e2 = new TitleBlockEntry("L", "B", new TitleBlockRegion(283.162, 0, 463.162, 70), 0.5, 2.0);
   Check("toan hoc: UnitHeightFor = s_fill * UnitHeight (khong phai chia)", Near(e2.UnitHeightFor(0.5), 1.0));
   Check("toan hoc: UnitHeightFor dung scale hien tai (0.25) = 0.5", Near(e2.UnitHeightFor(0.25), 0.5));

   // ---------- Chieu cao chu: TextHeight(mm giay) * UnitHeightFor(s_fill) ----------
   // Calibrate luu: UnitHeight = 1/s_cal va TextHeight = field.Height * s_cal (don vi giay).
   // Luc dien: chieu cao block = TextHeight * UnitHeightFor(s_fill) = field.Height * s_fill.
   const double FieldHeight = 3.2;  // mm giay cua o DIA_DIEM

   // (1) hieu chinh va dien CUNG scale => chu giu nguyen dung chieu cao luc hieu chinh.
   TitleBlockEntry sameScale = new TitleBlockEntry("L1", "TGIRR_TB_A2", region, 2.0, 1.0 / 2.0);
   double storedH2 = FieldHeight * 2.0;
   sameScale.Set("DIA_DIEM", 0.5, 0.5, storedH2, 120.0);
   Check("chieu cao (1): cal s=2 roi dien s=2 -> chu y nguyen (stored)",
    Near(storedH2 * sameScale.UnitHeightFor(2.0), storedH2));
   Check("chieu cao (1): TextHeight luc dien = field.Height * 2 (mm giay)",
    Near(storedH2 * sameScale.UnitHeightFor(2.0), FieldHeight * 2.0));

   // (2) block to gap doi luc dien => chu to gap doi so voi luc hieu chinh.
   Check("chieu cao (2): cal s=2 dien s=4 -> chu to gap 2 lan",
    Near(storedH2 * sameScale.UnitHeightFor(4.0), storedH2 * 2.0));

   // (3) du lieu v1: khong biet scale luc hieu chinh -> fill = h * s_fill (dung hanh vi cu).
   // Lay entry that qua file v1 de kiem ca duong nap du lieu cu, khong chi doc hang so.
   var legacyHeight = TitleBlockMap.Load(v1Path).Global();
   Check("chieu cao (3): v1 dien s=2 -> 3.1 * 2",
    Near(legacyHeight.Get("TVGS").TextHeight * legacyHeight.UnitHeightFor(2.0), 3.1 * 2.0));
   Check("chieu cao (3): v1 dien s=0.5 -> 3.1 * 0.5",
    Near(legacyHeight.Get("TVGS").TextHeight * legacyHeight.UnitHeightFor(0.5), 3.1 * 0.5));

   // (4) entry co unitHeight = 1 (s_cal = 1) -> h * s_fill.
   var unitOne = new TitleBlockEntry("L4", "TGIRR_TB_A2", region, 1.0, 1.0);
   unitOne.Set("DU_AN", 0.5, 0.8, 4.2, 0.0);
   Check("chieu cao (4): unitHeight=1 dien s=2 -> h * 2",
    Near(unitOne.Get("DU_AN").TextHeight * unitOne.UnitHeightFor(2.0), 4.2 * 2.0));
   Check("chieu cao (4): unitHeight=1 dien s=1 -> giu nguyen",
    Near(unitOne.Get("DU_AN").TextHeight * unitOne.UnitHeightFor(1.0), 4.2));
   // Seed theo khung mau A2 co Scale = 1 nen cung cho h * s_fill.
   var seedHeight = TitleBlockMap.Default().Global();
   Check("chieu cao (4b): seed dien s=2 -> h * 2",
    Near(seedHeight.Get("DU_AN").TextHeight * seedHeight.UnitHeightFor(2.0), 4.2 * 2.0));
   Check("chieu cao (4b): seed dien s=1 -> giu nguyen",
    Near(seedHeight.Get("DU_AN").TextHeight * seedHeight.UnitHeightFor(1.0), 4.2));

   // Be rong o: CellWidth luu theo don vi GIAY luc hieu chinh (hieu X world tho = local * s_cal), cung he voi TextHeight.
   // Calibrate s_cal=2, o rong 120 (don vi giay) -> luu thang 120 (KHONG chia cho scale, khong luu 60 local).
   // Dien: MText.Width = CellWidth * UnitHeightFor(s_fill) = CellWidth * s_fill / s_cal.
   var widthMap = TitleBlockMap.Default();
   var widthEntry = widthMap.EntryFor("L2", "TGIRR_TB_A2", region, 2.0, 1.0 / 2.0);
   widthEntry.Set("DU_AN", 0.2, 0.8, 8.4, 120.0);
   string widthPath = Path.Combine(dir, "width.txt");
   widthMap.Save(widthPath);
   var widthBack = TitleBlockMap.Load(widthPath).Find("L2", "TGIRR_TB_A2");
   Check("be rong o: luu va doc lai dung mm giay",
    Near(widthBack.Get("DU_AN").CellWidth, 120.0) && Near(widthBack.UnitHeight, 0.5));
   Check("be rong o: cal s=2 luu 120 mm giay (khong phai 60 local)",
    Near(widthBack.Get("DU_AN").CellWidth, 120.0));
   Check("be rong o: dien cung block (he so 1) -> MText.Width = 120, khong wrap nua o",
    Near(widthBack.Get("DU_AN").CellWidth * widthBack.UnitHeightFor(2.0), 120.0));
   Check("be rong o: dien s_fill=4 (he so 2) -> MText.Width = 240",
    Near(widthBack.Get("DU_AN").CellWidth * widthBack.UnitHeightFor(4.0), 240.0));
   // Cung chieu voi chieu cao: ti le Width/Height luc dien = ti le luc cal, doi scale khong lam lech ti le.
   Check("be rong o: ti le be rong/chieu cao giu nguyen khi doi scale",
    Near((widthBack.Get("DU_AN").CellWidth * widthBack.UnitHeightFor(4.0))
     / (widthBack.Get("DU_AN").TextHeight * widthBack.UnitHeightFor(4.0)),
     widthBack.Get("DU_AN").CellWidth / widthBack.Get("DU_AN").TextHeight));

   var r = new TitleBlockRegion(10, 20, 190, 90);
   double u, v;
   r.ToUnit(100, 55, out u, out v);
   Check("toan hoc: chuan hoa U theo vung", Near(u, 0.5));
   Check("toan hoc: chuan hoa V theo vung", Near(v, 0.5));
   Check("toan hoc: LocalX nguoc voi ToUnit", Near(r.LocalX(0.5), 100));
   Check("toan hoc: LocalY nguoc voi ToUnit", Near(r.LocalY(0.5), 55));
   var swapped = new TitleBlockRegion(190, 90, 10, 20);
   Check("toan hoc: vung tu 2 goc doi dien bat ky", Near(swapped.MinX, 10) && Near(swapped.MaxY, 90) && swapped.IsValid);
   Check("toan hoc: vung suy bien khong hop le", !new TitleBlockRegion(5, 5, 5, 5).IsValid);

   // ---------- Replace / Remove (hieu chinh lai) ----------
   var replaceMap = TitleBlockMap.Default();
   replaceMap.EntryFor("Layout A", "TGIRR_TB_A2", region, 0.5, 2.0).Set("DU_AN", 0.9, 0.9, 4.2, 0);
   var fresh = replaceMap.Replace("Layout A", "TGIRR_TB_A2", new TitleBlockRegion(0, 0, 200, 80), 0.25, 4.0);
   Check("hieu chinh lai: Replace bo vi tri cu cua chinh layout", fresh.Get("DU_AN") == null);
   Check("hieu chinh lai: Replace cap nhat anchor moi", Near(fresh.Region.MaxX, 200) && Near(fresh.Scale, 0.25));
   Check("hieu chinh lai: khong tao entry trung", replaceMap.Entries.Count(x => x.LayoutName == "Layout A") == 1);
   Check("hieu chinh lai: khong dung entry layout khac", replaceMap.Global() != null);
   Check("hieu chinh lai: Remove tra ve true", replaceMap.Remove("Layout A", "TGIRR_TB_A2"));
   Check("hieu chinh lai: Remove lan hai tra ve false", !replaceMap.Remove("Layout A", "TGIRR_TB_A2"));

   // ---------- File hong / khong ton tai ----------
   Check("robust: file khong ton tai -> mac dinh", TitleBlockMap.Load(Path.Combine(dir, "khong-co.txt")).Global() != null);
   Check("robust: path rong -> mac dinh", TitleBlockMap.Load("").Global() != null);
   string brokenPath = Path.Combine(dir, "broken.txt");
   File.WriteAllLines(brokenPath, new[] {
    "v2",
    "@Layout A|TGIRR_TB_A2|rac|0.5|2",
    "@Layout B|TGIRR_TB_A2|0,0,180,70|khong-phai-so|2",
    "@Layout C|TGIRR_TB_A2|0,0,180,70|0.5|2",
    "DU_AN=0.1;0.2;4.2;100"
   }, new UTF8Encoding(false));
   var broken = TitleBlockMap.Load(brokenPath);
   Check("robust: bo qua entry hong, giu entry tot", broken.Find("Layout C", "TGIRR_TB_A2") != null);
   Check("robust: khong nap entry rac", broken.Find("Layout A", "TGIRR_TB_A2") == null);
   Check("robust: khong nap entry sai so", broken.Find("Layout B", "TGIRR_TB_A2") == null);
   Check("robust: o cua entry tot van doc duoc", Near(broken.Find("Layout C", "TGIRR_TB_A2").Get("DU_AN").U, 0.1));

   // ---------- Du lieu ho so van giu format v1 ----------
   var profile = new TitleBlockProfile { Paper = "A2" };
   profile.Set("DU_AN", "Nhà máy A");
   string profilePath = Path.Combine(dir, "profile.txt");
   profile.Save(profilePath);
   Check("ho so: file ho so van la v1 (khong doi)", File.ReadAllText(profilePath).StartsWith("v1"));
   Check("ho so: roundtrip", TitleBlockProfile.Load(profilePath).Get("DU_AN") == "Nhà máy A");

   Console.WriteLine();
   Console.WriteLine("TitleBlock.Regression: " + passed + " tests passed.");
  } finally {
   try { Directory.Delete(dir, true); } catch (Exception) { }
  }
 }
}
