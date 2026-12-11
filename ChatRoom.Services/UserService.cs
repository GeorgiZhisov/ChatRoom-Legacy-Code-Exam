using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.User;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;

        public UserService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<UserFormModel> GetUsersToAddAsync(int chatRoomId)
        {
            string roomName = await this.GetRoomNameAsync(chatRoomId);
            if (roomName == null)
            {
                return null;
            }

            var users = await this.dbContext.Users
                .AsNoTracking()
                .Where(u => !this.dbContext.ChatRoomsUsers
                    .Any(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == u.Id))
                .OrderBy(u => u.UserName)
                .Select(u => new UserModel { Id = u.Id, UserName = u.UserName })
                .ToListAsync();

            return new UserFormModel
            {
                Id = chatRoomId,
                RoomName = roomName,
                Users = users,
            };
        }

        public async Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId)
        {
            var room = await this.dbContext.ChatRooms
                .AsNoTracking()
                .Where(r => r.Id == chatRoomId)
                .Select(r => new { r.Name, r.OwnerId })
                .FirstOrDefaultAsync();

            if (room == null)
            {
                return null;
            }

            var users = await this.dbContext.ChatRoomsUsers
                .AsNoTracking()
                .Where(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId != room.OwnerId)
                .Select(cu => cu.ChatUser)
                .OrderBy(u => u.UserName)
                .Select(u => new UserModel { Id = u.Id, UserName = u.UserName })
                .ToListAsync();

            return new UserFormModel
            {
                Id = chatRoomId,
                RoomName = room.Name,
                Users = users,
            };
        }

        public async Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult? failure = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (failure != null)
            {
                return failure.Value;
            }

            if (await this.IsMemberAsync(chatRoomId, userId))
            {
                return MembershipResult.AlreadyMember;
            }

            await this.dbContext.ChatRoomsUsers.AddAsync(new ChatRoomUser
            {
                ChatRoomId = chatRoomId,
                ChatUserId = userId,
            });
            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        public async Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult? failure = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (failure != null)
            {
                return failure.Value;
            }

            if (userId == currentUserId)
            {
                // The owner must stay a member, otherwise they lose access to their own room.
                return MembershipResult.CannotRemoveOwner;
            }

            ChatRoomUser membership = await this.dbContext.ChatRoomsUsers
                .FirstOrDefaultAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);

            if (membership == null)
            {
                return MembershipResult.NotMember;
            }

            this.dbContext.ChatRoomsUsers.Remove(membership);
            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        private async Task<MembershipResult?> ValidateAsync(int chatRoomId, string userId, string currentUserId)
        {
            string ownerId = await this.dbContext.ChatRooms
                .Where(r => r.Id == chatRoomId)
                .Select(r => r.OwnerId)
                .FirstOrDefaultAsync();

            if (ownerId == null)
            {
                return MembershipResult.RoomNotFound;
            }

            if (ownerId != currentUserId)
            {
                return MembershipResult.NotOwner;
            }

            if (string.IsNullOrEmpty(userId) || !await this.dbContext.Users.AnyAsync(u => u.Id == userId))
            {
                return MembershipResult.UserNotFound;
            }

            return null;
        }

        private Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == chatRoomId && cu.ChatUserId == userId);

        private Task<string> GetRoomNameAsync(int chatRoomId)
            => this.dbContext.ChatRooms
                .Where(r => r.Id == chatRoomId)
                .Select(r => r.Name)
                .FirstOrDefaultAsync();
    }
}
