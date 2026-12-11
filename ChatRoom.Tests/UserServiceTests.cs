using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        private Task<bool> IsMemberAsync(int roomId, string userId)
            => this.dbContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == roomId && cu.ChatUserId == userId);

        private Task<int> MembershipCountAsync()
            => this.dbContext.ChatRoomsUsers.CountAsync();

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            // Act
            UserFormModel model = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            // Assert: only Maria is not a member of the London room.
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.UserMaria.UserName));
        }

        [Test]
        public async Task Test_GetUsersToAdd_UnknownRoom_ReturnsNull()
        {
            Assert.That(await this.userService.GetUsersToAddAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            string mariaId = this.testDb.UserMaria.Id;

            // Act
            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, mariaId, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.IsMemberAsync(roomId, mariaId), Is.True);

            UserFormModel toAdd = await this.userService.GetUsersToAddAsync(roomId);
            Assert.That(toAdd.Users, Is.Empty, "An added user must no longer be offered for adding.");
            UserFormModel toRemove = await this.userService.GetUsersToRemoveAsync(roomId);
            Assert.That(toRemove.Users.Select(u => u.Id), Does.Contain(mariaId));
        }

        [Test]
        public async Task Test_AddUserToRoom_ExistingMember_DoesNotDuplicate()
        {
            int countBefore = await this.MembershipCountAsync();

            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That(await this.MembershipCountAsync(), Is.EqualTo(countBefore));
        }

        [Test]
        public async Task Test_AddUserToRoom_SameUserTwice_AddsOnce()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string mariaId = this.testDb.UserMaria.Id;
            string ownerId = this.testDb.GuestUser.Id;

            MembershipResult first = await this.userService.AddUserToRoomAsync(roomId, mariaId, ownerId);
            MembershipResult second = await this.userService.AddUserToRoomAsync(roomId, mariaId, ownerId);

            Assert.That(first, Is.EqualTo(MembershipResult.Success));
            Assert.That(second, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That(await this.dbContext.ChatRoomsUsers
                .CountAsync(cu => cu.ChatRoomId == roomId && cu.ChatUserId == mariaId), Is.EqualTo(1));
        }

        [Test]
        public async Task Test_AddUserToRoom_NonOwner_IsRejected()
        {
            int countBefore = await this.MembershipCountAsync();

            // GuestUserTwo is a member, but not the owner, of the London room.
            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.IsMemberAsync(this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id), Is.False);
            Assert.That(await this.MembershipCountAsync(), Is.EqualTo(countBefore));
        }

        [Test]
        public async Task Test_AddUserToRoom_UnknownRoom_IsRejected()
        {
            int countBefore = await this.MembershipCountAsync();

            MembershipResult result = await this.userService.AddUserToRoomAsync(
                999, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(await this.MembershipCountAsync(), Is.EqualTo(countBefore));
        }

        [TestCase("no-such-user")]
        [TestCase("")]
        [TestCase(null)]
        public async Task Test_AddUserToRoom_UnknownUser_IsRejected(string userId)
        {
            int countBefore = await this.MembershipCountAsync();

            MembershipResult result = await this.userService.AddUserToRoomAsync(
                this.testDb.LondonChatRoom.Id, userId, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.MembershipCountAsync(), Is.EqualTo(countBefore));
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            // Act
            UserFormModel model = await this.userService.GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);

            // Assert: members except the owner (GuestUser).
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_GetUsersToRemove_UnknownRoom_ReturnsNull()
        {
            Assert.That(await this.userService.GetUsersToRemoveAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            string guestTwoId = this.testDb.GuestUserTwo.Id;

            // Act
            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, guestTwoId, this.testDb.GuestUser.Id);

            // Assert
            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            Assert.That(await this.IsMemberAsync(roomId, guestTwoId), Is.False);
            Assert.That(await this.IsMemberAsync(roomId, this.testDb.GuestUser.Id), Is.True);
            Assert.That(await this.IsMemberAsync(this.testDb.UniChatRoom.Id, guestTwoId), Is.True,
                "Membership in other rooms must not be touched.");

            UserFormModel toAdd = await this.userService.GetUsersToAddAsync(roomId);
            Assert.That(toAdd.Users.Select(u => u.Id), Does.Contain(guestTwoId));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NotMember_IsRejected()
        {
            int countBefore = await this.MembershipCountAsync();

            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotMember));
            Assert.That(await this.MembershipCountAsync(), Is.EqualTo(countBefore));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_Owner_IsRejected()
        {
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.CannotRemoveOwner));
            Assert.That(await this.IsMemberAsync(this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id), Is.True);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonOwner_IsRejected()
        {
            // GuestUser is a member of the Uni room, which GuestUserTwo owns.
            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.UniChatRoom.Id, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.IsMemberAsync(this.testDb.UniChatRoom.Id, this.testDb.GuestUserTwo.Id), Is.True);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_UnknownRoomOrUser_IsRejected()
        {
            int countBefore = await this.MembershipCountAsync();

            MembershipResult unknownRoom = await this.userService.RemoveUserFromRoomAsync(
                999, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);
            MembershipResult unknownUser = await this.userService.RemoveUserFromRoomAsync(
                this.testDb.LondonChatRoom.Id, "no-such-user", this.testDb.GuestUser.Id);

            Assert.That(unknownRoom, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(unknownUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.MembershipCountAsync(), Is.EqualTo(countBefore));
        }
    }
}
