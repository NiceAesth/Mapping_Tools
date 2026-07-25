using System;
using System.IO;

namespace Mapping_Tools.Classes.SystemTools {
    public static class CorePaths {
        public static string AppCommon { get; set; } = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        public static string AppDataPath { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mapping Tools");

        public static string ExportPath { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Mapping Tools", "Exports");
    }
}
