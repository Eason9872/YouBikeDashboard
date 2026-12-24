using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.Win32;
using SkiaSharp;
using YouBikeDashboard.Models;
using YouBikeDashboard.Services;

namespace YouBikeDashboard;

public partial class MainWindow : Window
{
    private const string AllDistricts = "全部行政區";

    private readonly CancellationTokenSource _lifetime = new();
    private readonly DispatcherTimer _polling = new() { Interval = TimeSpan.FromMinutes(1) };
    private IReadOnlyList<Station> _stations = Array.Empty<Station>();
    private DateTimeOffset? _lastFetch;
    private bool _updatingControls;
    private bool _refreshing;
    private bool _exporting;
    private bool _closed;

    public MainWindow()
    {
        _updatingControls = true;
        InitializeComponent();
        DistrictBox.ItemsSource = new[] { AllDistricts };
        DistrictBox.SelectedIndex = 0;
        StatusBox.SelectedIndex = 0;
        _updatingControls = false;

        Loaded += async (_, _) =>
        {
            AutoRefreshChanged(this, new RoutedEventArgs());
            await RefreshAsync();
        };
        Closed += (_, _) =>
        {
            _closed = true;
            _polling.Stop();
            _lifetime.Cancel();
            _lifetime.Dispose();
        };
        _polling.Tick += async (_, _) => await RefreshAsync();
    }

    private async void RefreshClicked(object sender, RoutedEventArgs e) => await RefreshAsync();

    private void AutoRefreshChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _closed)
            return;

        _polling.Stop();
        if (AutoRefreshBox.IsChecked == true)
            _polling.Start();
    }

    private async Task RefreshAsync()
    {
        if (_refreshing || _closed)
            return;

        _refreshing = true;
        RefreshButton.IsEnabled = false;
        FetchStatus.Text = "正在下載站點資料…";
        try
        {
            var rows = await OpenData.FetchAsync(_lifetime.Token);
            if (_closed)
                return;

            var selected = StationGrid.SelectedItems.Cast<Station>()
                .Select(station => station.Id).ToHashSet(StringComparer.Ordinal);
            _stations = rows;
            _lastFetch = OpenData.TaipeiNow;
            UpdateDistricts();
            ApplyFilters(selected);
            FetchStatus.Text = $"最後下載（臺灣時間） {_lastFetch:yyyy/MM/dd HH:mm:ss}　共 {_stations.Count:N0} 站";
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException
            or JsonException or IOException)
        {
            if (_closed)
                return;

            string reason = ex is JsonException ? "資料格式異常" : "連線失敗或逾時";
            FetchStatus.Text = _lastFetch is { } time
                ? $"{reason}，顯示上次成功下載的資料（{time:HH:mm:ss}）"
                : $"{reason}，請按「立即更新」重試。";
        }
        finally
        {
            _refreshing = false;
            if (!_closed)
                RefreshButton.IsEnabled = true;
        }
    }

    private void UpdateDistricts()
    {
        var current = DistrictBox.SelectedItem as string ?? AllDistricts;
        var districts = _stations.Select(row => row.District).Distinct()
            .OrderBy(name => name, StringComparer.Create(CultureInfo.GetCultureInfo("zh-TW"), false))
            .Prepend(AllDistricts).ToArray();

        _updatingControls = true;
        DistrictBox.ItemsSource = districts;
        DistrictBox.SelectedItem = districts.Contains(current) ? current : AllDistricts;
        _updatingControls = false;
    }

    private void FilterChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

    private void SearchChanged(object sender, TextChangedEventArgs e) => ApplyFilters();

    private void ClearFiltersClicked(object sender, RoutedEventArgs e)
    {
        _updatingControls = true;
        DistrictBox.SelectedIndex = 0;
        StatusBox.SelectedIndex = 0;
        SearchBox.Clear();
        _updatingControls = false;
        ApplyFilters();
    }

    private void ApplyFilters(IReadOnlySet<string>? selectedIds = null)
    {
        if (_updatingControls || _lastFetch is null)
            return;

        string? district = DistrictBox.SelectedIndex > 0 ? DistrictBox.SelectedItem as string : null;
        StationFilter status = (StationFilter)Math.Max(0, StatusBox.SelectedIndex);
        var rows = StationQuery.Filter(_stations, district, SearchBox.Text.Trim(), status).ToArray();
        var operating = rows.Where(row => row.IsOperating).ToArray();

        _updatingControls = true;
        StationGrid.ItemsSource = new ObservableCollection<Station>(rows);
        if (selectedIds is not null)
        {
            foreach (var row in rows.Where(row => selectedIds.Contains(row.Id)))
                StationGrid.SelectedItems.Add(row);
        }
        _updatingControls = false;

        CountText.Text = rows.Length.ToString("N0");
        RentText.Text = operating.Sum(row => row.Rentable).ToString("N0");
        ReturnText.Text = operating.Sum(row => row.Returnable).ToString("N0");
        EmptyText.Text = operating.Count(row => row.Rentable == 0).ToString("N0");
        UpdateChart(StationQuery.ChartRows(rows));
        UpdateSelectionDetails();
    }

    private void UpdateChart(Station[] rows)
    {
        ChartPlaceholder.Text = "目前條件沒有營運中的站點";
        ChartPlaceholder.Visibility = rows.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        StationChart.Visibility = rows.Length == 0 ? Visibility.Hidden : Visibility.Visible;
        if (rows.Length == 0)
        {
            StationChart.Series = Array.Empty<ISeries>();
            return;
        }

        StationChart.XAxes =
        [
            new Axis
            {
                Labels = rows.Select(row => row.DisplayName.Length > 9
                    ? row.DisplayName[..8] + "…" : row.DisplayName).ToArray(),
                MinStep = 1,
                ForceStepToMin = true,
                TextSize = 11
            }
        ];
        StationChart.YAxes = [new Axis { MinLimit = 0, MinStep = 1, TextSize = 11 }];
        StationChart.Series =
        [
            new ColumnSeries<int>
            {
                Name = "可借",
                Values = rows.Select(row => row.Rentable).ToArray(),
                Fill = new SolidColorPaint(SKColor.Parse("#078378"))
            },
            new ColumnSeries<int>
            {
                Name = "可還",
                Values = rows.Select(row => row.Returnable).ToArray(),
                Fill = new SolidColorPaint(SKColor.Parse("#6098E2"))
            }
        ];
    }

    private void StationSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_updatingControls)
            UpdateSelectionDetails();
    }

    private void UpdateSelectionDetails()
    {
        var selected = StationGrid.SelectedItems;
        SelectedText.Text = $"已選 {selected.Count:N0} 筆";
        ExportButton.IsEnabled = !_exporting && selected.Count > 0;

        var station = StationGrid.SelectedItem as Station;
        DetailTitle.Text = station?.DisplayName ?? "從下方清單選取站點";
        DetailAddress.Text = station?.Address ?? "";
        DetailStatus.Text = station is null ? "" : $"{station.Status}　可借 {station.Rentable}　可還 {station.Returnable}";
        DetailTime.Text = station is null ? "" : $"站點回報  {station.ReportedAt}";
    }

    private async void ExportClicked(object sender, RoutedEventArgs e)
    {
        if (_exporting || _lastFetch is not { } fetchedAt)
            return;

        var selected = StationGrid.SelectedItems.Cast<Station>().ToArray();
        if (selected.Length == 0)
            return;

        var dialog = new SaveFileDialog
        {
            Title = "匯出選取站點",
            Filter = "JSON 檔案 (*.json)|*.json",
            DefaultExt = ".json",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"youbike-{OpenData.TaipeiNow:yyyyMMdd-HHmmss}.json"
        };
        if (dialog.ShowDialog(this) != true)
            return;

        _exporting = true;
        ExportButton.IsEnabled = false;
        try
        {
            await OpenData.ExportAsync(dialog.FileName, selected, fetchedAt, _lifetime.Token);
            if (!_closed)
                MessageBox.Show(this, $"已匯出 {selected.Length} 個站點。", "匯出完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            if (!_closed)
                MessageBox.Show(this, "無法存檔，請確認資料夾可寫入，或選擇其他位置。", "匯出失敗",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        finally
        {
            _exporting = false;
            if (!_closed)
                UpdateSelectionDetails();
        }
    }
}
