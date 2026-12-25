using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureSales.Data;
using FurnitureSales.Models;
using FurnitureSales.Services;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
// ⚠ разрешение неоднозначности: System.Diagnostics.Contracts.Contract vs FurnitureSales.Models.Contract
using Contract = FurnitureSales.Models.Contract;

namespace FurnitureSales.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AppDbContext _db;
    private readonly DataService _data;
    private readonly ReportService _reports;
    private readonly ImportService _import;
    private readonly ExportService _export;
    private readonly ForecastService _forecast = new();

    public MainViewModel(AppDbContext db)
    {
        _db = db;
        _data = new DataService(db);
        _reports = new ReportService(db);
        _import = new ImportService(db);
        _export = new ExportService();

        LoadAll();
        BuildCharts();
        RefreshOverdue();
    }

    public Func<string[], Task<string?>>? PickFile { get; set; }
    public Func<string[], Task<string?>>? PickSaveFile { get; set; }

    private void LoadAll()
    {
        Models = new(_data.GetModels());
        Customers = new(_data.GetCustomers());
        Contracts = new(_data.GetContracts());
        Sales = new(_data.GetSales());
    }

    private void RefreshAll()
    {
        LoadAll();
        BuildCharts();
        RefreshOverdue();
    }

    // ==================== КОЛЛЕКЦИИ ====================
    [ObservableProperty] private ObservableCollection<FurnitureModel> _models = new();
    [ObservableProperty] private ObservableCollection<Customer> _customers = new();
    [ObservableProperty] private ObservableCollection<Contract> _contracts = new();
    [ObservableProperty] private ObservableCollection<Sale> _sales = new();

    // ==================== 1. МОДЕЛИ ====================
    [ObservableProperty] private FurnitureModel? _selectedModel;
    [ObservableProperty] private FurnitureModel _newModel = new();

    [RelayCommand]
    private void AddModel()
    {
        try { _data.AddModel(NewModel); NewModel = new FurnitureModel(); RefreshAll(); }
        catch (Exception ex) { LastError = ex.Message; }
    }

    [RelayCommand]
    private void UpdateModel()
    {
        if (SelectedModel is null) return;
        try { _data.UpdateModel(SelectedModel); RefreshAll(); }
        catch (Exception ex) { LastError = ex.Message; }
    }

    [RelayCommand]
    private void DeleteModel()
    {
        if (SelectedModel is null) return;
        try { _data.DeleteModel(SelectedModel.ModelId); RefreshAll(); }
        catch (Exception ex) { LastError = ex.Message; }
    }

    // ==================== 2. ПОКУПАТЕЛИ ====================
    [ObservableProperty] private Customer? _selectedCustomer;
    [ObservableProperty] private Customer _newCustomer = new();

    [RelayCommand]
    private void AddCustomer()
    {
        try { _data.AddCustomer(NewCustomer); NewCustomer = new Customer(); RefreshAll(); }
        catch (Exception ex) { LastError = ex.Message; }
    }

    [RelayCommand]
    private void UpdateCustomer()
    {
        if (SelectedCustomer is null) return;
        try { _data.UpdateCustomer(SelectedCustomer); RefreshAll(); }
        catch (Exception ex) { LastError = ex.Message; }
    }

    [RelayCommand]
    private void DeleteCustomer()
    {
        if (SelectedCustomer is null) return;
        try { _data.DeleteCustomer(SelectedCustomer.CustomerId); RefreshAll(); }
        catch (Exception ex) { LastError = ex.Message; }
    }

    // ==================== 3. ДОГОВОРЫ ====================
    [ObservableProperty] private DateTime? _filterFrom;
    [ObservableProperty] private DateTime? _filterTo;
    [ObservableProperty] private Customer? _filterCustomer;
    [ObservableProperty] private Contract? _selectedContract;

    [ObservableProperty] private string _newContractNumber = "";
    [ObservableProperty] private Customer? _newContractCustomer;
    [ObservableProperty] private DateTime? _newContractSigned = DateTime.Today;
    [ObservableProperty] private DateTime? _newContractExecution = DateTime.Today.AddMonths(1);
    [ObservableProperty] private string _newContractStatus = "В работе";

    [RelayCommand]
    private void ApplyFilter()
        => Contracts = new(_data.GetContracts(FilterFrom, FilterTo, FilterCustomer?.CustomerId));

    [RelayCommand]
    private void ResetFilter()
    {
        FilterFrom = FilterTo = null;
        FilterCustomer = null;
        Contracts = new(_data.GetContracts());
    }

    [RelayCommand]
    private void AddContract()
    {
        if (NewContractCustomer is null || NewContractSigned is null || NewContractExecution is null)
        { LastError = "Заполните номер, покупателя и даты"; return; }
        try
        {
            _data.AddContract(new Contract
            {
                Number = NewContractNumber,
                CustomerId = NewContractCustomer.CustomerId,
                SignedDate = NewContractSigned.Value,
                ExecutionDate = NewContractExecution.Value,
                Status = NewContractStatus
            });
            NewContractNumber = "";
            RefreshAll();
        }
        catch (Exception ex) { LastError = ex.Message; }
    }

    [RelayCommand]
    private void DeleteContract()
    {
        if (SelectedContract is null) return;
        try { _data.DeleteContract(SelectedContract.ContractId); RefreshAll(); }
        catch (Exception ex) { LastError = ex.Message; }
    }

    // ==================== 4. ПРОДАЖИ ====================
    [ObservableProperty] private Contract? _selectedSaleContract;
    [ObservableProperty] private FurnitureModel? _selectedSaleModel;
    [ObservableProperty] private int _saleQuantity = 1;
    [ObservableProperty] private Sale? _selectedSale;

    public decimal SaleSum => (SelectedSaleModel?.Price ?? 0) * SaleQuantity;
    partial void OnSelectedSaleModelChanged(FurnitureModel? value) => OnPropertyChanged(nameof(SaleSum));
    partial void OnSaleQuantityChanged(int value) => OnPropertyChanged(nameof(SaleSum));

    [RelayCommand]
    private void AddSale()
    {
        if (SelectedSaleContract is null || SelectedSaleModel is null)
        { LastError = "Выберите договор и модель"; return; }
        try
        {
            _data.AddSale(SelectedSaleContract.ContractId, SelectedSaleModel.ModelId, SaleQuantity);
            Sales = new(_data.GetSales());
            Contracts = new(_data.GetContracts());
        }
        catch (Exception ex) { LastError = ex.Message; }
    }

    [RelayCommand]
    private void DeleteSale()
    {
        if (SelectedSale is null) return;
        try { _data.DeleteSale(SelectedSale.SaleId); RefreshAll(); }
        catch (Exception ex) { LastError = ex.Message; }
    }

    // ==================== СООБЩЕНИЕ ОБ ОШИБКЕ ====================
    [ObservableProperty] private string _lastError = "";
    partial void OnLastErrorChanged(string value)
    {
        if (!string.IsNullOrEmpty(value)) _ = ClearErrorAsync();
    }
    private async Task ClearErrorAsync()
    {
        await Task.Delay(6000);
        await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => LastError = "");
    }

    // ==================== 5. ОТЧЁТЫ ====================
    public string[] ReportNames { get; } =
    {
        "1. Сводка по покупателям",
        "2. Сводка по моделям",
        "3. Непроданные модели",
        "4. Исполнение договоров",
        "5. Топ-5 моделей по выручке"
    };

    [ObservableProperty] private int _selectedReportIndex;
    [ObservableProperty] private DataView? _reportView;
    [ObservableProperty] private string _reportTitle = "Выберите отчёт и нажмите «Построить»";

    private readonly List<object[]> _currentReportRows = new();
    private string[] _currentReportHeaders = Array.Empty<string>();

    [RelayCommand]
    private void BuildReport()
    {
        var rows = SelectedReportIndex switch
        {
            0 => _reports.CustomersSummary(),
            1 => _reports.ModelsSummary(),
            2 => _reports.UnsoldModels(),
            3 => _reports.ContractsExecution(),
            4 => _reports.Top5Models(),
            _ => new List<object[]>()
        };

        _currentReportHeaders = SelectedReportIndex switch
        {
            0 => new[] { "Покупатель", "Договоров", "Продано ед.", "Сумма продаж, ₽" },
            1 => new[] { "Модель", "Стоимость, ₽", "Продаж, шт.", "Выручка, ₽" },
            2 => new[] { "Модель", "Стоимость, ₽" },
            3 => new[] { "Договор", "Покупатель", "Оформлен", "Исполнить", "Статус", "Сумма, ₽" },
            4 => new[] { "Модель", "Выручка, ₽", "Доля от общей выручки" },
            _ => Array.Empty<string>()
        };
        _currentReportRows.Clear();
        _currentReportRows.AddRange(rows);

        var dt = new DataTable();
        foreach (var h in _currentReportHeaders) dt.Columns.Add(h);
        foreach (var r in rows) dt.Rows.Add(r.Cast<object>().ToArray());

        ReportView = dt.DefaultView;
        ReportTitle = ReportNames[SelectedReportIndex];
    }

    [RelayCommand]
    private async Task ExportReportExcel()
    {
        if (PickSaveFile is null || _currentReportRows.Count == 0) return;
        var path = await PickSaveFile(new[] { "*.xlsx" });
        if (path is null) return;
        _export.ExportExcel(path, "Отчёт", _currentReportHeaders, _currentReportRows);
    }

    [RelayCommand]
    private async Task ExportReportPdf()
    {
        if (PickSaveFile is null || _currentReportRows.Count == 0) return;
        var path = await PickSaveFile(new[] { "*.pdf" });
        if (path is null) return;
        string? chart = File.Exists("Reports/chart_sales_by_model.png") ? "Reports/chart_sales_by_model.png" : null;
        _export.ExportPdf(path, ReportTitle, _currentReportHeaders, _currentReportRows, chart);
    }

    // ==================== 6. ГРАФИКИ ====================
    public ISeries[] SalesByModel { get; set; } = Array.Empty<ISeries>();
    public ISeries[] ShareByCustomer { get; set; } = Array.Empty<ISeries>();
    public ISeries[] MonthlyTrend { get; set; } = Array.Empty<ISeries>();
    public ISeries[] PriceHistogram { get; set; } = Array.Empty<ISeries>();

    public Axis[] ModelXAxis { get; set; } = { new() { Name = "Модель мебели", LabelsRotation = 20 } };
    public Axis[] MonthXAxis { get; set; } = { new() { Name = "Месяц" } };
    public Axis[] PriceXAxis { get; set; } = { new() { Name = "Стоимость модели, ₽" } };
    public Axis[] MoneyYAxis { get; set; } = { new() { Name = "Выручка, ₽" } };
    public Axis[] CountYAxis { get; set; } = { new() { Name = "Кол-во моделей" } };

    private void BuildCharts()
    {
        var byModel = _reports.ModelsSummary();
        ModelXAxis = new Axis[]
        {
            new()
            {
                Name = "Модель мебели",
                LabelsRotation = 20,
                Labels = byModel.Select(r => r[0]?.ToString() ?? "").ToArray()
            }
        };
        SalesByModel = new ISeries[]
        {
            new ColumnSeries<decimal>
            {
                Name = "Выручка, ₽",
                Values = byModel.Select(r => Convert.ToDecimal(r[3])).ToArray(),
                DataLabelsPaint = new SolidColorPaint(SKColors.Black)
            }
        };

        ShareByCustomer = _reports.CustomersSummary()
            .Where(r => Convert.ToDecimal(r[3]) > 0)
            .Select(r => (ISeries)new PieSeries<decimal>
            {
                Name = r[0]?.ToString(),
                Values = new[] { Convert.ToDecimal(r[3]) }
            }).ToArray();

        var months = _reports.MonthlyRevenue();
        MonthXAxis = new Axis[]
        {
            new() { Name = "Месяц", Labels = months.Keys.ToArray(), LabelsRotation = 15 }
        };
        MonthlyTrend = new ISeries[]
        {
            new LineSeries<decimal>
            {
                Name = "Выручка по месяцам",
                Values = months.Values.ToArray(),
                GeometryStroke = new SolidColorPaint(SKColors.SteelBlue, 2),
                Fill = null
            }
        };

        var prices = Models.Select(m => (double)m.Price).ToList();
        var (counts, labels) = BuildHistogram(prices, 5);
        PriceXAxis = new Axis[] { new() { Name = "Стоимость, ₽", Labels = labels } };
        PriceHistogram = new ISeries[]
        {
            new ColumnSeries<int> { Name = "Кол-во моделей", Values = counts }
        };
    }

    private static (int[] counts, string[] labels) BuildHistogram(List<double> values, int bins)
    {
        if (values.Count == 0) return (Array.Empty<int>(), Array.Empty<string>());
        double min = values.Min(), max = values.Max();
        if (max <= min) max = min + 1;
        double width = (max - min) / bins;
        var counts = new int[bins];
        foreach (var v in values)
        {
            int idx = (int)((v - min) / width);
            if (idx >= bins) idx = bins - 1;
            counts[idx]++;
        }
        var labels = new string[bins];
        for (int i = 0; i < bins; i++)
            labels[i] = $"{min + i * width:N0}–{min + (i + 1) * width:N0}";
        return (counts, labels);
    }

    [RelayCommand]
    private void SaveChart1()
        => ChartService.SaveCartesianPng("Reports/chart_sales_by_model.png", SalesByModel, ModelXAxis, MoneyYAxis);

    [RelayCommand]
    private void SaveChart2()
        => ChartService.SavePiePng("Reports/chart_customers_share.png", ShareByCustomer);

    [RelayCommand]
    private void SaveChart3()
        => ChartService.SaveCartesianPng("Reports/chart_monthly_trend.png", MonthlyTrend, MonthXAxis, MoneyYAxis);

    [RelayCommand]
    private void SaveChart4()
        => ChartService.SaveCartesianPng("Reports/chart_price_histogram.png", PriceHistogram, PriceXAxis, CountYAxis);

    // ==================== 7. ИМПОРТ / ЭКСПОРТ ====================
    public string[] ImportSources { get; } =
    {
        "CSV — покупатели", "CSV — модели", "CSV — договоры",
        "Excel — продажи (лист «Продажи»)", "JSON — полная структура", "XML"
    };
    [ObservableProperty] private int _selectedImportSource;
    [ObservableProperty] private string _importPath = "";
    [ObservableProperty] private ObservableCollection<ImportError> _importErrors = new();

    public string[] ExportSubjects { get; } = { "Модели", "Покупатели", "Договоры", "Продажи", "Отчёт 5 (топ-5)" };
    [ObservableProperty] private int _selectedExportSubject;
    public string[] ExportFormats { get; } = { "Excel (.xlsx)", "CSV (.csv)", "PDF (.pdf)" };
    [ObservableProperty] private int _selectedExportFormat;
    [ObservableProperty] private string _exportPath = "";

    [RelayCommand]
    private async Task BrowseImport()
    {
        if (PickFile is null) return;
        var p = await PickFile(new[] { "*.*" });
        if (p is not null) ImportPath = p;
    }

    [RelayCommand]
    private async Task BrowseExport()
    {
        if (PickSaveFile is null) return;
        var pattern = SelectedExportFormat switch { 0 => "*.xlsx", 1 => "*.csv", _ => "*.pdf" };
        var p = await PickSaveFile(new[] { pattern });
        if (p is not null) ExportPath = p;
    }

    [RelayCommand]
    private void Import()
    {
        _import.Errors.Clear();
        switch (SelectedImportSource)
        {
            case 0: _import.ImportCsv(ImportPath, "Customers"); break;
            case 1: _import.ImportCsv(ImportPath, "Models"); break;
            case 2: _import.ImportCsv(ImportPath, "Contracts"); break;
            case 3: _import.ImportExcelSales(ImportPath); break;
            case 4: _import.ImportJson(ImportPath); break;
            case 5: _import.ImportXml(ImportPath); break;
        }
        ImportErrors = new(_import.Errors);
        RefreshAll();
    }

    [RelayCommand]
    private void Export()
    {
        if (string.IsNullOrWhiteSpace(ExportPath)) { LastError = "Укажите путь сохранения"; return; }

        string[] headers;
        List<object[]> rows;

        switch (SelectedExportSubject)
        {
            case 0:
                headers = new[] { "ID", "Название", "Модель", "Характеристики", "Стоимость, ₽" };
                rows = _data.GetModels().Select(m => new object[] { m.ModelId, m.Name, m.Article, m.Characteristics, m.Price }).ToList();
                break;
            case 1:
                headers = new[] { "ID", "Код", "Название", "Адрес", "Телефон" };
                rows = _data.GetCustomers().Select(c => new object[] { c.CustomerId, c.Code, c.Name, c.Address, c.Phone }).ToList();
                break;
            case 2:
                headers = new[] { "№ договора", "Покупатель", "Оформлен", "Исполнить", "Сумма, ₽", "Статус" };
                rows = _data.GetContracts().Select(c => new object[] { c.Number, c.CustomerName, c.SignedDate.ToString("dd.MM.yyyy"), c.ExecutionDate.ToString("dd.MM.yyyy"), c.Total, c.Status }).ToList();
                break;
            case 3:
                headers = new[] { "ID", "Договор", "Модель", "Кол-во", "Цена, ₽", "Сумма, ₽" };
                rows = _data.GetSales().Select(s => new object[] { s.SaleId, s.ContractNumber, s.ModelName, s.Quantity, s.UnitPrice, s.Sum }).ToList();
                break;
            default:
                headers = new[] { "Модель", "Выручка, ₽", "Доля" };
                rows = _reports.Top5Models();
                break;
        }

        switch (SelectedExportFormat)
        {
            case 0: _export.ExportExcel(ExportPath, "Данные", headers, rows); break;
            case 1: _export.ExportCsv(ExportPath, headers, rows); break;
            case 2:
                _export.ExportPdf(ExportPath, "Отчёт по продажам", headers, rows,
                                      File.Exists("Reports/chart_sales_by_model.png") ? "Reports/chart_sales_by_model.png" : null); break;
        }
    }

    // ==================== 8. УВЕДОМЛЕНИЯ ====================
    public ObservableCollection<string> OverdueNotices { get; } = new();

    private void RefreshOverdue()
    {
        OverdueNotices.Clear();
        foreach (var msg in new NotificationService().GetOverdue(_db))
            OverdueNotices.Add(msg);
    }

    // ==================== 9. ПРОГНОЗ СПРОСА ====================
    [ObservableProperty] private string _forecastResult = "";

    [RelayCommand]
    private void BuildForecast()
    {
        if (SelectedSaleModel is null) { LastError = "Выберите модель на вкладке «Продажи»"; return; }
        var months = _reports.MonthlyRevenue().Values.ToList();
        var (a, b, f, r2) = _forecast.Forecast(months, 3);
        ForecastResult = $"Прогноз выручки через 3 мес.: {f:N2} ₽  (y = {a:N2} + {b:N2}·t, R² = {r2:F2})";
    }
}