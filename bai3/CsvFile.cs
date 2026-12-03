using System.Globalization;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace SupermarketManagement;

internal static class CsvFile
{
    private static readonly string[] Headers = { "Id", "Name", "Category", "Price", "Quantity", "ImagePath" };
    private static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";
    public static void Write(string path, IEnumerable<Product> products)
    {
        // UTF-8 BOM để Excel đọc tiếng Việt; dấu phẩy, escape theo chuẩn CSV.
        using var writer = new StreamWriter(path, false, new UTF8Encoding(true));
        writer.WriteLine(string.Join(",", Headers));
        foreach (var p in products)
            writer.WriteLine(string.Join(",", new[] { Quote(p.Id), Quote(p.Name), Quote(p.Category), p.Price.ToString(CultureInfo.InvariantCulture), p.Quantity.ToString(CultureInfo.InvariantCulture), Quote(p.ImagePath) }));
    }
    public static List<Product> Read(string path)
    {
        string header = File.ReadLines(path).FirstOrDefault() ?? throw new FormatException("File CSV trống.");
        using var parser = new TextFieldParser(path, Encoding.UTF8, true) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false };
        parser.SetDelimiters(header.Contains(';') ? ";" : ",");
        var columns = parser.ReadFields();
        if (columns == null || !columns.Select(s => s.Trim()).SequenceEqual(Headers, StringComparer.OrdinalIgnoreCase))
            throw new FormatException("Tiêu đề CSV phải là: " + string.Join(",", Headers));
        var result = new List<Product>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (!parser.EndOfData)
        {
            long line = parser.LineNumber;
            string[] f = parser.ReadFields() ?? Array.Empty<string>();
            if (f.Length != 6 || string.IsNullOrWhiteSpace(f[0]) || string.IsNullOrWhiteSpace(f[1]) || !frmProductCatalog.Categories.Contains(f[2]) ||
                !decimal.TryParse(f[3], NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var price) || price < 0 ||
                !int.TryParse(f[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var quantity) || quantity < 0 || quantity > 1_000_000 || !ids.Add(f[0].Trim()))
                throw new FormatException($"Dữ liệu không hợp lệ tại dòng {line} (kiểm tra mã trùng, loại, giá, số lượng).");
            string image = f[5];
            if (image.Length > 0 && !Path.IsPathRooted(image)) image = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, image));
            result.Add(new Product { Id = f[0].Trim(), Name = f[1].Trim(), Category = f[2], Price = price, Quantity = quantity, ImagePath = image });
        }
        return result;
    }
}
