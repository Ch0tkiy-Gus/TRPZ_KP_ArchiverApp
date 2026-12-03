using System.Windows;
using Microsoft.Data.Sqlite;
using ArchiverApp.Data;
using ArchiverApp.Services;
using ArchiverApp.Models;

namespace ArchiverApp
{
    public partial class MainWindow : Window
    {
        private SqliteArchiveRepository _repo;

        public MainWindow()
        {
            InitializeComponent();
            var db = new SqliteConnection("Data Source=archiver.db");
            _repo = new SqliteArchiveRepository(db);
            LoadArchives();
        }

        private void LoadArchives()
        {
            ArchivesDataGrid.ItemsSource = _repo.GetAllArchives();
        }

        private void CreateArchive_Click(object sender, RoutedEventArgs e)
        {
            var createWindow = new CreateArchiveWindow(_repo);
            if (createWindow.ShowDialog() == true)
            {
                LoadArchives();
            }
        }

        private void TestArchive_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            var facade = new ArchiverFacade(_repo);
         var result = facade.VerifyArchive(selected);
            MessageBox.Show(result.Message, result.IsValid ? "Успішно" : "Помилка");
        }

        private void CheckIntegrity_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            var facade = new ArchiverFacade(_repo);
            var result = facade.TestArchiveForDamage(selected);
            MessageBox.Show(
                result.Message,
                result.IsHealthy ? "Тестування пройдено" : "Архів пошкоджено",
                MessageBoxButton.OK,
                result.IsHealthy ? MessageBoxImage.Information : MessageBoxImage.Error
            );
        }


        private void OpenDetails_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            var facade = new ArchiverFacade(_repo);
            var detailsWindow = new ArchiveDetailsWindow(selected, facade)
            {
                Owner = this
            };
            detailsWindow.ShowDialog();
            LoadArchives();
        }

        private void DeleteArchive_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                 MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            var confirm = MessageBox.Show(
                $"Видалити архів \"{selected.Name}{selected.Format}\"?",
                "Підтвердження",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );

            if (confirm == MessageBoxResult.Yes)
         {
                var facade = new ArchiverFacade(_repo);
                facade.DeleteArchive(selected);
                LoadArchives();
            }  
        }

        private void SplitArchive_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            var facade = new ArchiverFacade(_repo);
            var result = facade.SplitArchive(selected);
            MessageBox.Show(
                result.Message,
                result.Success ? "Успішно" : "Помилка",
                MessageBoxButton.OK,
                result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
            );
        }

        private void ExtractArchive_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "Оберіть папку для розпакування архіву"
            };

            if (dialog.ShowDialog() != true)
                return;

            var facade = new ArchiverFacade(_repo);
            var result = facade.ExtractArchive(selected, dialog.FolderName);
            MessageBox.Show(
                result.Message,
                result.Success ? "Розпакування завершено" : "Помилка",
                MessageBoxButton.OK,
                result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
            );
        }

        private void MergeArchive_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            var facade = new ArchiverFacade(_repo);
            var result = facade.MergeArchiveParts(selected);
            MessageBox.Show(
                result.Message,
                result.Success ? "Об'єднання завершено" : "Помилка",
                MessageBoxButton.OK,
                result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
            );
        }
    }
}