using System;
using Avalonia;
using Velopack;

namespace Mapping_Tools {
    internal static class Program {
        [STAThread]
        public static void Main(string[] args) {
            VelopackApp.Build().Run();

            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace();
    }
}
