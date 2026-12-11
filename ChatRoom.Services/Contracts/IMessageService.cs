using System.Threading.Tasks;

namespace ChatRoom.Services.Contracts
{
    public interface IMessageService
    {
        /// <summary>Saves a message and returns its id.</summary>
        Task<int> SaveMessageAsync(int chatRoomId, string ownerId, string content);
    }
}
