# Bài 3 — Hệ thống MDI quản lý siêu thị

Mở `Bai3.csproj` và chạy F5.

## Kiểm thử
1. Mở Danh mục > Quản lý Sản phẩm nhiều lần: chỉ tồn tại một form con.
2. Nhập `MauDuLieu.csv` vào danh mục hoặc thêm sản phẩm thủ công.
3. Mở Danh mục > Quản lý Nhập xuất. Chọn sản phẩm và số lượng, bấm Nhập kho hoặc Xuất kho. Danh mục và số liệu tồn kho dùng chung BindingList, tự đồng bộ. Xuất quá tồn kho bị chặn.
4. Mở Báo cáo > Thống kê Doanh thu, bấm Tải Báo Cáo Doanh Thu. ProgressBar trên form cha chạy khoảng 4 giây. Trong thời gian đó, thử mở cửa sổ khác hoặc di chuyển form: UI không bị chặn.
5. Quan sát StatusStrip: mỗi 2 giây số đơn hàng giả lập cập nhật từ Task.Run thông qua Invoke về UI thread.
6. Dùng Cửa sổ > Cascade, Tile Horizontal, Tile Vertical. Đóng form báo cáo khi đang tải để kiểm tra hủy tác vụ. Thử Đăng xuất / Đăng nhập demo, rồi Thoát.

## File chính
- `frmMain.cs`: điều hướng MDI, quản lý phiên demo, tiến trình chung và Task.Run định kỳ + Invoke.
- `frmProductCatalog.cs`: danh mục sản phẩm kế thừa chức năng từ bài trước.
- `frmStockMovement.cs`: nhập xuất kho và lưu nhật ký trong bộ nhớ.
- `frmAsyncReport.cs`: snapshot trên UI thread, Task.Run + async/await, Task.Delay 4 giây và CancellationToken.
- `Product.cs`, `CsvFile.cs`: model và đọc ghi CSV.

Báo cáo doanh thu là giá trị giả định của phiếu xuất, không phải hệ thống thanh toán thật. Dữ liệu báo cáo là ảnh chụp tại thời điểm bấm nút, không thay đổi trong 4 giây xử lý. Chưa có đăng nhập bảo mật hoặc lưu lịch sử giao dịch lâu dài; đề bài chỉ yêu cầu mô phỏng kỹ thuật.
