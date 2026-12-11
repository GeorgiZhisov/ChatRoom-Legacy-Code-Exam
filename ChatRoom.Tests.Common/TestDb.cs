using System;

using ChatRoom.Data;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Tests.Common
{
    public class TestDb
    {
        private readonly string uniqueDbName;

        public TestDb()
        {
            // A GUID instead of DateTime.Now.Ticks: the clock can return the same value
            // for two tests in a row, which made them share one in-memory database.
            this.uniqueDbName = $"ChatRoom-TestDb-{Guid.NewGuid()}";
            this.SeedDatabase();
        }

        public ChatUser GuestUser { get; private set; } = null!;

        public ChatUser GuestUserTwo { get; private set; } = null!;

        public ChatUser UserMaria { get; private set; } = null!;

        public Data.ChatRoom LondonChatRoom { get; private set; } = null!;

        public Data.ChatRoom UniChatRoom { get; private set; } = null!;

        public ApplicationDbContext CreateDbContext()
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

            optionsBuilder.UseInMemoryDatabase(this.uniqueDbName);

            return new ApplicationDbContext(optionsBuilder.Options, false);
        }

        private void SeedDatabase()
        {
            // The users are created directly instead of through UserManager.CreateAsync(...).Wait(),
            // so the constructor never blocks on an asynchronous call.
            using ApplicationDbContext dbContext = this.CreateDbContext();
            string suffix = Guid.NewGuid().ToString("N").Substring(0, 6);

            // Create GuestUser
            this.GuestUser = CreateUser($"guest{suffix}", "guest@mail.com");

            // Create GuestUserTwo
            this.GuestUserTwo = CreateUser($"guestTwo{suffix}", "guestTwo@mail.com");

            // Create UserMaria
            this.UserMaria = CreateUser($"Maria{suffix}", "maria@mail.com");

            dbContext.Users.AddRange(this.GuestUser, this.GuestUserTwo, this.UserMaria);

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

            dbContext.SaveChanges();
        }

        private static ChatUser CreateUser(string userName, string email)
        {
            PasswordHasher<ChatUser> hasher = new PasswordHasher<ChatUser>();
            UpperInvariantLookupNormalizer normalizer = new UpperInvariantLookupNormalizer();

            ChatUser user = new ChatUser
            {
                UserName = userName,
                NormalizedUserName = normalizer.NormalizeName(userName),
                Email = email,
                NormalizedEmail = normalizer.NormalizeEmail(email),
            };

            // The password is the username, as in the application's seed data.
            user.PasswordHash = hasher.HashPassword(user, userName);

            return user;
        }
    }
}
