using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        Task<bool> ChatRoomExistsAsync(int chatRoomId);

        Task<bool> IsMemberAsync(int chatRoomId, string userId);

        /// <summary>Returns the room, or null when it does not exist.</summary>
        Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId);

        /// <summary>Returns the room with its messages and members, or null when it does not exist.</summary>
        Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId);

        /// <summary>Creates the room, makes the owner its first member and returns the new id.</summary>
        Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId);

        Task<bool> EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model);

        Task<bool> DeleteChatRoomAsync(int chatRoomId);
    }
}
