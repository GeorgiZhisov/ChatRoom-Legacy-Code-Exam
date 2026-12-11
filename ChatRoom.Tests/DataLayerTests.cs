using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Tests.Common;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    /// <summary>
    /// Regression tests for bugs found in the original data layer and test setup.
    /// </summary>
    [TestFixture]
    public class DataLayerTests : UnitTestsBase
    {
        private static ApplicationDbContext CreateSeededContext(string name)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(name)
                .Options;

            return new ApplicationDbContext(options, seedDb: true);
        }

        [Test]
        public async Task SeededUsers_HaveStampsAndStableIds()
        {
            // Before the fix every model build generated new random ids and stamps for
            // the seed users, so the seed data was different on every start.
            await using ApplicationDbContext first = CreateSeededContext(System.Guid.NewGuid().ToString());
            await first.Database.EnsureCreatedAsync();
            var users = await first.Users.OrderBy(u => u.UserName).ToListAsync();

            Assert.That(users.Select(u => u.UserName), Is.EqualTo(new[] { "guest", "guest2", "maria" }));
            Assert.That(users.All(u => !string.IsNullOrEmpty(u.SecurityStamp)), Is.True);
            Assert.That(users.All(u => !string.IsNullOrEmpty(u.ConcurrencyStamp)), Is.True);

            Assert.That(users.Select(u => u.Id), Is.EqualTo(new[]
            {
                "a1d5d3c4-1a3e-4d5f-9b1c-000000000001",
                "a1d5d3c4-1a3e-4d5f-9b1c-000000000002",
                "a1d5d3c4-1a3e-4d5f-9b1c-000000000003",
            }), "Seed users must have fixed ids so the seed is the same on every start.");
        }

        [Test]
        public async Task SeedData_ContainsRoomsMembersAndMessages()
        {
            await using ApplicationDbContext context = CreateSeededContext(System.Guid.NewGuid().ToString());
            await context.Database.EnsureCreatedAsync();

            Assert.That(await context.ChatRooms.CountAsync(), Is.EqualTo(2));
            Assert.That(await context.ChatRoomsUsers.CountAsync(), Is.EqualTo(4));
            Assert.That(await context.Messages.CountAsync(), Is.EqualTo(3));
        }

        [Test]
        public async Task SeededAndUnseededContexts_InSameProcess_GetTheirOwnModel()
        {
            // EF Core caches one model per context type. Before the fix the first
            // context built decided for every later one whether the seed data existed,
            // so the seedDb flag of the constructor was silently ignored.
            await using ApplicationDbContext seeded = CreateSeededContext(System.Guid.NewGuid().ToString());
            await seeded.Database.EnsureCreatedAsync();

            var unseededOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(System.Guid.NewGuid().ToString())
                .Options;
            await using ApplicationDbContext unseeded = new ApplicationDbContext(unseededOptions, seedDb: false);
            await unseeded.Database.EnsureCreatedAsync();

            Assert.That(await seeded.Users.AnyAsync(u => u.UserName == "guest"), Is.True);
            Assert.That(await unseeded.Users.AnyAsync(), Is.False);
            Assert.That(await unseeded.ChatRooms.AnyAsync(), Is.False);
        }

        [Test]
        public async Task TestDb_CreatesAnIsolatedDatabaseEachTime()
        {
            // Before the fix the database name came from DateTime.Now.Ticks and two
            // instances created close together could share one database.
            TestDb first = this.testDb;
            TestDb second = new TestDb();

            await using ApplicationDbContext firstContext = first.CreateDbContext();
            await using ApplicationDbContext secondContext = second.CreateDbContext();

            Assert.That(await firstContext.Users.CountAsync(), Is.EqualTo(3));
            Assert.That(await secondContext.Users.CountAsync(), Is.EqualTo(3));
            Assert.That(await firstContext.Users.AnyAsync(u => u.Id == second.GuestUser.Id), Is.False);
        }

        [Test]
        public async Task TestDb_UsersCanBeFoundByNormalizedName()
        {
            ChatUser user = await this.dbContext.Users
                .SingleAsync(u => u.NormalizedUserName == this.testDb.UserMaria.UserName.ToUpperInvariant());

            Assert.That(user.Id, Is.EqualTo(this.testDb.UserMaria.Id));
            Assert.That(user.SecurityStamp, Is.Not.Null.And.Not.Empty);

            var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<ChatUser>();
            Assert.That(hasher.VerifyHashedPassword(user, user.PasswordHash, user.UserName),
                Is.Not.EqualTo(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed),
                "Test users use their username as password.");
            Assert.That(user.PasswordHash, Is.Not.Null.And.Not.Empty);
        }
    }
}
