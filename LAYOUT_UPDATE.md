# Cập nhật bảy bố cục mới

## Cách mở dễ nhất

1. Dừng Play và đóng dự án Unity cũ.
2. Giải nén bản ZIP này vào thư mục **mới**, ví dụ `D:\Lumi_BoCucMoi`.
3. Mở `Echoes_Lumi\OPEN_GAME.cmd` hoặc thêm thư mục `Echoes_Lumi` bằng Unity Hub. Giữ Unity 6000.6.2f1 như bản trước.
4. Chờ Unity nhập và dựng các scene. Nếu chưa tự dựng, chọn **Echoes → Update map layouts**.
5. Bấm Play, chọn **Tiếp tục** để dùng tiến độ chiến dịch đang có. Chọn Chơi mới chỉ khi muốn bắt đầu lại.

Tên công ty/sản phẩm và tên save không đổi. Khi mở bản lưu, game tìm checkpoint cùng ID trong scene mới; nếu ID không còn tồn tại, game đưa Lumi về đầu màn hiện tại. Kỹ năng, quái đã hạ và mảnh đã nhặt vẫn được giữ. Không cần xóa save.

## Nếu đã tự chỉnh dự án cũ

Sao chép dự án cũ trước khi cập nhật. Đưa mã nguồn mới vào bản sao rồi dừng Play, chọn **Echoes → Update map layouts**. Lệnh này dựng lại cả bảy scene và các asset Generated; việc chỉ chép script sẽ chưa đổi những scene đã được dựng từ bản trước. Nếu đã sửa scene bằng tay, cần giữ bản sao của chúng trước khi dựng lại.

## Đường đi

- **Màn 1:** đường thấp nối xuyên rừng; nhánh phía trên đi qua tán cây rồi quay xuống.
- **Màn 2:** xuống mỏ, đánh quái thứ nhất, leo lên chỗ quái thứ hai, chọn **Q → Ký ức** để hiện hai cầu trước hang nhện.
- **Màn 3:** nhảy qua từng mái nhà. Bệ trôi nằm thấp là đường phụ; không bắt buộc đợi bệ trôi để qua màn.
- **Màn 4:** leo bậc tuyết, giữ W hoặc Space để lấy đủ độ cao. Checkpoint ở hai trại trên sườn và trước boss.
- **Màn 5:** xuống lòng chảo, quan sát vệt vàng báo lửa, sau đó leo lên phía lò rèn.
- **Màn 6:** tầng dưới đi phải, leo ở đầu phải rồi vòng trái trên tầng giữa. Chọn **Q → Linh hồn** để hiện bệ bên trái, leo lên tầng trên rồi đi phải tới nữ vương. Các bệ ở góc cầu thang được đặt lệch nhau: tới mép thoáng rồi giữ W hoặc Space để nhảy.
- **Màn 7:** vượt thành ngoài, xuống hào, leo thành trong rồi lên sân cuối.

Điều kiện mở cổng và phím chiến đấu giữ nguyên. Xem **MAP_LAYOUTS.png** để nhìn bố cục cả bảy màn.

## Phạm vi kiểm tra

- Phân tích cú pháp các script C# với nhánh Unity Editor bật.
- 302 kiểm tra mô hình hình học: tuyến từ đầu màn, quay lại nhặt mảnh từ mọi checkpoint, khoảng trống phía trên, vị trí quái và cổng, tầm đèn với bệ ẩn. Mô hình dùng tốc độ 5.2, lực nhảy 12, trọng lực 2.5 và trọng lực rơi 1.65; không dựa vào nhảy đôi hay nhảy tường. Các bệ trôi được loại khỏi tuyến bắt buộc khi kiểm tra.
- 252 kiểm tra logic chiến dịch/save bằng mã C# thực với lớp mô phỏng API Unity: bảy lần chuyển màn, mở kỹ năng, nhặt mảnh sau tải lại và chuyển checkpoint cũ sang sàn mới.
- Chưa biên dịch hoặc chơi thử bằng Unity Editor trong môi trường tạo bản cập nhật. Kiểm tra mô hình không thay thế va chạm Box2D thực tế; chạy **Echoes → Validate seven chapters** rồi chơi qua các góc cầu thang theo **QA_CHECKLIST.md**.
