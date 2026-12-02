using System.Windows;
using Microsoft.Win32;
using ArchiverApp.Models;
using ArchiverApp.Services;

namespace ArchiverApp
{
    public partial class ArchiveDetailsWindow : Window
    {
        private readonly Archive _archive;
        private readonly ArchiverFacade _facade;

        public ArchiveDetailsWindow(Archive archive, ArchiverFacade facade)
        {
            InitializeComponent();
            _archive = archive;
            _facade = facade;

            ArchiveInfoText.Text = $"Архів: {_archive.Name}{_archive.Format}";
            LoadItems();
        }

        private void LoadItems()
        {
            ItemsDataGrid.ItemsSource = _facade.GetArchiveItems(_archive);
        }

        private void AddFile_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Оберіть файл для додавання в архів"
            };

            if (dialog.ShowDialog() == true)
            {
                var result = _facade.AddFileToArchive(_archive, dialog.FileName);
                MessageBox.Show(
                    result.Message,
                    result.Success ? "Успішно" : "Помилка",
                    MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
                );

                if (result.Success)
                    LoadItems();
            }
        }

        private void RemoveFile_Click(object sender, RoutedEventArgs e)
        {
            if (ItemsDataGrid.SelectedItem is not ArchiveItem selected)
            {
                MessageBox.Show("Оберіть файл зі списку.");
                return;
            }

            var confirm = MessageBox.Show(
                $"Видалити файл \"{selected.InternalPath}\" з архіву?",
                "Підтвердження",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );

            if (confirm == MessageBoxResult.Yes)
            {
                var result = _facade.RemoveFileFromArchive(_archive, selected);
                MessageBox.Show(
                    result.Message,
                    result.Success ? "Успішно" : "Помилка",
                    MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
                );

                if (result.Success)
                    LoadItems();
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}