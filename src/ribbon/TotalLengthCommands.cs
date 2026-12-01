using System;
using System.Collections.Generic;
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
 /// Lenh TL: cong tong chieu dai cac duong da chon truoc (PICKFIRST), giong ban AutoLISP cu.
 /// Neu chua chon gi thi hoi chon doi tuong, nho vay bam nut tren toolbar/menu
 /// (^C^C xoa pickset) van dung duoc thay vi chi hien hop thoai "chua chon".
 /// </summary>
 public sealed class TotalLengthCommands {
  [CommandMethod("TGIRRTL")]
  public void Run() {
   Document doc = CadApp.DocumentManager.MdiActiveDocument;
   if (doc == null) return;
   PromptSelectionResult selection = doc.Editor.SelectImplied();
   if (selection.Status != PromptStatus.OK || selection.Value == null || selection.Value.Count == 0) {
    var options = new PromptSelectionOptions {
     MessageForAdding = "\nChọn Line, Arc, Circle, Polyline, Ellipse hoặc Spline để cộng chiều dài: "
    };
    selection = doc.Editor.GetSelection(options);
   }
   // Nguoi dung Esc: chi bao o dong lenh, khong bat hop thoai loi.
   if (selection.Status == PromptStatus.Cancel) {
    doc.Editor.WriteMessage("\nTL: Đã huỷ.\n");
    return;
   }
   if (selection.Status != PromptStatus.OK || selection.Value == null || selection.Value.Count == 0) {
    doc.Editor.WriteMessage("\n" + TotalLengthService.EmptyMessage + "\n");
    Application.ShowAlertDialog(TotalLengthService.EmptyMessage);
    return;
   }
   var lengths = new List<double>();
   using (Transaction tr = doc.TransactionManager.StartTransaction()) {
    foreach (ObjectId id in selection.Value.GetObjectIds()) {
     Curve curve = tr.GetObject(id, OpenMode.ForRead, false) as Curve;
     if (curve == null) continue;
     try { lengths.Add(curve.GetDistanceAtParameter(curve.EndParam)); }
     catch (CadRt.Exception) { }
    }
   }
   string message = TotalLengthService.Message(TotalLengthService.Sum(lengths));
   // Ghi ca ra dong lenh: mot so may tat hop thoai (FILEDIA/CMDECHO), khi do
   // nguoi dung van thay ket qua thay vi tuong lenh khong chay.
   doc.Editor.WriteMessage("\n" + message + "\n");
   Application.ShowAlertDialog(message);
  }
 }
}
