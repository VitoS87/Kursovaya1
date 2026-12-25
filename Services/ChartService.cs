using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.SKCharts;
using SkiaSharp;
using System.IO;
namespace FurnitureSales.Services;

public static class ChartService
{
    public static void SaveCartesianPng(string path, ISeries[] series,
                                        Axis[] xAxes, Axis[] yAxes, int w = 1000, int h = 600)
    {
        EnsureDir(path);
        var chart = new SKCartesianChart
        {
            Width = w,
            Height = h,
            Series = series,
            XAxes = xAxes,
            YAxes = yAxes
        };
        using var img = chart.GetImage();
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        using var fs = File.Create(path);
        data.SaveTo(fs);
    }

    public static void SavePiePng(string path, ISeries[] series, int w = 900, int h = 600)
    {
        EnsureDir(path);
        var chart = new SKPieChart { Width = w, Height = h, Series = series };
        using var img = chart.GetImage();
        using var data = img.Encode(SKEncodedImageFormat.Png, 100);
        using var fs = File.Create(path);
        data.SaveTo(fs);
    }

    private static void EnsureDir(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
    }
}