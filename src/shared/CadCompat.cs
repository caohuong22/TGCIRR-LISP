#if AUTOCAD
global using CadApp = Autodesk.AutoCAD.ApplicationServices.Application;
global using CadDb = Autodesk.AutoCAD.DatabaseServices;
global using CadEd = Autodesk.AutoCAD.EditorInput;
global using CadGeo = Autodesk.AutoCAD.Geometry;
global using CadRt = Autodesk.AutoCAD.Runtime;
global using CadWin = Autodesk.AutoCAD.Windows;
#elif ZWCAD
global using CadApp = ZwSoft.ZwCAD.ApplicationServices.Core.Application;
global using CadDb = ZwSoft.ZwCAD.DatabaseServices;
global using CadEd = ZwSoft.ZwCAD.EditorInput;
global using CadGeo = ZwSoft.ZwCAD.Geometry;
global using CadRt = ZwSoft.ZwCAD.Runtime;
global using CadWin = ZwSoft.ZwCAD.Windows;
#elif GSTARCAD
global using CadApp = Gssoft.Gscad.ApplicationServices.Core.Application;
global using CadDb = Gssoft.Gscad.DatabaseServices;
global using CadEd = Gssoft.Gscad.EditorInput;
global using CadGeo = Gssoft.Gscad.Geometry;
global using CadRt = Gssoft.Gscad.Runtime;
global using CadWin = Gssoft.Gscad.Windows;
#endif

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Thong tin host CAD dang chay (dung chung 1 ma nguon cho AutoCAD / ZWCAD / GstarCAD).
 /// </summary>
 internal static class CadHost {
#if AUTOCAD
  internal const string Name = "AutoCAD";
#elif ZWCAD
  internal const string Name = "ZWCAD";
#elif GSTARCAD
  internal const string Name = "GstarCAD";
#else
  internal const string Name = "AutoCAD";
#endif

  /// <summary>Lenh nap lai toan bo Lisp + plugin .NET cua TGIRR.</summary>
  internal const string ReloadCommand = "TGIRRLOAD";
 }

 /// <summary>
 /// Lop tuong thich khoi tao doi tuong CAD giua 3 host (vi du ZWCAD chi co ctor rong
 /// cho Line/Polyline va Plane can goc + vector phap tuyen).
 /// </summary>
 internal static class CadCompat {
  internal static CadDb.Line NewLine(CadGeo.Point3d start, CadGeo.Point3d end) {
#if ZWCAD
   return new CadDb.Line { StartPoint = start, EndPoint = end };
#else
   return new CadDb.Line(start, end);
#endif
  }

  internal static CadDb.Polyline NewPolyline(int capacity) {
#if ZWCAD
   return new CadDb.Polyline();
#else
   return new CadDb.Polyline(capacity);
#endif
  }

  internal static CadGeo.Plane NewPlane() {
#if ZWCAD
   return new CadGeo.Plane(new CadGeo.Point3d(0, 0, 0), new CadGeo.Vector3d(0, 0, 1));
#else
   return new CadGeo.Plane();
#endif
  }
 }
}
