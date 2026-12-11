namespace ChatRoom.Services.Models.ChatRoom
{
    public class ChatRoomModel
    {
        public int Id { get; init; }

        public string Name { get; init; }

        /// <summary>Username of the room owner.</summary>
        public string Owner { get; init; }

        public string OwnerId { get; init; }
    }
}
