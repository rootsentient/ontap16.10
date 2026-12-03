using System.ComponentModel;
using System.Globalization;
using System.Drawing;

namespace SupermarketManagement;

public sealed partial class frmProductCatalog : Form
{
    private readonly BindingList<Product> items;
    private readonly BindingSource bsDevices = new();
    private readonly BindingSource editorSource = new();
    private readonly ErrorProvider errors = new();
    private readonly TextBox txtDeviceId = new() { Name = "txtDeviceId", ReadOnly = true };
    private readonly TextBox txtDeviceName = new() { Name = "txtDeviceName" };
    private readonly ComboBox cboCategory = new() { Name = "cboCategory", DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox txtPrice = new() { Name = "txtPrice" };
    private readonly NumericUpDown numQuantity = new() { Name = "numQuantity", Minimum = 0, Maximum = 1_000_000, ThousandsSeparator = true };
    private readonly Button btnAdd = MakeButton("Thêm mới", "btnAdd");
    private readonly Button btnUpdate = MakeButton("Cập nhật", "btnUpdate");
    private readonly Button btnDelete = MakeButton("Xóa", "btnDelete");
    private readonly Button btnClear = MakeButton("Làm mới / Hủy", "btnClear");
    private readonly DataGridView dgvDevices = new() { Name = "dgvDevices", Dock = DockStyle.Fill };
    private readonly TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
    internal static readonly string[] Categories = { "Điện thoại", "Máy tính", "Máy tính bảng", "Tivi", "Phụ kiện", "Thiết bị khác" };
    private Product? selected;
    private EditBuffer editor = new();
    private bool busy;
    private int nextId = 1;

    // Bộ đệm nhập liệu: binding hai chiều nhưng chỉ ghi vào danh sách khi bấm Cập nhật.
    public sealed class EditBuffer
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Category { get; set; }
        public string PriceText { get; set; } = "";
        public decimal Quantity { get; set; }
    }

    public frmProductCatalog() : this(new BindingList<Product>()) { }
    public frmProductCatalog(BindingList<Product> data)
    {
        items = data;
        Text = "Danh mục sản phẩm";
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(240, 244, 249);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1000, 650);
        MinimumSize = new Size(720, 510);
        AutoScaleMode = AutoScaleMode.Dpi;
        errors.ContainerControl = this;
        errors.BlinkStyle = ErrorBlinkStyle.NeverBlink;
        BuildLayout();
        ConfigureGrid();
        cboCategory.Items.AddRange(Categories.Cast<object>().ToArray());
        bsDevices.DataSource = items;
        dgvDevices.DataSource = bsDevices;
        editorSource.DataSource = editor;
        BindControl(txtDeviceId, "Text", nameof(EditBuffer.Id));
        BindControl(txtDeviceName, "Text", nameof(EditBuffer.Name));
        BindControl(cboCategory, "SelectedItem", nameof(EditBuffer.Category));
        BindControl(txtPrice, "Text", nameof(EditBuffer.PriceText));
        BindControl(numQuantity, "Value", nameof(EditBuffer.Quantity));
        dgvDevices.SelectionChanged += (_, _) => SelectFromGrid();
        btnAdd.Click += (_, _) => AddItem();
        btnUpdate.Click += (_, _) => UpdateItem();
        btnDelete.Click += (_, _) => DeleteItem();
        btnClear.Click += (_, _) => ClearEditor();
        StartStatus();
        Shown += (_, _) => ClearEditor();
        FormClosed += (_, _) => { DisposeExtras(); errors.Dispose(); editorSource.Dispose(); bsDevices.Dispose(); };
        ClearEditor();
    }

    private static Button MakeButton(string text, string name) => new()
    {
        Name = name, Text = text, AutoSize = true, Height = 36,
        Padding = new Padding(10, 2, 10, 2), FlatStyle = FlatStyle.Flat,
        BackColor = Color.White, ForeColor = Color.FromArgb(25, 50, 80)
    };
    private void BuildLayout()
    {
        Controls.Add(layout);
        BuildMenus();
        var heading = new Label { Text = "DANH MỤC SẢN PHẨM", AutoSize = true, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Color.FromArgb(25, 50, 80), Margin = new Padding(4, 4, 0, 10) };
        AddRow(heading, SizeType.AutoSize);
        var group = new GroupBox { Text = "Thông tin thiết bị / sản phẩm", Dock = DockStyle.Fill, Padding = new Padding(12) };
        var input = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 3 };
        input.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        input.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        input.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105));
        input.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int i = 0; i < 3; i++) input.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
        Place(input, "Mã thiết bị", txtDeviceId, 0, 0);
        Place(input, "Tên thiết bị", txtDeviceName, 2, 0);
        Place(input, "Loại thiết bị", cboCategory, 0, 1);
        Place(input, "Đơn giá (VNĐ)", txtPrice, 2, 1);
        Place(input, "Số lượng tồn", numQuantity, 0, 2);
        AddPicture(input);
        group.Controls.Add(input);
        AddRow(group, SizeType.Absolute, 176);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 6, 0, 6), WrapContents = false };
        btnAdd.BackColor = Color.FromArgb(26, 103, 180); btnAdd.ForeColor = Color.White;
        btnDelete.ForeColor = Color.Firebrick;
        buttons.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });
        AddRow(buttons, SizeType.AutoSize);
        AddRow(dgvDevices, SizeType.Percent, 100);
        status.Items.AddRange(new ToolStripItem[] { totalQty, totalValue, clock }); AddRow(status, SizeType.AutoSize);
    }
    private void AddRow(Control control, SizeType type, float height = 0)
    {
        int row = layout.RowCount++;
        layout.RowStyles.Add(new RowStyle(type, height));
        layout.Controls.Add(control, 0, row);
    }
    private static void Place(TableLayoutPanel panel, string caption, Control control, int col, int row)
    {
        panel.Controls.Add(new Label { Text = caption, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, col, row);
        control.Dock = DockStyle.Fill;
        control.Margin = new Padding(3, 8, 24, 8);
        panel.Controls.Add(control, col + 1, row);
    }
    private void ConfigureGrid()
    {
        dgvDevices.AutoGenerateColumns = false;
        dgvDevices.ReadOnly = true;
        dgvDevices.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvDevices.MultiSelect = false;
        dgvDevices.AllowUserToAddRows = false;
        dgvDevices.AllowUserToDeleteRows = false;
        dgvDevices.AllowUserToResizeRows = false;
        dgvDevices.RowHeadersVisible = false;
        dgvDevices.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvDevices.BackgroundColor = Color.White;
        dgvDevices.BorderStyle = BorderStyle.None;
        dgvDevices.EnableHeadersVisualStyles = false;
        dgvDevices.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(25, 50, 80);
        dgvDevices.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgvDevices.ColumnHeadersHeight = 36;
        dgvDevices.RowTemplate.Height = 30;
        dgvDevices.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 246, 252);
        Column(nameof(Product.Id), "Mã thiết bị", 15);
        Column(nameof(Product.Name), "Tên thiết bị", 30);
        Column(nameof(Product.Category), "Loại thiết bị", 22);
        var price = Column(nameof(Product.Price), "Đơn giá", 20);
        price.DefaultCellStyle.Format = "C0";
        price.DefaultCellStyle.FormatProvider = CultureInfo.GetCultureInfo("vi-VN");
        price.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        Column(nameof(Product.Quantity), "Tồn kho", 13).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        Column(nameof(Product.ImagePath), "Đường dẫn ảnh", 22);
    }
    private DataGridViewTextBoxColumn Column(string property, string caption, float weight)
    {
        var column = new DataGridViewTextBoxColumn { Name = property, DataPropertyName = property, HeaderText = caption, FillWeight = weight, SortMode = DataGridViewColumnSortMode.NotSortable };
        dgvDevices.Columns.Add(column);
        return column;
    }
    private void BindControl(Control control, string property, string member)
    {
        control.DataBindings.Add(new Binding(property, editorSource, member, true, DataSourceUpdateMode.OnPropertyChanged));
    }
    private void SelectFromGrid()
    {
        if (busy) return;
        var item = dgvDevices.SelectedRows.Count > 0 ? dgvDevices.SelectedRows[0].DataBoundItem as Product : null;
        if (item != null && !ReferenceEquals(item, selected)) LoadEditor(item);
    }
    private void LoadEditor(Product? item)
    {
        selected = item;
        errors.Clear();
        editor = item == null ? new EditBuffer { Id = PreviewId() } : new EditBuffer
        {
            Id = item.Id, Name = item.Name, Category = item.Category,
            PriceText = item.Price.ToString(CultureInfo.CurrentCulture), Quantity = item.Quantity
        };
        editorSource.DataSource = editor;
        foreach (Control control in new Control[] { txtDeviceId, txtDeviceName, cboCategory, txtPrice, numQuantity })
            foreach (Binding binding in control.DataBindings) binding.ReadValue();
        if (item == null) cboCategory.SelectedIndex = -1;
        imagePath = item?.ImagePath ?? ""; ShowImage(imagePath);
        btnUpdate.Enabled = btnDelete.Enabled = item != null;
    }
    private string PreviewId()
    {
        while (items.Any(p => string.Equals(p.Id, $"TB{nextId:D4}", StringComparison.OrdinalIgnoreCase))) nextId++;
        return $"TB{nextId:D4}";
    }
    private void ClearEditor()
    {
        busy = true;
        try { dgvDevices.CurrentCell = null; dgvDevices.ClearSelection(); LoadEditor(null); }
        finally { busy = false; }
        txtDeviceName.Focus();
    }
    private bool ValidateInput(out decimal price)
    {
        errors.Clear();
        bool valid = true;
        if (string.IsNullOrWhiteSpace(txtDeviceName.Text)) { errors.SetError(txtDeviceName, "Tên thiết bị không được để trống."); valid = false; }
        if (cboCategory.SelectedIndex < 0) { errors.SetError(cboCategory, "Hãy chọn loại thiết bị."); valid = false; }
        if (!decimal.TryParse(txtPrice.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out price) || price < 0)
        { errors.SetError(txtPrice, "Đơn giá phải là số không âm, theo định dạng số của Windows."); valid = false; }
        return valid;
    }
    private void CommitEditor()
    {
        foreach (Control control in new Control[] { txtDeviceName, cboCategory, txtPrice, numQuantity })
            foreach (Binding binding in control.DataBindings) binding.WriteValue();
    }
    private void Apply(Product item, decimal price)
    {
        item.Name = editor.Name.Trim();
        item.Category = editor.Category ?? "";
        item.Price = price;
        item.Quantity = decimal.ToInt32(editor.Quantity);
        item.ImagePath = imagePath;
    }
    private void AddItem()
    {
        if (!ValidateInput(out var price)) return;
        CommitEditor();
        var item = new Product { Id = PreviewId() };
        Apply(item, price);
        busy = true;
        try { items.Add(item); nextId++; }
        finally { busy = false; }
        ClearEditor();
    }
    private void UpdateItem()
    {
        if (selected == null || !items.Contains(selected)) return;
        if (!ValidateInput(out var price)) return;
        CommitEditor();
        var item = selected;
        busy = true;
        try { Apply(item, price); }
        finally { busy = false; }
        LoadEditor(item);
    }
    private void DeleteItem()
    {
        if (selected == null) return;
        if (MessageBox.Show(this, $"Xóa thiết bị {selected.Name}?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        busy = true;
        try { items.Remove(selected); }
        finally { busy = false; }
        ClearEditor();
    }
        private readonly PictureBox picProductImage = new() { Name = "picProductImage", SizeMode = PictureBoxSizeMode.Zoom, Dock = DockStyle.Fill, BackColor = Color.WhiteSmoke };
    private readonly MenuStrip menu = new() { Dock = DockStyle.Fill, AllowMerge = false };
    private readonly ToolStrip tools = new() { Dock = DockStyle.Fill, GripStyle = ToolStripGripStyle.Hidden };
    private readonly StatusStrip status = new() { Dock = DockStyle.Fill, SizingGrip = false };
    private readonly ToolStripStatusLabel totalQty = new();
    private readonly ToolStripStatusLabel totalValue = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel clock = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    private string imagePath = "";

    private void BuildMenus()
    {
        var system = new ToolStripMenuItem("System");
        system.DropDownItems.Add("Open File", null, (_, _) => ImportCsv());
        system.DropDownItems.Add("Save Report", null, (_, _) => ExportCsv());
        system.DropDownItems.Add(new ToolStripSeparator());
        system.DropDownItems.Add("Exit", null, (_, _) => Close());
        var toolsMenu = new ToolStripMenuItem("Tools");
        toolsMenu.DropDownItems.Add("Import CSV", null, (_, _) => ImportCsv());
        toolsMenu.DropDownItems.Add("Export CSV", null, (_, _) => ExportCsv());
        menu.Items.AddRange(new ToolStripItem[] { system, toolsMenu });
        // Icon hệ thống có sẵn, không cần tải tài nguyên bên ngoài.
        AddTool("Mở / Nhập CSV", SystemIcons.Information, ImportCsv);
        AddTool("Lưu / Xuất CSV", SystemIcons.Application, ExportCsv);
        AddTool("Thoát", SystemIcons.Warning, Close);
        AddRow(menu, SizeType.AutoSize);
        AddRow(tools, SizeType.AutoSize);
        MainMenuStrip = menu;
    }
    private void AddTool(string text, Icon icon, Action action)
    {
        var button = new ToolStripButton(text, icon.ToBitmap()) { DisplayStyle = ToolStripItemDisplayStyle.ImageAndText };
        button.Click += (_, _) => action();
        tools.Items.Add(button);
    }
    private void AddPicture(TableLayoutPanel input)
    {
        input.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        var imagePanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        imagePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        imagePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        var choose = new Button { Text = "Chọn ảnh", Dock = DockStyle.Fill, Name = "btnChooseImage" };
        choose.Click += (_, _) => ChooseImage();
        imagePanel.Controls.Add(picProductImage, 0, 0);
        imagePanel.Controls.Add(choose, 0, 1);
        input.Controls.Add(imagePanel, 4, 0);
        input.SetRowSpan(imagePanel, 3);
    }
    private void StartStatus()
    {
        items.ListChanged += ItemsChanged;
        timer.Tick += (_, _) => UpdateClock();
        timer.Start();
        UpdateClock(); UpdateStatus();
        FormClosing += (_, e) =>
        {
            if (MdiParent != null || e.CloseReason != CloseReason.UserClosing) return;
            if (MessageBox.Show(this, "Bạn có chắc chắn muốn thoát? Dữ liệu chưa xuất CSV sẽ mất.", "Thoát", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) e.Cancel = true;
        };
    }
    private void ItemsChanged(object? sender, ListChangedEventArgs e)
    {
        UpdateStatus();
        // Nếu dữ liệu dùng chung thay đổi từ form khác, làm mới bản ghi đang chọn.
        if (!busy && selected != null && e.ListChangedType == ListChangedType.ItemChanged && e.NewIndex >= 0 && e.NewIndex < items.Count && ReferenceEquals(items[e.NewIndex], selected)) LoadEditor(selected);
        if (!busy && selected != null && !items.Contains(selected)) ClearEditor();
    }
    private void UpdateClock() => clock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
    private void UpdateStatus()
    {
        totalQty.Text = $"Số loại: {items.Count} | Tổng SL: {items.Sum(p => (long)p.Quantity):N0}";
        try { totalValue.Text = "Tổng giá trị kho: " + items.Sum(p => p.Price * p.Quantity).ToString("C0", CultureInfo.GetCultureInfo("vi-VN")); }
        catch (OverflowException) { totalValue.Text = "Tổng giá trị kho vượt giới hạn số."; }
    }
    private void ChooseImage()
    {
        using var dialog = new OpenFileDialog { Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp", CheckFileExists = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try { ShowImage(dialog.FileName, true); imagePath = dialog.FileName; }
        catch (Exception ex) { MessageBox.Show(this, "Không đọc được ảnh: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    private void ShowImage(string path, bool throwOnError = false)
    {
        Image? next = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(path))
            {
                using var stream = File.OpenRead(path);
                using var original = Image.FromStream(stream);
                next = new Bitmap(original); // đóng file ngay, không khóa ảnh
            }
        }
        catch when (!throwOnError) { /* CSV có thể chứa ảnh chưa tồn tại trên máy hiện tại. */ }
        var old = picProductImage.Image;
        picProductImage.Image = next;
        old?.Dispose();
    }
    private void ImportCsv()
    {
        using var dialog = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv", CheckFileExists = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var loaded = CsvFile.Read(dialog.FileName);
            if (items.Count > 0 && MessageBox.Show(this, "Thay thế danh sách hiện tại bằng dữ liệu CSV?", "Nhập CSV", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            busy = true;
            items.RaiseListChangedEvents = false;
            try { items.Clear(); foreach (var product in loaded) items.Add(product); }
            finally { items.RaiseListChangedEvents = true; items.ResetBindings(); busy = false; }
            ClearEditor();
            MessageBox.Show(this, $"Đã nhập {loaded.Count} sản phẩm.", "Hoàn tất");
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Lỗi nhập CSV", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    private void ExportCsv()
    {
        using var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", DefaultExt = "csv", AddExtension = true, FileName = "BaoCaoKho.csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try { CsvFile.Write(dialog.FileName, items); MessageBox.Show(this, "Đã xuất báo cáo CSV.", "Hoàn tất"); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Lỗi xuất CSV", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    private void DisposeExtras()
    {
        items.ListChanged -= ItemsChanged;
        timer.Stop(); timer.Dispose();
        picProductImage.Image?.Dispose();
        picProductImage.Image = null;
    }

}
