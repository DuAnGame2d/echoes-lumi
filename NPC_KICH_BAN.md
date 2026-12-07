# Kịch bản NPC · Vết chỉ đỏ
## Lore nối hai lớp câu chuyện

Nền văn minh cũ thắp **đèn linh hồn** bằng chính tên và ký ức của mình. Đèn cháy càng lâu, người ta quên càng nhanh. Khi đèn cạn, tên người bị xóa dần và bóng tối tràn về. Liên bị cuốn vào vì đã cho người khác mượn tên (Thư viện) và gánh lời hứa của Lumi (Lò rèn). Chiếc đèn của Lumi là ngọn đèn cuối còn cháy, nên việc tìm em gái cũng là việc lần ra vì sao thế giới tắt.

**Aren** là một thủ thư và người giữ đèn đầu tiên. Bà gửi tên thật của mình vào ngọn lửa đầu tiên ở Thành Nhật Thực để nó cháy qua đêm dài nhất. Bà mờ dần qua từng chương (độ mờ giảm từ 100% xuống 38%) và là NPC duy nhất xuất hiện ở cả bảy chương.

## Hệ thống

- Mỗi NPC có 4 giai đoạn lời thoại theo tiến độ chương: **vừa đến → có 1 mảnh đỏ → boss thức → boss gục**. Nói chuyện lần đầu ở mỗi giai đoạn đọc đầy đủ, các lần sau chỉ nói một câu ngắn.
- 6 lựa chọn lớn trong game. Mỗi lựa chọn *nhớ* cộng 1 điểm `remember` (tối đa 6). Điểm này quyết định lời của Aren, của Liên và đoạn kết:
  - **0–2 điểm:** ánh sáng trở về nhưng vài cái tên còn ngủ trong đèn.
  - **3–4 điểm:** bình minh trọn vẹn.
  - **5–6 điểm:** mọi cái tên được trả lại, kể cả tên thật của Aren.
- Lựa chọn của Ông Tro: *Rèn lại đèn* tăng sát thương phép +1 nhưng không được cộng điểm nhớ. *Giữ đèn* cộng 1 điểm.
- Lựa chọn của Nhị: *Nhận sáp* ghi cờ `wax` (làm chuông nghe nghẹt và tiếng người ngân trong chuông lặng đi). *Để chuông vang* cộng 1 điểm.

## Vị trí các NPC

| Chương | NPC | Đứng ở | Hình dạng |
|---|---|---|---|
| 1. Rừng Vọng Nguyệt | Lão Khắc Bia | bệ `grove`, x = 14.8 | người thật |
| 2. Hang Thạch Âm | Thợ Đếm | bệ `rise`, x = 22.6 | bóng mờ, bồng bềnh |
| 3. Phố Chuông Chìm | Nhị · Lái đò | bệ `step`, x = 4.7 | người thật |
| 4. Đèo Cánh Trắng | Người Đưa Thư | bệ `climb_a`, x = 4.6 | bóng mờ, bồng bềnh |
| 5. Lò Rèn Tro Đỏ | Ông Tro · Thợ rèn | bệ `rim`, x = 6.6 | người thật |
| 6. Thư Viện Tĩnh Danh | Bà Mực · Thủ thư | bệ `middle`, x = 11.5 | người thật |
| 7. Thành Nhật Thực | Bóng của Liên | bệ `citadel`, x = 80.5 | bóng mờ, bồng bềnh, chỉ hiện sau khi hạ boss |
| mọi chương | Aren · Người giữ rừng | lối vào, x = -2.7 | mờ dần theo chương |

---

## Chương 1 · Rừng Vọng Nguyệt

### Aren · Người giữ rừng
*Giai đoạn 1 (vừa đến): giữ nguyên lời mở đầu, gợi ý đường đi và lời khuyên trong `Chapters.cs`.*  
*Độ mờ: 100%.*

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Aren · Người giữ rừng:** Sợi chỉ con buộc vụng, nhưng chặt. Liên học nút thắt từ chính con.  
> **Aren · Người giữ rừng:** Đi tiếp. Khu rừng này chỉ giữ tên những ai còn nhớ đường về.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Aren · Người giữ rừng:** Gạc sói lóe đỏ rồi đấy. Nó không muốn hại con.  
> **Aren · Người giữ rừng:** Nó đang giữ một cái tên và sợ buông tay. Hãy đánh sao cho nó thôi sợ.  

**Sau khi hạ boss**

> **Aren · Người giữ rừng:** Chuông của Liên vẫn còn tiếng. Nghe không? Dưới hang có người đang đếm.  
> **Aren · Người giữ rừng:** Cầm đèn cho vững. Từ giờ nó sẽ nặng hơn.  

### Lão Khắc Bia

**Khi vừa đến**

> **Lão Khắc Bia:** Đừng đứng trước bia lúc trời sụp tối, cháu. Tên người ta rơi khỏi đá như bụi.  
> **Lumi:** Em gái cháu tên Liên. Sáng nay tên em ấy biến mất khỏi bia làng.  
> **Lão Khắc Bia:** Biến mất… hay bị mượn? Ta khắc đá ba mươi năm, chưa cái tên nào tự bỏ đi.  
> **Lão Khắc Bia:** Mỗi mùa ta chép bia làng lên tấm ván này. Cháu soi đèn thử đi, ánh sáng nhớ rõ hơn mắt người.  

- Lựa chọn **“Soi đèn vào tấm ván”** (+1 điểm nhớ):

  > **Lão Khắc Bia:** Thấy không? Chỗ trống có vết đục mới, nét run run. Có người đã cố khắc lại tên.  
  > **Lumi:** Nét chữ này… là của Liên.  
  > **Lão Khắc Bia:** Thế thì tên con bé chưa mất. Nó đang được người ta gánh hộ.  

- Lựa chọn **“Cất đèn, đi tiếp”** (ghi cờ bia=skipped):

  > **Lão Khắc Bia:** Ừ. Có những chỗ trống người ta chưa đủ can đảm nhìn.  
  > **Lão Khắc Bia:** Khi nào cháu muốn, tấm ván vẫn ở đây.  

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Lão Khắc Bia:** Cháu thấy vết móng sói sau bia chưa? Nó cào đá để giữ tên khỏi phai.  
> **Lão Khắc Bia:** Ta cứ tưởng nó là kẻ trộm. Hóa ra nó là kẻ giữ bia duy nhất còn thức.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Lão Khắc Bia:** Khi gạc nó đỏ, cháu đứng yên một nhịp rồi hãy lùi. Sói không đuổi kẻ đứng im.  
> **Lão Khắc Bia:** Đừng nhắm vào gạc. Nhắm vào chỗ nó sắp đáp xuống.  

**Sau khi hạ boss**

> **Lão Khắc Bia:** Cháu đã lấy được chiếc chuông. Ta nghe tiếng đục đá dưới đất, giống hệt tiếng ta khắc bia hồi trẻ.  
> **Lão Khắc Bia:** Đi đi. Ta ở lại giữ tấm ván. Nếu tên Liên quay về, ta sẽ khắc thật sâu.  

**Nói lại (câu ngắn khi đã nghe rồi):**

- Khi vừa đến: “Tấm ván vẫn ở đây, cháu. Tên nào cũng đang đợi người nhớ.”
- Sau khi nhặt mảnh đỏ đầu tiên: “Sói giữ bia, ta giữ ván. Mỗi người giữ một nửa.”
- Khi boss thức tỉnh (đủ 2 mảnh): “Đứng yên một nhịp rồi hãy lùi. Nhớ nhé.”
- Sau khi hạ boss: “Ta ở lại giữ ván. Cháu đi đi.”

## Chương 2 · Hang Thạch Âm

### Aren · Người giữ rừng
*Giai đoạn 1 (vừa đến): giữ nguyên lời mở đầu, gợi ý đường đi và lời khuyên trong `Chapters.cs`.*  
*Độ mờ: 92%.*

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Aren · Người giữ rừng:** Mỏ này từng thắp bằng đèn linh hồn. Mỗi người thợ gửi một cái tên vào ngọn lửa để đèn khỏi tắt.  
> **Aren · Người giữ rừng:** Đèn cháy càng lâu, người ta quên càng nhanh. Cái giá ấy không ai ghi lên tường.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Aren · Người giữ rừng:** Nhện Mẫu giữ lại những kẻ chưa được gọi tên. Nó nhốt họ để họ khỏi biến mất.  
> **Aren · Người giữ rừng:** Con nhìn tơ nó đi về đâu thì biết nó sợ mất ai.  

**Sau khi hạ boss**

> **Aren · Người giữ rừng:** Hai mươi mốt dấu chân dẫn ra thang máy. Con đã đếm đủ rồi.  
> **Aren · Người giữ rừng:** Người ra khỏi mỏ cuối cùng không để lại tên. Con hãy lần theo người đó.  

### Thợ Đếm

**Khi vừa đến**

> **Thợ Đếm:** Một, hai, ba… Đừng chen vào, cháu. Ta mất nhịp là cả mỏ mất người.  
> **Lumi:** Ông đang đếm ai vậy?  
> **Thợ Đếm:** Những người chưa ra khỏi mỏ. Hai mươi người. Mỗi lần đếm đủ, lại có tiếng nhỏ bên tai: ‘còn thiếu một’.  
> **Thợ Đếm:** Cháu đi dọc lối này, thấy dấu chân nào thì nhớ giúp ta.  

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Thợ Đếm:** Cháu đếm giúp ta chưa? Dấu chân dẫn ra thang máy, cháu thấy bao nhiêu cặp?  

- Lựa chọn **“Hai mươi mốt.”** (+1 điểm nhớ):

  > **Thợ Đếm:** Hai… mươi… mốt? Không thể. Sổ chỉ có hai mươi.  
  > **Lumi:** Cặp nhỏ nhất ở cuối. Có người đi cùng các ông, nhỏ đến mức giấy không ghi.  
  > **Thợ Đếm:** Vậy tiếng ‘còn thiếu một’ bấy lâu là con bé ấy. Cảm ơn cháu. Cuối cùng ta cũng đếm đủ.  

- Lựa chọn **“Hai mươi.”** (ghi cờ dem=twenty):

  > **Thợ Đếm:** Ừ, hai mươi. Đúng như sổ.  
  > **Thợ Đếm:** Vậy tiếng ‘còn thiếu một’ là của ai nhỉ… Thôi, ta đếm lại từ đầu.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Thợ Đếm:** Nhện Mẫu nhốt người để họ khỏi biến mất. Nhưng bị nhốt rồi, tên họ cũng thôi lớn lên.  
> **Thợ Đếm:** Cháu cắt tơ nó bằng ánh sáng thôi. Đừng cắt bằng sợ hãi.  

**Sau khi hạ boss**

> **Thợ Đếm:** Sổ thợ đã mở. Có người ký tên thay người cuối cùng để cả mỏ được ra ngoài.  
> **Thợ Đếm:** Một, hai, ba… hai mươi mốt. Lần đầu ta nghe con số này mà thấy nhẹ cả người.  

**Nói lại (câu ngắn khi đã nghe rồi):**

- Khi vừa đến: “Một, hai, ba… Cháu cứ đi, đừng làm ta mất nhịp.”
- Sau khi nhặt mảnh đỏ đầu tiên: “Đếm đi, đếm lại. Có người đang chờ con số đúng.”
- Khi boss thức tỉnh (đủ 2 mảnh): “Tơ nó đi đâu, nó sợ mất ai. Nhớ lấy.”
- Sau khi hạ boss: “Hai mươi mốt. Ta không bao giờ đếm sai nữa.”

## Chương 3 · Phố Chuông Chìm

### Aren · Người giữ rừng
*Giai đoạn 1 (vừa đến): giữ nguyên lời mở đầu, gợi ý đường đi và lời khuyên trong `Chapters.cs`.*  
*Độ mờ: 84%.*

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Aren · Người giữ rừng:** Ngày xưa chuông phố này gọi người về ăn trưa. Giờ nó gọi người đi.  
> **Aren · Người giữ rừng:** Mỗi hồi chuông lấy một gương mặt. Nếu con quên ta, đừng giận, chuông làm đấy.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Aren · Người giữ rừng:** Hộ Vệ không đánh vì ghét. Nó giữ chuông cho khỏi rung thêm.  
> **Aren · Người giữ rừng:** Nhảy qua sóng rồi hãy lại gần. Đừng đứng trước tiếng chuông khi con còn nhớ mẹ.  

**Sau khi hạ boss**

> **Aren · Người giữ rừng:** Giọng mẹ con nằm trong đồng, nhưng đồng không giữ nổi tình thương của bà.  
> **Aren · Người giữ rừng:** Lên đèo đi. Gió trên đó mang tin của những người chưa kịp nói.  

### Nhị · Lái đò

**Khi vừa đến**

> **Nhị · Lái đò:** Đò không chạy nữa đâu, cậu bé. Nước dâng đến mái rồi, ta chỉ còn chèo qua các nóc nhà.  
> **Lumi:** Cô có nghe tiếng chuông không? Mỗi hồi chuông, cháu quên thêm một gương mặt.  
> **Nhị · Lái đò:** Ai cũng quên. Ta bịt tai bằng sáp từ mười mùa trước mà vẫn nghe. Chuông không đi qua tai, nó đi qua trí nhớ.  
> **Nhị · Lái đò:** Ta còn mấy viên sáp. Cậu lấy một viên, hay để lại cho người khác?  

- Lựa chọn **“Nhận sáp bịt tai”** (ghi cờ wax=1):

  > **Nhị · Lái đò:** Nhét vào tai đi. Tiếng chuông vẫn vang, nhưng nó sẽ không lấy được mặt ai nữa.  
  > **Nhị · Lái đò:** Đổi lại, cậu không nghe được giọng ai gọi mình trong đồng. Công bằng thôi.  

- Lựa chọn **“Để tiếng chuông vang”** (+1 điểm nhớ):

  > **Nhị · Lái đò:** Cậu cứng đầu y như một cô bé ta từng chở qua đây.  
  > **Nhị · Lái đò:** Nếu nghe giọng quen trong chuông, đừng lao tới. Nó kéo người xuống nước đấy.  

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Nhị · Lái đò:** Hồi trước, một cô bé trạc mười tuổi bắt ta chở qua phố. Em bảo anh trai sẽ lần theo sợi chỉ đỏ, nhờ ta buộc nó vào cột buồm.  
> **Nhị · Lái đò:** Sợi chỉ ấy còn ở bến dưới mái nhà. Đêm xuống, ta thấy nó lay dù chẳng có gió.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Nhị · Lái đò:** Hộ Vệ nện búa khi sóng chuông yếu. Nó sợ im lặng hơn sợ cậu.  
> **Nhị · Lái đò:** Đứng xa, nhảy qua sóng. Chạm vào chuông thì cậu không nghe ta nói nữa.  

**Sau khi hạ boss**

> **Nhị · Lái đò:** Giọng mẹ cậu là của cậu, không phải của chuông. Cậu mang nó theo nhé.  
> **Nhị · Lái đò:** Ta vẫn chèo ở đây. Một ngày nước rút, ghé thăm cô lái đò bịt tai nhé.  

**Nói lại (câu ngắn khi đã nghe rồi):**

- Khi vừa đến: “Sáp ở trong túi ta, đò ở dưới chân ta. Cậu cần gì cứ nói.”
- Sau khi nhặt mảnh đỏ đầu tiên: “Sợi chỉ ở nóc nhà thấp nhất đấy.”
- Khi boss thức tỉnh (đủ 2 mảnh): “Đứng xa rồi nhảy. Đừng chạm chuông.”
- Sau khi hạ boss: “Ta vẫn chèo ở đây.”

## Chương 4 · Đèo Cánh Trắng

### Aren · Người giữ rừng
*Giai đoạn 1 (vừa đến): giữ nguyên lời mở đầu, gợi ý đường đi và lời khuyên trong `Chapters.cs`.*  
*Độ mờ: 76%.*

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Aren · Người giữ rừng:** Có những lá thư không đến nơi vì người nhận đã mất tên.  
> **Aren · Người giữ rừng:** Người Đưa Thư vẫn đi. Đó là lời hứa duy nhất ông ấy còn nhớ.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Aren · Người giữ rừng:** Cú ngồi đợi một đứa trẻ cứu nó khỏi bẫy. Nó đã đợi lâu hơn bất cứ ai chịu đợi.  
> **Aren · Người giữ rừng:** Cứ để nó thấy đèn của con. Loài chim biết ánh sáng từ rất xa.  

**Sau khi hạ boss**

> **Aren · Người giữ rừng:** Tấm bản đồ trong móng cú là con đường Liên đã đi.  
> **Aren · Người giữ rừng:** Xuống lò rèn, con sẽ gặp một thứ của chính mình. Đừng quay mặt đi.  

### Người Đưa Thư

**Khi vừa đến**

> **Người Đưa Thư:** Thư đây! Thư cho… à. Cho ai nhỉ? Tên người nhận bay mất theo gió từ trưa.  
> **Lumi:** Cháu tìm em gái. Cô bé có đi qua đây không?  
> **Người Đưa Thư:** Đứa trẻ nào qua đây cũng nhờ ta chuyển thư lên đỉnh, để chim cú đọc hộ. Nó nhìn xa hơn ta.  
> **Người Đưa Thư:** Cháu cầm bức thư này đi, tên người nhận bị tuyết xóa mất rồi. Cháu mở ra, hay không?  

- Lựa chọn **“Mở thư ra đọc”** (+1 điểm nhớ):

  > **Lumi:** ‘Anh nhớ ăn cơm đúng giờ nhé. Em để sợi chỉ ở cửa, đừng cởi ra.’  
  > **Người Đưa Thư:** Nét viết nghiêng như người vừa chạy vừa viết. Gửi đúng người rồi đấy.  
  > **Người Đưa Thư:** Cuối thư ký một cái tên bốn chữ cái, bắt đầu bằng chữ L. Giờ ta nhớ ra rồi.  

- Lựa chọn **“Chuyển đi, không đọc”** (ghi cờ thu=sealed):

  > **Người Đưa Thư:** Lễ phép đấy. Thư chỉ nên mở khi người nhận sẵn sàng.  
  > **Người Đưa Thư:** Cháu cứ giữ. Gió sẽ nhắc cháu mở nó đúng lúc.  

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Người Đưa Thư:** Ta đã gửi một ngàn bức thư mà chưa bức nào có hồi âm. Cháu thấy ta điên không?  
> **Người Đưa Thư:** Điên cũng tốt. Điên thì còn đi. Người tỉnh táo đã ngồi lại với tuyết cả rồi.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Người Đưa Thư:** Cú Tuyết đợi một đứa trẻ cứu nó khỏi bẫy từ lâu lắm. Nó tưởng cháu là đứa trẻ ấy.  
> **Người Đưa Thư:** Giương đèn lên cho nó thấy. Nó sẽ hiểu cháu không phải. Rồi nó mới đánh thật.  

**Sau khi hạ boss**

> **Người Đưa Thư:** Bản đồ lò rèn rơi ra từ móng nó. Nó chọn đưa cho cháu thay vì đưa cho gió.  
> **Người Đưa Thư:** Còn ta thì đi tiếp. Thư đây! Thư cho Lumi… Ồ. Lần này ta nhớ tên rồi.  

**Nói lại (câu ngắn khi đã nghe rồi):**

- Khi vừa đến: “Thư đây! Thư… ôi, lại quên.”
- Sau khi nhặt mảnh đỏ đầu tiên: “Điên cũng tốt, cháu ạ. Điên thì còn đi.”
- Khi boss thức tỉnh (đủ 2 mảnh): “Giương đèn lên cho nó thấy.”
- Sau khi hạ boss: “Thư cho Lumi. Ta nhớ rồi.”

## Chương 5 · Lò Rèn Tro Đỏ

### Aren · Người giữ rừng
*Giai đoạn 1 (vừa đến): giữ nguyên lời mở đầu, gợi ý đường đi và lời khuyên trong `Chapters.cs`.*  
*Độ mờ: 66%.*

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Aren · Người giữ rừng:** Lò này từng rèn đèn cho cả một thị trấn. Chỉ một chiếc không bao giờ nguội: chiếc của con.  
> **Aren · Người giữ rừng:** Đừng hỏi vì sao con xin rèn nó. Rồi con sẽ nhớ.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Aren · Người giữ rừng:** Kỳ Nhông không canh lửa, nó canh một lời hứa. Nó đang đợi người trả giá.  
> **Aren · Người giữ rừng:** Đừng đứng trên vệt vàng. Lửa nhớ chỗ nào đã từng nóng.  

**Sau khi hạ boss**

> **Aren · Người giữ rừng:** Ánh sáng vay từ ký ức phải trả về cho người đã sống qua nó. Con đọc dòng khắc rồi chứ?  
> **Aren · Người giữ rừng:** Thư viện ở kế tiếp. Ở đó người ta cất những thứ đã trả và chưa trả.  

### Ông Tro · Thợ rèn

**Khi vừa đến**

> **Ông Tro · Thợ rèn:** Lại là cái đèn nứt đó. Mười năm rồi nó vẫn chưa nguội.  
> **Lumi:** Ông là người đã rèn đèn cho cháu?  
> **Ông Tro · Thợ rèn:** Cháu đứng đúng chỗ này, cao ngang bễ lò. Cháu đưa ta chiếc đèn nứt, bảo: ‘giữ giùm cháu giọng của mẹ’.  
> **Ông Tro · Thợ rèn:** Ta rèn được cái vỏ. Phần ruột là của cháu: ký ức đổi lấy ánh sáng. Ta đã nói giá, cháu gật đầu.  
> **Ông Tro · Thợ rèn:** Giờ ta hỏi lại, vì có thể hồi đó cháu chưa hiểu hết. Ta rèn lại đèn cho mạnh hơn nhé?  

- Lựa chọn **“Rèn lại đèn, mạnh hơn”** (ghi cờ forge=reforge):

  > **Ông Tro · Thợ rèn:** Được. Phép của cháu sẽ sáng gắt hơn, đổi lại ta lấy đi một kỷ niệm nhỏ.  
  > **Ông Tro · Thợ rèn:** Đừng lo, ta chỉ lấy cái cháu ít nhớ nhất. Nếu có cái như thế.  
  > **Lumi:** Cháu… quên mất vừa định hỏi điều gì.  

- Lựa chọn **“Giữ đèn như hiện tại”** (+1 điểm nhớ và ghi cờ forge=keep):

  > **Ông Tro · Thợ rèn:** Ừ. Đèn cũ ánh sáng ít, nhưng nhớ nhiều.  
  > **Ông Tro · Thợ rèn:** Cháu mang theo thứ gì cũng được, miễn đừng nhét ký ức của người khác vào cho nó sáng thêm.  

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Ông Tro · Thợ rèn:** Cháu với em cháu giống nhau lắm: cứ nhào vào lửa trước rồi mới hỏi lửa nóng bao nhiêu.  
> **Ông Tro · Thợ rèn:** Trên bễ lò có hai dấu tay. Một cái nhỏ phủ lên cái lớn. Cháu để ý chưa?  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Ông Tro · Thợ rèn:** Kỳ Nhông không canh lò, nó canh lời hứa. Nó đợi người trả giá.  
> **Ông Tro · Thợ rèn:** Thấy vệt vàng dưới đất thì rời đi. Đừng đứng nghĩ.  

**Sau khi hạ boss**

> **Ông Tro · Thợ rèn:** Bản khắc ghi rồi chứ: ánh sáng vay từ ký ức phải trả về cho người đã sống qua nó.  
> **Ông Tro · Thợ rèn:** Đèn của cháu, một ngày nào đó cháu phải trả. Khi ấy đem lại đây, ta sẽ nấu chảy nó êm nhất có thể.  

**Nói lại (câu ngắn khi đã nghe rồi):**

- Khi vừa đến: “Lửa còn đó, cháu cứ đi.”
- Sau khi nhặt mảnh đỏ đầu tiên: “Hai dấu tay trên bễ lò. Nhớ nhìn kỹ.”
- Khi boss thức tỉnh (đủ 2 mảnh): “Thấy vệt vàng thì rời đi.”
- Sau khi hạ boss: “Khi nào cần trả đèn, ta ở đây.”

## Chương 6 · Thư Viện Tĩnh Danh

### Aren · Người giữ rừng
*Giai đoạn 1 (vừa đến): giữ nguyên lời mở đầu, gợi ý đường đi và lời khuyên trong `Chapters.cs`.*  
*Độ mờ: 52%.*

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Aren · Người giữ rừng:** Ta từng làm thủ thư ở nơi này, rất lâu trước khi làm người giữ rừng.  
> **Aren · Người giữ rừng:** Nếu thấy chiếc ghế nào mang tên ta, đừng ngồi.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Aren · Người giữ rừng:** Nữ Vương không phải Liên. Bà ta là nỗi sợ nhất của con khi đã đội vương miện.  
> **Aren · Người giữ rừng:** Khi bà dừng bút, nỗi sợ ấy đang nghĩ lại. Hãy dùng nhịp đó.  

**Sau khi hạ boss**

> **Aren · Người giữ rừng:** Trang cuối đã nhẹ như lông. Con vừa trả lại một cái tên.  
> **Aren · Người giữ rừng:** Thành Nhật Thực còn lại. Ta sẽ đợi ở cuối đường, nếu ta còn đủ rõ để đợi.  

### Bà Mực · Thủ thư

**Khi vừa đến**

> **Bà Mực · Thủ thư:** Suỵt. Ở đây, mọi tiếng bước chân đều được ghi vào sổ.  
> **Lumi:** Cháu tìm một cuốn sách rất nặng. Mỗi trang là một ngày em gái cháu cho người khác mượn tên.  
> **Bà Mực · Thủ thư:** Ta biết. Ta đếm ghế trống mỗi đêm. Bốn trăm mười hai chiếc. Chiếc đầu bàn mang biển tên cô bé.  
> **Bà Mực · Thủ thư:** Chữ trên biển nhòe đi mỗi ngày. Cháu mang theo cây bút này, khi nào cần thì viết lại.  

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Bà Mực · Thủ thư:** Còn một chiếc ghế không tên, ngay cạnh chiếc của cô bé. Cháu muốn trả nó cho ai?  

- Lựa chọn **“Viết tên người thợ mỏ”** (+1 điểm nhớ):

  > **Lumi:** Cháu không biết tên ông ấy. Cháu chỉ biết ông đếm đến hai mươi mốt.  
  > **Bà Mực · Thủ thư:** Vậy hãy viết điều cháu biết. Tên là thứ người ta cho nhau, chưa chắc là thứ người ta tìm thấy.  
  > **Bà Mực · Thủ thư:** Xong rồi. Chiếc ghế vừa nhẹ đi một chút.  

- Lựa chọn **“Để chiếc ghế trống”** (ghi cờ ghe=empty):

  > **Bà Mực · Thủ thư:** Cũng được. Ghế trống cũng là một lời nhắc.  
  > **Bà Mực · Thủ thư:** Nhưng ghế càng để lâu, càng nhiều người ngồi nhầm.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Bà Mực · Thủ thư:** Nữ Vương chép bùa khi nỗi sợ của bà ta lớn lên. Bà ta không ghét cháu, chỉ không muốn cháu rời đi.  
> **Bà Mực · Thủ thư:** Khi bà ta dừng bút, cháu có một nhịp để thở. Đừng phí nó.  

**Sau khi hạ boss**

> **Bà Mực · Thủ thư:** Trang cuối đã nhẹ. Cháu viết bằng chính nét chữ của mình.  
> **Bà Mực · Thủ thư:** Ta giữ lại chiếc ghế đầu bàn cho cô bé. Khi nào cô bé về, trên đó sẽ có một cái tên rõ ràng.  

**Nói lại (câu ngắn khi đã nghe rồi):**

- Khi vừa đến: “Suỵt. Sổ đang ghi.”
- Sau khi nhặt mảnh đỏ đầu tiên: “Ghế nào cũng đợi một cái tên.”
- Khi boss thức tỉnh (đủ 2 mảnh): “Bà ta dừng bút là cháu có một nhịp. Nhớ nhé.”
- Sau khi hạ boss: “Ghế đầu bàn vẫn giữ cho cô bé.”

## Chương 7 · Thành Nhật Thực

### Aren · Người giữ rừng
*Giai đoạn 1 (vừa đến): giữ nguyên lời mở đầu, gợi ý đường đi và lời khuyên trong `Chapters.cs`.*  
*Độ mờ: 38%.*

**Sau khi nhặt mảnh đỏ đầu tiên**

> **Aren · Người giữ rừng:** Thành này là nơi ngọn đèn linh hồn đầu tiên được thắp.  
> **Aren · Người giữ rừng:** Ta đã gửi tên mình vào ngọn lửa ấy để nó cháy qua đêm dài nhất.  

**Khi boss thức tỉnh (đủ 2 mảnh)**

> **Aren · Người giữ rừng:** Kỵ Sĩ không có tên. Hắn là mọi cái tên người ta đã gửi vào đèn rồi bỏ quên.  
> **Aren · Người giữ rừng:** Đừng hận hắn. Hãy đánh để hắn được nghỉ.  

**Sau khi hạ boss**

*Thay bằng ba kết thúc theo điểm nhớ (xem cuối tài liệu).*

### Bóng của Liên

**Sau khi hạ boss**

*Thay bằng ba kết thúc theo điểm nhớ (xem cuối tài liệu).*

---

## Đoạn kết theo điểm nhớ

### Aren, Thành Nhật Thực, sau khi hạ Kỵ Sĩ

**Mức 1 (0–2 điểm):**

> **Aren · Người giữ rừng:** Đèn đã về. Nhưng vài cái tên vẫn ngủ trong ngọn lửa, và ta là một trong số đó.  
> **Aren · Người giữ rừng:** Không sao. Con vẫn nhớ Liên. Thế là đủ để thế giới có chỗ bắt đầu lại.  

**Mức 2 (3–4 điểm):**

> **Aren · Người giữ rừng:** Đèn đã về, bình minh đã trở lại. Con làm nhiều hơn một đứa trẻ cầm đèn có thể.  
> **Aren · Người giữ rừng:** Ta vẫn chỉ là Aren. Nhưng con cứ đi, ta quen làm một tiếng gió rồi.  

**Mức 3 (5–6 điểm):**

> **Aren · Người giữ rừng:** Con đã trả lại từng cái tên mình mượn, kể cả những cái tên con không biết là của ai.  
> **Aren · Người giữ rừng:** Tên ta là Sương. Lâu lắm rồi ta mới nghe lại nó. Con gọi thử đi.  
> **Lumi:** Chào bà, Sương.  
> **Aren · Người giữ rừng:** Ừ. Nghe nhẹ như sương sớm.  

### Bóng của Liên (chỉ hiện sau khi hạ Kỵ Sĩ)

**Mức 1 (0–2 điểm):**

> **Liên:** Anh.  
> **Lumi:** Liên… anh sợ mình sẽ lại quên tên em.  
> **Bóng của Liên:** Anh quên bớt cũng được. Chỉ cần đừng quên em là em, không phải chiếc đèn.  
> **Bóng của Liên:** Em là Liên. Nghe rõ chưa? Anh nói lại một lần nữa đi.  
> **Lumi:** Em là Liên.  

**Mức 2 (3–4 điểm):**

> **Liên:** Anh.  
> **Lumi:** Liên. Anh tìm em lâu quá.  
> **Bóng của Liên:** Em nghe thấy hết. Tiếng anh gọi trong chuông, trong lò, trong từng trang sách.  
> **Bóng của Liên:** Em là Liên. Lần này anh nghe bằng tai của anh nhé.  
> **Lumi:** Anh nghe rồi. Rõ lắm.  

**Mức 3 (5–6 điểm):**

> **Liên:** Anh.  
> **Lumi:** Liên. Anh đã trả hết rồi, những cái tên anh mượn.  
> **Bóng của Liên:** Em biết. Cô lái đò, người đưa thư, ông thợ mỏ… ai cũng nhờ em nhắn lại: cảm ơn.  
> **Bóng của Liên:** Em là Liên. Còn câu cuối này mẹ dặn: anh nhớ ăn cơm đúng giờ chưa?  
> **Lumi:** Anh nhớ rồi. Về nhà thôi.  

### Dòng kết trên màn hình cuối

- **Mức 1:** Ánh sáng quay về từng mái nhà, nhưng vài cái tên vẫn còn ngủ trong đèn. Lumi hứa sẽ đi tìm chúng, từng cái một.

- **Mức 2:** Bình minh trở lại. Liên nói tên mình, và thế giới lại có thêm một câu chuyện để kể.

- **Mức 3:** Mọi cái tên được trả về chủ cũ, kể cả những cái tên bị quên từ trước khi Lumi sinh ra. Trên bia làng, một dòng chữ mới được khắc: Liên.
