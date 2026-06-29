using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using NetworkFileManager.Controls;
using NetworkFileManager.Models;
using NetworkFileManager.Services;
using NetworkFileManager.Utils;

namespace NetworkFileManager.Forms
{
    public partial class MainForm : Form
    {
        private TabControl _tabControl;
        private ToolStrip _toolStrip;
        private ContextMenuStrip _contextMenu;
        private FileSystemService _fsService;
        private string _sessionFile;

        public MainForm()
        {
            InitializeComponent();
            _fsService = new FileSystemService();
            _sessionFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "NetworkFileManager",
                "session.txt");

            Directory.CreateDirectory(Path.GetDirectoryName(_sessionFile));
            InitializeUI();
            LoadSession();
            FormClosing += MainForm_FormClosing;
        }

        private void InitializeComponent()
        {
            this.Text = "Network File Manager";
            this.Size = new Size(1200, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Icon = SystemIcons.Application;
        }

        private void InitializeUI()
        {
            _toolStrip = new ToolStrip
            {
                Dock = DockStyle.Top,
                GripStyle = ToolStripGripStyle.Hidden
            };

            var btnAddTab = new ToolStripButton("+ Вкладка", null, BtnAddTab_Click)
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text
            };

            var btnGoUp = new ToolStripButton("⬆ Вверх", null, BtnGoUp_Click)
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text
            };

            var btnRefresh = new ToolStripButton("🔄 Обновить", null, BtnRefresh_Click)
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text
            };

            _toolStrip.Items.Add(btnAddTab);
            _toolStrip.Items.Add(new ToolStripSeparator());
            _toolStrip.Items.Add(btnGoUp);
            _toolStrip.Items.Add(new ToolStripSeparator());
            _toolStrip.Items.Add(btnRefresh);

            _tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Alignment = TabAlignment.Top
            };

            _contextMenu = new ContextMenuStrip();
            var deleteItem = new ToolStripMenuItem("Удалить", null, DeleteItem_Click);
            var renameItem = new ToolStripMenuItem("Переименовать", null, RenameItem_Click);
            var createFolderItem = new ToolStripMenuItem("Создать папку", null, CreateFolder_Click);

            _contextMenu.Items.Add(createFolderItem);
            _contextMenu.Items.Add(new ToolStripSeparator());
            _contextMenu.Items.Add(renameItem);
            _contextMenu.Items.Add(deleteItem);

            Controls.Add(_tabControl);
            Controls.Add(_toolStrip);
        }

        private void BtnAddTab_Click(object sender, EventArgs e)
        {
            string path = ShowPathDialog();
            if (!string.IsNullOrEmpty(path) && _fsService.PathExists(path))
            {
                AddTab(path);
            }
            else if (!string.IsNullOrEmpty(path))
            {
                MessageBox.Show("Указанный путь не существует или недоступен.", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string ShowPathDialog()
        {
            using (var dialog = new Form())
            {
                dialog.Text = "Добавить сетевую папку";
                dialog.Size = new Size(500, 150);
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = false;

                var lblPath = new Label
                {
                    Text = "Введите путь к сетевой папке:",
                    Location = new Point(10, 15),
                    AutoSize = true
                };

                var txtPath = new TextBox
                {
                    Location = new Point(10, 40),
                    Width = 460,
                    Text = @"C:\Users"
                };

                var btnOk = new Button
                {
                    Text = "OK",
                    Location = new Point(390, 75),
                    Size = new Size(75, 25),
                    DialogResult = DialogResult.OK
                };

                var btnCancel = new Button
                {
                    Text = "Отмена",
                    Location = new Point(300, 75),
                    Size = new Size(75, 25),
                    DialogResult = DialogResult.Cancel
                };

                dialog.Controls.AddRange(new Control[] { lblPath, txtPath, btnOk, btnCancel });
                dialog.AcceptButton = btnOk;
                dialog.CancelButton = btnCancel;

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    return txtPath.Text.Trim();
                }
                return null;
            }
        }

        private void AddTab(string path, string customTitle = null)
        {
            foreach (FolderTabPage existingTab in _tabControl.TabPages)
            {
                if (existingTab.CurrentPath.Equals(path, StringComparison.OrdinalIgnoreCase))
                {
                    _tabControl.SelectedTab = existingTab;
                    return;
                }
            }

            string title = customTitle ?? _fsService.GetFolderName(path);
            var newTab = new FolderTabPage(this, path, title);
            _tabControl.TabPages.Add(newTab);
            _tabControl.SelectedTab = newTab;
        }

        public void UpdateCurrentTabPath(string path)
        {
            if (_tabControl.SelectedTab is FolderTabPage)
            {
                var currentTab = _tabControl.SelectedTab as FolderTabPage;
                if (currentTab != null)
                    currentTab.CurrentPath = path;
            }
        }

        public void ShowContextMenu(string itemPath, Point location)
        {
            _contextMenu.Tag = itemPath;
            _contextMenu.Show(_tabControl.SelectedTab, location);
        }

        private async void DeleteItem_Click(object sender, EventArgs e)
        {
            string path = _contextMenu.Tag?.ToString();
            if (string.IsNullOrEmpty(path)) return;

            string name = Path.GetFileName(path);
            var result = MessageBox.Show($"Удалить '{name}'? Это действие необратимо.", "Подтверждение удаления",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                try
                {
                    await _fsService.DeleteItemAsync(path);
                    if (_tabControl.SelectedTab is FolderTabPage)
                    {
                        var currentTab = _tabControl.SelectedTab as FolderTabPage;
                        if (currentTab != null)
                            currentTab.RefreshContent();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void RenameItem_Click(object sender, EventArgs e)
        {
            string oldPath = _contextMenu.Tag?.ToString();
            if (string.IsNullOrEmpty(oldPath)) return;

            string oldName = Path.GetFileName(oldPath);
            string newName = ShowInputDialog("Введите новое имя:", "Переименование", oldName);

            if (!string.IsNullOrEmpty(newName) && newName != oldName)
            {
                try
                {
                    await _fsService.RenameItemAsync(oldPath, newName);
                    if (_tabControl.SelectedTab is FolderTabPage)
                    {
                        var currentTab = _tabControl.SelectedTab as FolderTabPage;
                        if (currentTab != null)
                            currentTab.RefreshContent();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void CreateFolder_Click(object sender, EventArgs e)
        {
            if (!(_tabControl.SelectedTab is FolderTabPage))
                return;

            var currentTab = _tabControl.SelectedTab as FolderTabPage;
            if (currentTab == null) return;

            string folderName = ShowInputDialog("Введите имя новой папки:", "Создание папки", "Новая папка");

            if (!string.IsNullOrEmpty(folderName))
            {
                try
                {
                    await _fsService.CreateFolderAsync(currentTab.CurrentPath, folderName);
                    currentTab.RefreshContent();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private string ShowInputDialog(string prompt, string title, string defaultValue = "")
        {
            using (var dialog = new Form())
            {
                dialog.Text = title;
                dialog.Size = new Size(400, 150);
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;

                var lblPrompt = new Label
                {
                    Text = prompt,
                    Location = new Point(10, 15),
                    AutoSize = true
                };

                var txtInput = new TextBox
                {
                    Location = new Point(10, 40),
                    Width = 360,
                    Text = defaultValue
                };

                var btnOk = new Button
                {
                    Text = "OK",
                    Location = new Point(290, 75),
                    Size = new Size(75, 25),
                    DialogResult = DialogResult.OK
                };

                var btnCancel = new Button
                {
                    Text = "Отмена",
                    Location = new Point(200, 75),
                    Size = new Size(75, 25),
                    DialogResult = DialogResult.Cancel
                };

                dialog.Controls.AddRange(new Control[] { lblPrompt, txtInput, btnOk, btnCancel });
                dialog.AcceptButton = btnOk;
                dialog.CancelButton = btnCancel;

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    return txtInput.Text.Trim();
                }
                return null;
            }
        }

        private void BtnGoUp_Click(object sender, EventArgs e)
        {
            if (_tabControl.SelectedTab is FolderTabPage)
            {
                var currentTab = _tabControl.SelectedTab as FolderTabPage;
                if (currentTab != null)
                    currentTab.GoUp();
            }
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            if (_tabControl.SelectedTab is FolderTabPage)
            {
                var currentTab = _tabControl.SelectedTab as FolderTabPage;
                if (currentTab != null)
                    currentTab.RefreshContent();
            }
        }

        // ✅ СОХРАНЕНИЕ СЕССИИ В ОБЫЧНЫЙ TXT (БЕЗ JSON!)
        private void SaveSession()
        {
            try
            {
                using (var writer = new StreamWriter(_sessionFile))
                {
                    writer.WriteLine(_tabControl.TabPages.Count);

                    foreach (FolderTabPage tab in _tabControl.TabPages)
                    {
                        writer.WriteLine(tab.CurrentPath);
                        writer.WriteLine(tab.Text);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сохранения сессии: {ex.Message}");
            }
        }

        // ✅ ЗАГРУЗКА СЕССИИ ИЗ ОБЫЧНОГО TXT (БЕЗ JSON!)
        private void LoadSession()
        {
            try
            {
                if (!File.Exists(_sessionFile))
                {
                    AddTab(@"C:\");
                    return;
                }

                using (var reader = new StreamReader(_sessionFile))
                {
                    string line = reader.ReadLine();
                    if (!int.TryParse(line, out int count))
                    {
                        AddTab(@"C:\");
                        return;
                    }

                    for (int i = 0; i < count; i++)
                    {
                        string path = reader.ReadLine();
                        string title = reader.ReadLine();

                        if (string.IsNullOrEmpty(path))
                            continue;

                        if (_fsService.PathExists(path))
                        {
                            AddTab(path, title);
                        }
                        else
                        {
                            var tab = new FolderTabPage(this, path, $"[Нет доступа] {title}");
                            _tabControl.TabPages.Add(tab);
                        }
                    }
                }

                if (_tabControl.TabPages.Count == 0)
                {
                    AddTab(@"C:\");
                }

                if (_tabControl.TabPages.Count > 0)
                    _tabControl.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки сессии: {ex.Message}", "Предупреждение",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                AddTab(@"C:\");
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            SaveSession();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _tabControl.MouseDoubleClick += TabControl_MouseDoubleClick;
        }

        private void TabControl_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            for (int i = 0; i < _tabControl.TabPages.Count; i++)
            {
                Rectangle rect = _tabControl.GetTabRect(i);
                if (rect.Contains(e.Location))
                {
                    if (_tabControl.TabPages[i] is FolderTabPage)
                    {
                        var currentTab = _tabControl.TabPages[i] as FolderTabPage;
                        if (currentTab != null)
                        {
                            string newPath = ShowInputDialog(
                                "Изменить путь к папке:", "Редактирование пути", currentTab.CurrentPath);

                            if (!string.IsNullOrEmpty(newPath) && newPath != currentTab.CurrentPath)
                            {
                                if (_fsService.PathExists(newPath))
                                {
                                    currentTab.CurrentPath = newPath;
                                    currentTab.Text = _fsService.GetFolderName(newPath);
                                    currentTab.RefreshContent();
                                }
                                else
                                {
                                    MessageBox.Show("Указанный путь не существует или недоступен.", "Ошибка",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            }
                        }
                    }
                    break;
                }
            }
        }
    }
}