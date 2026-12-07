# Cách đưa NPC vào dự án

1. Chép các file trong thư mục này đè vào `Assets/` của dự án, giữ nguyên đường dẫn:
   - `Scripts/Campaign/StoryScript.cs` (mới) · toàn bộ lời thoại và `StoryState`
   - `Scripts/Gameplay/StoryNPC.cs` (mới) · NPC chọn lời theo tiến độ chương
   - `Scripts/Gameplay/DialogueRunner.cs` (sửa) · ghi cờ khi chọn lựa chọn
   - `Scripts/Gameplay/GameUI.cs` (sửa) · hiện dòng kết theo điểm nhớ ở chương 7
   - `Scripts/Campaign/LumiCombat.cs` (sửa) · +1 sát thương phép nếu chọn rèn lại đèn
   - `Editor/CampaignBuilder.cs` (sửa) · dựng Aren và NPC từng chương, tạo DialogueData
2. Để Unity biên dịch, rồi chọn **Echoes → Build seven chapters** khi đã dừng Play. Bộ dựng tạo thư mục `Assets/Generated/Data/Story` và các file DialogueData trong đó.
3. Chơi lại từ chương 1. Bản lưu cũ vẫn dùng được; NPC chỉ xuất hiện sau khi dựng lại scene.

Muốn sửa lời thoại: sửa chữ trong `StoryScript.cs` rồi dựng lại. Không cần sửa asset bằng tay.

Hình của tám NPC nằm trong Assets/Art/Story_NPCs.png. Bộ dựng cắt atlas theo 4 cột, 2 hàng. Với dự án đang dùng, chép cả Assets/Editor, Assets/Scripts và ảnh mới vào thư mục tương ứng trước khi dựng lại. Khi mở bản ZIP trong thư mục mới, OPEN_GAME.cmd sẽ mở Unity và bộ dựng chạy ở lần nhập đầu. Chọn Tiếp tục để chơi từ save cũ. Những chương đã đi qua sẽ không tự nhận điểm nhớ.

## Bản phòng thử thách

Dừng Play rồi chọn Echoes > Build seven chapters để dựng lại các scene.
Mỗi chương thêm ba phòng, checkpoint đầu phòng và một thư ở nhánh cao.
Mỗi chương có tám quái thường xen kẽ cận chiến và tầm xa, cùng một boss.
Các slot thưởng 0, 1, 2 giữ ID lưu cũ. Lính mới dùng slot từ 3 trở đi.

- **Rừng.** Bật đèn và ghé ba trạm. Ở phòng 2 và 3, đứng tại trạm để nạp dần. Ngoài trạm, bóng tối làm đèn hao nhanh và lấy máu khi đèn tắt.
- **Hang.** Đi qua ba dấu theo thứ tự. Dấu cuối cần Ký ức. Phòng 3 đếm 16 giây kể từ dấu đầu.
- **Phố Chuông.** Tránh triều trên bệ cao. Bệ cuối nằm trên đỉnh triều. L hạ và đóng băng mặt nước trong năm giây.
- **Đèo.** Phòng giữa có tuyết đuổi. Tuyết xuất hiện cách Lumi 5 đơn vị và chờ 3 giây ở lượt đầu, rồi tăng tốc từ 3,2 lên 5 đơn vị mỗi giây. Khi chạm Lumi, tuyết lùi về khoảng cách 5 đơn vị và đợi 1,5 giây. U chắn đòn.
- **Lò Rèn.** Vùng cam báo trước nhát búa. Phòng đầu chỉ có một vùng đòn và nhịp chậm hơn. Các phòng sau có nhịp so le. L làm nguội sáu giây. Dùng I trong vòng 3 đơn vị tính từ dấu cuối để mở cổng. Dải đứng từ ngoài vùng búa đến sát giới hạn dùng I rộng khoảng 1,4 đơn vị mỗi bên.
- Thư viện: E xoay gương tới góc 45°, 90°, 135°. Phòng hai cần Linh hồn. Phòng ba cần O sau khi chỉnh đủ gương.
- Thành: chọn tuyến thấp hoặc tuyến cao. Ba lớp dùng K, L, O tại ba dấu của mỗi lớp.

Bẫy địa hình có tiếng báo ngắn trước khi nổ. Càng xa bẫy, tiếng càng nhỏ. Khi dùng L làm nguội bẫy ở bể thoát hơi, tiếng bẫy tắt ngay và trở lại khi hết 9 giây. Bạn có thể tắt cùng các hiệu ứng âm thanh khác trong menu cài đặt.

Nhấn W hoặc Space để nhảy. Giữ phím lâu hơn để nhảy cao. Tiếng chân đổi theo mặt nền và có âm riêng khi Lumi chạm đất.

Cổng phòng mở khi hoàn thành cơ chế. E ở dấu cuối của phòng đã mở đưa Lumi về đầu phòng.
Thư được lưu bằng khóa riêng, có thể đọc lại nội dung khi bắt đầu một lượt chơi mới.

Phòng gương hiện kiểm tra góc của ba trạm. Chưa có tia phản chiếu vật lý nhiều lần.
Tuyến trên ở Thành dùng chung các dấu lõi với tuyến thấp.
Đoạn xe goòng, băng chuyền và boss cuối nhắc lại chiêu của boss cũ chưa được bổ sung trong bản này.
Thời lượng 4–6 phút cần được đo bằng chơi thử thực tế.
