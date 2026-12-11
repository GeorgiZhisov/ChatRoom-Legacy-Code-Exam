using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            // Arrange
            int messagesBefore = await this.dbContext.Messages.CountAsync();
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUserTwo.Id;

            // Act
            int messageId = await this.messageService.SaveMessageAsync(roomId, ownerId, "Hello London!");

            // Assert
            Assert.That(await this.dbContext.Messages.CountAsync(), Is.EqualTo(messagesBefore + 1));

            Message saved = await this.dbContext.Messages.SingleAsync(m => m.Id == messageId);
            Assert.That(saved.Content, Is.EqualTo("Hello London!"));
            Assert.That(saved.ChatRoomId, Is.EqualTo(roomId));
            Assert.That(saved.OwnerId, Is.EqualTo(ownerId));
        }

        [Test]
        public async Task Test_SaveComment_NonMember_IsRejected()
        {
            // Maria is not a member of the London room.
            await Assert.ThatAsync(
                () => this.messageService.SaveMessageAsync(
                    this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, "Let me in"),
                Throws.InvalidOperationException);

            Assert.That(await this.dbContext.Messages.AnyAsync(m => m.Content == "Let me in"), Is.False);
        }

        [Test]
        public async Task Test_SaveComment_UnknownRoom_IsRejected()
        {
            await Assert.ThatAsync(
                () => this.messageService.SaveMessageAsync(999, this.testDb.GuestUser.Id, "Nowhere"),
                Throws.InvalidOperationException);

            Assert.That(await this.dbContext.Messages.AnyAsync(), Is.False);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public async Task Test_SaveComment_EmptyContent_IsRejected(string content)
        {
            await Assert.ThatAsync(
                () => this.messageService.SaveMessageAsync(
                    this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id, content),
                Throws.ArgumentException);

            Assert.That(await this.dbContext.Messages.AnyAsync(), Is.False);
        }
    }
}
