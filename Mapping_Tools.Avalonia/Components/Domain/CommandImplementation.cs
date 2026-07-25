using System;
using System.Windows.Input;

namespace Mapping_Tools.Components.Domain {
    public class CommandImplementation : ICommand {
        private readonly Action<object> execute;
        private readonly Func<object, bool> canExecute;

        public CommandImplementation(Action<object> execute, Func<object, bool> canExecute = null) {
            this.execute = execute ?? throw new ArgumentNullException(nameof(execute));
            this.canExecute = canExecute ?? (_ => true);
        }

        public bool CanExecute(object parameter) {
            return canExecute(parameter);
        }

        public void Execute(object parameter) {
            execute(parameter);
        }

        public event EventHandler CanExecuteChanged;

        public void Refresh() {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
