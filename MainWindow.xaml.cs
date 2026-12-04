using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.Data.Sqlite;
using ArchiverApp.Data;
using ArchiverApp.Services;
using ArchiverApp.Models;

namespace ArchiverApp
{
    public partial class MainWindow : Window
    {
        private readonly SqliteArchiveRepository _repo;

        public MainWindow()
        {
            InitializeComponent();
            var db = new SqliteConnection("Data Source=archiver.db");
            _repo = new SqliteArchiveRepository(db);
            LoadArchives();
        }

        private void LoadArchives()
        {
            try
            {
                ArchivesDataGrid.ItemsSource = _repo.GetAllArchives();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка завантаження списку архівів із БД:\n{ex.Message}", "Помилка бази даних", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadArchivesAsync()
        {
            try
            {
                ArchivesDataGrid.ItemsSource = await Task.Run(() => _repo.GetAllArchives());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Помилка оновлення списку архівів:\n{ex.Message}", "Помилка бази даних", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task RunBusyAsync(Func<Task> operation)
        {
            IsEnabled = false;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                await operation();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Сталася непередбачена помилка:\n{ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                Mouse.OverrideCursor = null;
                IsEnabled = true;
            }
        }

        private async void CreateArchive_Click(object sender, RoutedEventArgs e)
        {
            var createWindow = new CreateArchiveWindow(_repo)
            {
                Owner = this
            };

            if (createWindow.ShowDialog() == true)
            {
                await LoadArchivesAsync();
            }
        }

        private async void TestArchive_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            await RunBusyAsync(async () =>
            {
                var facade = new ArchiverFacade(_repo);
                var result = await facade.VerifyArchiveAsync(selected);
                MessageBox.Show(result.Message, result.IsValid ? "Успішно" : "Помилка");
            });
        }

        private async void CheckIntegrity_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            await RunBusyAsync(async () =>
            {
                var facade = new ArchiverFacade(_repo);
                var result = await facade.TestArchiveForDamageAsync(selected);
                MessageBox.Show(
                    result.Message,
                    result.IsHealthy ? "Тестування пройдено" : "Архів пошкоджено",
                    MessageBoxButton.OK,
                    result.IsHealthy ? MessageBoxImage.Information : MessageBoxImage.Error
                );
            });
        }

        private async void OpenDetails_Click(object sender, RoutedEventArgs e)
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
            await LoadArchivesAsync();
        }

        private async void DeleteArchive_Click(object sender, RoutedEventArgs e)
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
                await RunBusyAsync(async () =>
                {
                    var facade = new ArchiverFacade(_repo);
                    var result = await facade.DeleteArchiveAsync(selected);
                    if (!result.Success)
                    {
                        MessageBox.Show(result.Message, "Помилка видалення", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    await LoadArchivesAsync();
                });
            }
        }

        private async void SplitArchive_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            await RunBusyAsync(async () =>
            {
                var facade = new ArchiverFacade(_repo);
                var result = await facade.SplitArchiveAsync(selected);
                MessageBox.Show(
                    result.Message,
                    result.Success ? "Успішно" : "Помилка",
                    MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
                );
            });
        }

        private async void ExtractArchive_Click(object sender, RoutedEventArgs e)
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

            await RunBusyAsync(async () =>
            {
                var facade = new ArchiverFacade(_repo);
                var result = await facade.ExtractArchiveAsync(selected, dialog.FolderName);
                MessageBox.Show(
                    result.Message,
                    result.Success ? "Розпакування завершено" : "Помилка",
                    MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
                );
            });
        }

        private async void MergeArchive_Click(object sender, RoutedEventArgs e)
        {
            if (ArchivesDataGrid.SelectedItem is not Archive selected)
            {
                MessageBox.Show("Оберіть архів зі списку.");
                return;
            }

            await RunBusyAsync(async () =>
            {
                var facade = new ArchiverFacade(_repo);
                var result = await facade.MergeArchivePartsAsync(selected);
                MessageBox.Show(
                    result.Message,
                    result.Success ? "Об'єднання завершено" : "Помилка",
                    MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
                );
            });
        }
    }
}