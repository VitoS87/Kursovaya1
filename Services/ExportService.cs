using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using iTextSharp.text;
using iTextSharp.text.pdf;
using OfficeOpenXml;

namespace FurnitureSales.Services;

public class ExportService
{
    public void ExportExcel(string path, string sheetName, string[] headers, IEnumerable<object[]> rows)
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        using var pkg = new ExcelPackage();
        var ws = pkg.Workbook.Worksheets.Add(sheetName);

        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cells[1, i + 1].Value = headers[i];
            ws.Cells[1, i + 1].Style.Font.Bold = true;
        }

        int r = 2;
        foreach (var row in rows)
        {
            for (int i = 0; i < row.Length; i++)
            {
                ws.Cells[r, i + 1].Value = row[i];
                if (row[i] is decimal or double)
                    ws.Cells[r, i + 1].Style.Numberformat.Format = "#,##0.00 \"₽\"";
            }
            r++;
        }

        if (ws.Dimension is not null) ws.Cells[ws.Dimension.Address].AutoFitColumns();
        EnsureDir(path);
        File.WriteAllBytes(path, pkg.GetAsByteArray());
    }

    public void ExportCsv(string path, string[] headers, IEnumerable<object[]> rows)
    {
        var sb = new StringBuilder(string.Join(";", headers));
        foreach (var row in rows)
            sb.AppendLine().Append(string.Join(";", row.Select(v =>
                v is decimal or double ? Convert.ToDecimal(v).ToString("0.##") : v?.ToString())));
        EnsureDir(path);
        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    public void ExportPdf(string path, string title, string[] headers,
                          IEnumerable<object[]> rows, string? chartPngPath = null)
    {
        EnsureDir(path);
        var doc = new Document(PageSize.A4, 40, 40, 40, 40);
        PdfWriter.GetInstance(doc, new FileStream(path, FileMode.Create));
        doc.Open();

        var bf = GetBaseFont();
        doc.Add(new Paragraph(title, new Font(bf, 16, Font.BOLD)));
        doc.Add(new Paragraph(" ", new Font(bf, 6)));

        var table = new PdfPTable(headers.Length) { WidthPercentage = 100 };
        foreach (var h in headers)
            table.AddCell(new Phrase(h, new Font(bf, 10, Font.BOLD)));

        decimal total = 0;
        foreach (var row in rows)
        {
            foreach (var cell in row)
                table.AddCell(new Phrase(cell?.ToString() ?? "", new Font(bf, 10)));
            if (row.Length > 0 && row[^1] is decimal d) total += d;
        }
        doc.Add(table);
        doc.Add(new Paragraph($"ИТОГО: {total:N2} ₽", new Font(bf, 12, Font.BOLD)));

        if (chartPngPath != null && File.Exists(chartPngPath))
        {
            var img = Image.GetInstance(chartPngPath);
            img.ScaleToFit(500f, 350f);
            doc.Add(img);
        }
        doc.Close();
    }

    private static BaseFont GetBaseFont()
    {
        string[] candidates =
        {
            @"c:\windows\fonts\arial.ttf",
            @"c:\windows\fonts\times.ttf",
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/usr/share/fonts/dejavu/DejaVuSans.ttf"
        };
        foreach (var f in candidates)
            if (File.Exists(f))
                return BaseFont.CreateFont(f, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
        return BaseFont.CreateFont(BaseFont.HELVETICA, BaseFont.CP1252, BaseFont.EMBEDDED);
    }

    private static void EnsureDir(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
    }
}