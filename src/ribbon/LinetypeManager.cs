using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
#if AUTOCAD
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
#elif ZWCAD
using ZwSoft.ZwCAD.ApplicationServices;
using ZwSoft.ZwCAD.DatabaseServices;
using ZwSoft.ZwCAD.EditorInput;
#elif GSTARCAD
using Gssoft.Gscad.ApplicationServices;
using Gssoft.Gscad.DatabaseServices;
using Gssoft.Gscad.EditorInput;
#endif
using Microsoft.Win32;

namespace Tgirrr.CadLisp
{
    internal sealed class LinetypeManager : Window
    {
        readonly Document doc;
        readonly TextBox filter = new TextBox();
        readonly ListBox types = new ListBox();
        readonly ListBox layers = new ListBox();
        readonly TextBlock detail = new TextBlock { TextWrapping = TextWrapping.Wrap };
        readonly TextBlock sample = new TextBlock { FontFamily = new System.Windows.Media.FontFamily("Consolas"), TextWrapping = TextWrapping.Wrap };
        readonly Dictionary<string, List<string>> usage = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, string> samples = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        readonly List<string> layerNames = new List<string>();
        readonly List<ObjectId> direct = new List<ObjectId>();
        string Current { get { return types.SelectedItem as string; } }

        internal LinetypeManager(Document document)
        {
            doc = document;
            Title = "TNET · Quản lý nét trong bản vẽ";
            Width = 780;
            Height = 570;
            MinWidth = 640;
            MinHeight = 500;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            PaletteTheme.ApplyDialogTheme(this);
            var root = new DockPanel { Margin = new Thickness(16) };
            var top = new StackPanel();
            top.Children.Add(new Label { Content = "Tìm kiểu nét trong DWG" });
            top.Children.Add(filter);
            DockPanel.SetDock(top, Dock.Top);
            root.Children.Add(top);
            var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
            Add(actions, "Thêm nét", () => Edit(false));
            Add(actions, "Sửa / sao chép", () => Edit(true));
            Add(actions, "Tra từ đối tượng", Inspect);
            Add(actions, "Chọn đối tượng dùng trực tiếp", SelectDirect);
            Add(actions, "Gán cho đối tượng", AssignObjects);
            Add(actions, "Gán cho layer…", AssignLayer);
            Add(actions, "Căn trên đối tượng…", Fit);
            DockPanel.SetDock(actions, Dock.Bottom);
            root.Children.Add(actions);
            var columns = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            columns.ColumnDefinitions.Add(new ColumnDefinition());
            columns.ColumnDefinitions.Add(new ColumnDefinition());
            columns.Children.Add(types);
            var right = new DockPanel { Margin = new Thickness(14, 0, 0, 0) };
            Grid.SetColumn(right, 1);
            columns.Children.Add(right);
            foreach (var item in new FrameworkElement[] { sample, detail, new Label { Content = "Layer đang dùng nét này" } })
            {
                DockPanel.SetDock(item, Dock.Top);
                right.Children.Add(item);
            }
            right.Children.Add(layers);
            root.Children.Add(columns);
            var tabs = new TabControl();
            tabs.Items.Add(new TabItem { Header = "Nét trong bản vẽ", Content = root });
            var library = new DockPanel { Margin = new Thickness(16) };
            var presets = new ListBox();
            var buttons = new WrapPanel();
            Add(buttons, "Nạp vào bản vẽ", () => {
                var preset = presets.SelectedItem as LinetypeDefinition;
                if (preset == null) return;
                LinetypeService.LoadLibrary(doc, preset.SourcePath, new[] { preset.Name });
                filter.Clear();
                Reload(preset.Name);
                tabs.SelectedIndex = 0;
            });
            DockPanel.SetDock(buttons, Dock.Bottom);
            library.Children.Add(buttons);
            library.Children.Add(presets);
            var libraryTab = new TabItem { Header = "Thư viện nét của anh", Content = library };
            tabs.SelectionChanged += (s,e) => {
                if (e.OriginalSource == tabs && tabs.SelectedItem == libraryTab) {
                    presets.ItemsSource = LinetypeService.Library();
                    presets.SelectedIndex = 0;
                }
            };
            tabs.Items.Add(libraryTab);
            Content = tabs;
            types.SelectionChanged += (s, e) => ShowUsage();
            filter.TextChanged += (s, e) => Filter(Current);
            Reload(null);
        }

        void Add(Panel panel, string title, Action action)
        {
            var b = PaletteTheme.MakeButton(title, false);
            b.MinWidth = 0;
            b.Margin = new Thickness(2);
            b.Padding = new Thickness(8, 5, 8, 5);
            b.Click += (s, e) => {
                try { action(); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "TNET"); }
            };
            panel.Children.Add(b);
        }

        void Reload(string preferred)
        {
            usage.Clear();
            samples.Clear();
            layerNames.Clear();
            using (var tr = doc.TransactionManager.StartTransaction())
            {
                var db = doc.Database;
                var table = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
                foreach (ObjectId id in table)
                {
                    var record = (LinetypeTableRecord)tr.GetObject(id, OpenMode.ForRead);
                    usage[record.Name] = new List<string>();
                    var pattern = new List<string>();
                    var unit = record.PatternLength / 24;
                    for (int i = 0; i < record.NumDashes; i++)
                    {
                        double d = record.DashLengthAt(i);
                        string t = record.ShapeStyleAt(i).IsNull || record.ShapeNumberAt(i) != 0 ? "" : record.TextAt(i);
                        int width = unit > 0 ? Math.Max(1, (int)Math.Min(24, Math.Round(Math.Abs(d) / unit))) : 1;
                        pattern.Add((t ?? "") + (d == 0 ? "·" : new string(d > 0 ? '━' : ' ', width)));
                    }
                    samples[record.Name] = (pattern.Count == 0 ? "" : string.Concat(Enumerable.Repeat(string.Concat(pattern), 3)) + "\n") + record.AsciiDescription;
                }
                var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                foreach (ObjectId id in lt)
                {
                    var l = (LayerTableRecord)tr.GetObject(id, OpenMode.ForRead);
                    if (!l.IsDependent) layerNames.Add(l.Name);
                    var rec = (LinetypeTableRecord)tr.GetObject(l.LinetypeObjectId, OpenMode.ForRead);
                    usage[rec.Name].Add(l.Name);
                }
            }
            Filter(preferred);
        }

        void Filter(string preferred)
        {
            var names = usage.Keys.Where(n => n.IndexOf(filter.Text, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(n => n).ToList();
            types.ItemsSource = names;
            types.SelectedItem = names.FirstOrDefault(n => string.Equals(n, preferred, StringComparison.OrdinalIgnoreCase)) ?? names.FirstOrDefault();
        }

        void ShowUsage()
        {
            direct.Clear();
            string n = Current;
            layers.ItemsSource = n == null ? null : usage[n].OrderBy(x => x);
            sample.Text = n == null ? "" : samples[n];
            detail.Text = n == null ? "" : n;
        }

        void SelectDirect()
        {
            if (Current == null) return;
            direct.Clear();
            using (var tr = doc.TransactionManager.StartTransaction())
            {
                var space = (BlockTableRecord)tr.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForRead);
                foreach (ObjectId id in space)
                {
                    var entity = tr.GetObject(id, OpenMode.ForRead) as Entity;
                    if (entity != null && string.Equals(entity.Linetype, Current, StringComparison.OrdinalIgnoreCase)) direct.Add(id);
                }
            }
            if (direct.Count == 0) { detail.Text = "Không có đối tượng gán trực tiếp trong không gian hiện tại."; return; }
            doc.Editor.SetImpliedSelection(direct.ToArray());
            Close();
        }

        T Prompt<T>(Func<T> action)
        {
            using (doc.Editor.StartUserInteraction(new System.Windows.Interop.WindowInteropHelper(this).Handle))
                return action();
        }

        void Inspect()
        {
            var pick = Prompt(() => doc.Editor.GetEntity("\nChọn đối tượng để tra nét: "));
            if (pick.Status != PromptStatus.OK) return;
            using (var tr = doc.TransactionManager.StartTransaction())
            {
                var ent = (Entity)tr.GetObject(pick.ObjectId, OpenMode.ForRead);
                var n = ent.Linetype;
                bool inherited = ent.LinetypeId == doc.Database.ByLayerLinetype;
                if (inherited)
                {
                    var l = (LayerTableRecord)tr.GetObject(ent.LayerId, OpenMode.ForRead);
                    n = ((LinetypeTableRecord)tr.GetObject(l.LinetypeObjectId, OpenMode.ForRead)).Name;
                }
                filter.Clear();
                types.SelectedItem = n;
                detail.Text = n + " · " + (inherited ? "ByLayer · " : "Thuộc tính đối tượng · ") + ent.Layer;
            }
        }

        void Edit(bool existing)
        {
            LinetypeDefinition definition = null;
            if (existing)
            {
                if (Current == null) return;
                definition = LinetypeService.Library()
                    .FirstOrDefault(d => string.Equals(d.Name, Current, StringComparison.OrdinalIgnoreCase));
                if (definition == null)
                {
                    var dlg = new OpenFileDialog { Filter = "Thư viện nét (*.lin)|*.lin", Title = "Chọn file LIN nguồn của nét " + Current };
                    if (dlg.ShowDialog(this) != true) return;
                    definition = LinetypeService.Read(dlg.FileName).FirstOrDefault(d => string.Equals(d.Name, Current, StringComparison.OrdinalIgnoreCase));
                    if (definition == null) throw new InvalidOperationException("File đã chọn không có mẫu nét được hỗ trợ mang tên " + Current);
                }
            }
            var editor = new LinetypeWindow { Owner = this };
            if (definition != null) editor.ApplyDef(definition);
            editor.ShowDialog();
            Reload(editor.SavedName ?? Current);
        }

        bool Confirm(string text) { return MessageBox.Show(this, text, "TNET", MessageBoxButton.OKCancel) == MessageBoxResult.OK; }

        void AssignObjects()
        {
            string name = Current;
            if (name == null) return;
            var selection = Prompt(() => doc.Editor.GetSelection());
            if (selection.Status != PromptStatus.OK) return;
            var ids = selection.Value.GetObjectIds();
            if (!Confirm("Gán nét " + name + " cho " + ids.Length + " đối tượng?")) return;
            using (doc.LockDocument())
            using (var tr = doc.TransactionManager.StartTransaction())
            {
                foreach (var id in ids) ((Entity)tr.GetObject(id, OpenMode.ForWrite)).Linetype = name;
                tr.Commit();
            }
            doc.Editor.Regen();
        }

        void AssignLayer()
        {
            var n = Current;
            if (n == null) return;
            var dlg = new Window { Title = "Gán nét " + n + " cho layer", Width = 350, Height = 420, Owner = this, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            PaletteTheme.ApplyDialogTheme(dlg);
            var list = new ListBox { ItemsSource = layerNames.OrderBy(s => s) };
            var panel = new DockPanel { Margin = new Thickness(10) };
            var ok = PaletteTheme.MakeButton("Áp dụng cho layer đã chọn", true);
            ok.Margin = new Thickness(0, 8, 0, 0);
            ok.Click += (s, e) => { if (list.SelectedItem != null) dlg.DialogResult = true; };
            DockPanel.SetDock(ok, Dock.Bottom);
            panel.Children.Add(ok);
            panel.Children.Add(list);
            dlg.Content = panel;
            if (dlg.ShowDialog() != true) return;
            using (doc.LockDocument())
            using (var tr = doc.TransactionManager.StartTransaction())
            {
                var db = doc.Database;
                var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                var table = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
                var id = table[n];
                if (id == db.ByLayerLinetype || id == db.ByBlockLinetype) throw new InvalidOperationException("Hãy chọn kiểu nét cụ thể cho layer.");
                ((LayerTableRecord)tr.GetObject(lt[(string)list.SelectedItem], OpenMode.ForWrite)).LinetypeObjectId = id;
                tr.Commit();
            }
            doc.Editor.Regen();
            Reload(n);
        }

        void Fit()
        {
            Prompt(() => {
                var pick = doc.Editor.GetEntity("\nChọn đường thẳng hoặc polyline để căn nét: ");
                if (pick.Status != PromptStatus.OK) return false;
                using (doc.LockDocument())
                using (var tr = doc.TransactionManager.StartTransaction())
                {
                    var db = doc.Database;
                    var ent = (Entity)tr.GetObject(pick.ObjectId, OpenMode.ForRead);
                    var line = ent as Line;
                    var poly = ent as Polyline;
                    if (line == null && poly == null) throw new InvalidOperationException("Chỉ hỗ trợ LINE và LWPOLYLINE.");
                    var id = ent.LinetypeId;
                    if (id == db.ByLayerLinetype) id = ((LayerTableRecord)tr.GetObject(ent.LayerId, OpenMode.ForRead)).LinetypeObjectId;
                    var record = (LinetypeTableRecord)tr.GetObject(id, OpenMode.ForRead);
                    double length = line != null ? line.Length : poly.Length;
                    var scale = LinetypeFit.Propose(length, record.PatternLength * db.Ltscale, ent.LinetypeScale);
                    if (!scale.HasValue) throw new InvalidOperationException("Không có mẫu lặp hoặc đường quá ngắn để chứa một chu kỳ ở tỷ lệ hiện tại.");
                    ent.UpgradeOpen();
                    ent.LinetypeScale = scale.Value;
                    if (poly != null) poly.Plinegen = true;
                    doc.TransactionManager.QueueForGraphicsFlush();
                    ent.Draw();
                    doc.Editor.UpdateScreen();
                    var options = new PromptKeywordOptions("\nTỷ lệ đề xuất " + scale.Value.ToString("0.###") + ". Chọn thao tác");
                    options.Keywords.Add("Apply");
                    options.Keywords.Add("Huy");
                    options.Keywords.Default = "Huy";
                    options.AllowNone = true;
                    var choice = doc.Editor.GetKeywords(options);
                    if (choice.Status != PromptStatus.OK || choice.StringResult != "Apply") return false;
                    tr.Commit();
                    return true;
                }
            });
            doc.Editor.Regen();
        }
    }
}
