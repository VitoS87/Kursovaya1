using Avalonia.Controls;
using Avalonia.Platform.Storage;
using FurnitureSales.Data;
using FurnitureSales.ViewModels;

namespace FurnitureSales.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var db = new AppDbContext();
        DatabaseInitializer.EnsureCreated(db);
        DatabaseInitializer.Seed(db);

        var vm = new MainViewModel(db);

        vm.PickFile = async patterns =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Выберите файл",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Поддерживаемые файлы") { Patterns = patterns }
                }
            });
            return files.Count > 0 ? files[0].TryGetLocalPath() : null;
        };

        vm.PickSaveFile = async patterns =>
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Сохранить как",
                SuggestedFileName = "export",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("Файлы") { Patterns = patterns }
                }
            });
            return file?.TryGetLocalPath();
        };

        DataContext = vm;
    }
}