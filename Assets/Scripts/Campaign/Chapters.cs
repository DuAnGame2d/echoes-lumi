using System;
using System.Collections.Generic;

namespace EchoesOfTheForgotten.Gameplay
{
    // The scene name and kill IDs are save identifiers. Titles can be translated freely.
    public sealed class Chapter
    {
        public readonly string Scene, Title, Boss, Opening, Reveal, Advice;
        public readonly string[] Echoes;
        public Chapter(string scene,string title,string boss,string opening,string reveal,string advice,
                       params string[] echoes)
        {
            Scene=scene;Title=title;Boss=boss;Opening=opening;Reveal=reveal;Advice=advice;
            Echoes=echoes;
        }
    }
    public static class Chapters
    {
        public const string Slot = "lumi_seven_chapters";
        public static readonly Chapter[] All = {
            new Chapter("MoonlitForest","Rừng Vọng Nguyệt","Lang Vương Gạc Bạc",
              "Mỗi sáng, một cái tên biến mất khỏi bia làng. Hôm nay, đến lượt tên em gái Lumi. Trên phiến đá trống còn mắc một sợi chỉ đỏ.",
              "Lang Vương nhả chiếc chuông nhỏ của Liên. Từ trong chuông vang lên tiếng đục đá dưới lòng đất.",
              "Khi gạc sói lóe đỏ, lùi khỏi tầm vồ. Bắn linh đạn khi nó vừa đáp.",
              "Sợi chỉ được thắt nút vụng về. Liên vẫn buộc như thế để anh lần đường về.",
              "Mặt sau tấm bia có vết móng sói. Nó cào đá để giữ lấy cái tên đang phai."),
            new Chapter("CrystalHollow","Hang Thạch Âm","Nhện Mẫu Thủy Tinh",
              "Dưới mỏ, mỗi nhát cuốc đều vọng lại hai lần. Tiếng thứ hai là giọng Liên đang đếm những người mắc kẹt.",
              "Trong kén cuối là sổ thợ. Liên đã ký tên thay người thợ cuối cùng để tất cả được ra ngoài.",
              "Nhện nhả tơ theo hướng cũ. Nhảy qua tơ và dùng K khi nó lùi xa.",
              "Người thợ đánh ba vạch lên bình nước cuối cùng. Vạch thứ tư do một bàn tay nhỏ viết thêm.",
              "Danh sách có hai mươi người, nhưng có hai mươi mốt dấu chân dẫn đến thang máy."),
            new Chapter("DrownedBells","Phố Chuông Chìm","Hộ Vệ Chuông Đồng",
              "Một thị trấn chìm dưới nước vẫn đổ chuông vào buổi trưa. Mỗi hồi chuông lấy đi một gương mặt trong trí nhớ của Lumi.",
              "Bên trong quả chuông là giọng mẹ. Bà dùng tiếng chuông để gửi Liên tới trạm gác trên đèo.",
              "Búa gõ xuống sẽ tạo sóng sát đất. Nhảy qua sóng rồi dùng L ở gần hộ vệ.",
              "Ngôi nhà thấp nhất vẫn treo hai chiếc áo mưa. Chiếc nhỏ không còn ai nhớ là của ai.",
              "Người kéo chuông đã lấy sáp bịt tai mình, nhưng vẫn nghe được tiếng khóc từ trong đồng."),
            new Chapter("FrostPass","Đèo Cánh Trắng","Cú Tuyết Hàn Sương",
              "Gió mang theo những lá thư không người nhận. Trên đỉnh đèo, một con cú vẫn chờ đứa trẻ từng cứu nó khỏi bẫy.",
              "Cú mở móng, thả bản đồ lò rèn. Liên đã đi tìm cách phá chiếc chuông, dù phá nó có thể khiến em mất giọng.",
              "Cú bắn chùm băng. Bật U để đỡ đợt đầu rồi áp sát khi cánh nó hạ xuống.",
              "Bức thư buộc vào lông cánh chỉ có một dòng: Anh đừng đổi tên mình lấy tên em.",
              "Dấu giày dừng dưới vách tuyết. Từ đó trở đi chỉ còn những vết móng chim."),
            new Chapter("EmberForge","Lò Rèn Tro Đỏ","Kỳ Nhông Dung Nham",
              "Lò rèn vẫn nóng sau mười mùa đông. Trong than hồng, Lumi thấy hình mình năm nhỏ đang trao cho thợ rèn một chiếc đèn nứt.",
              "Lumi nhớ ra chính mình từng xin rèn đèn để giữ giọng mẹ. Cái giá bị ghi trên một trang sách ở thư viện.",
              "Nền đất lóe sáng trước khi lửa trồi lên. Rời điểm sáng và đặt I dưới chân kỳ nhông.",
              "Trên bễ lò có hai dấu tay. Dấu của Liên phủ lên dấu của Lumi để cùng gánh lời hứa.",
              "Bản khắc ghi: ánh sáng vay từ ký ức phải được trả về cho người đã sống qua nó."),
            new Chapter("SilentArchive","Thư Viện Tĩnh Danh","Nữ Vương Trang Trắng",
              "Có một cuốn sách trống nhưng nặng đến mức Lumi không nhấc nổi. Từng trang là một ngày Liên đã cho người khác mượn tên.",
              "Trang cuối viết bằng nét chữ Lumi. Thứ ngồi trên ngai không phải Liên, mà là nỗi sợ phải quên của chính anh.",
              "Nữ vương đổi giữa tia truy đuổi và ấn nổ. Dùng O khi bà dừng lại viết bùa.",
              "Thủ thư ngồi đếm ghế trống. Bà đặt một tấm biển mang tên Liên lên chiếc ghế đầu bàn.",
              "Lumi viết lại tên người thợ mỏ. Một trang giấy lập tức nhẹ như lông."),
            new Chapter("EclipseKeep","Thành Nhật Thực","Kỵ Sĩ Vô Danh",
              "Trước ngai trống, kỵ sĩ nâng chiếc đèn giống hệt đèn của Lumi. Sau lưng hắn là bóng một cô bé đang đợi anh tắt đèn.",
              "Lumi đặt đèn xuống. Khi ánh sáng cuối cùng tỏa về từng mái nhà, Liên tự nói tên mình. Lần này anh nghe bằng chính đôi tai, chẳng cần mượn tiếng vọng.",
              "Kỵ sĩ đổi chiêu sau mỗi lần ra đòn. Nhìn vệt báo đỏ, né sang bên rồi phản công bằng P.",
              "Trong mũ sắt là vết xước đúng chỗ Lumi từng ngã lúc tập kiếm. Kẻ giữ cửa nhớ cả điều anh muốn quên.",
              "Liên không xin anh giữ em trong đèn. Em chỉ muốn được kể tiếp câu chuyện của mình.")
        };
        public static readonly string[] SkillNames = {"Linh đạn","Lôi cầu","Gai băng","Hộ quang","Địa hỏa","Lôi ấn","Tam tinh","Bình minh"};
        public static readonly string[] Keys = {"J","K","L","U","I","O","P","H"};
        public static readonly float[] Recovery = {.30f,1.5f,2f,6f,3.2f,3.7f,4f,6.5f};
        public static int IndexOf(string scene) => Array.FindIndex(All, c=>c.Scene==scene);
        public static string Fragment(int stage,int slot) => $"ch{stage+1}_shard{slot+1}";
        public static string Kill(int stage,int slot) => $"ch{stage+1}_foe{slot+1}";
        public static bool BossAwake(ISet<string> memories,int stage) =>
            memories.Contains(Fragment(stage,0)) && memories.Contains(Fragment(stage,1));
        public static bool GateOpen(ISet<string> memories,int stage,bool bossDefeated) =>
            bossDefeated && BossAwake(memories,stage) && memories.Contains(Fragment(stage,2));
        public static string Next(int stage) => stage+1<All.Length ? All[stage+1].Scene : null;
    }
}
