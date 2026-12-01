#if AUTOCAD
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
#elif ZWCAD
using ZwSoft.ZwCAD.ApplicationServices;
using ZwSoft.ZwCAD.DatabaseServices;
using ZwSoft.ZwCAD.EditorInput;
using ZwSoft.ZwCAD.Geometry;
using ZwSoft.ZwCAD.Runtime;
#elif GSTARCAD
using Gssoft.Gscad.ApplicationServices;
using Gssoft.Gscad.DatabaseServices;
using Gssoft.Gscad.EditorInput;
using Gssoft.Gscad.Geometry;
using Gssoft.Gscad.Runtime;
#endif

namespace Tgirrr.CadLisp {
 public sealed class CopySequenceCommands {
  // CPLUS: copy theo quy luật một đối tượng được chọn.
  // TOÀN BỘ vòng chọn điểm đặt nằm trong MỘT transaction để một lần chạy lệnh
  // = một undo group (giống COPY native của AutoCAD): Ctrl+Z một lần là xóa
  // hết các bản đã đặt trong lần chạy, dù người dùng thoát bằng Enter hay Esc.
  [CommandMethod("TGIRRCPLUS")]
  public void CPlus() {
   Document doc = CadApp.DocumentManager.MdiActiveDocument;
   if (doc == null) return;
   Editor ed = doc.Editor;

   // Bước 1: chọn đối tượng gốc.
   var opt = new PromptEntityOptions("\nChọn TEXT, MTEXT, MULTILEADER, ATTRIBUTE hoặc DIMENSION: ");
   opt.SetRejectMessage("\nĐối tượng này chưa được CPLUS hỗ trợ.");
   opt.AddAllowedClass(typeof(DBText), false);
   opt.AddAllowedClass(typeof(MText), false);
   opt.AddAllowedClass(typeof(MLeader), false);
   opt.AddAllowedClass(typeof(AttributeReference), false);
   opt.AddAllowedClass(typeof(Dimension), false);
   PromptEntityResult pick = ed.GetEntity(opt);
   if (pick.Status != PromptStatus.OK) return;

   // Transaction riêng, chỉ đọc dữ liệu gốc: không commit gì nên không tạo undo step.
   CopySequenceTarget target;
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    try {
     target = CopySequenceTarget.Create(tr, pick.ObjectId);
    } catch (System.Exception ex) {
     ed.WriteMessage("\nCPLUS: " + ex.Message);
     return;
    }
   }
   if (target == null) {
    ed.WriteMessage("\nCPLUS: Không đọc được đối tượng gốc.");
    return;
   }

   // Bước 2: hộp thoại quy luật tăng.
   var window = new CopySequenceWindow(target.Original, target.Kind);
   if (CadApp.ShowModalWindow(window) != true) return;
   SequenceSettings settings = window.Settings;
   if (settings == null) return;

   // Bước 3: điểm gốc copy.
   PromptPointResult baseResult = ed.GetPoint("\nChọn điểm gốc copy: ");
   if (baseResult.Status != PromptStatus.OK) return;

   // Bước 4: một transaction cho toàn bộ vòng đặt bản copy.
   int index = 1;
   int count = 0;
   bool listDone = false;
   string failure = null;
   using (doc.LockDocument())
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    try {
     var space = (BlockTableRecord)tr.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForWrite);
     while (true) {
      string next = CopySequenceService.Apply(target.Original, settings, index);
      if (next == null) {
       listDone = true;
       break;
      }
      var placeOptions = new PromptPointOptions("\nChọn điểm đặt bản copy <Enter để kết thúc>: ") {
       BasePoint = baseResult.Value,
       UseBasePoint = true,
       UseDashedLine = true
      };
      PromptPointResult point = ed.GetPoint(placeOptions);
      if (point.Status != PromptStatus.OK) break;
      target.CloneAt(tr, space, point.Value - baseResult.Value, next);
      index++;
      count++;
     }
     // Enter/Esc sau khi đã đặt >= 1 bản: commit để giữ các bản copy (ngữ cảnh
     // COPY native). Chưa đặt bản nào: không commit -> abort, không để lại gì.
     if (count > 0) tr.Commit();
    } catch (System.Exception ex) {
     // Using sẽ Dispose transaction chưa commit -> abort, không để rác half-state.
     failure = ex.Message;
    }
   }

   if (failure != null) {
    ed.WriteMessage("\nCPLUS: Lỗi khi tạo bản copy (" + failure + ").");
    if (count > 0) ed.WriteMessage("\nCPLUS: Đã hủy toàn bộ " + count + " bản copy của lần chạy này.");
    return;
   }
   if (listDone) ed.WriteMessage("\nDanh sách đã hết.");
   ed.WriteMessage("\nCPLUS: Đã tạo " + count + " bản copy " + target.Kind + ".");
  }
 }
}
