namespace Booking.Models;

public sealed class PharmacySummaryDetailRow
{
    public DateTime? Date { get; set; }
    public string? Reference { get; set; }
    public string? Patient { get; set; }
    public string? PaymentOrStatus { get; set; }
    public decimal Amount { get; set; }
}
