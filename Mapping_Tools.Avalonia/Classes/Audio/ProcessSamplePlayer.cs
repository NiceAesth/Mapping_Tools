using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Mapping_Tools.Classes.HitsoundStuff;
using NAudio.Wave;

namespace Mapping_Tools.Classes.Audio {
    public class ProcessSamplePlayer : ISamplePlayer {
        public static readonly ProcessSamplePlayer Instance = new();

        private readonly object playLock = new();
        private Process currentProcess;

        public Task PlayAsync(SampleGeneratingArgs args) {
            return Task.Run(() => {
                var generator = SampleImporter.ImportSample(args);

                if (generator == null) {
                    throw new InvalidDataException("Could not load the specified sample.");
                }

                var tempFile = Path.Combine(Path.GetTempPath(), $"mt_sample_preview_{Guid.NewGuid():N}.wav");
                WaveFileWriter.CreateWaveFile(tempFile, generator.GetSampleProvider().ToWaveProvider16());

                lock (playLock) {
                    StopInternal();
                    currentProcess = StartPlayerProcess(tempFile);
                }
            });
        }

        public void Stop() {
            lock (playLock) {
                StopInternal();
            }
        }

        private void StopInternal() {
            var process = currentProcess;
            currentProcess = null;

            if (process == null) {
                return;
            }

            try {
                if (!process.HasExited) {
                    process.Kill();
                }
            } catch {
            }
        }

        private static Process StartPlayerProcess(string path) {
            Process process;

            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) {
                process = StartProcess("afplay", path);
            } else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) {
                var escapedPath = path.Replace("'", "''");
                process = StartProcess("powershell", "-NoProfile", "-Command", $"(New-Object Media.SoundPlayer '{escapedPath}').PlaySync()");
            } else {
                try {
                    process = StartProcess("paplay", path);
                } catch (Win32Exception) {
                    process = StartProcess("aplay", path);
                }
            }

            var pathToDelete = path;
            process.EnableRaisingEvents = true;
            process.Exited += (_, _) => {
                try {
                    File.Delete(pathToDelete);
                } catch {
                }
            };

            return process;
        }

        private static Process StartProcess(string fileName, params string[] arguments) {
            var startInfo = new ProcessStartInfo(fileName) {
                UseShellExecute = false,
                CreateNoWindow = true
            };

            foreach (var argument in arguments) {
                startInfo.ArgumentList.Add(argument);
            }

            return Process.Start(startInfo);
        }
    }
}
