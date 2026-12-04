using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using ArchiverApp.Data;
using ArchiverApp.Services;

namespace ArchiverApp
{
    public partial class CreateArchiveWindow : Window
    {
        private readonly SqliteArchiveRepository _repo;
        private readonly List<string> _selectedPaths = new List<string>();

        public CreateArchiveWindow(SqliteArchiveRepository repo)
        {
            InitializeComponent();
            _repo = repo;
        }

        private void SelectFiles_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Multiselect = true,
                Title = "Оберіть файли для архівації"
            };

            if (dialog.ShowDialog() == true)
            {
                foreach (var file in dialog.FileNames)
                {
                    if (!_selectedPaths.Contains(file))
                    {
                        _selectedPaths.Add(file);
                        FilesListBox.Items.Add($"[Файл] {file}");
                    }
                }
            }
        }

        private void SelectFolder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Multiselect = true,
                Title = "Оберіть папку для архівації"
            };

            if (dialog.ShowDialog() == true)
            {
                foreach (var folder in dialog.FolderNames)
                {
                    if (!_selectedPaths.Contains(folder))
                    {
                        _selectedPaths.Add(folder);
                        FilesListBox.Items.Add($"[Папка] {folder}");
                    }
                }
            }
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            string name = NameTextBox.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Введіть назву архіву.");
                return;
            }

            if (!int.TryParse(CompressionTextBox.Text, out int compressionLevel) || compressionLevel < 1 || compressionLevel > 3)
            {
                MessageBox.Show("Рівень стиснення має бути від 1 до 3 (1 — легкий, 2 — оптимальний, 3 — максимальний).");
                return;
            }

            if (_selectedPaths.Count == 0)
            {
                MessageBox.Show("Оберіть хоча б один файл або папку.");
                return;
            }

            string format = (FormatComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? ".zip";

            IsEnabled = false;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                var facade = new ArchiverFacade(_repo);
                await facade.CreateArchiveAsync(name, format, compressionLevel, _selectedPaths);

                DialogResult = true;
                Close();
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Помилка створення архіву", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Непередбачена помилка під час архівації:\n{ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                IsEnabled = true;
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}