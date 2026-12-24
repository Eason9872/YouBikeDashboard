using System.Windows;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using SkiaSharp;

namespace YouBikeDashboard;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        var typeface = SKFontManager.Default.MatchCharacter('臺');
        if (typeface is not null)
        {
            LiveCharts.Configure(config => config.HasTextSettings(new TextSettings { DefaultTypeface = typeface }));
        }

        base.OnStartup(e);
    }
}
