namespace EchoesOfTheForgotten.Interfaces
{
    /// <summary>
    /// Interface cho các đối tượng mà người chơi có thể tương tác.
    /// Được sử dụng bởi Soul Lamp, PressureSwitch, và các đối tượng khác.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>
        /// Kiểm tra xem đối tượng có thể tương tác được hay không.
        /// </summary>
        bool CanInteract { get; }

        /// <summary>
        /// Thực hiện hành động tương tác.
        /// </summary>
        void Interact();

        /// <summary>
        /// Lấy thông báo gợi ý tương tác hiển thị cho người chơi.
        /// </summary>
        /// <returns>Chuỗi gợi ý tương tác.</returns>
        string GetInteractionPrompt();
    }
}
