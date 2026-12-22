using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sumi.Core.Entities;

namespace Sumi.Infrastructure.Data.Configurations;

public sealed class WritingAttemptConfiguration : IEntityTypeConfiguration<WritingAttempt>
{
    private const int EnumLength = 16;

    public void Configure(EntityTypeBuilder<WritingAttempt> builder)
    {
        builder.ToTable("writing_attempt");
        builder.Property(a => a.Char).HasMaxLength(8);
        builder.Property(a => a.Mode).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(a => a.InputDevice).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(a => a.Strictness).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(a => a.RawStrokes).StoreAsJson();
        builder.Property(a => a.Result).StoreAsJson();
    }
}
