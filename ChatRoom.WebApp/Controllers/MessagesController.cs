using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.Message;
using ChatRoom.WebApp.Claims;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly IMessageService messageService;
        private readonly IChatService chatService;

        public MessagesController(IMessageService messageService, IChatService chatService)
        {
            this.messageService = messageService;
            this.chatService = chatService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(int chatRoomId, MessageFormModel model)
        {
            // Before: anyone could post into any room id, and a missing room crashed with a database error.
            if (!await this.chatService.ChatRoomExistsAsync(chatRoomId))
            {
                return this.NotFound();
            }

            if (!await this.chatService.IsMemberAsync(chatRoomId, this.User.Id()))
            {
                return this.Unauthorized();
            }

            if (!this.ModelState.IsValid)
            {
                ModelError error = this.ModelState.Values.SelectMany(entry => entry.Errors).FirstOrDefault();
                this.TempData["Error"] = error?.ErrorMessage;

                return this.RedirectToAction("Details", "ChatRoom", new { id = chatRoomId });
            }

            await this.messageService.SaveMessageAsync(chatRoomId, this.User.Id(), model.NewMessage);

            return this.RedirectToAction("Details", "ChatRoom", new { id = chatRoomId });
        }
    }
}
