using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace ChatRoom.Data
{
    /// <summary>
    /// Keeps the seeded and the unseeded model apart in EF Core's model cache.
    /// </summary>
    public class SeedAwareModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime)
            => context is ApplicationDbContext appContext
                ? (context.GetType(), appContext.SeedDb, designTime)
                : (object)(context.GetType(), designTime);
    }
}
