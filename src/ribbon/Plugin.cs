using Autodesk.AutoCAD.Runtime;
using Autodesk.Windows;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Collections.Generic;
using System.Windows.Media;
[assembly: ExtensionApplication(typeof(Tgirrr.CadLisp.Plugin))]
namespace Tgirrr.CadLisp {
 public sealed class Plugin : IExtensionApplication {
  static RibbonControl hookedRibbon;
  static bool keepTabActive;
  static bool wasContextual;
  static bool internalSwitch;

  public void Initialize(){
    ComponentManager.ItemInitialized+=OnItem;
    Autodesk.AutoCAD.ApplicationServices.Application.Idle+=OnIdle;
    LoadSettingsWindow.Changed+=OnSettingsChanged;
    Build();
  }
  public void Terminate(){
    ComponentManager.ItemInitialized-=OnItem;
    Autodesk.AutoCAD.ApplicationServices.Application.Idle-=OnIdle;
    LoadSettingsWindow.Changed-=OnSettingsChanged;
    if(hookedRibbon!=null){
      hookedRibbon.PropertyChanged-=OnRibbonPropertyChanged;
      hookedRibbon=null;
    }
  }
  void OnItem(object sender,RibbonItemEventArgs e)=>Build();
  void OnIdle(object sender,EventArgs e){
    if(ComponentManager.Ribbon!=null){
      Autodesk.AutoCAD.ApplicationServices.Application.Idle-=OnIdle;
      Build();
    }
  }

  static void HookRibbon(RibbonControl ribbon){
    if(ribbon==null||ReferenceEquals(hookedRibbon,ribbon))return;
    if(hookedRibbon!=null) hookedRibbon.PropertyChanged-=OnRibbonPropertyChanged;
    hookedRibbon=ribbon;
    hookedRibbon.PropertyChanged+=OnRibbonPropertyChanged;
  }

  static void OnRibbonPropertyChanged(object sender,PropertyChangedEventArgs e){
    if(internalSwitch)return;
    if(!string.IsNullOrEmpty(e.PropertyName)&&e.PropertyName!="ActiveTab")return;
    var ribbon=ComponentManager.Ribbon;
    if(ribbon==null)return;
    var active=ribbon.ActiveTab;
    if(active==null)return;
    if(active.Id=="TGIRR_TAB"){
      keepTabActive=true;
      wasContextual=false;
    }else if(active.IsContextualTab||active.IsMergedContextualTab){
      wasContextual=true;
    }else if(wasContextual&&keepTabActive){
      wasContextual=false;
      ribbon.Dispatcher.BeginInvoke(new Action(()=>{
        if(!keepTabActive)return;
        var tab=ribbon.FindTab("TGIRR_TAB");
        if(tab==null||!tab.IsVisible)return;
        internalSwitch=true;
        try{ tab.IsActive=true; }finally{ internalSwitch=false; }
      }));
    }else{
      keepTabActive=false;
      wasContextual=false;
    }
  }

  /// <summary>TGIRRSETTINGS vua dong: dung lai tab de nut hien/an theo cai dat moi.</summary>
  static void OnSettingsChanged(){
    try { Rebuild(); } catch { }
  }

  /// <summary>Dung lai tab TGIRR (giu nguyen trang thai an/hien va tab dang chon).</summary>
  static void Rebuild(){
    var ribbon=ComponentManager.Ribbon;
    if(ribbon==null)return;
    bool visible=true;
    bool active=keepTabActive;
    var existing=ribbon.FindTab("TGIRR_TAB");
    internalSwitch=true;
    try{
      if(existing!=null){
        visible=existing.IsVisible;
        active=active||existing.IsActive;
        ribbon.Tabs.Remove(existing);
      }
      Build();
      var tab=ribbon.FindTab("TGIRR_TAB");
      if(tab!=null){
        tab.IsVisible=visible;
        if(active&&visible) tab.IsActive=true;
      }
    }finally{
      internalSwitch=false;
    }
  }

  [CommandMethod("TGIRR_RIBBON")]
  [CommandMethod("TGIRRRIBBON")]
  public static void ShowRibbonCommand(){
    var doc=Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;
    if(ComponentManager.Ribbon==null){
      doc?.SendStringToExecute("_.RIBBON ",true,false,false);
    }
    Build();
    var ribbon=ComponentManager.Ribbon;
    if(ribbon!=null){
      var tab=ribbon.FindTab("TGIRR_TAB");
      if(tab!=null){
        keepTabActive=true;
        wasContextual=false;
        internalSwitch=true;
        try{
          tab.IsVisible=true;
          tab.IsActive=true;
        }finally{
          internalSwitch=false;
        }
      }
    }
    var ed=doc?.Editor;
    ed?.WriteMessage("\n[TGIRR] Đã hiển thị Ribbon Tab 'TGIRR CAD LISP'.\n");
  }
  static void Build(){
    var ribbon=ComponentManager.Ribbon;
    if(ribbon==null)return;
    HookRibbon(ribbon);
    var existing=ribbon.FindTab("TGIRR_TAB");
    // Tab da co: khong dung vao. Nguoi dung co the da an tab hoac dang lam viec o tab khac.
    if(existing!=null)return;
    var tab=new RibbonTab{Id="TGIRR_TAB",Name="TGIRR CAD LISP",Title="TGIRR CAD LISP",IsVisible=true};
    // Moi panel + nut sinh tu TgToolCatalog (nguồn src/catalog/tools.json),
    // nen tooltip cua Ribbon khong the lech voi palette / menu / docs.
    foreach (TgToolCatalog.TgRibbonPanel def in TgToolCatalog.RibbonPanels){
      var items=new List<RibbonItem>();
      foreach (TgToolInfo tool in def.Items){
        if(tool==null)continue;
        // Lenh da tat trong TGIRRSETTINGS thi khong hien nut (nhuong ten cho LISP khac).
        if(!LoadSettingsStore.IsEnabled(tool.Id))continue;
        var tip=new RibbonToolTip{Title=tool.TipTitle,Content=tool.TipDesc,Command=tool.TipCommand};
        if(!string.IsNullOrEmpty(tool.TipUsage)) tip.ExpandedContent="Cách dùng:\n"+tool.TipUsage;
        var smallImage=IconFor(tool, 16);
        var largeImage=IconFor(tool, 32);
        items.Add(new RibbonButton{
          Text=tool.Id,
          ShowText=false,
          Size=RibbonItemSize.Large,
          Orientation=System.Windows.Controls.Orientation.Vertical,
          CommandHandler=HandlerFor(tool),
          Image=smallImage,
          LargeImage=largeImage,
          ToolTip=tip
        });
      }
      if(items.Count==0)continue;
      var source=new RibbonPanelSource{Title=def.Title};
      foreach (RibbonItem item in items) source.Items.Add(item);
      tab.Panels.Add(new RibbonPanel{Source=source});
    }
    ribbon.Tabs.Add(tab);
    // Khong tu bat tab: CAD mo len giu nguyen tab dang dung cua nguoi dung.
    // Muon nhay ve tab TGIRR thi go TGIRRRIBBON (hoac TGIRR_RIBBON).
  }

  /// <summary>"window" = mo hop thoai dung rieng (TNET); con lai go lenh qua command line.</summary>
  static System.Windows.Input.ICommand HandlerFor(TgToolInfo tool){
    if(tool.Runner=="window") return new WindowHandler(tool.Cmd);
    return new LispHandler(tool.Cmd,tool.KeepSelection);
  }

  /// <summary>Icon vector dung chung (src/shared/ToolIcons.cs) cho moi be mat.</summary>
  static ImageSource IconFor(TgToolInfo tool, int size = 32) {
    return ToolIcons.For(TgToolCatalog.RibbonIconByKey(tool.Id), PaletteTheme.Accent(tool.Accent), size);
  }
 }
 public sealed class LispHandler:ICommand{readonly string command;readonly bool preserveSelection;public LispHandler(string value,bool keepSelection=false){command=value;preserveSelection=keepSelection;}public event EventHandler CanExecuteChanged{add{}remove{}}public bool CanExecute(object parameter)=>Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument!=null;public void Execute(object parameter){var doc=Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;if(doc!=null)doc.SendStringToExecute((preserveSelection?"":"\x1b\x1b")+"_."+command+" ",true,false,false);}}
 public sealed class WindowHandler:ICommand{readonly string command;public WindowHandler(string value){command=value;}public event EventHandler CanExecuteChanged{add{}remove{}}public bool CanExecute(object parameter)=>Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument!=null;public void Execute(object parameter){var doc=Autodesk.AutoCAD.ApplicationServices.Application.DocumentManager.MdiActiveDocument;if(doc!=null)doc.SendStringToExecute((command=="TNET"?"\x1b\x1b":"")+"_."+command+" ",true,false,false);}}
}
