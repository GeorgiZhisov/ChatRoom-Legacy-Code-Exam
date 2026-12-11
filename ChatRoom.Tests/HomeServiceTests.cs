using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Home;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class HomeServiceTests : UnitTestsBase
    {
        private IHomeService homeService;

        [SetUp]
        public void SetUp()
        {
            this.homeService = new HomeService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsCorrectChatRooms()
        {
            // Act
            HomeViewModel model = await this.homeService.GetUserRoomsAsync(this.testDb.GuestUser.Id);

            // Assert
            Assert.That(model.ChatRooms.Select(r => r.Id),
                Is.EqualTo(new[] { this.testDb.LondonChatRoom.Id, this.testDb.UniChatRoom.Id }));

            var london = model.ChatRooms.Single(r => r.Id == this.testDb.LondonChatRoom.Id);
            Assert.That(london.Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(london.Owner, Is.EqualTo(this.testDb.GuestUser.UserName));

            var uni = model.ChatRooms.Single(r => r.Id == this.testDb.UniChatRoom.Id);
            Assert.That(uni.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_GetUserRooms_UserWithoutRooms_ReturnsEmptyList()
        {
            HomeViewModel model = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            Assert.That(model.ChatRooms, Is.Empty);
        }

        [Test]
        public async Task Test_GetUserRooms_IncludesRoomsWhereUserWasAdded()
        {
            this.dbContext.ChatRoomsUsers.Add(new ChatRoomUser
            {
                ChatRoomId = this.testDb.UniChatRoom.Id,
                ChatUserId = this.testDb.UserMaria.Id,
            });
            await this.dbContext.SaveChangesAsync();

            HomeViewModel model = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            Assert.That(model.ChatRooms.Select(r => r.Name), Is.EqualTo(new[] { this.testDb.UniChatRoom.Name }));
        }
    }
}
