using Generator_sprawdzianów.Models;
using System;
using System.IO;
using Newtonsoft.Json;

namespace Generator_sprawdzianów.Services
{
    public static class ProjectSaver
    {
        public static void SaveToPath(ProjectModel project, string targetPath)
        {
            string tempFolder = Path.Combine(Path.GetTempPath(), "gsproj_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempFolder);

            try
            {
                // 1. JSON z pełną informacją o typach
                var settings = new JsonSerializerSettings
                {
                    TypeNameHandling = TypeNameHandling.All,
                    Formatting = Formatting.Indented
                };

                string json = JsonConvert.SerializeObject(project, settings);
                File.WriteAllText(Path.Combine(tempFolder, "project.json"), json);

                // 2. Kopiowanie obrazków
                string imagesFolder = Path.Combine(tempFolder, "images");
                Directory.CreateDirectory(imagesFolder);

                string? projectFolder = project.ProjectFolder;
                string? projectImagesFolder = null;

                if (!string.IsNullOrWhiteSpace(projectFolder))
                    projectImagesFolder = Path.Combine(projectFolder, "images");

                // 2A. Obrazy PDF Designer
                foreach (var el in project.PdfSettings.Elements)
                {
                    if (el.Type == PdfElementType.ImageBlock)
                    {
                        var prop = el.GetType().GetProperty("ImagePath");
                        if (prop == null) continue;

                        string? imagePath = prop.GetValue(el) as string;
                        if (string.IsNullOrWhiteSpace(imagePath)) continue;

                        string fileName = Path.GetFileName(imagePath);
                        string? sourcePath = null;

                        if (!string.IsNullOrWhiteSpace(projectImagesFolder))
                        {
                            var candidate = Path.Combine(projectImagesFolder, fileName);
                            if (File.Exists(candidate))
                                sourcePath = candidate;
                        }

                        if (sourcePath == null && File.Exists(imagePath))
                        {
                            sourcePath = imagePath;
                            fileName = Path.GetFileName(sourcePath);
                        }

                        if (sourcePath == null)
                            continue;

                        string dest = Path.Combine(imagesFolder, fileName);
                        dest = GetUniqueFilePath(dest);

                        File.Copy(sourcePath, dest, overwrite: false);

                        // ustawiamy nową nazwę pliku
                        prop.SetValue(el, Path.GetFileName(dest));
                    }

                }

                // 2B. Obrazy z pytań
                foreach (var section in project.Sections)
                {
                    foreach (var q in section.Questions)
                    {
                        if (!string.IsNullOrWhiteSpace(q.ImagePath))
                        {
                            string fileName = Path.GetFileName(q.ImagePath);
                            string? sourcePath = null;

                            if (!string.IsNullOrWhiteSpace(projectImagesFolder))
                            {
                                var candidate = Path.Combine(projectImagesFolder, fileName);
                                if (File.Exists(candidate))
                                    sourcePath = candidate;
                            }

                            if (sourcePath == null && File.Exists(q.ImagePath))
                            {
                                sourcePath = q.ImagePath;
                                fileName = Path.GetFileName(sourcePath);
                            }

                            if (sourcePath == null)
                                continue;

                            string dest = Path.Combine(imagesFolder, fileName);
                            dest = GetUniqueFilePath(dest);

                            File.Copy(sourcePath, dest, overwrite: false);

                            q.ImagePath = Path.GetFileName(dest);
                        }
                    }
                }

                static string GetUniqueFilePath(string path)
                {
                    if (!File.Exists(path))
                        return path;

                    string dir = Path.GetDirectoryName(path);
                    string name = Path.GetFileNameWithoutExtension(path);
                    string ext = Path.GetExtension(path);

                    int counter = 1;
                    string newPath;

                    do
                    {
                        newPath = Path.Combine(dir, $"{name}_{counter}{ext}");
                        counter++;
                    }
                    while (File.Exists(newPath));

                    return newPath;
                }

                // 3. ZIP
                if (File.Exists(targetPath))
                    File.Delete(targetPath);

                System.IO.Compression.ZipFile.CreateFromDirectory(tempFolder, targetPath);
            }
            finally
            {
                if (Directory.Exists(tempFolder))
                    Directory.Delete(tempFolder, true);
            }
        }

    }
}
