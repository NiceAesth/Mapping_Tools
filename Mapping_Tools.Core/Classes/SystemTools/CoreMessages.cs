using System;

namespace Mapping_Tools.Classes.SystemTools {
    public enum CoreMessageResult {
        None = 0,
        OK = 1,
        Cancel = 2,
        Yes = 6,
        No = 7
    }

    public static class CoreMessages {
        public static Action<string, string> ShowError = (message, caption) => Console.Error.WriteLine($"{caption}: {message}");

        public static Action<string, string> ShowWarning = (message, caption) => Console.Error.WriteLine($"{caption}: {message}");

        public static Action<string, string> ShowInfo = (message, caption) => Console.Error.WriteLine($"{caption}: {message}");

        public static Func<string, string, CoreMessageResult> ShowOkCancel = (message, caption) => {
            Console.Error.WriteLine($"{caption}: {message}");
            return CoreMessageResult.OK;
        };

        public static Func<string, string, CoreMessageResult> ShowYesNo = (message, caption) => {
            Console.Error.WriteLine($"{caption}: {message}");
            return CoreMessageResult.No;
        };

        public static Func<string, string, CoreMessageResult> ShowYesNoCancel = (message, caption) => {
            Console.Error.WriteLine($"{caption}: {message}");
            return CoreMessageResult.Cancel;
        };

        public static Action<string> QueueMessage = message => Console.Error.WriteLine(message);
    }

    public static class CoreDialogs {
        public static Func<string, string> SaveProjectDialog = initialDirectory => "";

        public static Func<string, string> LoadProjectDialog = initialDirectory => "";

        public static Func<string> GetCurrentBeatmap = () => "";

        public static Action ForceReloadEditor = () => { };
    }
}
