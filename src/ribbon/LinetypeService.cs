#if AUTOCAD
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.ApplicationServices;
#elif ZWCAD
using ZwSoft.ZwCAD.DatabaseServices;
using ZwSoft.ZwCAD.ApplicationServices;
#elif GSTARCAD
using Gssoft.Gscad.DatabaseServices;
using Gssoft.Gscad.ApplicationServices;
#endif
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
namespace Tgirrr.CadLisp {
 internal static class LinetypeService {
  internal static string DefaultPath { get { var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"TGIRR CAD LISP");Directory.CreateDirectory(dir);return Path.Combine(dir,"TGIRR_Linetypes.lin"); } }
  internal static string HdpePath {
   get {
    var path = Path.Combine(Path.GetDirectoryName(DefaultPath), "HDPE.lin");
    bool replacing = File.Exists(path);
    if (replacing) {
     using (var hash = System.Security.Cryptography.SHA256.Create())
     using (var input = File.OpenRead(path)) {
      // Upgrade only the original, unedited HDPE preset library.
      if (BitConverter.ToString(hash.ComputeHash(input)).Replace("-", "") != "5EE2E8F2FC79E677DA0C7BB686363E2704B9AD75179FB4B2E1F581848386293C") return path;
     }
    }
    var staged = path + "." + Guid.NewGuid().ToString("N");
    try {
     using (var resource = typeof(LinetypeService).Assembly.GetManifestResourceStream("TGIRR.HDPE.lin"))
     using (var output = File.Create(staged)) resource.CopyTo(output);
     if (replacing) File.Replace(staged, path, null);
     else try { File.Move(staged, path); }
     catch (IOException) when (File.Exists(path)) { }
    } finally { if (File.Exists(staged)) File.Delete(staged); }
    return path;
   }
  }
  internal static List<LinetypeDefinition> Library() {
   return Read(DefaultPath).Concat(Read(HdpePath)).GroupBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
       .Select(group => group.First()).ToList();
  }
  internal static string Definition(string name,string description,double dash,double before,string text,string style,double y,double scale,double after){return LinetypeFile.Definition(name,description,dash,before,text,style,y,scale,after);}
  internal static List<LinetypeDefinition> Read(string path){return LinetypeFile.Read(path);}
  internal static void Save(string path,string name,string definition){LinetypeFile.Save(path,name,definition);}
  internal static List<string> DrawingNames(Document doc){return DrawingNamesAll(doc).Where(n=>n!="ByLayer"&&n!="ByBlock"&&n!="Continuous").ToList();}
  internal static List<string> DrawingNamesAll(Document doc){using(doc.LockDocument())using(var tr=doc.TransactionManager.StartTransaction()){var table=(LinetypeTable)tr.GetObject(doc.Database.LinetypeTableId,OpenMode.ForRead);return table.Cast<CadDb.ObjectId>().Select(id=>((LinetypeTableRecord)tr.GetObject(id,OpenMode.ForRead)).Name).OrderBy(n=>n).ToList();}}
  internal static Extents3d MeasureLabel(TextStyleTableRecord style, string label, double scale)
  {
   using (var probe = new DBText { TextStyleId = style.ObjectId, TextString = label,
       Height = scale * (style.TextSize > 0 ? style.TextSize : 1),
       WidthFactor = style.XScale, Oblique = style.ObliquingAngle })
    return probe.GeometricExtents;
  }

  internal static void BalancePipe(Transaction tr, ObjectId id, bool requested = false)
  {
   var type = (LinetypeTableRecord)tr.GetObject(id, OpenMode.ForRead);
   if (!requested && !Regex.IsMatch(type.Name, @"^(TGPIPE_|HDPE[ _-]*[0-9]+$)", RegexOptions.IgnoreCase)) return;
   if (type.IsDependent || type.NumDashes != 3 || type.DashLengthAt(0) <= 0 ||
       type.DashLengthAt(1) >= 0 || type.DashLengthAt(2) >= 0 ||
       !type.ShapeStyleAt(0).IsNull || !type.ShapeStyleAt(2).IsNull ||
       type.ShapeStyleAt(1).IsNull || type.ShapeRotationAt(1) != 0) return;
   var label = type.TextAt(1);
   if (string.IsNullOrWhiteSpace(label)) return;
   var style = (TextStyleTableRecord)tr.GetObject(type.ShapeStyleAt(1), OpenMode.ForRead);
   var box = MeasureLabel(style, label, type.ShapeScaleAt(1));
   double width = box.MaxPoint.X - box.MinPoint.X;
   if (!(width > 0)) return;
   double after = -type.DashLengthAt(1) + width;
   double length = type.DashLengthAt(0) - type.DashLengthAt(1) + after;
   var offset = new CadGeo.Vector2d(-box.MinPoint.X, -(box.MinPoint.Y + box.MaxPoint.Y) / 2);
   if (type.ShapeOffsetAt(1).IsEqualTo(offset) && Math.Abs(type.DashLengthAt(2) + after) < 1e-9 &&
       Math.Abs(type.PatternLength - length) < 1e-9) return;
   if (!type.IsWriteEnabled) type.UpgradeOpen();
   type.SetShapeOffsetAt(1, offset);
   type.SetDashLengthAt(2, -after);
   type.PatternLength = length;
  }

  internal static void LoadLibrary(Document doc, string path, IEnumerable<string> names)
  {
   var db = doc.Database;
   using (doc.LockDocument())
   using (var tr = db.TransactionManager.StartTransaction())
   {
    var types = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
    foreach (var name in names)
    {
     if (!types.Has(name)) db.LoadLineTypeFile(name, path);
     BalancePipe(tr, types[name]);
    }
    tr.Commit();
   }
   doc.Editor.Regen();
  }

  internal static void LoadAll(string path)
  {
   var definitions = Read(path);
   if (definitions.Count == 0) throw new InvalidOperationException("File LIN không có định nghĩa được hỗ trợ.");
   LoadLibrary(CadApp.DocumentManager.MdiActiveDocument, path, definitions.Select(item => item.Name));
  }
  internal static string NextName(Document doc, string desired, string path)
  {
   var names = new HashSet<string>(DrawingNamesAll(doc), StringComparer.OrdinalIgnoreCase);
   if (File.Exists(path))
    foreach (var line in File.ReadLines(path))
     if (line.TrimStart().StartsWith("*")) names.Add(line.Trim().Substring(1).Split(',')[0].Trim());
   if (!names.Contains(desired)) return desired;
   for (int i = 2; ; i++)
   {
    string candidate = desired + "_V" + i;
    if (!names.Contains(candidate)) return candidate;
   }
  }
  internal static List<string> AffectedLayers(Document doc, string name)
  {
   using (var tr = doc.TransactionManager.StartTransaction())
   {
    var db = doc.Database;
    var types = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
    if (!types.Has(name)) return new List<string>();
    var id = types[name];
    var layers = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
    return layers.Cast<ObjectId>().Select(i => (LayerTableRecord)tr.GetObject(i, OpenMode.ForRead))
        .Where(layer => layer.LinetypeObjectId == id).Select(layer => layer.Name).ToList();
   }
  }

  internal static void Update(Document doc, string path, string name, string definition, string style, bool hasText, bool autoBalance = false)
  {
   var db = doc.Database;
   string staged = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), Guid.NewGuid().ToString("N") + ".lin");
   bool existed = File.Exists(path);
   string backup = staged + ".bak";
   bool installed = false;
   try
   {
    if (existed) File.Copy(path, staged);
    Save(staged, name, definition);
    using (doc.LockDocument())
    using (var tr = db.TransactionManager.StartTransaction())
    using (var source = new Database(true, true))
    {
     var table = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
     if (table.Has(name))
     {
      var record = (LinetypeTableRecord)tr.GetObject(table[name], OpenMode.ForRead);
      if (record.IsDependent || record.ObjectId == db.ByLayerLinetype || record.ObjectId == db.ByBlockLinetype ||
          record.ObjectId == db.ContinuousLinetype) throw new InvalidOperationException("Không thể sửa nét hệ thống hoặc nét của Xref.");
     }
     if (hasText)
     {
      var styles = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
      if (!styles.Has(style)) throw new InvalidOperationException("Không tìm thấy Text Style: " + style);
      db.WblockCloneObjects(new ObjectIdCollection(new[] { styles[style] }), source.TextStyleTableId,
          new IdMapping(), DuplicateRecordCloning.Replace, false);
     }
     source.LoadLineTypeFile(name, staged);
     using (var read = source.TransactionManager.StartTransaction())
     {
      var records = (LinetypeTable)read.GetObject(source.LinetypeTableId, OpenMode.ForRead);
      source.WblockCloneObjects(new ObjectIdCollection(new[] { records[name] }), db.LinetypeTableId,
          new IdMapping(), DuplicateRecordCloning.Replace, false);
      read.Commit();
     }
     if (autoBalance && hasText) BalancePipe(tr, table[name], true);
     if (existed) File.Replace(staged, path, backup);
     else File.Move(staged, path);
     installed = true;
     tr.Commit();
    }
   }
   catch
   {
    if (installed)
    {
     if (existed) File.Replace(backup, path, null);
     else File.Delete(path);
    }
    throw;
   }
   finally
   {
    if (File.Exists(staged)) File.Delete(staged);
   }
   if (File.Exists(backup)) File.Delete(backup);
  }

  internal static int ReplaceAssignments(Document doc,string name,string oldName,bool selectedOnly){var db=doc.Database;using(doc.LockDocument()){CadDb.ObjectId[] ids;if(selectedOnly){var s=doc.Editor.SelectImplied();ids=s.Status==CadEd.PromptStatus.OK?s.Value.GetObjectIds():new CadDb.ObjectId[0];}else{using(var tr0=db.TransactionManager.StartTransaction()){var blocks=(BlockTable)tr0.GetObject(db.BlockTableId,OpenMode.ForRead);var all=new List<CadDb.ObjectId>();foreach(var bid in blocks){var btr=(BlockTableRecord)tr0.GetObject(bid,OpenMode.ForRead);if(btr.IsLayout)all.AddRange(btr.Cast<CadDb.ObjectId>());}ids=all.ToArray();}}
    int count=0;using(var tr=db.TransactionManager.StartTransaction()){foreach(var id in ids){var e=tr.GetObject(id,OpenMode.ForRead,false) as Entity;if(e!=null&&string.Equals(e.Linetype,oldName,StringComparison.OrdinalIgnoreCase)){e.UpgradeOpen();e.Linetype=name;count++;}}tr.Commit();}return count;}}
 }
}
