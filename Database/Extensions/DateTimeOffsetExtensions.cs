using System.Globalization;

namespace System;

internal static class DateTimeOffsetExtensions
{
    extension(DateTimeOffset? dateTimeOffset)
    {
        internal string GdsReadable()
        {
            return dateTimeOffset.GdsReadable(showYear: true);
        }

        internal string GdsReadable(bool showYear)
        {
            if (dateTimeOffset is null)
            {
                return string.Empty;
            }

            return GdsReadable(dateTimeOffset.Value, showYear);
        }
    }

    extension(DateTimeOffset dateTimeOffset)
    {
        internal string GdsReadable()
        {
            return dateTimeOffset.GdsReadable(showYear: true);
        }

        internal string GdsReadable(bool showYear)
        {
            if (showYear)
            {
                return dateTimeOffset.ToString("d MMMM yyyy", CultureInfo.CurrentCulture);
            }

            return dateTimeOffset.ToString("d MMMM", CultureInfo.CurrentCulture);
        }
    }
}