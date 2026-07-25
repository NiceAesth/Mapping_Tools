using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Mapping_Tools.Classes.JsonConverters;

namespace Mapping_Tools.Classes.SystemTools {
    public enum ErrorType
    {
        Success,
        Error,
        Warning
    }

    public static class ProjectManager {
        private class CrossAppSerializationBinder : ISerializationBinder {
            private static readonly DefaultSerializationBinder fallback = new();

            public Type BindToType(string assemblyName, string typeName) {
                try {
                    return fallback.BindToType(assemblyName, typeName);
                } catch (JsonSerializationException) {
                    var type = ResolveTypeAcrossAssemblies(assemblyName, typeName);
                    if (type != null)
                        return type;
                    throw;
                }
            }

            internal static Type ResolveTypeAcrossAssemblies(string assemblyName, string typeName) {
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                    var type = assembly.GetType(typeName);
                    if (type != null)
                        return type;
                }

                var fullName = string.IsNullOrEmpty(assemblyName) ? typeName : $"{typeName}, {assemblyName}";
                try {
                    return Type.GetType(fullName, ResolveAssembly, ResolveType, false);
                } catch (Exception) {
                    return null;
                }
            }

            private static Assembly ResolveAssembly(AssemblyName name) {
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                    if (string.Equals(assembly.GetName().Name, name.Name, StringComparison.Ordinal))
                        return assembly;
                }

                try {
                    return Assembly.Load(name);
                } catch (Exception) {
                    return typeof(ProjectManager).Assembly;
                }
            }

            private static Type ResolveType(Assembly assembly, string typeName, bool ignoreCase) {
                if (assembly != null) {
                    var type = assembly.GetType(typeName, false, ignoreCase);
                    if (type != null)
                        return type;
                }

                foreach (var candidate in AppDomain.CurrentDomain.GetAssemblies()) {
                    var type = candidate.GetType(typeName, false, ignoreCase);
                    if (type != null)
                        return type;
                }

                return null;
            }

            public void BindToName(Type serializedType, out string assemblyName, out string typeName) {
                fallback.BindToName(serializedType, out assemblyName, out typeName);
            }
        }

        public static Type ResolveType(string assemblyQualifiedName) {
            if (string.IsNullOrEmpty(assemblyQualifiedName))
                return null;

            var type = Type.GetType(assemblyQualifiedName, false);
            if (type != null)
                return type;

            var depth = 0;
            for (var i = 0; i < assemblyQualifiedName.Length; i++) {
                var c = assemblyQualifiedName[i];
                if (c == '[') depth++;
                else if (c == ']') depth--;
                else if (c == ',' && depth == 0) {
                    return CrossAppSerializationBinder.ResolveTypeAcrossAssemblies(
                        assemblyQualifiedName.Substring(i + 1).Trim(),
                        assemblyQualifiedName.Substring(0, i).Trim());
                }
            }

            return CrossAppSerializationBinder.ResolveTypeAcrossAssemblies(null, assemblyQualifiedName.Trim());
        }

        private static readonly JsonSerializer serializer = new() {
            NullValueHandling = NullValueHandling.Ignore,
            TypeNameHandling = TypeNameHandling.Objects,
            TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
            Formatting = Formatting.Indented,
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
            Converters = { new Vector2Converter()},
            SerializationBinder = new CrossAppSerializationBinder()
        };

        public static void WriteJson(StreamWriter streamWriter, object obj) {
            using (JsonTextWriter reader = new JsonTextWriter(streamWriter)) {
                serializer.Serialize(reader, obj);
            }
        }

        public static void SaveJson(string path, object obj) {
            using (StreamWriter fs = new StreamWriter(path)) {
                WriteJson(fs, obj);
            }
        }
        
        public static T LoadJson<T>(string path) {
            using (StreamReader fs = new StreamReader(path)) {
                using (JsonReader reader = new JsonTextReader(fs)) {
                    return serializer.Deserialize<T>(reader);
                }
            }
        }

        public static T LoadJson<T>(Stream stream) {
            using (StreamReader fs = new StreamReader(stream)) {
                using (JsonReader reader = new JsonTextReader(fs)) {
                    return serializer.Deserialize<T>(reader);
                }
            }
        }

        public static void AutoSaveProject<T>(ISavable<T> view) {
            string path = view.AutoSavePath;
            SaveProject(view, path);

            if (view is IHasExtraAutoSaveTarget hasExtraAutoSaveTarget) {
                SaveProject(view, hasExtraAutoSaveTarget.ExtraAutoSavePath);
            }
        }

        public static void SaveProjectDialog<T>(ISavable<T> view) {
            Directory.CreateDirectory(view.DefaultSaveFolder);
            string path = CoreDialogs.SaveProjectDialog(view.DefaultSaveFolder);
            SaveProject(view, path);
        }

        public static void SaveProject<T>(ISavable<T> view, string path) {
            // If the file name is not an empty string open it for saving.
            if (string.IsNullOrEmpty(path)) return;
            try {
                SaveJson(path, view.GetSaveData());
            } catch (Exception ex) {
                Console.WriteLine(ex.StackTrace);
                Console.WriteLine(ex.Message);

                CoreMessages.ShowError("Project could not be saved!", "Error");
                ex.Show();
            }
        }

        public static void LoadProject<T>(ISavable<T> view, bool dialog=false, bool message=true) {
            if (dialog)
                Directory.CreateDirectory(view.DefaultSaveFolder);
            string path = dialog ? CoreDialogs.LoadProjectDialog(view.DefaultSaveFolder) : view.AutoSavePath;

            // If the file name is not an empty string open it for saving.
            if (path == "") return;
            if (!dialog && !File.Exists(path)) return;
            try {
                T project = LoadJson<T>(path);

                if (project == null) {
                    throw new Exception("Loaded project is a null reference.");
                }

                view.SetSaveData(project);
            } catch (Exception ex) {
                Console.WriteLine(ex.StackTrace);
                Console.WriteLine(ex.Message);

                if (message) {
                    CoreMessages.ShowError("Project could not be loaded!", "Error");
                    ex.Show();
                }
            }
        }

        public static void NewProject<T>(ISavable<T> view, bool dialog = false, bool message = true) {
            if (dialog) {
                var messageBoxResult = CoreMessages.ShowYesNo("Are you sure you want to start a new project? All unsaved progress will be lost.", "Confirm new project");
                if (messageBoxResult != CoreMessageResult.Yes) return;
            }

            try {
                T project = Activator.CreateInstance<T>();
                view.SetSaveData(project);
            } catch (Exception ex) {
                Console.WriteLine(ex.StackTrace);
                Console.WriteLine(ex.Message);

                if (message) {
                    CoreMessages.ShowError("New project could not be initialized!", "Error");
                    ex.Show();
                }
            }
        }

        /// <summary>
        /// Gets the project file for a savable tool with optional dialog.
        /// Uses default save path if no dialog is used.
        /// </summary>
        /// <typeparam name="T">The type of the project data</typeparam>
        /// <param name="view">The tool to get the project from</param>
        /// <param name="dialog">Whether to use a dialog</param>
        /// <returns></returns>
        public static T GetProject<T>(ISavable<T> view, bool dialog=false) {
            if (dialog)
                Directory.CreateDirectory(view.DefaultSaveFolder);
            string path = dialog ? CoreDialogs.LoadProjectDialog(view.DefaultSaveFolder) : view.AutoSavePath;

            return LoadJson<T>(path);
        }

        public static void SaveToolFile<T, T2>(ISavable<T> view, T2 obj, bool dialog = false) {
            if (dialog)
                Directory.CreateDirectory(view.DefaultSaveFolder);
            string path = dialog ? CoreDialogs.SaveProjectDialog(view.DefaultSaveFolder) : view.AutoSavePath;

            SaveJson(path, obj);
        }

        public static T2 LoadToolFile<T, T2>(ISavable<T> view, bool dialog = false) {
            if (dialog)
                Directory.CreateDirectory(view.DefaultSaveFolder);
            string path = dialog ? CoreDialogs.LoadProjectDialog(view.DefaultSaveFolder) : view.AutoSavePath;

            return LoadJson<T2>(path);
        }

        public static bool IsSavable(object obj) {
            return IsSavable(obj.GetType());
        }

        public static bool IsSavable(Type type) {
            return type.GetInterfaces().Any(x =>
                x.IsGenericType &&
                x.GetGenericTypeDefinition() == typeof(ISavable<>));
        }
    }
}
