using System.ComponentModel;
using Avalonia;
using Mapping_Tools.Classes;
using Mapping_Tools.Classes.SystemTools;

namespace Mapping_Tools.Views {
    [HiddenTool]
    public abstract class SingleRunMappingTool : MappingTool {
        protected readonly BackgroundWorker BackgroundWorker;

        public static readonly StyledProperty<bool> CanRunProperty =
            AvaloniaProperty.Register<SingleRunMappingTool, bool>(nameof(CanRun), true);

        public static readonly StyledProperty<int> ProgressProperty =
            AvaloniaProperty.Register<SingleRunMappingTool, int>(nameof(Progress));

        public static readonly StyledProperty<bool> VerboseProperty =
            AvaloniaProperty.Register<SingleRunMappingTool, bool>(nameof(Verbose));

        public bool CanRun {
            get => GetValue(CanRunProperty);
            set => SetValue(CanRunProperty, value);
        }

        public int Progress {
            get => GetValue(ProgressProperty);
            set => SetValue(ProgressProperty, value);
        }

        public bool Verbose {
            get => GetValue(VerboseProperty);
            set => SetValue(VerboseProperty, value);
        }

        protected SingleRunMappingTool() {
            BackgroundWorker = new BackgroundWorker();
            BackgroundWorker.DoWork += BackgroundWorker_DoWork;
            BackgroundWorker.RunWorkerCompleted += BackgroundWorker_RunWorkerCompleted;
            BackgroundWorker.WorkerReportsProgress = true;
            BackgroundWorker.ProgressChanged += BackgroundWorker_ProgressChanged;
        }

        protected virtual void BackgroundWorker_DoWork(object sender, DoWorkEventArgs e) { }

        protected virtual void BackgroundWorker_ProgressChanged(object sender, ProgressChangedEventArgs e) {
            Progress = e.ProgressPercentage;
        }

        protected virtual void BackgroundWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e) {
            if (e.Error != null) {
                e.Error.Show();
            } else if (!string.IsNullOrEmpty(e.Result as string)) {
                if (Verbose) {
                    CoreMessages.ShowInfo(e.Result.ToString(), "Result");
                } else {
                    CoreMessages.QueueMessage(e.Result.ToString());
                }
            }

            Progress = 0;
            CanRun = true;
        }

        protected static void UpdateProgressBar(BackgroundWorker worker, int progress) {
            if (worker != null && worker.WorkerReportsProgress) {
                worker.ReportProgress(progress);
            }
        }
    }
}
