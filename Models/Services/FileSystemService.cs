using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace NetworkFileManager.Services
{
    /// <summary>
    /// Сервис для работы с файловой системой
    /// </summary>
    public class FileSystemService
    {
        public async Task<(List<string> folders, List<string> files)> GetDirContentAsync(string path)
        {
            return await Task.Run(() =>
            {
                var folders = new List<string>();
                var files = new List<string>();

                try
                {
                    if (!Directory.Exists(path))
                        return (folders, files);

                    foreach (var dir in Directory.GetDirectories(path))
                        folders.Add(dir);

                    foreach (var file in Directory.GetFiles(path))
                        files.Add(file);
                }
                catch (UnauthorizedAccessException)
                {
                    throw new Exception("Нет доступа к этой папке.");
                }
                catch (PathTooLongException)
                {
                    throw new Exception("Путь слишком длинный.");
                }
                catch (Exception ex)
                {
                    throw new Exception($"Ошибка чтения директории: {ex.Message}");
                }

                return (folders, files);
            });
        }

        public async Task CopyFilesAsync(IEnumerable<string> sourcePaths, string destDir)
        {
            await Task.Run(() =>
            {
                foreach (var src in sourcePaths)
                {
                    try
                    {
                        string fileName = Path.GetFileName(src);
                        string destPath = Path.Combine(destDir, fileName);

                        if (File.Exists(destPath))
                        {
                            string name = Path.GetFileNameWithoutExtension(fileName);
                            string ext = Path.GetExtension(fileName);
                            int counter = 1;
                            while (File.Exists(Path.Combine(destDir, $"{name} ({counter}){ext}")))
                                counter++;
                            destPath = Path.Combine(destDir, $"{name} ({counter}){ext}");
                        }

                        File.Copy(src, destPath, false);
                    }
                    catch (Exception ex)
                    {
                        throw new Exception($"Ошибка копирования {Path.GetFileName(src)}: {ex.Message}");
                    }
                }
            });
        }

        public async Task DeleteItemAsync(string path)
        {
            await Task.Run(() =>
            {
                try
                {
                    if (Directory.Exists(path))
                        Directory.Delete(path, true);
                    else if (File.Exists(path))
                        File.Delete(path);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Ошибка удаления: {ex.Message}");
                }
            });
        }

        public async Task CreateFolderAsync(string parentPath, string folderName)
        {
            await Task.Run(() =>
            {
                try
                {
                    string newPath = Path.Combine(parentPath, folderName);
                    if (Directory.Exists(newPath))
                        throw new Exception("Папка с таким именем уже существует.");

                    Directory.CreateDirectory(newPath);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Ошибка создания папки: {ex.Message}");
                }
            });
        }

        public async Task RenameItemAsync(string oldPath, string newName)
        {
            await Task.Run(() =>
            {
                try
                {
                    string dir = Path.GetDirectoryName(oldPath);
                    string newPath = Path.Combine(dir, newName);

                    if (Directory.Exists(oldPath))
                        Directory.Move(oldPath, newPath);
                    else if (File.Exists(oldPath))
                        File.Move(oldPath, newPath);
                    else
                        throw new Exception("Элемент не найден.");
                }
                catch (Exception ex)
                {
                    throw new Exception($"Ошибка переименования: {ex.Message}");
                }
            });
        }

        public bool PathExists(string path)
        {
            return Directory.Exists(path) || File.Exists(path);
        }

        public string GetFolderName(string path)
        {
            try
            {
                return new DirectoryInfo(path).Name;
            }
            catch
            {
                return path;
            }
        }
    }
}