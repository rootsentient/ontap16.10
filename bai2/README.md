# Bài 2 — Quản lý kho và xuất báo cáo

Mở `Bai2.csproj` và chạy F5. Tận dụng CRUD, validation và binding của Bài 1.

## Kiểm thử
1. Thêm sản phẩm hoặc chọn Tools > Import CSV, mở `MauDuLieu.csv`.
2. Chọn một dòng, bấm Chọn ảnh để mở JPG/PNG/BMP, bấm Cập nhật để lưu đường dẫn. Grid chỉ hiển thị đường dẫn.
3. Quan sát StatusStrip: số loại, tổng số lượng, tổng giá trị và giờ hiện tại. Với file mẫu, tổng số lượng 35, tổng giá trị 160.800.000 VNĐ.
4. Chọn Tools > Export CSV hoặc System > Save Report, chọn vị trí lưu.
5. Nhập lại file đã xuất để kiểm tra khôi phục. Import thay thế danh sách sau khi xác nhận và kiểm tra toàn bộ file.
6. Nhấn Exit hoặc X, kiểm tra hộp thoại Yes/No.

CSV: `Id,Name,Category,Price,Quantity,ImagePath`; UTF-8, hỗ trợ dấu ngoặc kép và dấu phẩy trong tên; có thể nhập file phân cách bằng chấm phẩy với cùng tiêu đề. Giá CSV viết theo InvariantCulture, không có dấu hàng nghìn. Ảnh không tồn tại sẽ không hiển thị; đường dẫn vẫn được giữ.
