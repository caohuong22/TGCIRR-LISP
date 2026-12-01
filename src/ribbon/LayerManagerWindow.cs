using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
#if AUTOCAD
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Colors;
#elif ZWCAD
using ZwSoft.ZwCAD.ApplicationServices;
using ZwSoft.ZwCAD.DatabaseServices;
using ZwSoft.ZwCAD.Colors;
#elif GSTARCAD
using Gssoft.Gscad.ApplicationServices;
using Gssoft.Gscad.DatabaseServices;
using Gssoft.Gscad.Colors;
#endif
using Microsoft.Win32;

namespace Tgirrr.CadLisp
{
    internal sealed partial class LayerManagerWindow : Window
    {
        readonly Document doc;
        readonly ListView drawing = GridList(false);
        readonly ListView library = GridList(true);
        readonly TabControl tabs = new TabControl();
        readonly TextBlock status = new TextBlock { Margin = new Thickness(4, 8, 4, 0), TextWrapping = TextWrapping.Wrap };
        readonly TextBox findDrawing = new TextBox();
        readonly TextBox findLibrary = new TextBox();
        List<LayerEntry> drawn, saved, catalog;
        static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;

        internal LayerManagerWindow(Document doc)
        {
            this.doc = doc;
            Title = "TGL · Quản lý layer";
            Width = 850;
            Height = 540;
            MinWidth = 620;
            MinHeight = 380;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            PaletteTheme.ApplyDialogTheme(this);
            status.Foreground = PaletteTheme.Brush(PaletteTheme.DimText);
            var root = new DockPanel { Margin = new Thickness(14) };
            DockPanel.SetDock(status, Dock.Bottom);
            root.Children.Add(status);
            root.Children.Add(tabs);
            Content = root;
            var dwgActions = Page("Layer trong bản vẽ", drawing, findDrawing);
            Add(dwgActions, "Dùng layer", () => Use(Pick(drawing), false, true));
            Add(dwgActions, "Lưu vào thư viện…", () => Edit(Pick(drawing), false));
            var libActions = Page("Thư viện của anh", library, findLibrary);
            Add(libActions, "Tạo và dùng", () => Use(Pick(library), false, true));
            Add(libActions, "Cập nhật theo mẫu", () => Use(Pick(library), true, false));
            Add(libActions, "Thêm mẫu…", () => Edit(new LayerEntry("", "7", "Continuous"), false));
            Add(libActions, "Sửa mẫu…", () => Edit(Pick(library), true));
            Add(libActions, "Xóa mẫu…", Delete);
            Add(libActions, "Tạo cả bộ…", CreateSet);
            findDrawing.TextChanged += (s,e) => Filter(drawing, drawn, findDrawing.Text);
            findLibrary.TextChanged += (s,e) => Filter(library, catalog, findLibrary.Text);
            Reload();
            AddPipePage();
            tabs.SelectedIndex = 2;
        }

        static ListView GridList(bool source)
        {
            var view = new GridView();
            var columns = new[] { "Tên layer", "Màu", "Kiểu nét", "File LIN nguồn" };
            var keys = new[] { "Name", "Color", "Linetype", "Source" };
            var widths = new[] { 200, 78, 160, 310 };
            for (int i = 0; i < (source ? 4 : 3); i++)
                view.Columns.Add(new GridViewColumn { Header = columns[i], Width = widths[i], DisplayMemberBinding = new System.Windows.Data.Binding(keys[i]) });
            return new ListView { View = view, SelectionMode = SelectionMode.Single };
        }

        WrapPanel Page(string title, ListView list, TextBox search)
        {
            var panel = new DockPanel { Margin = new Thickness(8) };
            var label = new Label { Content = "Tìm theo tên layer hoặc kiểu nét" };
            var actions = new WrapPanel { Margin = new Thickness(0,8,0,0) };
            foreach (var item in new FrameworkElement[] { label, search, actions })
            {
                DockPanel.SetDock(item, item == actions ? Dock.Bottom : Dock.Top);
                panel.Children.Add(item);
            }
            panel.Children.Add(list);
            tabs.Items.Add(new TabItem { Header = title, Content = panel });
            return actions;
        }

        void Add(Panel panel, string title, Action action)
        {
            var button = PaletteTheme.MakeButton(title, false);
            button.MinWidth = 0;
            button.Margin = new Thickness(2);
            button.Padding = new Thickness(9, 5, 9, 5);
            button.Click += (s,e) => {
                try { action(); }
                catch (OperationCanceledException) { status.Text = "Đã hủy."; }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "TGL"); }
            };
            panel.Children.Add(button);
        }

        static LayerEntry Pick(ListView list)
        {
            return list.SelectedItem as LayerEntry ?? throw new InvalidOperationException("Chọn một layer trong danh sách.");
        }

        static void Filter(ListView list, List<LayerEntry> items, string text)
        {
            list.ItemsSource = items.Where(x => x.Name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 ||
                x.Linetype.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(x => x.Name).ToList();
        }

        void Reload()
        {
            drawn = new List<LayerEntry>();
            using (var tr = doc.TransactionManager.StartTransaction())
            {
                var table = (LayerTable)tr.GetObject(doc.Database.LayerTableId, OpenMode.ForRead);
                foreach (ObjectId id in table)
                {
                    var layer = (LayerTableRecord)tr.GetObject(id, OpenMode.ForRead);
                    if (layer.IsDependent) continue;
                    var type = (LinetypeTableRecord)tr.GetObject(layer.LinetypeObjectId, OpenMode.ForRead);
                    var color = layer.Color;
                    string code = color.ColorMethod == ColorMethod.ByColor ?
                        string.Format("#{0:X2}{1:X2}{2:X2}", color.Red, color.Green, color.Blue) : color.ColorIndex.ToString();
                    drawn.Add(new LayerEntry(layer.Name, code, type.Name));
                }
            }
            saved = LayerLibraryStore.Load();
            catalog = LayerSetService.LibraryTemplates(saved);
            Filter(drawing, drawn, findDrawing.Text);
            Filter(library, catalog, findLibrary.Text);
        }

        static IEnumerable<string> FileNames(string path)
        {
            if (!File.Exists(path)) return Enumerable.Empty<string>();
            return File.ReadLines(path).Select(s => s.Trim()).Where(s => s.StartsWith("*"))
                .Select(s => s.Substring(1).Split(',')[0].Trim()).Where(s => s.Length > 0).ToArray();
        }

        static string FindSource(string type, string previous)
        {
            foreach (string path in new[] { previous, LinetypeService.DefaultPath, LinetypeService.HdpePath })
                if (FileNames(path).Contains(type, Names)) return path;
            return "";
        }

        string Browse(Window owner, string title)
        {
            var dlg = new OpenFileDialog { Title = title, Filter = "Thư viện nét (*.lin)|*.lin" };
            return dlg.ShowDialog(owner) == true ? dlg.FileName : null;
        }

        void Edit(LayerEntry initial, bool modifying)
        {
            var dlg = new Window { Owner = this, Title = modifying ? "Sửa mẫu layer" : "Lưu mẫu layer", Width = 500,
                SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            PaletteTheme.ApplyDialogTheme(dlg);
            var body = new StackPanel { Margin = new Thickness(16) };
            dlg.Content = body;
            var name = new TextBox { Text = initial.Name };
            var color = new TextBox { Text = initial.Color };
            var type = new ComboBox { IsEditable = true };
            var previous = saved.FirstOrDefault(x => Names.Equals(x.Name, initial.Name) && Names.Equals(x.Linetype, initial.Linetype));
            var source = new TextBox { Text = FindSource(initial.Linetype, previous?.Source ?? initial.Source) };
            var types = LinetypeService.DrawingNamesAll(doc).Where(n => !Names.Equals(n,"ByLayer") && !Names.Equals(n,"ByBlock") && !n.Contains("|"))
                .Concat(FileNames(LinetypeService.DefaultPath)).Concat(FileNames(LinetypeService.HdpePath)).Concat(FileNames(source.Text)).Distinct(Names).OrderBy(n => n).ToList();
            type.ItemsSource = types;
            type.Text = initial.Linetype;
            Field(body, "Tên layer", name);
            Field(body, "Màu ACI (1–255) hoặc RGB (#RRGGBB)", color);
            Field(body, "Kiểu nét", type);
            Field(body, "File LIN dùng khi bản vẽ thiếu nét", source);
            var buttons = new WrapPanel { Margin = new Thickness(0,10,0,0) };
            body.Children.Add(buttons);
            Add(buttons, "Chọn LIN…", () => {
                var file = Browse(dlg, "Chọn thư viện nét");
                if (file == null) return;
                var available = FileNames(file).ToList();
                if (available.Count == 0) throw new InvalidOperationException("File LIN chưa có định nghĩa nét.");
                var current = type.Text;
                source.Text = file;
                type.ItemsSource = available;
                type.Text = available.Contains(current, Names) ? current : available[0];
            });
            LayerEntry result = null;
            Add(buttons, "Lưu mẫu", () => {
                var n = name.Text.Trim();
                SymbolUtilityServices.ValidateSymbolName(n, false);
                var c = color.Text.Trim().ToUpperInvariant();
                if (LayerSetService.NormalizeColor(c) != c) throw new InvalidOperationException("Nhập màu từ 1 đến 255 hoặc #RRGGBB.");
                var t = type.Text.Trim();
                if (t.Length == 0 || Names.Equals(t,"ByLayer") || Names.Equals(t,"ByBlock") || t.Contains("|"))
                    throw new InvalidOperationException("Chọn kiểu nét cụ thể cho layer.");
                var file = source.Text.Trim();
                if (Names.Equals(t,"Continuous")) file = "";
                else if (file.Length == 0) file = FindSource(t, "");
                if (file.Length > 0 && !FileNames(file).Contains(t, Names))
                    throw new InvalidOperationException("File LIN không chứa nét " + t + ". Chọn lại nguồn hoặc xóa đường dẫn.");
                if (saved.Any(x => Names.Equals(x.Name,n)) && !(modifying && Names.Equals(initial.Name,n)) &&
                    MessageBox.Show(dlg,"Thay mẫu đã lưu " + n + "?", "TGL",MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                result = new LayerEntry(n,c,t,file);
                dlg.DialogResult = true;
            });
            if (dlg.ShowDialog() != true) return;
            var entries = LayerLibraryStore.Load();
            entries.RemoveAll(x => Names.Equals(x.Name,result.Name) || (modifying && Names.Equals(x.Name,initial.Name)));
            entries.Add(result);
            LayerLibraryStore.Save(entries);
            Reload();
            AddPipePage();
            tabs.SelectedIndex = 2;
            findLibrary.Clear();
            library.SelectedItem = saved.First(x => Names.Equals(x.Name,result.Name));
            status.Text = "Đã lưu mẫu " + result.Name + ".";
        }

        static void Field(Panel body, string label, Control control)
        {
            body.Children.Add(new Label { Content = label });
            body.Children.Add(control);
        }

        void Delete()
        {
            var item = Pick(library);
            if (!saved.Any(x => Names.Equals(x.Name, item.Name))) { status.Text = "Đây là mẫu chuẩn TGIRR. Chọn Sửa mẫu để lưu phiên bản cá nhân."; return; }
            if (MessageBox.Show(this,"Xóa mẫu " + item.Name + " khỏi thư viện cá nhân?", "TGL", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            var entries = LayerLibraryStore.Load();
            entries.RemoveAll(x => Names.Equals(x.Name,item.Name));
            LayerLibraryStore.Save(entries);
            Reload();
            status.Text = "Đã xóa mẫu " + item.Name + ".";
        }

        void Use(LayerEntry item, bool update, bool current)
        {
            if (update && !drawn.Any(x => Names.Equals(x.Name,item.Name))) throw new InvalidOperationException("Layer chưa có trong DWG. Chọn Tạo và dùng.");
            if (update && MessageBox.Show(this,"Áp màu " + item.Color + " và nét " + item.Linetype + " cho layer " + item.Name + "?",
                "TGL",MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
            Apply(new[]{item}, update, current ? item.Name : null);
            if (current) Close();
            else { Reload(); status.Text = "Đã cập nhật " + item.Name + "."; }
        }

        void CreateSet()
        {
            var all = catalog;
            int missing = all.Count(x => !drawn.Any(d => Names.Equals(x.Name,d.Name)));
            if (MessageBox.Show(this,"Tạo " + missing + " layer còn thiếu và chuyển sang " + LayerSetService.CurrentLayer + "? Các layer đã có giữ nguyên thuộc tính.",
                "TGL", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
            Apply(all,false,LayerSetService.CurrentLayer);
            Reload();
            status.Text = "Đã tạo " + missing + " layer.";
        }

        void Apply(IEnumerable<LayerEntry> items, bool update, string current)
        {
            var db = doc.Database;
            var repairs = new Dictionary<string,string>(Names);
            using (doc.LockDocument())
            using (var tr = db.TransactionManager.StartTransaction())
            {
                var layers = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                var types = (LinetypeTable)tr.GetObject(db.LinetypeTableId, OpenMode.ForRead);
                foreach (var item in items)
                {
                    if (!update && layers.Has(item.Name))
                    {
                        var existing = (LayerTableRecord)tr.GetObject(layers[item.Name], OpenMode.ForRead);
                        if (!existing.IsDependent) LinetypeService.BalancePipe(tr, existing.LinetypeObjectId);
                        continue;
                    }
                    if (!types.Has(item.Linetype))
                    {
                        var file = FindSource(item.Linetype, item.Source);
                        if (file.Length == 0)
                        {
                            file = Browse(this, "Chọn lại file LIN chứa nét " + item.Linetype);
                            if (file == null) throw new OperationCanceledException();
                            if (!FileNames(file).Contains(item.Linetype,Names)) throw new InvalidOperationException("File LIN không chứa nét " + item.Linetype);
                        }
                        db.LoadLineTypeFile(item.Linetype,file);
                        repairs[item.Linetype] = file;
                    }
                    bool missing;
                    LayerSetCommands.EnsureLayer(db,tr,item,out missing);
                    if (missing) throw new InvalidOperationException("Chưa nạp được nét " + item.Linetype);
                }
                if (current != null) db.Clayer = layers[current];
                tr.Commit();
            }
            if (repairs.Count > 0)
            {
                var entries = LayerLibraryStore.Load();
                bool changed = false;
                foreach (var item in entries)
                    if (repairs.TryGetValue(item.Linetype,out var path) && !File.Exists(item.Source))
                    { item.Source = path; changed = true; }
                if (changed) LayerLibraryStore.Save(entries);
            }
            doc.Editor.Regen();
        }
    }
}
