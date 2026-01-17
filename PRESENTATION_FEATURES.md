# HỆ THỐNG QUẢN LÝ KHO HÀNG - GIỚI THIỆU CHỨC NĂNG

## 📦 Quản Lý Sản Phẩm
- **Tạo/Sửa/Xóa** sản phẩm với thông tin đầy đủ
- **Tìm kiếm nâng cao** theo tên, ID hoặc danh mục
- **Quản lý giá nhập/xuất** và tồn kho
- **Hỗ trợ SKU** cho từng sản phẩm
- **Kiểm soát tính duy nhất** của tên và SKU

---

## 📂 Quản Lý Danh Mục
- **Phân loại sản phẩm** thành các danh mục
- **Tìm kiếm danh mục** theo tên hoặc ID
- **Xem chi tiết** danh mục và sản phẩm liên quan
- **Thao tác CRUD** đầy đủ (Tạo, Xem, Sửa, Xóa)

---

## 🏢 Quản Lý Nhà Cung Cấp
- **Lưu trữ thông tin** nhà cung cấp (tên, địa chỉ, SĐT, email)
- **Tìm kiếm** theo tên, email hoặc số điện thoại
- **Xem chi tiết** nhà cung cấp và lịch sử phiếu nhập
- **Quản lý liên hệ** và thông tin giao dịch

---

## 👥 Quản Lý Khách Hàng
- **Quản lý thông tin khách hàng** (tên, địa chỉ, SĐT, email)
- **Tìm kiếm khách hàng** theo tên, email hoặc số điện thoại
- **Xem lịch sử phiếu xuất** của từng khách hàng
- **Theo dõi giao dịch** và quan hệ khách hàng

---

## 📥 Phiếu Nhập Kho
- **Tạo phiếu nhập** từ nhà cung cấp
- **Thêm chi tiết sản phẩm** với số lượng và giá nhập
- **Hỗ trợ nhập từ Excel** (upload và xử lý dữ liệu hàng loạt)
- **Quản lý ngày nhập** và lọc theo thời gian
- **Cập nhật tồn kho** tự động khi xác nhận phiếu nhập
- **Lịch sử đầy đủ** với chi tiết từng phiếu

---

## 📤 Phiếu Xuất Kho
- **Tạo phiếu xuất** cho khách hàng
- **Chọn sản phẩm có tồn kho** và nhập số lượng xuất
- **Hỗ trợ xuất sang Excel** (in báo cáo chi tiết)
- **Lọc theo ngày** và khách hàng
- **Cập nhật tồn kho** tự động và kiểm soát số lượng
- **Tính toán tổng tiền** xuất hàng

---

## 📊 5 Loại Báo Cáo Thống Kê

### 1️⃣ **Báo Cáo Tồn Kho** (Inventory Report)
- Xem tồn kho hiện tại của tất cả sản phẩm
- Lọc theo danh mục
- Hiển thị tổng nhập/xuất/tồn

### 2️⃣ **Báo Cáo Hàng Sắp Hết** (Low Stock Report)
- Cảnh báo sản phẩm dưới ngưỡng tồn kho
- Cấu hình ngưỡng thấp tùy chỉnh
- Ưu tiên bổ sung hàng

### 3️⃣ **Báo Cáo Hàng Bán Chạy** (Fast Selling Report)
- Thống kê sản phẩm xuất nhiều nhất
- Xác định sản phẩm phổ biến
- Hỗ trợ kế hoạch kinh doanh

### 4️⃣ **Báo Cáo Giao Dịch** (Transaction Report)
- Chi tiết tất cả nhập/xuất theo thời gian
- Lọc theo sản phẩm, ngày tháng
- Theo dõi lịch sử đầy đủ

### 5️⃣ **Báo Cáo Thiếu Hàng** (Stockout Report)
- Thống kê yêu cầu không đáp ứng được
- Tính phần trăm thiếu hàng
- Phân tích nhu cầu vs cung cấp

---

## ✉️ Dịch Vụ Gửi Email Tự Động
- **Thông báo cảnh báo** khi hàng sắp hết
- **Gửi email hàng loạt** cho nhà cung cấp hoặc khách hàng
- **Tự động chạy nền** định kỳ
- **Dịch vụ nền** `LowStockBackgroundService` kiểm tra liên tục
- **Tích hợp SMTP** để gửi thông báo đáng tin cậy

---

## 🔐 Tính Năng Bảo Mật
- **Xác thực người dùng** (đăng nhập/đăng ký)
- **Phân quyền truy cập** cho các chức năng quan trọng
- **Mã hóa mật khẩu** an toàn
- **Ghi log giao dịch** cho audit

---

## 🎯 Công Nghệ Sử Dụng
- **ASP.NET Core MVC** - Khung ứng dụng web
- **Entity Framework Core** - Truy cập cơ sở dữ liệu
- **ClosedXML** - Xử lý file Excel
- **ZXing** - Quét mã QR/barcode
- **SMTP Service** - Gửi email

---

**Ngày cập nhật:** December 26, 2025
