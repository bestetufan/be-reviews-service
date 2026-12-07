using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ReviewService.Infrastructure.Converters;

public sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(
            value => DateTime.SpecifyKind(value, DateTimeKind.Unspecified),
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }
}
