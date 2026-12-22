using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sumi.Core.Entities;

namespace Sumi.Infrastructure.Data.Configurations;

public sealed class WritingAttemptConfiguration : IEntityTypeConfiguration<WritingAttempt>
{
    private const int EnumLength = 16;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public void Configure(EntityTypeBuilder<WritingAttempt> builder)
    {
        builder.ToTable("writing_attempt");
        builder.Property(a => a.Char).HasMaxLength(8);
        builder.Property(a => a.Mode).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(a => a.InputDevice).HasConversion<string>().HasMaxLength(EnumLength);
        builder.Property(a => a.Strictness).HasConversion<string>().HasMaxLength(EnumLength);
        StoreAsJson(builder.Property(a => a.RawStrokes));
        StoreAsJson(builder.Property(a => a.Result));
    }

    private static void StoreAsJson<T>(PropertyBuilder<T> property) where T : class =>
        property.HasColumnType("jsonb").HasConversion(
            value => JsonSerializer.Serialize(value, Json),
            json => JsonSerializer.Deserialize<T>(json, Json)!,
            // Attempts are written once and never changed, so comparing references is enough.
            new ValueComparer<T>((a, b) => ReferenceEquals(a, b), value => value.GetHashCode(), value => value));
}
