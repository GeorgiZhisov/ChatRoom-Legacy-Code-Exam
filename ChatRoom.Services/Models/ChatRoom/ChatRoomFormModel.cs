using System.ComponentModel.DataAnnotations;

using ChatRoom.Data;

namespace ChatRoom.Services.Models.ChatRoom
{
    using static DataConstants;

    public class ChatRoomFormModel
    {
        [Required]
        [StringLength(MaxRoomName, MinimumLength = MinRoomName,
            ErrorMessage = "Room name should be between {2} and {1} characters long.")]
        public string Name { get; set; }
    }
}
