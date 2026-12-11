using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Tests.Common;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    public class UnitTestsBase
    {
        protected TestDb testDb;
        protected ApplicationDbContext dbContext;

        [SetUp]
        public async Task SetUpBase()
        {
            // Instantiate the testing db with a db context
            this.testDb = await TestDb.CreateAsync();
            this.dbContext = this.testDb.CreateDbContext();
        }

        [TearDown]
        public async Task TearDownBase()
        {
            await this.dbContext.DisposeAsync();
        }
    }
}
