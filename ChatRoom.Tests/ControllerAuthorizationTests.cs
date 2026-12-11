using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;
using ChatRoom.WebApp.Controllers;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    /// <summary>
    /// Checks that the controllers enforce access rules on the server.
    /// </summary>
    [TestFixture]
    public class ControllerAuthorizationTests : UnitTestsBase
    {
        private sealed class NoOpTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

            public void SaveTempData(HttpContext context, IDictionary<string, object> values)
            {
            }
        }

        private static T WithUser<T>(T controller, ChatUser user)
            where T : Controller
        {
            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.Id),
                        new Claim(ClaimTypes.Name, user.UserName),
                    },
                    "Test")),
            };

            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.TempData = new TempDataDictionary(httpContext, new NoOpTempDataProvider());
            return controller;
        }

        private MessagesController CreateMessagesController(ChatUser user)
            => WithUser(new MessagesController(new MessageService(this.dbContext), new ChatService(this.dbContext)), user);

        private ChatRoomController CreateChatRoomController(ChatUser user)
            => WithUser(new ChatRoomController(new ChatService(this.dbContext), new UserService(this.dbContext)), user);

        [Test]
        public async Task PostMessage_NonMember_IsUnauthorizedAndNotSaved()
        {
            // Before the fix any logged-in user could post into any room.
            var controller = this.CreateMessagesController(this.testDb.UserMaria);

            IActionResult result = await controller.Create(
                this.testDb.LondonChatRoom.Id, new MessageFormModel { NewMessage = "Intruder" });

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
            Assert.That(await this.dbContext.Messages.AnyAsync(m => m.Content == "Intruder"), Is.False);
        }

        [Test]
        public async Task PostMessage_UnknownRoom_IsNotFound()
        {
            // Before the fix this failed with a database foreign key error.
            var controller = this.CreateMessagesController(this.testDb.GuestUser);

            IActionResult result = await controller.Create(999, new MessageFormModel { NewMessage = "Hello?" });

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
            Assert.That(await this.dbContext.Messages.AnyAsync(), Is.False);
        }

        [Test]
        public async Task PostMessage_Member_SavesAndRedirectsToRoom()
        {
            var controller = this.CreateMessagesController(this.testDb.GuestUserTwo);

            IActionResult result = await controller.Create(
                this.testDb.LondonChatRoom.Id, new MessageFormModel { NewMessage = "Hi all" });

            var redirect = result as RedirectToActionResult;
            Assert.That(redirect, Is.Not.Null);
            Assert.That(redirect.ActionName, Is.EqualTo("Details"));
            Assert.That(redirect.RouteValues["id"], Is.EqualTo(this.testDb.LondonChatRoom.Id));

            Message saved = await this.dbContext.Messages.SingleAsync();
            Assert.That(saved.Content, Is.EqualTo("Hi all"));
            Assert.That(saved.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
        }

        [Test]
        public async Task Details_NonMember_IsUnauthorized()
        {
            var controller = this.CreateChatRoomController(this.testDb.UserMaria);

            IActionResult result = await controller.Details(this.testDb.LondonChatRoom.Id);

            Assert.That(result, Is.InstanceOf<UnauthorizedResult>());
        }

        [Test]
        public async Task ManageMembers_NonOwner_IsUnauthorized()
        {
            // GuestUserTwo is a member, but not the owner, of the London room.
            var controller = this.CreateChatRoomController(this.testDb.GuestUserTwo);
            int roomId = this.testDb.LondonChatRoom.Id;
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            Assert.That(await controller.AddUser(roomId), Is.InstanceOf<UnauthorizedResult>());
            Assert.That(await controller.RemoveUser(roomId), Is.InstanceOf<UnauthorizedResult>());
            Assert.That(
                await controller.AddUser(this.testDb.UserMaria.Id, new UserFormModel { Id = roomId }),
                Is.InstanceOf<UnauthorizedResult>());
            Assert.That(
                await controller.RemoveUser(this.testDb.GuestUser.Id, new UserFormModel { Id = roomId }),
                Is.InstanceOf<UnauthorizedResult>());

            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
        }

        [Test]
        public async Task ManageMembers_UnknownRoom_IsNotFound()
        {
            var controller = this.CreateChatRoomController(this.testDb.GuestUser);

            Assert.That(await controller.AddUser(999), Is.InstanceOf<NotFoundResult>());
            Assert.That(await controller.RemoveUser(999), Is.InstanceOf<NotFoundResult>());
            Assert.That(
                await controller.AddUser(this.testDb.UserMaria.Id, new UserFormModel { Id = 999 }),
                Is.InstanceOf<NotFoundResult>());
        }

        [Test]
        public async Task AddThenRemoveUser_Owner_RedirectsToUpdatedRoom()
        {
            var controller = this.CreateChatRoomController(this.testDb.GuestUser);
            int roomId = this.testDb.LondonChatRoom.Id;
            string mariaId = this.testDb.UserMaria.Id;

            var added = await controller.AddUser(mariaId, new UserFormModel { Id = roomId }) as RedirectToActionResult;
            Assert.That(added?.ActionName, Is.EqualTo("Details"));
            Assert.That(await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == roomId && cu.ChatUserId == mariaId), Is.True);

            var details = await controller.Details(roomId) as ViewResult;
            var model = details?.Model as ChatRoomViewModel;
            Assert.That(model?.Members, Does.Contain(this.testDb.UserMaria.UserName));

            var removed = await controller.RemoveUser(mariaId, new UserFormModel { Id = roomId }) as RedirectToActionResult;
            Assert.That(removed?.ActionName, Is.EqualTo("Details"));
            Assert.That(await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == roomId && cu.ChatUserId == mariaId), Is.False);
        }

        [Test]
        public async Task AddUser_Duplicate_RedirectsBackWithError()
        {
            var controller = this.CreateChatRoomController(this.testDb.GuestUser);
            int roomId = this.testDb.LondonChatRoom.Id;

            var result = await controller.AddUser(this.testDb.GuestUserTwo.Id, new UserFormModel { Id = roomId })
                as RedirectToActionResult;

            Assert.That(result?.ActionName, Is.EqualTo("AddUser"));
            Assert.That(controller.TempData["Error"], Is.Not.Null);
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == roomId), Is.EqualTo(2));
        }

        [Test]
        public async Task DeleteAndEdit_NonOwner_IsUnauthorizedAndRoomUnchanged()
        {
            var controller = this.CreateChatRoomController(this.testDb.GuestUserTwo);
            int roomId = this.testDb.LondonChatRoom.Id;

            Assert.That(await controller.Delete(new ChatRoomModel { Id = roomId }), Is.InstanceOf<UnauthorizedResult>());
            Assert.That(
                await controller.Edit(roomId, new ChatRoomFormModel { Name = "Hijacked" }),
                Is.InstanceOf<UnauthorizedResult>());

            Data.ChatRoom room = await this.dbContext.ChatRooms.AsNoTracking().SingleAsync(r => r.Id == roomId);
            Assert.That(room.Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
        }
    }
}
