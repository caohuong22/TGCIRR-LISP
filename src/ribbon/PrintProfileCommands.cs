using System;
using System.Collections.Generic;
using System.Globalization;
#if AUTOCAD
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
#elif ZWCAD
using ZwSoft.ZwCAD.ApplicationServices;
using ZwSoft.ZwCAD.DatabaseServices;
using ZwSoft.ZwCAD.EditorInput;
using ZwSoft.ZwCAD.Runtime;
#elif GSTARCAD
using Gssoft.Gscad.ApplicationServices;
using Gssoft.Gscad.DatabaseServices;
using Gssoft.Gscad.EditorInput;
using Gssoft.Gscad.Runtime;
#endif

namespace Tgirrr.CadLisp {
 /// <summary>
 /// TGIRRIN (lenh tat TGIRRIN): BANG QUAN LY PROFILE IN THEO LAYOUT (pham vi 1 ban ve).
 /// Liet ke MOI layout cua ban ve hien hanh kem cau hinh in (page setup) DANG DUNG, cho chon profile
 /// in da luu roi ap cho mot layout hoac TAT CA layout bang PlotSettingsValidator.
 /// KHONG in that (khong PlotEngine/Publish) va KHONG batch nhieu file.
 ///
 /// API chi dung tren ca 3 host (da kiem tra metadata Assembly AutoCAD 2023 / ZWCAD / GstarCAD):
 ///   PlotSettingsValidator.Current (static) + SetPlotConfigurationName/SetCanonicalMediaName/
 ///   SetClosestMediaName/SetPlotPaperUnits/SetPlotType/SetUseStandardScale/SetStdScale/
 ///   SetPlotRotation/SetCurrentStyleSheet/SetPlotCentered/SetPlotWindowArea; Layout (IS-A PlotSettings),
 ///   PlotSettings properties doc (PlotConfigurationName, CanonicalMediaName, PlotType, ...).
 /// KHONG dung: PlotFactory / PlotEngine / Publish (ZWCAD + GstarCAD khong co), LayoutManager.Current.
 ///
 /// Ban command (nhom MappedFromRibbon) khong duoc dinh nghia ham thuoc nhom RawFromShared
 /// (PrintProfileService) — port-config.ps1 thay nguyen van nuong, dinh nghia cheo nhom la drift.
 /// </summary>
 public sealed class PrintProfileCommands {
  /// <summary>Ten Model space (bo qua khi liet ke: LayoutId = Null la model space, day la len bao hiem).</summary>
  const string ModelSpaceName = "*Model_Space";

  /// <summary>Ten lenh .NET noi bo: LISP shim (TGIRRCOMMANDS.lsp) goi lenh nay.</summary>
  const string InternalCommand = "TGIRR" + "IN";

  /// <summary>Khoang chia goc xoay -> PlotRotation cua CAD: 0 = 0 do, 90 -> 1, 180 -> 2, 270 -> 3.</summary>
  const int RotationStepDeg = 90;

  /// <summary>
  /// PlotSettingsValidator cua ban ve: PlotSettingsValidator.Current co tren ca 3 host (doc metadata
  /// AutoCAD 2023 acdbmgd, ZWCAD ZwDatabaseMgd, GstarCAD GcDbMgd deu co prop Current static).
  /// Khong co moi truong CAD (chay ngoai) thi nem — command bat va bao loi ra dong lenh.
  /// </summary>
  static PlotSettingsValidator Validator() {
   return PlotSettingsValidator.Current;
  }

  [CommandMethod("TGIRRIN")]
  public void Run() {
   Document doc = CadApp.DocumentManager.MdiActiveDocument;
   if (doc == null) return;
   Editor ed = doc.Editor;
   try {
    // Giu handle cua lock trong suot thoi gian hien hop thoai (using). Truoc day chi goi
    // doc.LockDocument() roi bo handle: lock co the bi thu hoi khi GC finalize, va cac lan sua truc
    // tiep tren luoi se ghi page setup ma khong co document lock.
    using (DocumentLock docLock = doc.LockDocument()) {
     List<PrintProfile> profiles = LoadProfiles();
     List<PrintLayoutRow> rows;
     using (var tr = doc.TransactionManager.StartTransaction()) {
      rows = ScanLayouts(tr, doc.Database);
      tr.Commit();
     }
     if (rows.Count == 0) {
      ed.WriteMessage("\n[TGIRR] Bản vẽ chưa có Layout nào (paper space) — thêm Layout rồi chạy lại.");
      return;
     }

     var window = new PrintProfileWindow(rows, profiles, PrintProfileService.DefaultStorePath());
     // Sua truc tiep tren luoi (t7): hop thoai goi lai day de ghi page setup cua DUNG layout vua sua.
     // Ban ve dang duoc khoa boi chinh lenh nay (docLock o tren) nen mo transaction moi trong handler
     // la an toan; moi lan sua la mot transaction rieng -> undo CAD van chuan.
     window.ApplyLayoutEdit = delegate(PrintProfileWindow.LayoutEditRequest request) {
      return ApplyInlineEdit(doc, request);
     };
     if (CadApp.ShowModalWindow(window) != true) return;
     if (window.ProfilesSaved) SaveProfiles(window.Profiles);
     if (!window.ApplyRequested) return;
     ApplyCommand(doc, window);
    }
   } catch (System.Exception ex) {
    ed.WriteMessage("\nTGIRR IN: " + ex.Message);
   }
  }

  // ------------------------------------------------------------------ doc cau hinh in

  /// <summary>
  /// Quet MOI layout (paper space) cua Database: duyet BlockTable, giu record co LayoutId != Null
  /// (dau hieu chac chan paper space tren ca 3 host), bo model space, sort TabOrder.
  /// </summary>
  static List<PrintLayoutRow> ScanLayouts(Transaction tr, Database db) {
   var rows = new List<PrintLayoutRow>();
   var table = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
   foreach (ObjectId btrId in table) {
    var btr = tr.GetObject(btrId, OpenMode.ForRead, false) as BlockTableRecord;
    if (btr == null || btr.LayoutId.IsNull) continue;
    if (btr.IsAnonymous || btr.IsFromExternalReference) continue;
    if (string.Equals(SafeName(btr), ModelSpaceName, StringComparison.OrdinalIgnoreCase)) continue;
    var layout = tr.GetObject(btr.LayoutId, OpenMode.ForRead, false) as Layout;
    if (layout == null) continue;
    string name = layout.LayoutName;
    if (string.IsNullOrEmpty(name)) continue;
    var row = new PrintLayoutRow(name);
    row.TabOrder = LayoutTabOrder(tr, btr.LayoutId);
    ReadSetup(tr, btr.LayoutId, row);
    rows.Add(row);
   }
   return PrintLayoutRows.Sort(rows);
  }

  /// <summary>Thu tu tab layout theo Layout.TabOrder (co tren ca 3 host).</summary>
  static int? LayoutTabOrder(Transaction tr, ObjectId layoutId) {
   if (layoutId.IsNull) return null;
   try {
    var layout = tr.GetObject(layoutId, OpenMode.ForRead, false) as Layout;
    if (layout != null) return layout.TabOrder;
   } catch { }
   return null;
  }

  static string SafeName(BlockTableRecord btr) {
   try { return btr.Name ?? ""; } catch { return ""; }
  }

  /// <summary>
  /// Doc cau hinh in HIEN HANH cua layout: Layout IS-A PlotSettings tren ca 3 host (base type
  /// cua ZWCAD/GstarCAD Layout la PlotSettings — da doc metadata), nen cast thang khong can mo
  /// lai doi tuong. Tung thuoc tinh doc trong try/catch: host nao tu choi thi de trong + ghi ten
  /// truong vao FailedFields, khong lam hong ca bang.
  /// </summary>
  static void ReadSetup(Transaction tr, ObjectId layoutId, PrintLayoutRow row) {
   PlotSettings settings = null;
   try { settings = tr.GetObject(layoutId, OpenMode.ForRead, false) as PlotSettings; } catch (System.Exception ex) {
    row.SetupError = ex.Message;
   }
   if (settings == null) {
    if (row.SetupError.Length == 0) row.SetupError = "Không mở được đối tượng Layout của host này.";
    return;
   }
   row.HasSetup = true;
   row.Device = ReadString(row, "máy in", delegate { return settings.PlotConfigurationName; });
   row.Media = ReadString(row, "khổ giấy", delegate { return settings.CanonicalMediaName; });
   // HasSetup = CO may in that, khong chi la "mo duoc doi tuong Layout": ReadString luon nuot
   // try/catch nen truoc day layout chua chon may in van bi bao "Da cai" (mat canh bao thuc).
   // May in "None" (khong in ra may nao) van tinh la da cai.
   row.HasSetup = !PrintProfileService.IsBlank(row.Device);
   row.StyleSheet = ReadString(row, "kiểu in", delegate { return settings.CurrentStyleSheet; });
   row.PlotType = (PrintPlotType)ReadInt(row, "vùng in", delegate { return (int)settings.PlotType; }, (int)PrintPlotType.Layout);
   row.PaperUnits = (PrintPaperUnits)ReadInt(row, "đơn vị giấy", delegate { return (int)settings.PlotPaperUnits; },
    (int)PrintPaperUnits.Millimet);
   row.PlotRotationDeg = ReadInt(row, "xoay", delegate {
    return ((int)settings.PlotRotation % 4) * RotationStepDeg;
   }, 0);
   row.UseStandardScale = ReadBool(row, "tỷ lệ chuẩn", delegate { return settings.UseStandardScale; }, true);
   row.PlotCentered = ReadBool(row, "canh giữa", delegate { return settings.PlotCentered; }, true);
   double scale = 0.0;
   try {
    if (row.UseStandardScale) scale = settings.StdScale;
    else {
     // Ty le tu chon: CustomPrintScale.Numerator/Denominator (co ca 3 host), khoi chia 0.
     // CustomScale la struct nen phai kiem tra Denominator truoc khi chia.
     CustomScale custom = settings.CustomPrintScale;
     if (custom.Denominator > 0.0) scale = custom.Numerator / custom.Denominator;
    }
   } catch {
    scale = 0.0;
    row.FailedFields.Add("tỷ lệ");
   }
   if (scale > 0.0 && !double.IsNaN(scale) && !double.IsInfinity(scale)) row.StdScale = scale;
  }

  static string ReadString(PrintLayoutRow row, string label, Func<string> read) {
   try { return read() ?? ""; } catch { row.FailedFields.Add(label); return ""; }
  }

  static int ReadInt(PrintLayoutRow row, string label, Func<int> read, int fallback) {
   try { return read(); } catch { row.FailedFields.Add(label); return fallback; }
  }

  static bool ReadBool(PrintLayoutRow row, string label, Func<bool> read, bool fallback) {
   try { return read(); } catch { row.FailedFields.Add(label); return fallback; }
  }

  // ------------------------------------------------------------------ ap profile

  /// <summary>Ap profile cho cac layout nguoi dung da chon trong bang.</summary>
  static void ApplyCommand(Document doc, PrintProfileWindow window) {
   Editor ed = doc.Editor;
   PrintProfile profile = PrintProfileService.Find(window.Profiles, window.SelectedProfile);
   if (profile == null) {
    ed.WriteMessage("\n[TGIRR] Chưa chọn profile in — chọn một profile trong danh sách rồi bấm lại.");
    return;
   }
   string problem = PrintProfileService.FirstMessage(profile);
   if (problem.Length > 0) {
    ed.WriteMessage("\n[TGIRR] Profile \"" + profile.Name + "\" chưa dùng được: " + problem);
    return;
   }
   List<string> targets = window.TargetLayouts;
   if (targets == null || targets.Count == 0) {
    ed.WriteMessage("\n[TGIRR] Chưa chọn layout nào — tick ít nhất 1 layout trong bảng.");
    return;
   }

   int applied = 0, failed = 0;
   string lastError = "";
   using (var tr = doc.TransactionManager.StartTransaction()) {
    try {
     PlotSettingsValidator validator = Validator();
     foreach (string layoutName in targets) {
      Layout target = FindLayoutForWrite(tr, doc.Database, layoutName);
      if (target == null) {
       failed++;
       lastError = "\"" + layoutName + "\": không mở được layout để ghi page setup.";
       ed.WriteMessage("\n[TGIRR] " + lastError);
       continue;
      }
      string error;
      if (ApplyAtomically(validator, target, profile, true, out error)) applied++;
      else {
       failed++;
       lastError = "\"" + layoutName + "\": " + error;
       ed.WriteMessage("\n[TGIRR] " + lastError);
      }
     }
     tr.Commit();
    } catch (System.Exception ex) {
     try { tr.Abort(); } catch { }
     ed.WriteMessage("\n[TGIRR] Lỗi khi áp page setup: " + ex.Message + " — không layout nào bị đổi.");
     return;
    }
   }
   ed.WriteMessage("\n[TGIRR] " + PrintLayoutRows.ApplySummary(profile.Name, applied, failed));
   if (failed > 0 && lastError.Length > 0) ed.WriteMessage("\n[TGIRR] Lỗi gần nhất: " + lastError);
   if (applied > 0) {
    ed.WriteMessage("\n[TGIRR] Page setup đã đổi; xem lại bằng lệnh PAGE SETUP của CAD trước khi in.");
   }
  }

  /// <summary>
  /// Ap MOT profile cho MOT layout. Thu tu SET rat quan trong: don vi giay, ROI vung in (Window +
  /// toa do, neu profile dung kieu nay), ROI ma moi doi may in / media (SetPlotConfigurationName,
  /// SetClosestMediaName) — doi may in/khổ giấy lam CAD chon lai media va co the thu hep vung in,
  /// nen dat vung in sau cung cua nhom nay; sau do ty le, xoay, kieu mau, canh giua. Moi buoc tu
  /// choi (host khong ho tro gia tri) thi dung lai va bao ro buoc sai — them thuoc tinh khi page
  /// setup dang sai nua se lam nguoi dung hieu nham.
  /// </summary>
  static bool ApplyToLayout(PlotSettingsValidator validator, PlotSettings settings, PrintProfile profile,
   out string error) {
   return ApplyToLayout(validator, settings, profile, true, out error);
  }

  /// <summary>
  /// Nhu tren, nhung co the BO QUA phan dat lai vung in (applyPlotType = false). Dung cho sua truc
  /// tiep tren luoi: khi nguoi dung chi sua may in / kho giay / ty le... thi kieu vung in cua layout
  /// phai giu NGUYEN — profile dung tu mot dong khong mang toa do vung Window, dat lai se lam mat
  /// vung in dang dung cua layout.
  /// </summary>
  static bool ApplyToLayout(PlotSettingsValidator validator, PlotSettings settings, PrintProfile profile,
   bool applyPlotType, out string error) {
   error = "";
   string device = profile.PlotConfigurationName == null ? "" : profile.PlotConfigurationName.Trim();
   string media = profile.CanonicalMediaName == null ? "" : profile.CanonicalMediaName.Trim();

   try { validator.SetPlotPaperUnits(settings, ToPaperUnit(profile.PaperUnits)); } catch (System.Exception ex) {
    error = "không đặt được đơn vị giấy in (" + ex.Message + ").";
    return false;
   }

   // Vung in: Window chi dat khi co toa do (khong co toa do -> giu vung in cua layout).
   if (applyPlotType) {
    PrintPlotType plotType = profile.PlotType;
    bool useWindow = false;
    if (plotType == PrintPlotType.Window) {
     if (PrintProfileService.HasWindowArea(profile)) useWindow = true;
     else plotType = PrintPlotType.Layout;
    }
    try {
     validator.SetPlotType(settings, (PlotType)(int)plotType);
    } catch (System.Exception ex) {
     error = "không đặt được vùng in " + PrintProfileService.PlotTypeLabel(plotType) + " (" + ex.Message + ").";
     return false;
    }
    if (useWindow) {
     try {
      validator.SetPlotWindowArea(settings,
       new Extents2d(profile.WindowMinX, profile.WindowMinY, profile.WindowMaxX, profile.WindowMaxY));
     } catch (System.Exception ex) {
      error = "không đặt được vùng cửa sổ cần in (" + ex.Message + ").";
      return false;
     }
    }
   }

   try {
    if (device.Length > 0) {
     try {
      validator.SetPlotConfigurationName(settings, device, media);
     } catch (System.Exception) {
      // Media khong thuoc may in nay -> dat may in truoc, media theo sau (hoac media gan nhat).
      validator.SetPlotConfigurationName(settings, device, null);
      if (media.Length > 0) validator.SetCanonicalMediaName(settings, media);
     }
    } else if (media.Length > 0) {
     validator.SetCanonicalMediaName(settings, media);
    }
    if (media.Length == 0 && profile.PaperWidthMm > 0.0 && profile.PaperHeightMm > 0.0) {
     // Profile mau chi biet kich thuoc kho giay (chua co ten media): chon media gan nhat cua may in.
     // Canh giua = false khi kho DUNG (cao hon rong) cho ra ban portrait dung huong khung ten.
     bool landscape = !(profile.PaperHeightMm > profile.PaperWidthMm);
     validator.SetClosestMediaName(settings, profile.PaperWidthMm, profile.PaperHeightMm,
      ToPaperUnit(profile.PaperUnits), landscape);
    }
   } catch (System.Exception ex) {
    error = "không đặt được máy in/khổ giấy (" + ex.Message + ") — kiểm tra máy in \"" +
     (device.Length == 0 ? "(giữ nguyên)" : device) + "\" đã có trong CAD chưa.";
    return false;
   }

   double scale = 0.0;
   bool hasScale = PrintProfileService.TryParseRatio(profile.StdScaleRatio, out scale) && scale > 0.0;
   try {
    // SetStdScale nhan so CHIA: 0.01 = 1:100, 2 = 2:1. Ty le chuan thi dat UseStandardScale truoc.
    validator.SetUseStandardScale(settings, profile.UseStandardScale);
    if (hasScale && profile.UseStandardScale) validator.SetStdScale(settings, scale);
    if (hasScale && !profile.UseStandardScale) validator.SetCustomPrintScale(settings, new CustomScale(scale, 1.0));
   } catch (System.Exception ex) {
    error = "không đặt được tỷ lệ " + (profile.StdScaleRatio ?? "") + " (" + ex.Message
     + ") — bật \"dùng tỷ lệ chuẩn\" hoặc chọn tỷ lệ trong bảng chuẩn của CAD.";
    return false;
   }

   try {
    validator.SetPlotRotation(settings, (PlotRotation)((profile.PlotRotationDeg / RotationStepDeg) % 4));
   } catch (System.Exception ex) {
    error = "không đặt được góc xoay " + profile.PlotRotationDeg + "° (" + ex.Message + ").";
    return false;
   }

   if (!PrintProfileService.IsBlank(profile.StyleSheet)) {
    try { validator.SetCurrentStyleSheet(settings, profile.StyleSheet.Trim()); } catch (System.Exception ex) {
     error = "không đặt được kiểu in theo màu \"" + profile.StyleSheet.Trim() + "\" (" + ex.Message
      + ") — kiểm tra file .ctb/.stb đã có trong CAD chưa.";
     return false;
    }
   }

   try { validator.SetPlotCentered(settings, profile.PlotCentered); } catch (System.Exception ex) {
    error = "không đặt được canh giữa (" + ex.Message + ").";
    return false;
   }
   return true;
  }

  static bool ApplyAtomically(PlotSettingsValidator validator, Layout target, PrintProfile profile,
   bool applyPlotType, out string error) {
   using (var candidate = new PlotSettings(false)) {
    candidate.CopyFrom(target);
    if (!ApplyToLayout(validator, candidate, profile, applyPlotType, out error)) return false;
    target.CopyFrom(candidate);
    return true;
   }
  }

  /// <summary>Don vi giay in cua profile -> PlotPaperUnit cua CAD (0 = inch, 1 = mm).</summary>
  static PlotPaperUnit ToPaperUnit(PrintPaperUnits units) {
   return (PlotPaperUnit)(int)units;
  }

  // ------------------------------------------------------------------ sua truc tiep tren luoi

  /// <summary>
  /// Ghi MOT sua truc tiep tren luoi (TGIRRIN): mo transaction rieng cho dung layout, kiem tra bang
  /// PrintProfileService, ap page setup bang chinh ApplyToLayout cua nut "Áp", roi doc lai cau hinh
  /// tu ban ve de tra ve dong moi cho luoi. Loi o bat ky buoc nao -> KHONG commit (transaction huy)
  /// nen page setup cua layout giu nguyen, khong bi "nua voi"; moi lan sua la mot transaction rieng
  /// nen undo cua CAD van chuan.
  /// </summary>
  static PrintProfileWindow.LayoutEditResult ApplyInlineEdit(Document doc,
   PrintProfileWindow.LayoutEditRequest request) {
   var result = new PrintProfileWindow.LayoutEditResult();
   if (request == null || request.Profile == null) {
    result.Message = "Không có giá trị cần ghi.";
    return result;
   }
   string layoutName = request.LayoutName ?? "";
   PrintProfile profile = request.Profile;
   // Vung in kieu Window: dong du lieu khong mang toa do, nen khi nguoi dung khong sua chinh o
   // "Vung in" thi kieu vung in cua layout duoc giu nguyen (khong dat lai) va cac truong con lai
   // duoc kiem tra voi mot kieu vung in khac Window de khong bao loi WindowArea gia.
   bool keepPlotType = !request.PlotTypeEdited && profile.PlotType == PrintPlotType.Window;
   PrintProfile check = profile;
   if (keepPlotType) {
    check = profile.Clone();
    check.PlotType = PrintPlotType.Extents;
   }
   string problem = PrintProfileService.FirstMessage(check);
   if (problem.Length > 0) {
    result.Message = problem;
    return result;
   }
   try {
    using (var tr = doc.TransactionManager.StartTransaction()) {
     Layout target = FindLayoutForWrite(tr, doc.Database, layoutName);
     if (target == null) {
      result.Message = "Không tìm thấy layout \"" + PrintProfileService.LayoutLabel(layoutName)
       + "\" trong bản vẽ — dòng giữ nguyên giá trị cũ.";
      return result;
     }
     string error;
     if (!ApplyAtomically(Validator(), target, profile, !keepPlotType, out error)) {
      result.Message = error + " Dòng giữ nguyên giá trị cũ.";
      return result;
     }
     var refreshed = new PrintLayoutRow(layoutName);
     ReadSetup(tr, target.ObjectId, refreshed);
     tr.Commit();
     result.Ok = true;
     result.Row = refreshed;
     return result;
    }
   } catch (System.Exception ex) {
    result.Message = "Không ghi được page setup của layout \"" + PrintProfileService.LayoutLabel(layoutName)
     + "\": " + ex.Message + " — dòng giữ nguyên giá trị cũ.";
    return result;
   }
  }

  /// <summary>
  /// Mo layout theo ten o che do GHI (nut "Áp" va sua truc tiep dung chung): duyet BlockTable, dong nao
  /// co LayoutId != Null la paper space; ten lay tu BlockTableRecord.
  /// </summary>
  static Layout FindLayoutForWrite(Transaction tr, Database db, string layoutName) {
   var table = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
   foreach (ObjectId btrId in table) {
    var btr = tr.GetObject(btrId, OpenMode.ForRead, false) as BlockTableRecord;
    if (btr == null || btr.LayoutId.IsNull) continue;
    var layout = tr.GetObject(btr.LayoutId, OpenMode.ForRead, false) as Layout;
    if (layout == null || !string.Equals(layout.LayoutName, layoutName, StringComparison.OrdinalIgnoreCase)) continue;
    layout.UpgradeOpen();
    return layout;
   }
   return null;
  }

  // ------------------------------------------------------------------ kho profile

  /// <summary>Doc kho profile; kho rong (chua co file) -> bo profile mau (chi them khi CHUA co file).</summary>
  static List<PrintProfile> LoadProfiles() {
   string path = PrintProfileService.DefaultStorePath();
   List<PrintProfile> stored = PrintProfileService.LoadFromFile(path);
   return PrintProfileService.EnsureStore(stored, PrintProfileService.Seeds());
  }

  /// <summary>
  /// Ghi kho profile (hop thoai da sua). Loi ghi khong duoc lam mat ket qua ap page setup nhung
  /// phai bao ra dong lenh: nuot loi lam nguoi dung tuong profile da duoc luu.
  /// </summary>
  static void SaveProfiles(List<PrintProfile> profiles) {
   try {
    PrintProfileService.SaveToFile(PrintProfileService.DefaultStorePath(), profiles);
   } catch (System.Exception ex) {
    CadApp.DocumentManager.MdiActiveDocument.Editor.WriteMessage(
     "\n[TGIRR] Không lưu được kho profile in (" + ex.Message + ") — page setup vừa áp vẫn giữ nguyên.");
   }
  }
 }
}
