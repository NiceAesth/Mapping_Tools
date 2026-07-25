using System;
using System.Collections.ObjectModel;
using System.Linq;
using Mapping_Tools.Classes.SystemTools;
using NAudio.Utils;

namespace Mapping_Tools.Classes {
    public static class GenericExtensions
    {
        public static int RemoveAll<T>(this ObservableCollection<T> coll, Func<T, bool> condition) {
            var itemsToRemove = coll.Where(condition).ToList();

            foreach (var itemToRemove in itemsToRemove) {
                coll.Remove(itemToRemove);
            }

            return itemsToRemove.Count;
        }

        public static CoreMessageResult Show(this Exception exception) {
            var result = CoreMessages.ShowOkCancel(exception.MessageStackTrace(), "Error");
            if (result == CoreMessageResult.Cancel) return result;
            var ex = exception.InnerException;
            while (ex != null) {
                result = CoreMessages.ShowOkCancel(ex.MessageStackTrace(), "Inner exception");
                ex = result == CoreMessageResult.OK ? ex.InnerException : null;
            }

            return CoreMessageResult.OK;
        }

        public static string MessageStackTrace(this Exception exception) {
            return exception.Message + "\n\n" + exception.StackTrace;
        }
    }
}
