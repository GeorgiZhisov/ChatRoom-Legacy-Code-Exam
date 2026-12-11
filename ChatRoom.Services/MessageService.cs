using System;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class MessageService : IMessageService
    {
        private readonly ApplicationDbContext dbContext;

        public MessageService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<int> SaveMessageAsync(int chatRoomId, string ownerId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new ArgumentException("Message content cannot be empty.", nameof(content));
            }

            bool isMember = await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == ownerId);

            if (!isMember)
            {
                throw new InvalidOperationException("Only members of a chat room can post messages in it.");
            }

            Message message = new Message
            {
                Content = content,
                ChatRoomId = chatRoomId,
                OwnerId = ownerId,
            };

            await this.dbContext.Messages.AddAsync(message);
            await this.dbContext.SaveChangesAsync();

            return message.Id;
        }
    }
}
