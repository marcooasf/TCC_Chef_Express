using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ChefExpress.Infrastructure.Persistence.Conversions;

/// <summary>
/// Every <see cref="DateTime"/> in the database is UTC. MariaDB's <c>datetime</c> does not store the kind, so values
/// came back as <see cref="DateTimeKind.Unspecified"/> and were serialized without "Z" (the browser then read them as
/// local time, 3 hours off). Reading marks them as UTC; writing converts local times to UTC.
/// </summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
