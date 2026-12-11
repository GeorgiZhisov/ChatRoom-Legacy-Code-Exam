using System.ComponentModel.DataAnnotations;

using static ChatRoom.Data.DataConstants;

namespace ChatRoom.Services.Models.Message
{
    public class MessageFormModel
    {
        public string CurrentUser { get; init; }

        [Required(ErrorMessage = "Message cannot be empty.")]
        [StringLength(MaxMessageContent, MinimumLength = MinMessageContent,
            ErrorMessage = "Message must be between {2} and {1} characters long.")]
        public string NewMessage { get; set; }
    }
}
