# Bài 1 — Quản lý danh mục thiết bị điện tử

Mở `Bai1.csproj` và chạy F5 trong Visual Studio 2022.

## Cấu trúc
- `Device.cs`: Model có INotifyPropertyChanged, giúp BindingList cập nhật Grid khi sửa thuộc tính.
- `frmDeviceManager.cs`: Giao diện tạo bằng code, validation, CRUD, Data Binding hai chiều.
- `Program.cs`: Khởi động Form.

## Kiểm thử
1. Bấm Thêm mới khi chưa nhập: ErrorProvider báo tên, loại và đơn giá.
2. Nhập tên Laptop Dell, loại Máy tính, giá 15000000, số lượng 5; bấm Thêm mới. Grid xuất hiện dòng mới không cần nạp lại danh sách.
3. Chọn dòng trên Grid: thông tin hiện lên ô nhập. Sửa số lượng thành 10 và bấm Cập nhật; Grid tự cập nhật qua INotifyPropertyChanged/BindingList.
4. Sửa tên nhưng bấm Làm mới / Hủy: thay đổi chưa xác nhận không được ghi vào danh sách.
5. Chọn dòng, bấm Xóa: chọn No để giữ hoặc Yes để xóa.

Dữ liệu nằm trong RAM. Mã thiết bị tự sinh TB0001, TB0002... Bộ đệm nhập liệu tránh làm thay đổi dữ liệu ngay khi gõ hoặc khi validation chưa hợp lệ.
