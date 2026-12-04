using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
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
            LoadMetadata();
        }

        private void LoadItems()
        {
            try
            {
                ItemsDataGrid.ItemsSource = _facade.GetArchiveItems(_archive);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не вдалося завантажити список файлів:\n{ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadItemsAsync()
        {
            try
            {
                ItemsDataGrid.ItemsSource = await Task.Run(() => _facade.GetArchiveItems(_archive));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не вдалося оновити список файлів:\n{ex.Message}", "Помилка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMetadata()
        {
         var meta = _facade.GetArchiveMetadata(_archive);
         CreatedAtText.Text = $"Створено: {meta.CreatedAt:dd.MM.yyyy HH:mm}";
         MetaCompressionTextBox.Text = meta.CompressionLevel.ToString();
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

        private void SaveMetadata_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(MetaCompressionTextBox.Text, out int level))
            {
                MessageBox.Show("Введіть ціле число від 1 до 3.");
                return;
            }

            var result = _facade.UpdateArchiveMetadata(_archive, level, false);
            MessageBox.Show(result.Message, result.Success ? "Успіх" : "Помилка");
        }

        private async void AddFile_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Оберіть файл для додавання в архів"
            };

            if (dialog.ShowDialog() != true)
                return;

            await RunBusyAsync(async () =>
            {
                var result = await _facade.AddFileToArchiveAsync(_archive, dialog.FileName);
                MessageBox.Show(
                    result.Message,
                    result.Success ? "Успішно" : "Помилка",
                    MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
                );

                if (result.Success)
                    await LoadItemsAsync();
            });
        }

        private async void AddFolder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Оберіть папку для додавання в архів"
            };

            if (dialog.ShowDialog() != true)
                return;

            await RunBusyAsync(async () =>
            {
                var result = await _facade.AddFolderToArchiveAsync(_archive, dialog.FolderName);
                MessageBox.Show(
                    result.Message,
                    result.Success ? "Успішно" : "Помилка",
                    MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
                );

                if (result.Success)
                    await LoadItemsAsync();
            });
        }

        private async void RemoveFile_Click(object sender, RoutedEventArgs e)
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
                await RunBusyAsync(async () =>
                {
                    var result = await _facade.RemoveFileFromArchiveAsync(_archive, selected);
                    MessageBox.Show(
                        result.Message,
                        result.Success ? "Успішно" : "Помилка",
                        MessageBoxButton.OK,
                        result.Success ? MessageBoxImage.Information : MessageBoxImage.Error
                    );

                    if (result.Success)
                        await LoadItemsAsync();
                });
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}