using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoesOfTheForgotten.Gameplay
{
    // All NPC dialogue lives here, in plain code, like Chapters.cs. The editor builder turns it into DialogueData assets.
    // A line written as "Speaker|text" is spoken by Speaker; without a bar it belongs to the talk's own speaker.
    // Choice commands: "set:key=value" and "add:key+1" (several can be joined with ';'), stored by StoryState.
    public sealed class Pick
    {
        public readonly string Text, Command;
        public readonly Talk Next;
        public Pick(string text,string command,Talk next){Text=text;Command=command;Next=next;}
    }
    public sealed class Talk
    {
        public readonly string Id, Speaker;
        public readonly string[] Lines;
        public readonly Pick[] Picks;
        public Talk(string id,string speaker,string[] lines,Pick[] picks){Id=id;Speaker=speaker;Lines=lines;Picks=picks;}
    }
    public sealed class Npc
    {
        public readonly string Id, Name, Surface;
        public readonly int Stage, MinPhase;
        public readonly float X, Height;
        public readonly Color Tint;
        public readonly bool Ghost;
        public readonly Talk[] Phases, Again, Endings;
        public Npc(string id,string name,int stage,string surface,float x,int minPhase,Color tint,bool ghost,float height,
                   Talk[] phases,Talk[] again,Talk[] endings)
        {Id=id;Name=name;Stage=stage;Surface=surface;X=x;MinPhase=minPhase;Tint=tint;Ghost=ghost;Height=height;Phases=phases;Again=again;Endings=endings;}
    }

    public static class StoryScript
    {
        const string Aren="Aren · Người giữ rừng";
        static Talk T(string id,string speaker,string[] lines,params Pick[] picks)=>new Talk(id,speaker,lines,picks);
        static Pick P(string text,string command,Talk next)=>new Pick(text,command,next);

        // Phase 0 (arrival) is built from Chapters.cs and ChapterLayouts.cs; these are phases 1-3 for each chapter.
        static readonly Talk[][] ArenLater = {
            new Talk[]{ T("aren0_p1",Aren,new[]{"Sợi chỉ con buộc vụng, nhưng chặt. Liên học nút thắt từ chính con.","Đi tiếp. Khu rừng này chỉ giữ tên những ai còn nhớ đường về."}), T("aren0_p2",Aren,new[]{"Gạc sói lóe đỏ rồi đấy. Nó không muốn hại con.","Nó đang giữ một cái tên và sợ buông tay. Hãy đánh sao cho nó thôi sợ."}), T("aren0_p3",Aren,new[]{"Chuông của Liên vẫn còn tiếng. Nghe không? Dưới hang có người đang đếm.","Cầm đèn cho vững. Từ giờ nó sẽ nặng hơn."}) },
            new Talk[]{ T("aren1_p1",Aren,new[]{"Mỏ này từng thắp bằng đèn linh hồn. Mỗi người thợ gửi một cái tên vào ngọn lửa để đèn khỏi tắt.","Đèn cháy càng lâu, người ta quên càng nhanh. Cái giá ấy không ai ghi lên tường."}), T("aren1_p2",Aren,new[]{"Nhện Mẫu giữ lại những kẻ chưa được gọi tên. Nó nhốt họ để họ khỏi biến mất.","Con nhìn tơ nó đi về đâu thì biết nó sợ mất ai."}), T("aren1_p3",Aren,new[]{"Hai mươi mốt dấu chân dẫn ra thang máy. Con đã đếm đủ rồi.","Người ra khỏi mỏ cuối cùng không để lại tên. Con hãy lần theo người đó."}) },
            new Talk[]{ T("aren2_p1",Aren,new[]{"Ngày xưa chuông phố này gọi người về ăn trưa. Giờ nó gọi người đi.","Mỗi hồi chuông lấy một gương mặt. Nếu con quên ta, đừng giận, chuông làm đấy."}), T("aren2_p2",Aren,new[]{"Hộ Vệ không đánh vì ghét. Nó giữ chuông cho khỏi rung thêm.","Nhảy qua sóng rồi hãy lại gần. Đừng đứng trước tiếng chuông khi con còn nhớ mẹ."}), T("aren2_p3",Aren,new[]{"Giọng mẹ con nằm trong đồng, nhưng đồng không giữ nổi tình thương của bà.","Lên đèo đi. Gió trên đó mang tin của những người chưa kịp nói."}) },
            new Talk[]{ T("aren3_p1",Aren,new[]{"Có những lá thư không đến nơi vì người nhận đã mất tên.","Người Đưa Thư vẫn đi. Đó là lời hứa duy nhất ông ấy còn nhớ."}), T("aren3_p2",Aren,new[]{"Cú ngồi đợi một đứa trẻ cứu nó khỏi bẫy. Nó đã đợi lâu hơn bất cứ ai chịu đợi.","Cứ để nó thấy đèn của con. Loài chim biết ánh sáng từ rất xa."}), T("aren3_p3",Aren,new[]{"Tấm bản đồ trong móng cú là con đường Liên đã đi.","Xuống lò rèn, con sẽ gặp một thứ của chính mình. Đừng quay mặt đi."}) },
            new Talk[]{ T("aren4_p1",Aren,new[]{"Lò này từng rèn đèn cho cả một thị trấn. Chỉ một chiếc không bao giờ nguội: chiếc của con.","Đừng hỏi vì sao con xin rèn nó. Rồi con sẽ nhớ."}), T("aren4_p2",Aren,new[]{"Kỳ Nhông không canh lửa, nó canh một lời hứa. Nó đang đợi người trả giá.","Đừng đứng trên vệt vàng. Lửa nhớ chỗ nào đã từng nóng."}), T("aren4_p3",Aren,new[]{"Ánh sáng vay từ ký ức phải trả về cho người đã sống qua nó. Con đọc dòng khắc rồi chứ?","Thư viện ở kế tiếp. Ở đó người ta cất những thứ đã trả và chưa trả."}) },
            new Talk[]{ T("aren5_p1",Aren,new[]{"Ta từng làm thủ thư ở nơi này, rất lâu trước khi làm người giữ rừng.","Nếu thấy chiếc ghế nào mang tên ta, đừng ngồi."}), T("aren5_p2",Aren,new[]{"Nữ Vương không phải Liên. Bà ta là nỗi sợ nhất của con khi đã đội vương miện.","Khi bà dừng bút, nỗi sợ ấy đang nghĩ lại. Hãy dùng nhịp đó."}), T("aren5_p3",Aren,new[]{"Trang cuối đã nhẹ như lông. Con vừa trả lại một cái tên.","Thành Nhật Thực còn lại. Ta sẽ đợi ở cuối đường, nếu ta còn đủ rõ để đợi."}) },
            new Talk[]{ T("aren6_p1",Aren,new[]{"Thành này là nơi ngọn đèn linh hồn đầu tiên được thắp.","Ta đã gửi tên mình vào ngọn lửa ấy để nó cháy qua đêm dài nhất."}), T("aren6_p2",Aren,new[]{"Kỵ Sĩ không có tên. Hắn là mọi cái tên người ta đã gửi vào đèn rồi bỏ quên.","Đừng hận hắn. Hãy đánh để hắn được nghỉ."}), null }
        };
        static readonly float[] ArenAlpha = { 1f, 0.92f, 0.84f, 0.76f, 0.66f, 0.52f, 0.38f };
        // Chapter 7, after the knight falls: the line depends on how often Lumi chose to remember (see StoryState.Tier).
        static readonly Talk[] ArenEnding = {
            T("aren6_end0",Aren,new[]{"Đèn đã về. Nhưng vài cái tên vẫn ngủ trong ngọn lửa, và ta là một trong số đó.","Không sao. Con vẫn nhớ Liên. Thế là đủ để thế giới có chỗ bắt đầu lại."}),
            T("aren6_end1",Aren,new[]{"Đèn đã về, bình minh đã trở lại. Con làm nhiều hơn một đứa trẻ cầm đèn có thể.","Ta vẫn chỉ là Aren. Nhưng con cứ đi, ta quen làm một tiếng gió rồi."}),
            T("aren6_end2",Aren,new[]{"Con đã trả lại từng cái tên mình mượn, kể cả những cái tên con không biết là của ai.","Tên ta là Sương. Lâu lắm rồi ta mới nghe lại nó. Con gọi thử đi.","Lumi|Chào bà, Sương.","Ừ. Nghe nhẹ như sương sớm."})
        };
        static readonly string[] EndingNotes = {
            "Ánh sáng quay về từng mái nhà, nhưng vài cái tên vẫn còn ngủ trong đèn. Lumi hứa sẽ đi tìm chúng, từng cái một.",
            "Bình minh trở lại. Liên nói tên mình, và thế giới lại có thêm một câu chuyện để kể.",
            "Mọi cái tên được trả về chủ cũ, kể cả những cái tên bị quên từ trước khi Lumi sinh ra. Trên bia làng, một dòng chữ mới được khắc: Liên."
        };
        public static string EndingNote() => EndingNotes[StoryState.Tier()];

        static readonly Npc[] Cast = {
            new Npc("khacbia","Lão Khắc Bia",0,"grove",14.8f,0,new Color(0.86f,0.78f,0.62f,1f),false,1.6f,
              new Talk[]{
                T("khacbia_p0","Lão Khắc Bia",new[]{"Đừng đứng trước bia lúc trời sụp tối, cháu. Tên người ta rơi khỏi đá như bụi.","Lumi|Em gái cháu tên Liên. Sáng nay tên em ấy biến mất khỏi bia làng.","Biến mất… hay bị mượn? Ta khắc đá ba mươi năm, chưa cái tên nào tự bỏ đi.","Mỗi mùa ta chép bia làng lên tấm ván này. Cháu soi đèn thử đi, ánh sáng nhớ rõ hơn mắt người."},P("Soi đèn vào tấm ván","add:remember+1",T("khacbia_p0_c1","Lão Khắc Bia",new[]{"Thấy không? Chỗ trống có vết đục mới, nét run run. Có người đã cố khắc lại tên.","Lumi|Nét chữ này… là của Liên.","Thế thì tên con bé chưa mất. Nó đang được người ta gánh hộ."})),P("Cất đèn, đi tiếp","set:bia=skipped",T("khacbia_p0_c2","Lão Khắc Bia",new[]{"Ừ. Có những chỗ trống người ta chưa đủ can đảm nhìn.","Khi nào cháu muốn, tấm ván vẫn ở đây."}))),
                T("khacbia_p1","Lão Khắc Bia",new[]{"Cháu thấy vết móng sói sau bia chưa? Nó cào đá để giữ tên khỏi phai.","Ta cứ tưởng nó là kẻ trộm. Hóa ra nó là kẻ giữ bia duy nhất còn thức."}),
                T("khacbia_p2","Lão Khắc Bia",new[]{"Khi gạc nó đỏ, cháu đứng yên một nhịp rồi hãy lùi. Sói không đuổi kẻ đứng im.","Đừng nhắm vào gạc. Nhắm vào chỗ nó sắp đáp xuống."}),
                T("khacbia_p3","Lão Khắc Bia",new[]{"Cháu đã lấy được chiếc chuông. Ta nghe tiếng đục đá dưới đất, giống hệt tiếng ta khắc bia hồi trẻ.","Đi đi. Ta ở lại giữ tấm ván. Nếu tên Liên quay về, ta sẽ khắc thật sâu."})},
              new Talk[]{
                T("khacbia_again0","Lão Khắc Bia",new[]{"Tấm ván vẫn ở đây, cháu. Tên nào cũng đang đợi người nhớ."}),
                T("khacbia_again1","Lão Khắc Bia",new[]{"Sói giữ bia, ta giữ ván. Mỗi người giữ một nửa."}),
                T("khacbia_again2","Lão Khắc Bia",new[]{"Đứng yên một nhịp rồi hãy lùi. Nhớ nhé."}),
                T("khacbia_again3","Lão Khắc Bia",new[]{"Ta ở lại giữ ván. Cháu đi đi."})},
              null),
            new Npc("thodem","Thợ Đếm",1,"rise",22.6f,0,new Color(0.55f,0.9f,1f,0.78f),true,1.7f,
              new Talk[]{
                T("thodem_p0","Thợ Đếm",new[]{"Một, hai, ba… Đừng chen vào, cháu. Ta mất nhịp là cả mỏ mất người.","Lumi|Ông đang đếm ai vậy?","Những người chưa ra khỏi mỏ. Hai mươi người. Mỗi lần đếm đủ, lại có tiếng nhỏ bên tai: ‘còn thiếu một’.","Cháu đi dọc lối này, thấy dấu chân nào thì nhớ giúp ta."}),
                T("thodem_p1","Thợ Đếm",new[]{"Cháu đếm giúp ta chưa? Dấu chân dẫn ra thang máy, cháu thấy bao nhiêu cặp?"},P("Hai mươi mốt.","add:remember+1",T("thodem_p1_c1","Thợ Đếm",new[]{"Hai… mươi… mốt? Không thể. Sổ chỉ có hai mươi.","Lumi|Cặp nhỏ nhất ở cuối. Có người đi cùng các ông, nhỏ đến mức giấy không ghi.","Vậy tiếng ‘còn thiếu một’ bấy lâu là con bé ấy. Cảm ơn cháu. Cuối cùng ta cũng đếm đủ."})),P("Hai mươi.","set:dem=twenty",T("thodem_p1_c2","Thợ Đếm",new[]{"Ừ, hai mươi. Đúng như sổ.","Vậy tiếng ‘còn thiếu một’ là của ai nhỉ… Thôi, ta đếm lại từ đầu."}))),
                T("thodem_p2","Thợ Đếm",new[]{"Nhện Mẫu nhốt người để họ khỏi biến mất. Nhưng bị nhốt rồi, tên họ cũng thôi lớn lên.","Cháu cắt tơ nó bằng ánh sáng thôi. Đừng cắt bằng sợ hãi."}),
                T("thodem_p3","Thợ Đếm",new[]{"Sổ thợ đã mở. Có người ký tên thay người cuối cùng để cả mỏ được ra ngoài.","Một, hai, ba… hai mươi mốt. Lần đầu ta nghe con số này mà thấy nhẹ cả người."})},
              new Talk[]{
                T("thodem_again0","Thợ Đếm",new[]{"Một, hai, ba… Cháu cứ đi, đừng làm ta mất nhịp."}),
                T("thodem_again1","Thợ Đếm",new[]{"Đếm đi, đếm lại. Có người đang chờ con số đúng."}),
                T("thodem_again2","Thợ Đếm",new[]{"Tơ nó đi đâu, nó sợ mất ai. Nhớ lấy."}),
                T("thodem_again3","Thợ Đếm",new[]{"Hai mươi mốt. Ta không bao giờ đếm sai nữa."})},
              null),
            new Npc("nhi","Nhị · Lái đò",2,"step",4.7f,0,new Color(0.5f,0.95f,0.9f,1f),false,1.6f,
              new Talk[]{
                T("nhi_p0","Nhị · Lái đò",new[]{"Đò không chạy nữa đâu, cậu bé. Nước dâng đến mái rồi, ta chỉ còn chèo qua các nóc nhà.","Lumi|Cô có nghe tiếng chuông không? Mỗi hồi chuông, cháu quên thêm một gương mặt.","Ai cũng quên. Ta bịt tai bằng sáp từ mười mùa trước mà vẫn nghe. Chuông không đi qua tai, nó đi qua trí nhớ.","Ta còn mấy viên sáp. Cậu lấy một viên, hay để lại cho người khác?"},P("Nhận sáp bịt tai","set:wax=1",T("nhi_p0_c1","Nhị · Lái đò",new[]{"Nhét vào tai đi. Tiếng chuông vẫn vang, nhưng nó sẽ không lấy được mặt ai nữa.","Đổi lại, cậu không nghe được giọng ai gọi mình trong đồng. Công bằng thôi."})),P("Để tiếng chuông vang","add:remember+1",T("nhi_p0_c2","Nhị · Lái đò",new[]{"Cậu cứng đầu y như một cô bé ta từng chở qua đây.","Nếu nghe giọng quen trong chuông, đừng lao tới. Nó kéo người xuống nước đấy."}))),
                T("nhi_p1","Nhị · Lái đò",new[]{"Hồi trước, một cô bé trạc mười tuổi bắt ta chở qua phố. Em bảo anh trai sẽ lần theo sợi chỉ đỏ, nhờ ta buộc nó vào cột buồm.","Sợi chỉ ấy còn ở bến dưới mái nhà. Đêm xuống, ta thấy nó lay dù chẳng có gió."}),
                T("nhi_p2","Nhị · Lái đò",new[]{"Hộ Vệ nện búa khi sóng chuông yếu. Nó sợ im lặng hơn sợ cậu.","Đứng xa, nhảy qua sóng. Chạm vào chuông thì cậu không nghe ta nói nữa."}),
                T("nhi_p3","Nhị · Lái đò",new[]{"Giọng mẹ cậu là của cậu, không phải của chuông. Cậu mang nó theo nhé.","Ta vẫn chèo ở đây. Một ngày nước rút, ghé thăm cô lái đò bịt tai nhé."})},
              new Talk[]{
                T("nhi_again0","Nhị · Lái đò",new[]{"Sáp ở trong túi ta, đò ở dưới chân ta. Cậu cần gì cứ nói."}),
                T("nhi_again1","Nhị · Lái đò",new[]{"Sợi chỉ ở nóc nhà thấp nhất đấy."}),
                T("nhi_again2","Nhị · Lái đò",new[]{"Đứng xa rồi nhảy. Đừng chạm chuông."}),
                T("nhi_again3","Nhị · Lái đò",new[]{"Ta vẫn chèo ở đây."})},
              null),
            new Npc("dualthu","Người Đưa Thư",3,"climb_a",4.6f,0,new Color(0.8f,0.9f,1f,0.72f),true,1.7f,
              new Talk[]{
                T("dualthu_p0","Người Đưa Thư",new[]{"Thư đây! Thư cho… à. Cho ai nhỉ? Tên người nhận bay mất theo gió từ trưa.","Lumi|Cháu tìm em gái. Cô bé có đi qua đây không?","Đứa trẻ nào qua đây cũng nhờ ta chuyển thư lên đỉnh, để chim cú đọc hộ. Nó nhìn xa hơn ta.","Cháu cầm bức thư này đi, tên người nhận bị tuyết xóa mất rồi. Cháu mở ra, hay không?"},P("Mở thư ra đọc","add:remember+1",T("dualthu_p0_c1","Người Đưa Thư",new[]{"Lumi|‘Anh nhớ ăn cơm đúng giờ nhé. Em để sợi chỉ ở cửa, đừng cởi ra.’","Nét viết nghiêng như người vừa chạy vừa viết. Gửi đúng người rồi đấy.","Cuối thư ký một cái tên bốn chữ cái, bắt đầu bằng chữ L. Giờ ta nhớ ra rồi."})),P("Chuyển đi, không đọc","set:thu=sealed",T("dualthu_p0_c2","Người Đưa Thư",new[]{"Lễ phép đấy. Thư chỉ nên mở khi người nhận sẵn sàng.","Cháu cứ giữ. Gió sẽ nhắc cháu mở nó đúng lúc."}))),
                T("dualthu_p1","Người Đưa Thư",new[]{"Ta đã gửi một ngàn bức thư mà chưa bức nào có hồi âm. Cháu thấy ta điên không?","Điên cũng tốt. Điên thì còn đi. Người tỉnh táo đã ngồi lại với tuyết cả rồi."}),
                T("dualthu_p2","Người Đưa Thư",new[]{"Cú Tuyết đợi một đứa trẻ cứu nó khỏi bẫy từ lâu lắm. Nó tưởng cháu là đứa trẻ ấy.","Giương đèn lên cho nó thấy. Nó sẽ hiểu cháu không phải. Rồi nó mới đánh thật."}),
                T("dualthu_p3","Người Đưa Thư",new[]{"Bản đồ lò rèn rơi ra từ móng nó. Nó chọn đưa cho cháu thay vì đưa cho gió.","Còn ta thì đi tiếp. Thư đây! Thư cho Lumi… Ồ. Lần này ta nhớ tên rồi."})},
              new Talk[]{
                T("dualthu_again0","Người Đưa Thư",new[]{"Thư đây! Thư… ôi, lại quên."}),
                T("dualthu_again1","Người Đưa Thư",new[]{"Điên cũng tốt, cháu ạ. Điên thì còn đi."}),
                T("dualthu_again2","Người Đưa Thư",new[]{"Giương đèn lên cho nó thấy."}),
                T("dualthu_again3","Người Đưa Thư",new[]{"Thư cho Lumi. Ta nhớ rồi."})},
              null),
            new Npc("ongtro","Ông Tro · Thợ rèn",4,"rim",6.6f,0,new Color(1f,0.64f,0.38f,1f),false,1.8f,
              new Talk[]{
                T("ongtro_p0","Ông Tro · Thợ rèn",new[]{"Lại là cái đèn nứt đó. Mười năm rồi nó vẫn chưa nguội.","Lumi|Ông là người đã rèn đèn cho cháu?","Cháu đứng đúng chỗ này, cao ngang bễ lò. Cháu đưa ta chiếc đèn nứt, bảo: ‘giữ giùm cháu giọng của mẹ’.","Ta rèn được cái vỏ. Phần ruột là của cháu: ký ức đổi lấy ánh sáng. Ta đã nói giá, cháu gật đầu.","Giờ ta hỏi lại, vì có thể hồi đó cháu chưa hiểu hết. Ta rèn lại đèn cho mạnh hơn nhé?"},P("Rèn lại đèn, mạnh hơn","set:forge=reforge",T("ongtro_p0_c1","Ông Tro · Thợ rèn",new[]{"Được. Phép của cháu sẽ sáng gắt hơn, đổi lại ta lấy đi một kỷ niệm nhỏ.","Đừng lo, ta chỉ lấy cái cháu ít nhớ nhất. Nếu có cái như thế.","Lumi|Cháu… quên mất vừa định hỏi điều gì."})),P("Giữ đèn như hiện tại","add:remember+1;set:forge=keep",T("ongtro_p0_c2","Ông Tro · Thợ rèn",new[]{"Ừ. Đèn cũ ánh sáng ít, nhưng nhớ nhiều.","Cháu mang theo thứ gì cũng được, miễn đừng nhét ký ức của người khác vào cho nó sáng thêm."}))),
                T("ongtro_p1","Ông Tro · Thợ rèn",new[]{"Cháu với em cháu giống nhau lắm: cứ nhào vào lửa trước rồi mới hỏi lửa nóng bao nhiêu.","Trên bễ lò có hai dấu tay. Một cái nhỏ phủ lên cái lớn. Cháu để ý chưa?"}),
                T("ongtro_p2","Ông Tro · Thợ rèn",new[]{"Kỳ Nhông không canh lò, nó canh lời hứa. Nó đợi người trả giá.","Thấy vệt vàng dưới đất thì rời đi. Đừng đứng nghĩ."}),
                T("ongtro_p3","Ông Tro · Thợ rèn",new[]{"Bản khắc ghi rồi chứ: ánh sáng vay từ ký ức phải trả về cho người đã sống qua nó.","Đèn của cháu, một ngày nào đó cháu phải trả. Khi ấy đem lại đây, ta sẽ nấu chảy nó êm nhất có thể."})},
              new Talk[]{
                T("ongtro_again0","Ông Tro · Thợ rèn",new[]{"Lửa còn đó, cháu cứ đi."}),
                T("ongtro_again1","Ông Tro · Thợ rèn",new[]{"Hai dấu tay trên bễ lò. Nhớ nhìn kỹ."}),
                T("ongtro_again2","Ông Tro · Thợ rèn",new[]{"Thấy vệt vàng thì rời đi."}),
                T("ongtro_again3","Ông Tro · Thợ rèn",new[]{"Khi nào cần trả đèn, ta ở đây."})},
              null),
            new Npc("bamuc","Bà Mực · Thủ thư",5,"middle",11.5f,0,new Color(0.66f,0.62f,1f,1f),false,1.6f,
              new Talk[]{
                T("bamuc_p0","Bà Mực · Thủ thư",new[]{"Suỵt. Ở đây, mọi tiếng bước chân đều được ghi vào sổ.","Lumi|Cháu tìm một cuốn sách rất nặng. Mỗi trang là một ngày em gái cháu cho người khác mượn tên.","Ta biết. Ta đếm ghế trống mỗi đêm. Bốn trăm mười hai chiếc. Chiếc đầu bàn mang biển tên cô bé.","Chữ trên biển nhòe đi mỗi ngày. Cháu mang theo cây bút này, khi nào cần thì viết lại."}),
                T("bamuc_p1","Bà Mực · Thủ thư",new[]{"Còn một chiếc ghế không tên, ngay cạnh chiếc của cô bé. Cháu muốn trả nó cho ai?"},P("Viết tên người thợ mỏ","add:remember+1",T("bamuc_p1_c1","Bà Mực · Thủ thư",new[]{"Lumi|Cháu không biết tên ông ấy. Cháu chỉ biết ông đếm đến hai mươi mốt.","Vậy hãy viết điều cháu biết. Tên là thứ người ta cho nhau, chưa chắc là thứ người ta tìm thấy.","Xong rồi. Chiếc ghế vừa nhẹ đi một chút."})),P("Để chiếc ghế trống","set:ghe=empty",T("bamuc_p1_c2","Bà Mực · Thủ thư",new[]{"Cũng được. Ghế trống cũng là một lời nhắc.","Nhưng ghế càng để lâu, càng nhiều người ngồi nhầm."}))),
                T("bamuc_p2","Bà Mực · Thủ thư",new[]{"Nữ Vương chép bùa khi nỗi sợ của bà ta lớn lên. Bà ta không ghét cháu, chỉ không muốn cháu rời đi.","Khi bà ta dừng bút, cháu có một nhịp để thở. Đừng phí nó."}),
                T("bamuc_p3","Bà Mực · Thủ thư",new[]{"Trang cuối đã nhẹ. Cháu viết bằng chính nét chữ của mình.","Ta giữ lại chiếc ghế đầu bàn cho cô bé. Khi nào cô bé về, trên đó sẽ có một cái tên rõ ràng."})},
              new Talk[]{
                T("bamuc_again0","Bà Mực · Thủ thư",new[]{"Suỵt. Sổ đang ghi."}),
                T("bamuc_again1","Bà Mực · Thủ thư",new[]{"Ghế nào cũng đợi một cái tên."}),
                T("bamuc_again2","Bà Mực · Thủ thư",new[]{"Bà ta dừng bút là cháu có một nhịp. Nhớ nhé."}),
                T("bamuc_again3","Bà Mực · Thủ thư",new[]{"Ghế đầu bàn vẫn giữ cho cô bé."})},
              null),
            new Npc("lien","Bóng của Liên",6,"citadel",80.5f,3,new Color(1f,0.82f,0.92f,0.7f),true,1.25f,
              new Talk[]{
                null,
                null,
                null,
                T("lien_p3","Bóng của Liên",new[]{"Anh."})},
              new Talk[]{
                null,
                null,
                null,
                T("lien_again3","Liên",new[]{"Anh, mình về nhà thôi."})},
              new Talk[]{
                T("lien_end0","Bóng của Liên",new[]{"Liên|Anh.","Lumi|Liên… anh sợ mình sẽ lại quên tên em.","Anh quên bớt cũng được. Chỉ cần đừng quên em là em, không phải chiếc đèn.","Em là Liên. Nghe rõ chưa? Anh nói lại một lần nữa đi.","Lumi|Em là Liên."}),
                T("lien_end1","Bóng của Liên",new[]{"Liên|Anh.","Lumi|Liên. Anh tìm em lâu quá.","Em nghe thấy hết. Tiếng anh gọi trong chuông, trong lò, trong từng trang sách.","Em là Liên. Lần này anh nghe bằng tai của anh nhé.","Lumi|Anh nghe rồi. Rõ lắm."}),
                T("lien_end2","Bóng của Liên",new[]{"Liên|Anh.","Lumi|Liên. Anh đã trả hết rồi, những cái tên anh mượn.","Em biết. Cô lái đò, người đưa thư, ông thợ mỏ… ai cũng nhờ em nhắn lại: cảm ơn.","Em là Liên. Còn câu cuối này mẹ dặn: anh nhớ ăn cơm đúng giờ chưa?","Lumi|Anh nhớ rồi. Về nhà thôi."})})
        };

        static Talk Echo(string id,Talk source)=>source==null?null:T(id,source.Speaker,new[]{source.Lines[source.Lines.Length-1]});

        public static Npc[] CastFor(int stage)
        {
            var list=new List<Npc>();
            var ch=Chapters.All[stage];
            var arrival=T("aren"+stage+"_p0",Aren,new[]{ch.Opening,ChapterLayouts.All[stage].Hint,ch.Advice});
            var phases=new Talk[]{arrival,ArenLater[stage][0],ArenLater[stage][1],ArenLater[stage][2]};
            var again=new Talk[]{T("aren"+stage+"_again0",Aren,new[]{ch.Advice}),
                Echo("aren"+stage+"_again1",phases[1]),Echo("aren"+stage+"_again2",phases[2]),Echo("aren"+stage+"_again3",phases[3])};
            float alpha=ArenAlpha[stage];
            list.Add(new Npc("aren"+stage,Aren,stage,"entry",-2.7f,0,new Color(1,1,1,alpha),alpha<.7f,1.75f,
                phases,again,stage==6?ArenEnding:null));
            foreach(var npc in Cast) if(npc.Stage==stage) list.Add(npc);
            return list.ToArray();
        }
    }

    // Story flags kept in the save (CustomData, key "story:<name>").
    public static class StoryState
    {
        public static string Get(string key)
        {
            var s=GameSession.Instance;
            return s==null||s.Data==null?"":s.Data.CustomData.Get("story:"+key);
        }
        public static int Count(string key){int n;return int.TryParse(Get(key),out n)?n:0;}
        public static void Set(string key,string value)
        {
            var s=GameSession.Instance;
            if(s!=null&&s.Data!=null)s.Data.CustomData.Set("story:"+key,value);
        }
        public static void Apply(string command)
        {
            if(string.IsNullOrEmpty(command))return;
            foreach(var part in command.Split(';'))
            {
                var text=part.Trim();
                if(text.StartsWith("set:"))
                {
                    var pair=text.Substring(4).Split('=');
                    if(pair.Length==2)Set(pair[0],pair[1]);
                }
                else if(text.StartsWith("add:"))
                {
                    int plus=text.IndexOf('+');
                    int amount;
                    if(plus>4&&int.TryParse(text.Substring(plus+1),out amount))
                    {
                        string key=text.Substring(4,plus-4);
                        Set(key,(Count(key)+amount).ToString());
                    }
                }
            }
        }
        // 0 = few names kept, 1 = the usual dawn, 2 = every name returned.
        public static int Tier(){int n=Count("remember");return n<=2?0:n<=4?1:2;}
    }
}
