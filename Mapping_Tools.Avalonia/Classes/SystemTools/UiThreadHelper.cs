using System;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace Mapping_Tools.Classes.SystemTools {
    public static class UiThreadHelper {
        public static T RunSync<T>(Func<Task<T>> action) {
            if (Dispatcher.UIThread.CheckAccess()) {
                var task = action();
                var frame = new DispatcherFrame();
                task.ContinueWith(_ => frame.Continue = false, TaskScheduler.Default);
                Dispatcher.UIThread.PushFrame(frame);
                return task.GetAwaiter().GetResult();
            }

            return Dispatcher.UIThread.InvokeAsync(action).GetAwaiter().GetResult();
        }
    }
}
