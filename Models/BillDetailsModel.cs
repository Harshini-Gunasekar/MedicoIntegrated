using System;
using System.Collections.Generic;

namespace Booking.Models
{
    public class ActiveAdmissionListItem
    {
        public Guid ip_id { get; set; }
        public string? ip_no { get; set; }
        public decimal custid { get; set; }
        public string? custcode { get; set; }
        public string? patient_name { get; set; }
        public string? mobile { get; set; }
        public string? gender { get; set; }
        public int? ageyears { get; set; }
        public bool? isvip { get; set; }
        public int dcode { get; set; }
        public string? doctor_name { get; set; }
        public string? admission_type { get; set; }
        public string? admission_reason { get; set; }
        public DateTime admitdate { get; set; }
        public DateTime? expected_dischargedate { get; set; }
        public string? ip_status { get; set; }
        public int? bedcode { get; set; }
        public string? bedname { get; set; }
        public string? roomtype_name { get; set; }
        public string? ward_name { get; set; }
        public string? floor_name { get; set; }
        public bool isinsurancepatient { get; set; }
        public string? insurance_status { get; set; }
        public double unbilled_amount { get; set; }
        public double advance_balance { get; set; }
    }

    public class ActiveAdmissionListResult
    {
        public List<ActiveAdmissionListItem> data { get; set; } = new();
        public int totalCount { get; set; }
    }

    public class DischargedAdmissionListItem
    {
        public Guid ip_id { get; set; }
        public string? ip_no { get; set; }
        public decimal custid { get; set; }
        public string? custcode { get; set; }
        public string? patient_name { get; set; }
        public string? mobile { get; set; }
        public string? gender { get; set; }
        public int dcode { get; set; }
        public string? doctor_name { get; set; }
        public DateTime admitdate { get; set; }
        public DateTime? dischargedate { get; set; }
        public string? discharge_type { get; set; }
        public int? bedcode { get; set; }
        public string? bedname { get; set; }
        public string? roomtype_name { get; set; }
        public string? ward_name { get; set; }
        public int bill_count { get; set; }
        public double bill_amount { get; set; }
        public double paid_amount { get; set; }
        public double due_amount { get; set; }
        public double unbilled_amount { get; set; }
        public double advance_deposited { get; set; }
        public double advance_used { get; set; }
        public double advance_refunded { get; set; }
        public double advance_balance { get; set; }
    }

    public class DischargedAdmissionListResult
    {
        public List<DischargedAdmissionListItem> data { get; set; } = new();
        public int totalCount { get; set; }
    }
}
