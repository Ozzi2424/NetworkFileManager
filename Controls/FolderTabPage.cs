using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using NetworkFileManager.Services;
using NetworkFileManager.Forms;

namespace NetworkFileManager.Controls
{
    public class FolderTabPage : TabPage
    {
        public string CurrentPath { get; set; }
        public ListView ListView { get; private set; }
        private readonly FileSystemService _fsService;
        private readonly MainForm _mainForm;

        public FolderTabPage(MainForm mainForm, string path, string title)
        {
            _mainForm = mainForm;
            _fsService = new FileSystemService();
            CurrentPath = path;
            Text = title;

            InitializeListView();
            SubscribeEvents();
            RefreshContent();
        }

        private void InitializeListView()
        {
            ListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = false,
                MultiSelect = true,
                AllowDrop = true
            };

            ListView.Columns.Add("Имя", 250);
            ListView.Columns.Add("Тип", 120);
            ListView.Columns.Add("Размер", 100);
            ListView.Columns.Add("Дата изменения", 150);

            Controls.Add(ListView);
        }

        private void SubscribeEvents()
        {
            ListView.ItemActivate += ListView_ItemActivate;
            ListView.MouseClick += ListView_MouseClick;
            ListView.DragEnter += ListView_DragEnter;
            ListView.DragDrop += ListView_DragDrop;
        }

        public async void RefreshContent()
        {
            try
            {
                ListView.Items.Clear();
                var result = await _fsService.GetDirContentAsync(CurrentPath);

                foreach (var dir in result.folders)
                {
                    var item = new ListViewItem(Path.GetFileName(dir))
                    {
                        Tag = dir
                    };
                    item.SubItems.Add("Папка");
                    item.SubItems.Add("");
                    item.SubItems.Add(Directory.GetLastWriteTime(dir).ToString("g"));
                    ListView.Items.Add(item);
                }

                foreach (var file in result.files)
                {
                    var item = new ListViewItem(Path.GetFileName(file))
                    {
                        Tag = file
                    };
                    var fi = new FileInfo(file);
                    item.SubItems.Add("Файл");
                    item.SubItems.Add(FormatSize(fi.Length));
                    item.SubItems.Add(fi.LastWriteTime.ToString("g"));
                    ListView.Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string FormatSize(long bytes)
        {
            string[] sizes = { "Б", "КБ", "МБ", "ГБ", "ТБ" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }

        private void ListView_ItemActivate(object sender, EventArgs e)
        {
            if (ListView.SelectedItems.Count == 0) return;

            var item = ListView.SelectedItems[0];
            string path = item.Tag.ToString();

            if (Directory.Exists(path))
            {
                CurrentPath = path;
                RefreshContent();
                Text = _fsService.GetFolderName(path);
                _mainForm.UpdateCurrentTabPath(path);
            }
            else if (File.Exists(path))
            {
                try
                {
                    System.Diagnostics.Process.Start(path);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось открыть файл: {ex.Message}", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ListView_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                var hit = ListView.HitTest(e.Location);
                if (hit.Item != null)
                {
                    ListView.SelectedItems.Clear();
                    hit.Item.Selected = true;
                    _mainForm.ShowContextMenu(hit.Item.Tag.ToString(), e.Location);
                }
                else
                {
                    _mainForm.ShowContextMenu(null, e.Location);
                }
            }
        }

        private void ListView_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        private async void ListView_DragDrop(object sender, DragEventArgs e)
        {
            try
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files == null || files.Length == 0) return;

                await _fsService.CopyFilesAsync(files, CurrentPath);
                RefreshContent();
                MessageBox.Show($"Файлы успешно скопированы ({files.Length} шт.)", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка копирования", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void GoUp()
        {
            try
            {
                string parent = Directory.GetParent(CurrentPath)?.FullName;
                if (!string.IsNullOrEmpty(parent))
                {
                    CurrentPath = parent;
                    RefreshContent();
                    Text = _fsService.GetFolderName(parent);
                    _mainForm.UpdateCurrentTabPath(parent);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка навигации: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}