namespace ChatRoom.Services.Models.ChatRoom
{
    public enum MembershipResult
    {
        Success,
        RoomNotFound,
        UserNotFound,
        NotOwner,
        AlreadyMember,
        NotMember,
        CannotRemoveOwner,
    }
}
