using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            // Arrange
            var room = this.testDb.LondonChatRoom;
            this.dbContext.Messages.AddRange(
                new Message { Content = "First", ChatRoomId = room.Id, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Second", ChatRoomId = room.Id, OwnerId = this.testDb.GuestUserTwo.Id },
                new Message { Content = "Other room", ChatRoomId = this.testDb.UniChatRoom.Id, OwnerId = this.testDb.GuestUser.Id });
            await this.dbContext.SaveChangesAsync();

            // Act
            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(room.Id, this.testDb.GuestUserTwo.Id);

            // Assert
            Assert.That(details, Is.Not.Null);
            Assert.That(details.Id, Is.EqualTo(room.Id));
            Assert.That(details.Name, Is.EqualTo(room.Name));
            Assert.That(details.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(details.CurrentUser, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            Assert.That(details.Messages.Select(m => m.Content), Is.EqualTo(new[] { "First", "Second" }));
            Assert.That(details.Messages.Select(m => m.Owner),
                Is.EqualTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
            Assert.That(details.Members, Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.UserName,
                this.testDb.GuestUserTwo.UserName,
            }));
        }

        [Test]
        public async Task Test_GetChatDetails_UnknownRoom_ReturnsNull()
        {
            ChatRoomViewModel details = await this.chatService.GetChatDetailsAsync(999, this.testDb.GuestUser.Id);

            Assert.That(details, Is.Null);
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsOwnerAndName()
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(this.testDb.UniChatRoom.Id);

            Assert.That(room, Is.Not.Null);
            Assert.That(room.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
            Assert.That(room.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            Assert.That(await this.chatService.GetChatRoomAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_ChatRoomExistsAndIsMember_ReturnCorrectValues()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            Assert.That(await this.chatService.ChatRoomExistsAsync(roomId), Is.True);
            Assert.That(await this.chatService.ChatRoomExistsAsync(999), Is.False);
            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.GuestUserTwo.Id), Is.True);
            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.UserMaria.Id), Is.False);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            // Arrange
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();
            var model = new ChatRoomFormModel { Name = "Maria's Room" };

            // Act
            int newId = await this.chatService.SaveChatRoomAsync(model, this.testDb.UserMaria.Id);

            // Assert
            Assert.That(await this.dbContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore + 1));

            Data.ChatRoom saved = await this.dbContext.ChatRooms
                .Include(r => r.Members)
                .SingleAsync(r => r.Id == newId);
            Assert.That(saved.Name, Is.EqualTo("Maria's Room"));
            Assert.That(saved.OwnerId, Is.EqualTo(this.testDb.UserMaria.Id));
            Assert.That(saved.Members.Select(m => m.ChatUserId), Is.EqualTo(new[] { this.testDb.UserMaria.Id }),
                "The owner must be the room's first member.");
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            this.dbContext.Messages.Add(new Message
            {
                Content = "Bye",
                ChatRoomId = roomId,
                OwnerId = this.testDb.GuestUser.Id,
            });
            await this.dbContext.SaveChangesAsync();

            // Act
            bool deleted = await this.chatService.DeleteChatRoomAsync(roomId);

            // Assert
            Assert.That(deleted, Is.True);
            Assert.That(await this.dbContext.ChatRooms.AnyAsync(r => r.Id == roomId), Is.False);
            Assert.That(await this.dbContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == roomId), Is.False);
            Assert.That(await this.dbContext.Messages.AnyAsync(m => m.ChatRoomId == roomId), Is.False);
            Assert.That(await this.dbContext.ChatRooms.AnyAsync(r => r.Id == this.testDb.UniChatRoom.Id), Is.True,
                "Other rooms must not be touched.");
        }

        [Test]
        public async Task Test_DeleteChatRoom_UnknownRoom_ReturnsFalse()
        {
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();

            bool deleted = await this.chatService.DeleteChatRoomAsync(999);

            Assert.That(deleted, Is.False);
            Assert.That(await this.dbContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore));
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.UniChatRoom.Id;
            var model = new ChatRoomFormModel { Name = "Renamed Group" };

            // Act
            bool edited = await this.chatService.EditChatRoomAsync(roomId, model);

            // Assert
            Assert.That(edited, Is.True);

            using ApplicationDbContext freshContext = this.testDb.CreateDbContext();
            Data.ChatRoom room = await freshContext.ChatRooms.FindAsync(roomId);
            Assert.That(room.Name, Is.EqualTo("Renamed Group"));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
        }

        [Test]
        public async Task Test_EditChatRoom_UnknownRoom_ReturnsFalse()
        {
            bool edited = await this.chatService.EditChatRoomAsync(999, new ChatRoomFormModel { Name = "Nope" });

            Assert.That(edited, Is.False);
            Assert.That(await this.dbContext.ChatRooms.AnyAsync(r => r.Name == "Nope"), Is.False);
        }
    }
}
