using JobTrack.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobTrack.Data.Configurations;

public class ApplicationConfiguration : IEntityTypeConfiguration<Application>
{
    public void Configure(EntityTypeBuilder<Application> b)
    {
        b.ToTable("Applications");
        b.HasKey(a => a.Id);

        b.Property(a => a.Company).HasMaxLength(200).IsRequired();
        b.Property(a => a.Role).HasMaxLength(200).IsRequired();
        b.Property(a => a.Url).HasMaxLength(2000);
        b.Property(a => a.Notes).HasMaxLength(10_000);
        b.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);

        // Npgsql maps a uint row version to the xmin system column: no extra column needed.
        b.Property(a => a.Version).IsRowVersion();

        b.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Loading a board = one user's cards, grouped by column, in order.
        b.HasIndex(a => new { a.UserId, a.Status, a.Position });
    }
}
