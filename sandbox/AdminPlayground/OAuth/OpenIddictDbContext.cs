using Microsoft.EntityFrameworkCore;

namespace AdminPlayground.OAuth;

internal sealed class OpenIddictDbContext(DbContextOptions<OpenIddictDbContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.UseOpenIddict();
    }
}
