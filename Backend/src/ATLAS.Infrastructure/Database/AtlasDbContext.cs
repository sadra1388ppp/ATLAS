using Microsoft.EntityFrameworkCore;

namespace ATLAS.Infrastructure.Database;

public sealed class AtlasDbContext(
    DbContextOptions<AtlasDbContext> options) : DbContext(options)
{
}
