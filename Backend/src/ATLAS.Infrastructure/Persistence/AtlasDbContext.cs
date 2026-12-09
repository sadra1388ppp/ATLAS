using Microsoft.EntityFrameworkCore;

namespace ATLAS.Infrastructure.Persistence;

public sealed class AtlasDbContext(
    DbContextOptions<AtlasDbContext> options) : DbContext(options)
{
}