using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using ArchiverApp.Data;
using ArchiverApp.Services;

namespace ArchiverApp
{
    public partial class CreateArchiveWindow : Window
    {
        private readonly SqliteArchiveRepository _repo;
        private List<string> _selectedFiles = new List<string>();

        public CreateArchiveWindow(SqliteArchiveRepository repo)
        {
            InitializeComponent();
            _repo = repo;
        }

        // вибір файлів для архіву
        private void SelectFiles_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Multiselect = true,
                Title = "Оберіть файли для архіву"
            };

            if (dialog.ShowDialog() == true)
            {
                foreach (var file in dialog.FileNames)
                {
                    if (!_selectedFiles.Contains(file))
                    {
                        _selectedFiles.Add(file);
                        FilesListBox.Items.Add(Path.GetFileName(file));
                    }
                }
            }
        }

        // перевірка полів і створення архіву через фасад
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                MessageBox.Show("Введіть назву архіву.");
                return;
            }

            if (_selectedFiles.Count == 0)
            {
                MessageBox.Show("Оберіть хоча б один файл.");
                return;
            }

            var format = (FormatComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? ".zip";

            var facade = new ArchiverFacade(_repo);
            facade.CreateArchive(
                NameTextBox.Text,
                format,
                int.Parse(CompressionTextBox.Text),
                _selectedFiles
            );

            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}