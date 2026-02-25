# 🧊 Hướng Dẫn Cài Đặt PNMeshView

**PNMeshView** là ứng dụng xem mô hình 3D hỗ trợ các định dạng **STL**, **OBJ**, **PLY** trên Ubuntu/Linux.

---

## Yêu Cầu Hệ Thống

| Yêu cầu | Chi tiết |
|----------|----------|
| Hệ điều hành | Ubuntu 20.04+ hoặc bản phân phối Linux tương đương |
| .NET SDK | Phiên bản **10.0** trở lên |
| RAM | Tối thiểu 2 GB |
| GPU | Hỗ trợ OpenGL 3.3+ (khuyến nghị) |

### Cài đặt .NET SDK (nếu chưa có)

```bash
# Kiểm tra .NET đã cài chưa
dotnet --version

# Nếu chưa có, cài đặt theo hướng dẫn chính thức:
# https://learn.microsoft.com/en-us/dotnet/core/install/linux-ubuntu
```

---

## Cài Đặt

### Bước 1: Tải mã nguồn

```bash
git clone <repository-url>
cd avalonia
```

### Bước 2: Chạy script cài đặt

```bash
sudo bash install.sh
```

Script sẽ tự động thực hiện:
- ✅ Biên dịch và cài đặt ứng dụng vào `/opt/pnmeshview/`
- ✅ Thêm ứng dụng vào **Application Menu**
- ✅ Đăng ký định dạng file STL, OBJ, PLY
- ✅ Đặt PNMeshView làm ứng dụng mặc định mở file `.stl`
- ✅ Tạo lệnh `pnmeshview` để chạy từ terminal

### Bước 3: Xác nhận cài đặt thành công

```bash
# Kiểm tra lệnh đã có
which pnmeshview

# Kiểm tra default app cho STL
xdg-mime query default model/stl
# → Kết quả: pnmeshview.desktop
```

---

## Sử Dụng

### Mở từ Application Menu

Tìm **"PNMeshView"** trong menu ứng dụng (nhấn phím Super / Windows và gõ "PNMeshView").

### Mở file từ File Manager

- **Double-click** file `.stl` → mở trực tiếp bằng PNMeshView
- **Click phải** file `.stl` / `.obj` / `.ply` → **Open With** → **PNMeshView**

### Mở từ Terminal

```bash
# Mở ứng dụng
pnmeshview

# Mở trực tiếp 1 file
pnmeshview /đường/dẫn/tới/model.stl
```

---

## Gỡ Cài Đặt

```bash
sudo bash uninstall.sh
```

Script sẽ xóa sạch toàn bộ: ứng dụng, menu entry, MIME types, và các liên kết mặc định.

---

## Xử Lý Sự Cố

| Vấn đề | Giải pháp |
|--------|-----------|
| `dotnet: command not found` | Cài .NET SDK theo link ở phần Yêu cầu hệ thống |
| App không hiện trong menu | Đăng xuất rồi đăng nhập lại, hoặc chạy `sudo update-desktop-database` |
| Double-click STL không mở app | Chạy `xdg-mime default pnmeshview.desktop model/stl` |
| Lỗi OpenGL khi mở app | Cập nhật driver GPU: `sudo apt update && sudo apt upgrade` |

---

## Điều Khiển Trong Ứng Dụng

| Thao tác | Phím / Chuột |
|----------|--------------|
| Xoay camera | Kéo chuột trái |
| Di chuyển camera | Kéo chuột giữa / phải |
| Zoom | Cuộn chuột |
| Mở file | Nút **Open File** hoặc kéo thả file vào cửa sổ |
| Chế độ wireframe | Nút **Wireframe** trên toolbar |
| Reset góc nhìn | Nút **Reset View** |
