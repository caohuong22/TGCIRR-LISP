using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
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

namespace Tgirrr.CadLisp
{
    internal static class PipeLayers
    {
        const string Prefix = "TGPIPE_";

        internal static List<LayerEntry> Plan(string diameters, string layerPattern, string labelPattern, string color)
        {
            if (!layerPattern.Contains("{d}") || !labelPattern.Contains("{d}"))
                throw new ArgumentException("Cả hai mẫu phải chứa {d} để phân biệt đường kính.");
            if (!int.TryParse(color, out int aci) || aci < 1 || aci > 255)
                throw new ArgumentException("Màu ACI phải từ 1 đến 255.");
            var sizes = new SortedSet<int>();
            foreach (string token in Regex.Split(diameters.Trim(), @"[,;\s]+"))
            {
                if (!int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out int size) || size < 1)
                    throw new ArgumentException("Nhập đường kính nguyên dương, ví dụ 32, 40, 63.");
                sizes.Add(size);
            }
            return sizes.Select(size => {
                string d = size.ToString(CultureInfo.InvariantCulture);
                string layer = layerPattern.Trim().Replace("{d}", d);
                string label = labelPattern.Trim().Replace("{d}", d);
                if (layer.Length > 255 || label.Length > 64 || label.Any(char.IsControl))
                    throw new ArgumentException("Tên layer hoặc chữ trên nét quá dài hoặc chứa ký tự điều khiển.");
                SymbolUtilityServices.ValidateSymbolName(layer, false);
                SymbolUtilityServices.ValidateSymbolName(Prefix + label, false);
                return new LayerEntry(layer, aci.ToString(), Prefix + label);
            }).ToList();
        }

        static bool LegacyPattern(LinetypeTableRecord type, string label, ObjectId standard)
        {
            double gap = 3 + label.Length * 2.5;
            return type.NumDashes == 3 && type.AsciiDescription == label &&
                type.DashLengthAt(0) == 15 && type.DashLengthAt(1) == -2 &&
                type.DashLengthAt(2) == -gap && type.ShapeStyleAt(2) == standard &&
                type.TextAt(2) == label && type.ShapeScaleAt(2) == 2.5 &&
                type.ShapeOffsetAt(2).IsEqualTo(new Vector2d(0, -1.25)) &&
                type.ShapeRotationAt(2) == 0;
        }

        internal static void Apply(Database db, IList<LayerEntry> plan)
        {
            using (var tr = db.TransactionManager.StartTransaction())
            using (var source = new Database(true, true))
            {
                var types = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
                var styles = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
                var style = (TextStyleTableRecord)tr.GetObject(styles["Standard"], OpenMode.ForRead);
                var toBuild = plan.Where(row => !types.Has(row.Linetype) || LegacyPattern(
                    (LinetypeTableRecord)tr.GetObject(types[row.Linetype], OpenMode.ForRead),
                    row.Linetype.Substring(Prefix.Length), style.ObjectId)).ToList();
                if (toBuild.Count > 0)
                {
                    // Let the CAD LIN reader encode upright rotation, including on reversed paths.
                    // A single ASCII template also supports Unicode labels via SetTextAt.
                    string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".lin");
                    try
                    {
                        System.IO.File.WriteAllText(path, "*TGL_PATTERN,TGL\r\nA,24,-1.5,[\"D\",Standard,S=2,U=0],-8\r\n");
                        source.LoadLineTypeFile("TGL_PATTERN", path);
                    }
                    finally { System.IO.File.Delete(path); }
                    using (var build = source.TransactionManager.StartTransaction())
                    {
                        var table = (LinetypeTable)build.GetObject(source.LinetypeTableId, OpenMode.ForWrite);
                        var template = (LinetypeTableRecord)build.GetObject(table["TGL_PATTERN"], OpenMode.ForRead);
                        foreach (var row in toBuild)
                        {
                            string label = row.Linetype.Substring(Prefix.Length);
                            var type = (LinetypeTableRecord)template.Clone();
                            type.Name = row.Linetype;
                            table.Add(type);
                            build.AddNewlyCreatedDBObject(type, true);
                            type.AsciiDescription = label;
                            using (var probe = new DBText { TextStyleId = style.ObjectId, TextString = label,
                                Height = 2, WidthFactor = style.XScale, Oblique = style.ObliquingAngle })
                            {
                                var box = probe.GeometricExtents;
                                double after = 1.5 + box.MaxPoint.X - box.MinPoint.X;
                                type.SetTextAt(1, label);
                                type.SetShapeScaleAt(1, style.TextSize > 0 ? 2 / style.TextSize : 2);
                                type.SetShapeOffsetAt(1, new Vector2d(-box.MinPoint.X, -(box.MinPoint.Y + box.MaxPoint.Y) / 2));
                                type.SetDashLengthAt(2, -after);
                                type.PatternLength = 24 + 1.5 + after;
                            }
                        }
                        build.Commit();
                    }
                    // Import the drawing's own style before cloning the completed records back.
                    db.WblockCloneObjects(new ObjectIdCollection(new[] { style.ObjectId }), source.TextStyleTableId,
                        new IdMapping(), DuplicateRecordCloning.Replace, false);
                    using (var read = source.TransactionManager.StartTransaction())
                    {
                        var table = (LinetypeTable)read.GetObject(source.LinetypeTableId, OpenMode.ForRead);
                        source.WblockCloneObjects(new ObjectIdCollection(toBuild.Select(row => table[row.Linetype]).ToArray()),
                            db.LinetypeTableId, new IdMapping(), DuplicateRecordCloning.Replace, false);
                        read.Commit();
                    }
                }
                foreach (var row in plan)
                {
                    LayerSetCommands.EnsureLayer(db, tr, row, out bool missing);
                    if (missing) throw new InvalidOperationException("Thiếu kiểu nét " + row.Linetype);
                }
                tr.Commit();
            }
        }
        static bool IsPipe(LayerTableRecord layer, LinetypeTableRecord type)
        {
            return type.Name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)
                || Regex.IsMatch(layer.Name, @"^(TG-(MAIN PIPE|DRIP)$|(?:TG-)?(?:PIPE|HDPE|LDPE|ỐNG)[ _-]*(?:D|DN)?\s*\d)", RegexOptions.IgnoreCase)
                || Regex.IsMatch(type.Name, @"^(HDPE|LDPE)[ _-]*\d", RegexOptions.IgnoreCase);
        }

        internal static List<ObjectId> UsedLayers(Database db, ObjectId[] selected)
        {
            var found = new Dictionary<string, ObjectId>(StringComparer.OrdinalIgnoreCase);
            using (var tr = db.TransactionManager.StartTransaction())
            {
                foreach (var id in selected)
                {
                    var curve = tr.GetObject(id, OpenMode.ForRead) as Curve;
                    if (curve == null || found.ContainsKey(curve.Layer)) continue;
                    var layer = (LayerTableRecord)tr.GetObject(curve.LayerId, OpenMode.ForRead);
                    var type = (LinetypeTableRecord)tr.GetObject(layer.LinetypeObjectId, OpenMode.ForRead);
                    if (IsPipe(layer, type)) found.Add(layer.Name, layer.ObjectId);
                }
            }
            return found.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase).Select(x => x.Value).ToList();
        }

        internal static void Legend(Database db, List<ObjectId> layers, Point3d origin, Matrix3d ucs)
        {
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var blocks = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForWrite);
                var block = new BlockTableRecord { Name = "*U" };
                blocks.Add(block);
                tr.AddNewlyCreatedDBObject(block, true);
                var rows = layers.Select(id => (LayerTableRecord)tr.GetObject(id, OpenMode.ForRead)).ToList();
                double height = db.Textsize > 0 ? db.Textsize : 2.5;
                double length = 22 * height;
                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    double y = -3 * i * height;
                    var line = new Line(new Point3d(0, y, 0), new Point3d(length, y, 0));
                    line.SetDatabaseDefaults(db);
                    line.LayerId = row.ObjectId;
                    line.ColorIndex = 256;
                    line.LinetypeId = db.ByLayerLinetype;
                    var type = (LinetypeTableRecord)tr.GetObject(row.LinetypeObjectId, OpenMode.ForRead);
                    if (type.PatternLength > 0) line.LinetypeScale = length / (2 * type.PatternLength * db.Ltscale);
                    block.AppendEntity(line);
                    tr.AddNewlyCreatedDBObject(line, true);
                    var label = new DBText();
                    label.SetDatabaseDefaults(db);
                    label.Layer = "0";
                    label.Position = new Point3d(length + 2 * height, y - height / 2, 0);
                    label.Height = height;
                    label.TextString = row.Name;
                    block.AppendEntity(label);
                    tr.AddNewlyCreatedDBObject(label, true);
                }
                var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);
                var reference = new BlockReference(origin, block.ObjectId);
                reference.SetDatabaseDefaults(db);
                reference.TransformBy(ucs);
                space.AppendEntity(reference);
                tr.AddNewlyCreatedDBObject(reference, true);
                tr.Commit();
            }
        }
    }
}
