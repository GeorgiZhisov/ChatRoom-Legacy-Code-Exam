using System.Collections.Generic;

using ChatRoom.Services.Models.User;

namespace ChatRoom.Services.Models.ChatRoom
{
    public class UserFormModel
    {
        /// <summary>Chat room id.</summary>
        public int Id { get; set; }

        public string RoomName { get; set; }

        public ICollection<UserModel> Users { get; set; } = new List<UserModel>();
    }
}
