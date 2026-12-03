using System.ComponentModel;
using System.Drawing;
using System.Globalization;

namespace SupermarketManagement;

public sealed class frmAsyncReport : Form
{
    private readonly frmMain main;
    private readonly BindingList<Product> products;
    private readonly BindingList<StockMovement> movements;
    private readonly Button load = new() { Text = "Tải Báo Cáo Doanh Thu", AutoSize = true, Height = 40, BackColor = Color.FromArgb(26, 103, 180), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
    private readonly Label state = new() { Text = "Sẵn sàng", AutoSize = true };
    private readonly TextBox output = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 13) };
    private CancellationTokenSource? running;

    public frmAsyncReport(frmMain main, BindingList<Product> products, BindingList<StockMovement> movements)
    {
        this.main = main; this.products = products; this.movements = movements;
        Text = "Thống kê doanh thu - Async/Await"; ClientSize = new Size(680, 450);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(16) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(load, 0, 0); layout.Controls.Add(state, 0, 1); layout.Controls.Add(output, 0, 2); Controls.Add(layout);
        load.Click += async (_, _) => await LoadReportAsync();
        FormClosed += (_, _) => running?.Cancel();
    }
    private async Task LoadReportAsync()
    {
        if (running != null) return;
        var cts = new CancellationTokenSource(); running = cts;
        load.Enabled = false; state.Text = "Đang xử lý nền (khoảng 4 giây)..."; output.Clear(); main.BeginJob();
        try
        {
            // Chụp dữ liệu trên UI thread, không đọc BindingList đang bind từ thread nền.
            var stockSnapshot = products.Select(p => (p.Price, p.Quantity)).ToArray();
            var movementSnapshot = movements.ToArray();
            var result = await Task.Run(async () =>
            {
                await Task.Delay(4000, cts.Token).ConfigureAwait(false);
                cts.Token.ThrowIfCancellationRequested();
                var sales = movementSnapshot.Where(m => m.Type == "Xuất").ToArray();
                return (Count: stockSnapshot.Length, Qty: stockSnapshot.Sum(p => (long)p.Quantity), Inventory: stockSnapshot.Sum(p => p.Price * p.Quantity), Exported: sales.Sum(m => (long)m.Quantity), Revenue: sales.Sum(m => m.Value));
            }, cts.Token);
            // await tiếp tục trên UI thread WinForms; có thể gán Control an toàn.
            if (IsDisposed || Disposing || cts.IsCancellationRequested) return;
            var culture = CultureInfo.GetCultureInfo("vi-VN");
            output.Text = string.Join(Environment.NewLine, new[] {
                "BÁO CÁO TỔNG HỢP", "", $"Số loại sản phẩm: {result.Count}", $"Tổng tồn kho: {result.Qty:N0}",
                "Giá trị kho: " + result.Inventory.ToString("C0", culture), $"Số lượng đã xuất: {result.Exported:N0}",
                "Doanh thu giả định: " + result.Revenue.ToString("C0", culture), "", "Doanh thu = số lượng xuất × đơn giá tại thời điểm xuất.", "Dữ liệu được chụp lúc bắt đầu tải báo cáo."
            });
            state.Text = "Hoàn thành lúc " + DateTime.Now.ToString("HH:mm:ss");
        }
        catch (OperationCanceledException) { if (!IsDisposed && !Disposing) state.Text = "Đã hủy."; }
        catch (Exception ex) { if (!IsDisposed && !Disposing) state.Text = "Lỗi: " + ex.Message; }
        finally
        {
            main.EndJob(); running = null; cts.Dispose();
            if (!IsDisposed && !Disposing) load.Enabled = true;
        }
    }
}
