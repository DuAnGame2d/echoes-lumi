using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoesOfTheForgotten.Data
{
    /// <summary>
    /// Một dòng thoại trong hệ thống dialogue.
    /// </summary>
    [Serializable]
    public class DialogueLine
    {
        [Tooltip("Tên người nói")]
        public string speakerName;

        [Tooltip("Ảnh chân dung người nói")]
        public Sprite speakerPortrait;

        [Tooltip("Nội dung câu thoại")]
        [TextArea(2, 5)]
        public string text;

        [Tooltip("Tốc độ hiệu ứng đánh chữ (ký tự/giây). 0 = mặc định")]
        [Min(0f)]
        public float typeSpeed = 0f;

        [Tooltip("Tự động chuyển sang dòng tiếp theo sau thời gian (giây). 0 = chờ input")]
        [Min(0f)]
        public float autoAdvanceDelay = 0f;
    }

    /// <summary>
    /// Một lựa chọn trong dialogue (dạng phân nhánh).
    /// </summary>
    [Serializable]
    public class DialogueChoice
    {
        [Tooltip("Nội dung lựa chọn hiển thị")]
        public string choiceText;

        [Tooltip("DialogueData sẽ chuyển sang nếu chọn lựa chọn này")]
        public DialogueData nextDialogue;

        [Tooltip("ID sự kiện kích hoạt khi chọn (tuỳ chọn)")]
        public string eventId;
    }

    /// <summary>
    /// ScriptableObject chứa dữ liệu hội thoại.
    /// Hỗ trợ nhiều dòng thoại, chân dung người nói, và phân nhánh lựa chọn.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogue", menuName = "Echoes/Dialogue Data")]
    public class DialogueData : ScriptableObject
    {
        [Header("--- Thông tin Dialogue ---")]
        [Tooltip("ID duy nhất để tham chiếu dialogue này")]
        [SerializeField] private string dialogueId;

        [Tooltip("Tiêu đề dialogue (dùng trong Editor)")]
        [SerializeField] private string title;

        [Header("--- Nội dung ---")]
        [Tooltip("Danh sách các dòng thoại theo thứ tự")]
        [SerializeField] private List<DialogueLine> lines = new List<DialogueLine>();

        [Header("--- Lựa chọn (hiện cuối dialogue) ---")]
        [Tooltip("Danh sách lựa chọn cho người chơi (nếu có)")]
        [SerializeField] private List<DialogueChoice> choices = new List<DialogueChoice>();

        [Header("--- Cài đặt ---")]
        [Tooltip("Tốc độ đánh chữ mặc định (ký tự/giây)")]
        [SerializeField, Min(1f)] private float defaultTypeSpeed = 30f;

        [Tooltip("Có thể bỏ qua dialogue không")]
        [SerializeField] private bool isSkippable = true;

        public static DialogueData CreateBossGreeting(string id, string boss, string words)
        {
            var data = CreateInstance<DialogueData>();
            data.dialogueId = id;
            data.lines.Add(new DialogueLine {
                speakerName = boss,
                text = words,
                typeSpeed = 36f,
                autoAdvanceDelay = 2.5f
            });
            return data;
        }

        // --- Properties ---
        /// <summary>ID duy nhất của dialogue.</summary>
        public string DialogueId => dialogueId;
        /// <summary>Tiêu đề.</summary>
        public string Title => title;
        /// <summary>Danh sách dòng thoại.</summary>
        public IReadOnlyList<DialogueLine> Lines => lines;
        /// <summary>Danh sách lựa chọn.</summary>
        public IReadOnlyList<DialogueChoice> Choices => choices;
        /// <summary>Tốc độ đánh chữ mặc định.</summary>
        public float DefaultTypeSpeed => defaultTypeSpeed;
        /// <summary>Dialogue có thể bỏ qua.</summary>
        public bool IsSkippable => isSkippable;

        /// <summary>Dialogue có lựa chọn phân nhánh hay không.</summary>
        public bool HasChoices => choices != null && choices.Count > 0;

        /// <summary>Số dòng thoại.</summary>
        public int LineCount => lines?.Count ?? 0;
    }
}
