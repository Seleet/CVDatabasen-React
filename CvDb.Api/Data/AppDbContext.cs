using CvDb.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace CvDb.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<CandidateCv> CandidateCvs => Set<CandidateCv>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CandidateCv>()
            .HasIndex(x => x.Email);
    }
}
