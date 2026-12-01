using System;
using System.Collections.Generic;
#if AUTOCAD
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
#elif ZWCAD
using ZwSoft.ZwCAD.DatabaseServices;
using ZwSoft.ZwCAD.Geometry;
#elif GSTARCAD
using Gssoft.Gscad.DatabaseServices;
using Gssoft.Gscad.Geometry;
#endif

namespace Tgirrr.CadLisp {
  /// <summary>
  /// Goi DrawOrderTable + Wipeout an toan cho 3 host (AutoCAD / ZWCAD / GstarCAD).
  ///
  /// Ly do ton tai file nay: bo API DrawOrderTable khac nhau giua cac ban CAD, goi
  /// truc tiep se khong bien dich duoc o moi khung dich. Da xac minh bang cach build
  /// thu voi DLL trong Reference\ (Cad2023\net48, Cad2026\net8.0, Cad2027):
  ///
  ///   API                                         net48   net8.0   net10.0
  ///   DrawOrderTable.MoveToBottom(ObjectIdCollection)   OK     OK       OK
  ///   DrawOrderTable.MoveToTop(ObjectIdCollection)      OK     OK       OK
  ///   DrawOrderTable.MoveAbove(ObjectIdCollection,id)   OK     OK       OK
  ///   DrawOrderTable.Remove(...)                       KHONG CO o ca 3 ban
  ///   Wipeout.SetFrom(polyline, normal, dir)           KHONG CO o ca 3 ban
  ///   Wipeout.SetFrom(Point2dCollection, normal)       OK     OK       OK
  ///
  /// Nen: (1) khong dung Remove — don draw order bang MoveToBottom/MoveAbove cho
  /// wipeout va van dung cho duong bao cu; (2) tao wipeout tu Point2dCollection 4 dinh.
  /// </summary>
  internal static class DrawOrderCompat {
    static ObjectIdCollection ToCollection(IList<ObjectId> ids) {
      var collection = new ObjectIdCollection();
      if (ids == null) return collection;
      for (int i = 0; i < ids.Count; i++) {
        if (!ids[i].IsNull) collection.Add(ids[i]);
      }
      return collection;
    }

    /// <summary>Dua cac ObjectId xuong CUOI draw order (bi moi thu khac che).</summary>
    internal static void MoveToBottom(DrawOrderTable order, IList<ObjectId> ids) {
      if (order == null || ids == null || ids.Count == 0) return;
      order.MoveToBottom(ToCollection(ids));
    }

    /// <summary>Dua cac ObjectId len TREN cung cua draw order (che moi thu khac).</summary>
    internal static void MoveToTop(DrawOrderTable order, IList<ObjectId> ids) {
      if (order == null || ids == null || ids.Count == 0) return;
      order.MoveToTop(ToCollection(ids));
    }

    /// <summary>Dua cac ObjectId len ngay TREN doi tuong moc (ho tro ca 3 ban).</summary>
    internal static void MoveAbove(DrawOrderTable order, IList<ObjectId> ids, ObjectId target) {
      if (order == null || ids == null || ids.Count == 0 || target.IsNull) return;
      order.MoveAbove(ToCollection(ids), target);
    }

    /// <summary>
    /// Hinh dang wipeout tu 4 dinh (da lam kin). AutoCAD khong co overload nhan
    /// Polyline tren ca 3 ban, nen truyen thang Point2dCollection.
    /// </summary>
    internal static Point2dCollection ToPointCollection(double minX, double minY, double maxX, double maxY) {
      var points = new Point2dCollection();
      points.Add(new Point2d(minX, minY));
      points.Add(new Point2d(maxX, minY));
      points.Add(new Point2d(maxX, maxY));
      points.Add(new Point2d(minX, maxY));
      return points;
    }
  }
}
