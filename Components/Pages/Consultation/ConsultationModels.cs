using System;
using System.Collections.Generic;

namespace Booking.Components.Pages.Consultation
{
    public class ConsultationPatientItem
    {
        public string UniqueKey => VisitType == "IP" ? $"IP:{IpId}" : $"OP:{OpId}";
        public string VisitType { get; set; } = "OP"; // "OP" or "IP"
        public Guid? OpId { get; set; }
        public Guid? IpId { get; set; }
        public decimal CustId { get; set; }
        public int DCode { get; set; }

        public string PatientId { get; set; } = string.Empty; // UHID / custcode / op_no / ip_no
        public string VisitNo { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string Age { get; set; } = "-";
        public string Gender { get; set; } = "-";
        public string Mobile { get; set; } = string.Empty;
        public string? PhotoUrl { get; set; }

        public DateTime VisitDate { get; set; } = DateTime.Now;
        public DateTime? RegDate { get; set; }
        public DateTime? LastVisit { get; set; }
        public string VisitStatus { get; set; } = "WAITING";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsVisited =>
            VisitStatus.Equals("CONSULTED", StringComparison.OrdinalIgnoreCase) ||
            VisitStatus.Equals("COMPLETED", StringComparison.OrdinalIgnoreCase) ||
            VisitStatus.Equals("FINALIZED", StringComparison.OrdinalIgnoreCase) ||
            VisitStatus.Equals("DISCHARGED", StringComparison.OrdinalIgnoreCase);

        public string MaskedMobile
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Mobile)) return "-";
                if (Mobile.Length <= 5) return Mobile;
                return Mobile.Substring(0, 5) + new string('*', Math.Min(5, Mobile.Length - 5));
            }
        }

        public string GenderShort
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Gender)) return "-";
                var g = Gender.Trim().ToUpperInvariant();
                if (g.StartsWith("F")) return "F";
                if (g.StartsWith("M")) return "M";
                return g;
            }
        }
    }

    public class ConsultationSymptomChip
    {
        public string Name { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
    }
}
