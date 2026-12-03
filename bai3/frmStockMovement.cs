using System.ComponentModel;
using System.Drawing;
using System.Globalization;

namespace SupermarketManagement;

public sealed record StockMovement(DateTime Time, string ProductId, string ProductName, string Type, int Quantity, decimal UnitPrice, decimal Value);

public sealed class frmStockMovement : Form
{
    private readonly BindingList<Product> products;
    private readonly BindingList<StockMovement> movements;
    private readonly BindingSource productSource = new();
    private readonly BindingSource movementSource = new();
    private readonly ComboBox cbo = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly NumericUpDown qty = new() { Minimum = 1, Maximum = 1_000_000, Width = 100 };
    public frmStockMovement(BindingList<Product> products, BindingList<StockMovement> movements)
    {
        this.products = products; this.movements = movements;
        Text = "Quản lý nhập xuất"; ClientSize = new Size(900, 450);
        Font = new Font("Segoe UI", 10);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 0, 0, 8) };
        var enter = new Button { Text = "Nhập kho", AutoSize = true };
        var exit = new Button { Text = "Xuất kho", AutoSize = true };
        actions.Controls.AddRange(new Control[] { new Label { Text = "Sản phẩm:", AutoSize = true, Margin = new Padding(0, 7, 0, 0) }, cbo, new Label { Text = "Số lượng:", AutoSize = true, Margin = new Padding(0, 7, 0, 0) }, qty, enter, exit });
        productSource.DataSource = products;
        cbo.DisplayMember = nameof(Product.Name); cbo.DataSource = productSource;
        var grid = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = false, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
        foreach (var (property, title, format) in new[] { ("Time", "Thời gian", "dd/MM HH:mm:ss"), ("ProductId", "Mã SP", ""), ("ProductName", "Sản phẩm", ""), ("Type", "Loại", ""), ("Quantity", "Số lượng", "N0"), ("UnitPrice", "Đơn giá", "C0"), ("Value", "Thành tiền", "C0") })
        {
            var col = new DataGridViewTextBoxColumn { DataPropertyName = property, HeaderText = title };
            col.DefaultCellStyle.Format = format; col.DefaultCellStyle.FormatProvider = CultureInfo.GetCultureInfo("vi-VN"); grid.Columns.Add(col);
        }
        movementSource.DataSource = movements; grid.DataSource = movementSource;
        layout.Controls.Add(actions, 0, 0); layout.Controls.Add(grid, 0, 1); Controls.Add(layout);
        enter.Click += (_, _) => MoveStock(true); exit.Click += (_, _) => MoveStock(false);
        FormClosed += (_, _) => { productSource.Dispose(); movementSource.Dispose(); };
    }
    private void MoveStock(bool incoming)
    {
        if (cbo.SelectedItem is not Product p || !products.Contains(p)) { MessageBox.Show(this, "Hãy thêm và chọn sản phẩm trước."); return; }
        int n = decimal.ToInt32(qty.Value);
        if ((!incoming && n > p.Quantity) || (incoming && p.Quantity + n > 1_000_000)) { MessageBox.Show(this, "Số lượng không hợp lệ hoặc vượt tồn kho / giới hạn."); return; }
        decimal value;
        try { value = p.Price * n; }
        catch (OverflowException) { MessageBox.Show(this, "Thành tiền vượt giới hạn số."); return; }
        p.Quantity += incoming ? n : -n;
        movements.Add(new StockMovement(DateTime.Now, p.Id, p.Name, incoming ? "Nhập" : "Xuất", n, p.Price, value));
    }
}
