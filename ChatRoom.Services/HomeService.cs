using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Home;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class HomeService : IHomeService
    {
        private readonly ApplicationDbContext dbContext;

        public HomeService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<HomeViewModel> GetUserRoomsAsync(string userId)
        {
            var chatRooms = await this.dbContext.ChatRoomsUsers
                .AsNoTracking()
                .Where(cu => cu.ChatUserId == userId)
                .Select(cu => cu.ChatRoom)
                .OrderBy(r => r.Id)
                .Select(r => new ChatRoomModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    Owner = r.Owner.UserName,
                    OwnerId = r.OwnerId,
                })
                .ToListAsync();

            return new HomeViewModel
            {
                ChatRooms = chatRooms,
            };
        }
    }
}
