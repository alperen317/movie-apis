using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Movie.Domain.Users;

namespace Movie.Infrastructure.Persistence.Configurations;

public sealed class TastePreferencesConfiguration : IEntityTypeConfiguration<TastePreferences>
{
    public void Configure(EntityTypeBuilder<TastePreferences> builder)
    {
        builder.ToTable("taste_preferences");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status)
            .HasLowerCaseStringConversion()
            .HasMaxLength(20);

        builder.Property(x => x.DecisionFactor)
            .HasMaxLength(50);

        builder.Property(x => x.Moods)
            .HasColumnType("text[]");

        builder.Property(x => x.Worlds)
            .HasColumnType("text[]");

        builder.Property(x => x.Themes)
            .HasColumnType("text[]");

        builder.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<TastePreferences>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.UserId)
            .IsUnique()
            .HasDatabaseName("taste_preferences_user_id_key");
    }
}
