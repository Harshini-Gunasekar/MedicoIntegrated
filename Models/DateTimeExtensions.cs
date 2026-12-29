using System;
using Booking.Models;

namespace Booking.Helpers
{
    public static class DateTimeExtensions
    {
        private static readonly TimeZoneInfo IndianTimeZone = GetIndianTimeZone();

        private static TimeZoneInfo GetIndianTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
            }
            catch
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
                }
                catch
                {
                    return TimeZoneInfo.CreateCustomTimeZone("IST", TimeSpan.FromHours(5.5), "India Standard Time", "India Standard Time");
                }
            }
        }

        public static DateTime ToIndianTime(this DateTime dt)
        {
            if (dt == DateTime.MinValue || dt == DateTime.MaxValue)
                return dt;

            if (dt.Kind == DateTimeKind.Utc)
            {
                return TimeZoneInfo.ConvertTimeFromUtc(dt, IndianTimeZone);
            }

            // Treat unspecified/local as UTC since API/DB returns UTC timestamps
            var utcDt = DateTime.SpecifyKind(dt, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTimeFromUtc(utcDt, IndianTimeZone);
        }

        public static DateTime? ToIndianTime(this DateTime? dt)
        {
            if (!dt.HasValue) return null;
            return dt.Value.ToIndianTime();
        }

        public static DateTime ToIndianTimeFromLocalOrUtc(this DateTime dt)
        {
            if (dt == DateTime.MinValue || dt == DateTime.MaxValue)
                return dt;

            var utcDateTime = dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime();
            return TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, IndianTimeZone);
        }

        public static bool IsApplicableToDateRange(this DoctorCurrentStatusModel status, DateTime fromDate, DateTime toDate)
        {
            var rangeStart = fromDate.Date;
            var rangeEnd = toDate.Date;
            var effectiveDate = (status.updated_at != default ? status.updated_at : status.created_at)
                .ToIndianTimeFromLocalOrUtc().Date;

            if (string.Equals(status.status, "ON_LEAVE", StringComparison.OrdinalIgnoreCase) &&
                (status.leave_from.HasValue || status.leave_to.HasValue))
            {
                var leaveStart = status.leave_from?.ToIndianTimeFromLocalOrUtc().Date ?? effectiveDate;
                var leaveEnd = status.leave_to?.ToIndianTimeFromLocalOrUtc().Date ?? effectiveDate;
                return leaveStart <= rangeEnd && leaveEnd >= rangeStart;
            }

            return effectiveDate >= rangeStart && effectiveDate <= rangeEnd;
        }

        public static TimeOnly ToIndianTime(this TimeOnly time)
        {
            return time.Add(TimeSpan.FromHours(5.5));
        }

        public static TimeOnly? ToIndianTime(this TimeOnly? time)
        {
            if (!time.HasValue) return null;
            return time.Value.ToIndianTime();
        }

        public static DateTimeOffset ToIndianTime(this DateTimeOffset dto)
        {
            if (dto == DateTimeOffset.MinValue || dto == DateTimeOffset.MaxValue)
                return dto;

            if (dto.Offset == TimeSpan.Zero)
            {
                return TimeZoneInfo.ConvertTime(dto, IndianTimeZone);
            }

            // Treat underlying clock time as UTC if API returned UTC without offset
            var utc = DateTime.SpecifyKind(dto.DateTime, DateTimeKind.Utc);
            var ist = TimeZoneInfo.ConvertTimeFromUtc(utc, IndianTimeZone);
            return new DateTimeOffset(ist, IndianTimeZone.GetUtcOffset(ist));
        }

        public static DateTimeOffset? ToIndianTime(this DateTimeOffset? dto)
        {
            if (!dto.HasValue) return null;
            return dto.Value.ToIndianTime();
        }

        public static DateTime ToUtcFromIndianTime(this DateTime dt)
        {
            if (dt == DateTime.MinValue || dt == DateTime.MaxValue)
                return dt;

            if (dt.Kind == DateTimeKind.Utc)
            {
                return dt;
            }

            try
            {
                var unspecified = DateTime.SpecifyKind(dt, DateTimeKind.Unspecified);
                return TimeZoneInfo.ConvertTimeToUtc(unspecified, IndianTimeZone);
            }
            catch
            {
                return DateTime.SpecifyKind(dt.AddHours(-5.5), DateTimeKind.Utc);
            }
        }

        public static DateTime? ToUtcFromIndianTime(this DateTime? dt)
        {
            if (!dt.HasValue) return null;
            return dt.Value.ToUtcFromIndianTime();
        }

        public static TimeOnly ToUtcFromIndianTime(this TimeOnly time)
        {
            return time.Add(TimeSpan.FromHours(-5.5));
        }

        public static TimeOnly? ToUtcFromIndianTime(this TimeOnly? time)
        {
            if (!time.HasValue) return null;
            return time.Value.ToUtcFromIndianTime();
        }
    }
}
