using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sumi.Core.Entities;

namespace Sumi.Infrastructure.Data.Configurations;

public sealed class StrokeSampleConfiguration : IEntityTypeConfiguration<StrokeSample>
{
    private const int EnumLength = 32;

    public void Configure(EntityTypeBuilder<StrokeSample> builder)
    {
        builder.ToTable("stroke_sample");
        builder.HasIndex(s => s.Writer);
        builder.Property(s => s.Writer).HasMaxLength(12);
        builder.Property(s => s.Char).HasMaxLength(8);
        builder.Property(s => s.Expected).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(s => s.InputDevice).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(s => s.RawStrokes).StoreAsJson();
    }
}
