# 臺北 YouBike 2.0 即時站點查詢

C#／WPF 期末專題。程式讀取臺北市政府交通局的即時 JSON，以 LiveCharts2 比較站點的可借車輛和可還空位，並將所選站點匯出為 JSON。

## 開啟專題

1. Windows 10 版本 2004 以上或 Windows 11，安裝 Visual Studio 2022（17.8 以上）。安裝時勾選「.NET 桌面開發」，並確認已安裝 .NET 8 SDK。
2. 解壓縮專題，開啟 `YouBikeDashboard.sln`。第一次需要連網供 NuGet 還原套件。
3. 按 **F5**。啟動後會讀取即時站點資料。也可以在 Windows 終端機執行 `dotnet run --project YouBikeDashboard.csproj`。

## 操作方式

- 啟動時會下載資料。保留「每分鐘更新」勾選可自動刷新，也可按「立即更新」。右下方是提供機關，左下方會顯示最近下載時間。站點詳情中的回報時間來自政府 JSON 的 `mday` 欄位。
- 可同時搭配地區、站名或地址、站點狀態。行政區選單沿用原始資料的 `sarea` 分類，包含「臺大公館校區」。營運中剩 1 至 3 輛列為「車輛偏少」。
- 圖表依可借車數由高至低顯示篩選結果中前五個營運站點。同分依站點代號排序。可借與可還合計也採營運中的站點。
- 從清單點選站點可看詳細資料。按住 **Ctrl** 可多選，**Shift** 可選取連續資料，接著按「匯出選取 JSON」。匯出檔會附上資料來源、資料下載時間、匯出時間與筆數。
- 更新失敗時，畫面會提示連線或資料格式異常。如已有先前成功取得的資料，畫面會保留該份資料與其下載時間。

## 程式架構

| 檔案 | 內容 |
| --- | --- |
| `MainWindow.xaml` | WPF 查詢畫面、DataGrid 和 LiveCharts2 |
| `MainWindow.xaml.cs` | 更新、篩選、圖表、選取和匯出事件 |
| `Models/Station.cs` | 政府欄位對應和站點顯示狀態 |
| `Services/OpenData.cs` | HTTP 下載、JSON 反序列化與匯出 |
| `Services/StationQuery.cs` | 站點篩選和圖表排序 |

## 報告與錄影

- `docs/Report.html` 可在瀏覽器開啟。先在 Windows 執行程式，用 **Win + Shift + S** 截取「全市總覽」及「大安區＋捷運並選取兩筆」兩個畫面。再在報告上傳對應圖片，按「列印 PDF」輸出。列印設定選 A4、縮放 100%、關閉瀏覽器頁首頁尾，並勾選背景圖形。
- `docs/Demo-Script.md` 有約 90 秒的操作順序、口說講稿與繳交流程。

## 資料來源

- [政府資料開放平臺｜YouBike2.0 臺北市公共自行車即時資訊](https://data.gov.tw/dataset/137993)，臺北市政府交通局，政府資料開放授權條款第 1 版。
- [即時 JSON](https://tcgbusfs.blob.core.windows.net/dotapp/youbike/v2/youbike_immediate.json)
- [LiveChartsCore.SkiaSharpView.WPF 2.0.5](https://www.nuget.org/packages/LiveChartsCore.SkiaSharpView.WPF/2.0.5)
