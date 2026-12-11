using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext dbContext;

        public ChatService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public Task<bool> ChatRoomExistsAsync(int chatRoomId)
            => this.dbContext.ChatRooms.AnyAsync(r => r.Id == chatRoomId);

        public Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);

        public Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId)
            => this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(r => r.Id == chatRoomId)
                .Select(r => new ChatRoomModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    Owner = r.Owner.UserName,
                    OwnerId = r.OwnerId,
                })
                .FirstOrDefaultAsync();

        public async Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId)
        {
            string currentUserName = await this.dbContext.Users
                .Where(u => u.Id == currentUserId)
                .Select(u => u.UserName)
                .FirstOrDefaultAsync();

            return await this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(r => r.Id == chatRoomId)
                .Select(r => new ChatRoomViewModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    CurrentUser = currentUserName,
                    OwnerId = r.OwnerId,
                    Messages = r.Messages
                        .OrderBy(m => m.Id)
                        .Select(m => new MessageViewModel
                        {
                            Id = m.Id,
                            Content = m.Content,
                            Owner = m.Owner.UserName,
                        })
                        .ToList(),
                    Members = r.Members
                        .Select(m => m.ChatUser.UserName)
                        .OrderBy(name => name)
                        .ToList(),
                })
                .FirstOrDefaultAsync();
        }

        public async Task<int> SaveChatRoomAsync(ChatRoomFormModel model, string ownerId)
        {
            Data.ChatRoom room = new Data.ChatRoom
            {
                Name = model.Name,
                OwnerId = ownerId,
            };

            // The owner is added as the first member in the same save.
            room.Members.Add(new ChatRoomUser { ChatUserId = ownerId });

            await this.dbContext.ChatRooms.AddAsync(room);
            await this.dbContext.SaveChangesAsync();

            return room.Id;
        }

        public async Task<bool> EditChatRoomAsync(int chatRoomId, ChatRoomFormModel model)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return false;
            }

            room.Name = model.Name;
            await this.dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteChatRoomAsync(int chatRoomId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms
                .Include(r => r.Members)
                .Include(r => r.Messages)
                .FirstOrDefaultAsync(r => r.Id == chatRoomId);

            if (room == null)
            {
                return false;
            }

            // Removed explicitly as well so the result does not depend on database cascades.
            this.dbContext.Messages.RemoveRange(room.Messages);
            this.dbContext.ChatRoomsUsers.RemoveRange(room.Members);
            this.dbContext.ChatRooms.Remove(room);
            await this.dbContext.SaveChangesAsync();

            return true;
        }
    }
}
