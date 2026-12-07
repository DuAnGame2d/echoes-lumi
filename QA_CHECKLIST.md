# Chơi thử trên Unity 6000.6.2f1

| Thao tác | Kết quả cần kiểm tra |
|---|---|
| Mở dự án trong thư mục mới | Scene MoonlitForest mở. Echoes → Validate seven chapters kiểm tra đủ 7 scene theo thứ tự và 21 mảnh riêng |
| Chơi mới và giữ D + J, dùng W hoặc Space khi chạy | Lumi vừa đi vừa bắn đạn phép, có hoạt ảnh và âm thanh |
| Chạm cột khi còn 2/5 HP | Cột ghi điểm hồi sinh và HP vẫn là 2/5 |
| Bấm R ở 2/5 HP, bấm lại ngay và tải tiếp save | HP lên 4/5. Đồng hồ 12 giây ngăn dùng lặp, tải lại giữ HP và hồi chiêu |
| Qua cổng khi thiếu máu | Màn kế tiếp bắt đầu với HP đã lưu |
| Nhấn K trước boss đầu | Thông báo chiêu chưa mở, không gây sát thương |
| Hạ quái, chưa nhặt mảnh rồi thoát Play và Tiếp tục | Quái đã hạ biến mất, viên đỏ vẫn nhặt được tại khu vực của nó |
| Lấy một mảnh và đến chỗ boss | Boss chưa chiến đấu. Sau khi nhặt mảnh thứ hai, boss thức tỉnh |
| Quan sát báo đòn rồi né hoặc phản công | Máu boss giảm khi đánh trúng, đòn đã né không trừ máu Lumi |
| Hạ boss đầu, chưa nhặt đá cuối rồi vào lại | K đã mở, boss không hồi sinh, mảnh thứ ba xuất hiện |
| Đến cổng khi còn thiếu mảnh, sau đó nhặt mảnh và nhấn E | Cổng báo thiếu trước khi nhặt, sau đó cho sang chương kế tiếp |
| Dừng Play khi đã sang chương 2, mở lại → Tiếp tục | Đúng chương, checkpoint, kỹ năng K, bộ đếm mảnh của chương mới |
| Mất hết HP hoặc rơi khỏi map | Hồi sinh đúng checkpoint, giữ kỹ năng và mảnh đã nhặt |
| Qua đủ 7 chương | Có 21 ID mảnh độc lập, 7 kỹ năng mở dần, nút đấu tập cuối cho phép thử H |
| Build Windows campaign | Bản build chuyển được qua đủ bảy scene |

## Bố cục riêng từng màn

- [ ] Menu Echoes → Validate seven chapters không báo sai vị trí bệ, checkpoint, quái hoặc cổng.
- [ ] Màn 1: cả lối mòn lẫn nhánh tán cây đi được; từ checkpoint trước boss có thể quay lại hai quái.
- [ ] Màn 2: camera theo xuống đáy mỏ; hai bệ ẩn hiện trong chế độ Ký ức; hồi sinh ở checkpoint mới không rơi xuống vực.
- [ ] Màn 3: đi hết bằng các mái cố định; thử cả hai bệ trôi phụ; không cần kỹ năng chưa mở để vượt mái.
- [ ] Màn 4: nhảy từ sườn dưới lên đỉnh bằng W hoặc Space; camera không cắt mất nhân vật hoặc bệ đáp.
- [ ] Màn 5: có thể đi xuống rồi leo ra lòng chảo; checkpoint không nằm trong vùng lửa; quái và mảnh rơi nằm trên sàn.
- [ ] Màn 6: đi đúng phải → trái → phải; thử các bước nhảy sát mép thoáng ở hai góc cầu thang; cầu Linh hồn có thể hiện trước khi bước ra vực.
- [ ] Màn 7: đi qua hào và hai tuyến thành lũy; chiến đấu trong sân boss cao; cổng ở cuối sân.
- [ ] Tải save bản cũ ở mỗi màn: giữ boss đã hạ/kỹ năng/mảnh; xuất hiện tại checkpoint cùng ID ở vị trí mới.
- [ ] Từ các checkpoint mới, quay lại được chỗ mảnh đã rơi nhưng chưa nhặt, kể cả sau khi thoát và tải lại.
- [ ] Ở đầu và cuối mỗi chương, đổi Game view giữa 16:9 và 21:9. Ảnh nền phủ kín khung hình cả khi camera rung.
- [ ] Chạy, đứng yên và nhảy ở các mặt nền. Chỉ nghe bước chân khi chạy trên mặt đất và một tiếng tiếp đất sau cú nhảy. Thử thêm băng tạm ở Phố Chuông.
- [ ] Dùng L ở bể thoát hơi khi bẫy đang phát tiếng. Âm của bẫy đó dừng ngay và báo lại sau khoảng 9 giây.
- [ ] Thử cả W và Space. Nhả phím sớm để nhảy thấp, giữ phím để nhảy cao; không cần nhảy đôi hoặc nhảy tường trên đường chính.
