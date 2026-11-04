using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Tgirrr.CadLisp {
 /// <summary>
 /// Nho bo cot danh muc da chon (dung chung cho hop thoai DANHMUC va lua chon profile in).
 /// File: %APPDATA%\TGIRR\danh-muc.txt, moi dong dang "khoa=gia tri".
 /// Tach rieng khoi TitleBlockIndexCommands vi part nguyen cua file command ZWCAD/GstarCAD
 /// (MappedFromRibbon) se tro ve TitleBlockIndexWindow -> TitleBlockIndexCommands (MappedFromShared)
 /// khac namespace: neu de cung file thi ban port ZWCAD/GstarCAD KHONG build duoc.
 /// </summary>
 internal static class TitleBlockIndexSettings {
  internal static string Root {
   get {
    string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    return Path.Combine(appData, "TGIRR");
   }
  }

  internal static string FilePath { get { return Path.Combine(Root, "danh-muc.txt"); } }

  /// <summary>Cac Key cot da luu (rong khi chua co file — ham Selection se dung mac dinh).</summary>
  internal static List<string> LoadKeys() {
   try {
    var keys = new List<string>();
    if (!File.Exists(FilePath)) return keys;
    foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8)) {
     string trimmed = line == null ? "" : line.Trim();
     int eq = trimmed.IndexOf('=');
     if (eq <= 0) continue;
     if (!string.Equals(trimmed.Substring(0, eq).Trim(), "keys", StringComparison.OrdinalIgnoreCase)) continue;
     foreach (string key in TitleBlockIndexService.ReadKeys(trimmed.Substring(eq + 1))) keys.Add(key);
    }
    return keys;
   } catch { return new List<string>(); }
  }

  internal static void SaveKeys(List<string> keys) {
   if (keys == null || keys.Count == 0) return;
   try {
    if (!Directory.Exists(Root)) Directory.CreateDirectory(Root);
    File.WriteAllLines(FilePath, new[] { "v1", "keys=" + string.Join(",", keys.ToArray()) },
     new UTF8Encoding(false));
   } catch { }
  }
 }
}
