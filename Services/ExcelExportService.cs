
using ClosedXML.Excel;
using LandData.Models;

namespace LandData.Services
{
    public class ExcelExportService
    {
        public void Export(IEnumerable<Region> regions, string path)
        {
            using var workbook = new XLWorkbook();

            var worksheet = workbook.Worksheets.Add("Данные регионов");

            string[] headers =
            {
                "Код региона",
                "Регион",
                "Вид правила",
                "Значение",
                "Числовое значение",
                "Комментарий",
                "Дата редакции",
                "Примечание",
                "Дата изменения"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
            }

            var header = worksheet.Range(1, 1, 1, headers.Length);

            header.Style.Font.Bold = true;
            header.Style.Font.FontColor =
                XLColor.White;
            header.Style.Fill.BackgroundColor =
                XLColor.DarkBlue;

            header.Style.Alignment.Horizontal =
                XLAlignmentHorizontalValues.Center;

            int row = 2;

            foreach (var region in regions.OrderBy(r => r.Code))
            {
                foreach (var rule in region.Rules.OrderBy(r => r.Category))
                {
                    worksheet.Cell(row, 1).Value = region.Code;
                    worksheet.Cell(row, 2).Value = region.Name;
                    worksheet.Cell(row, 3).Value = rule.CategoryName;
                    worksheet.Cell(row, 4).Value = rule.ValueText ?? "";

                    if (rule.ValueNumber.HasValue)
                    {
                        worksheet.Cell(row, 5).Value =
                            (double)rule.ValueNumber.Value;

                        worksheet.Cell(row, 5).Style.NumberFormat.Format =
                            "0.##%";
                    }

                    worksheet.Cell(row, 6).Value = rule.Comment ?? "";

                    if (rule.EditionDate.HasValue)
                    {
                        worksheet.Cell(row, 7).Value =
                            rule.EditionDate.Value;

                        worksheet.Cell(row, 7).Style.DateFormat.Format =
                            "dd.MM.yyyy";
                    }

                    worksheet.Cell(row, 8).Value = rule.Note ?? "";

                    worksheet.Cell(row, 9).Value = rule.UpdatedAt;
                    worksheet.Cell(row, 9).Style.DateFormat.Format =
                        "dd.MM.yyyy HH:mm";

                    row++;
                }
            }

            var usedRange = worksheet.RangeUsed();

            if (usedRange != null)
            {
                usedRange.Style.Alignment.Vertical =
                    XLAlignmentVerticalValues.Center;

                usedRange.Style.Alignment.WrapText = true;

                usedRange.Style.Border.OutsideBorder =
                    XLBorderStyleValues.Thin;

                usedRange.Style.Border.InsideBorder =
                    XLBorderStyleValues.Hair;
            }

            worksheet.SheetView.FreezeRows(1);
            worksheet.Columns().AdjustToContents();

            workbook.SaveAs(path);
        }
    }
}
