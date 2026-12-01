#if AUTOCAD
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;
#elif ZWCAD
using ZwSoft.ZwCAD.ApplicationServices;
using ZwSoft.ZwCAD.Runtime;
#elif GSTARCAD
using Gssoft.Gscad.ApplicationServices;
using Gssoft.Gscad.Runtime;
#endif

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Lệnh TNET: mở hộp thoại tạo/chỉnh sửa nét vẽ có chữ.
 /// Cho phép gõ TNET trực tiếp tại dòng lệnh AutoCAD, ngoài nút Ribbon.
 /// </summary>
 public sealed class LinetypeCommands {
  [CommandMethod("TGIRRTNET", CommandFlags.UsePickSet | CommandFlags.Redraw)]
  public void Run() {
   CadApp.ShowModalWindow(new LinetypeManager(CadApp.DocumentManager.MdiActiveDocument));
  }
 }
}