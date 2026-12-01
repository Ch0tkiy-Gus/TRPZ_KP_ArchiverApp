using System.Windows;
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

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}