using System;
using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ChatRoom.Tests.Common
{
    public class TestDb
    {
        private readonly string uniqueDbName;

        private TestDb()
        {
            // A GUID instead of DateTime.Now.Ticks: the system clock can return the same
            // value for two tests in a row, which made them share one in-memory database.
            this.uniqueDbName = $"ChatRoom-TestDb-{Guid.NewGuid()}";
        }

        public ChatUser GuestUser { get; private set; } = null!;

        public ChatUser GuestUserTwo { get; private set; } = null!;

        public ChatUser UserMaria { get; private set; } = null!;

        public Data.ChatRoom LondonChatRoom { get; private set; } = null!;

        public Data.ChatRoom UniChatRoom { get; private set; } = null!;

        public static async Task<TestDb> CreateAsync()
        {
            TestDb testDb = new TestDb();
            await testDb.SeedDatabaseAsync();
            return testDb;
        }

        public ApplicationDbContext CreateDbContext()
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

            optionsBuilder.UseInMemoryDatabase(this.uniqueDbName);

            return new ApplicationDbContext(optionsBuilder.Options, false);
        }

        private async Task SeedDatabaseAsync()
        {
            await using ApplicationDbContext dbContext = this.CreateDbContext();
            using UserStore<ChatUser> userStore = new UserStore<ChatUser>(dbContext);
            using UserManager<ChatUser> userManager = new UserManager<ChatUser>(
                userStore,
                Options.Create(new IdentityOptions()),
                new PasswordHasher<ChatUser>(),
                Array.Empty<IUserValidator<ChatUser>>(),
                Array.Empty<IPasswordValidator<ChatUser>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                null!,
                NullLogger<UserManager<ChatUser>>.Instance);

            string suffix = Guid.NewGuid().ToString("N").Substring(0, 8);

            this.GuestUser = await CreateUserAsync(userManager, $"guest{suffix}", "guest@mail.com");
            this.GuestUserTwo = await CreateUserAsync(userManager, $"guestTwo{suffix}", "guestTwo@mail.com");
            this.UserMaria = await CreateUserAsync(userManager, $"Maria{suffix}", "maria@mail.com");

            // GuestUser has LondonChatRoom
            this.LondonChatRoom = new Data.ChatRoom
            {
                Id = 1,
                Name = "Our Journey to London",
                OwnerId = this.GuestUser.Id,
            };
            dbContext.Add(this.LondonChatRoom);

            // GuestUserTwo has UniChatRoom
            this.UniChatRoom = new Data.ChatRoom
            {
                Id = 2,
                Name = "Informatics University Group",
                OwnerId = this.GuestUserTwo.Id,
            };
            dbContext.Add(this.UniChatRoom);

            dbContext.AddRange(new ChatRoomUser
            {
                ChatRoomId = this.LondonChatRoom.Id,
                ChatUserId = this.GuestUser.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.LondonChatRoom.Id,
                ChatUserId = this.GuestUserTwo.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.UniChatRoom.Id,
                ChatUserId = this.GuestUser.Id,
            },
            new ChatRoomUser
            {
                ChatRoomId = this.UniChatRoom.Id,
                ChatUserId = this.GuestUserTwo.Id,
            });

            await dbContext.SaveChangesAsync();
        }

        private static async Task<ChatUser> CreateUserAsync(
            UserManager<ChatUser> userManager, string userName, string email)
        {
            ChatUser user = new ChatUser
            {
                UserName = userName,
                Email = email,
            };

            IdentityResult result = await userManager.CreateAsync(user, userName);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not create test user: " +
                    string.Join("; ", result.Errors.Select(e => e.Description)));
            }

            return user;
        }
    }
}
