using Dapper.Contrib.Extensions;

namespace medico_backend.Model
{
    public class IPRegistrationModel
    {
        [Table("ip_registration")]
        public class IpRegistrationModel
        {
            [ExplicitKey]
            public Guid ip_id { get; set; } = Guid.NewGuid();

            public string ip_no { get; set; } = string.Empty;

            public decimal custid { get; set; }
            public Guid? booking_id { get; set; }
            public Guid? op_id { get; set; }

            public int dcode { get; set; }
            public int? referring_dcode { get; set; }
            public int? department_code { get; set; }

            public string admission_type { get; set; } = "PLANNED";
            public string? admission_reason { get; set; }
            public DateTime admitdate { get; set; }
            public DateTime? expected_dischargedate { get; set; }
            public DateTime? dischargedate { get; set; }
            public string? discharge_summary { get; set; }
            public string? discharge_type { get; set; }

            public int? branchcode { get; set; }
            public int? blockcode { get; set; }
            public int? flrcode { get; set; }
            public int? wrdcode { get; set; }
            public int? rmtcode { get; set; }
            public int? bedcode { get; set; }

            public string ip_status { get; set; } = "ADMITTED";
            public string? patient_status { get; set; }

            public bool isinsurancepatient { get; set; } = false;
            public bool isreimbursementpatient { get; set; } = false;
            public string? insurance_company { get; set; }
            public string? policyno { get; set; }
            public string? authorizationno { get; set; }
            public string? tpa_name { get; set; }
            public double? insurance_approved_amount { get; set; }
            public string? insurance_status { get; set; }

            public string? guardian_name { get; set; }
            public string? guardian_relation { get; set; }
            public string? guardian_contact { get; set; }
            public int? billing_rmtcode { get; set; }
            public string? billing_type { get; set; }
            public string? id_proof_name { get; set; }
            public string? id_proof_id { get; set; }
            public string? identification_mark { get; set; }
            public string? notes { get; set; }

            public string? tenant_code { get; set; }
            public bool isdeleted { get; set; } = false;
            public int? usercode { get; set; } = 1;
            public int? computercode { get; set; } = 1;
            public DateTime created_at { get; set; } =
                DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);
            public DateTime updated_at { get; set; } =
                DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);

            [Write(false)]
            public string? patient_name { get; set; }

            [Write(false)]
            public string? custcode { get; set; }

            [Write(false)]
            public string? name { get; set; }

            [Write(false)]
            public string? custname { get; set; }

            [Write(false)]
            public string? cust_name { get; set; }

            [Write(false)]
            public string? patientname { get; set; }

            [Write(false)]
            public string? mobile { get; set; }

            [Write(false)]
            public string? gender { get; set; }

            [Write(false)]
            public int? ageyears { get; set; }

            [Write(false)]
            public DateTime? dateofbirth { get; set; }

            [Write(false)]
            public bool? isvip { get; set; }

            [Write(false)]
            public bool? is_vip { get; set; }

            [Write(false)]
            public string? viprole { get; set; }

            public string GetPatientName()
            {
                if (!string.IsNullOrWhiteSpace(patient_name)) return patient_name;
                if (!string.IsNullOrWhiteSpace(name)) return name;
                if (!string.IsNullOrWhiteSpace(custname)) return custname;
                if (!string.IsNullOrWhiteSpace(cust_name)) return cust_name;
                if (!string.IsNullOrWhiteSpace(patientname)) return patientname;
                return string.Empty;
            }
        }

        // ─── Request DTOs ──────────────────────────────
        public class CreateIpRegistrationRequest
        {
            public decimal custid { get; set; }
            public Guid? booking_id { get; set; }
            public Guid? op_id { get; set; }
            public int dcode { get; set; }
            public int? referring_dcode { get; set; }
            public int? department_code { get; set; }
            public string admission_type { get; set; } = "PLANNED";
            public string? admission_reason { get; set; }
            public DateTime? admitdate { get; set; } = DateTime.Today;
            public DateTime? expected_dischargedate { get; set; }

            public int? branchcode { get; set; }
            public int? blockcode { get; set; }
            public int? flrcode { get; set; }
            public int? wrdcode { get; set; }
            public int? rmtcode { get; set; }
            public int bedcode { get; set; }        // required — must allocate a bed on admission
            public int? usercode { get; set; }

            public bool isinsurancepatient { get; set; } = false;
            public bool isreimbursementpatient { get; set; } = false;
            public string? insurance_company { get; set; }
            public string? policyno { get; set; }
            public string? authorizationno { get; set; }
            public string? tpa_name { get; set; }
            public double? insurance_approved_amount { get; set; }
            public string? insurance_status { get; set; } = "PENDING";

            public string? guardian_name { get; set; }
            public string? guardian_relation { get; set; }
            public string? guardian_contact { get; set; }
            public string? id_proof_name { get; set; }
            public string? id_proof_id { get; set; }
            public string? identification_mark { get; set; }
            public int? billing_rmtcode { get; set; }   // rate to charge (AC / Non-AC room type)
            public string? billing_type { get; set; }   // "AC" / "NON_AC" — for display only

            public string? notes { get; set; }
            public string? patient_status { get; set; } = "Normal";
        }

        public class DischargeRequest
        {
            public Guid ip_id { get; set; }
            public DateTime? dischargedate { get; set; }
            public string discharge_type { get; set; } = "NORMAL";
            public string? discharge_summary { get; set; }
        }

        // ─── UPDATE — IP/admission details ONLY. No bed/room fields.
        //     Room/bed changes must go through BedTransferController → /insert.
        public class UpdateIpRegistrationRequest
        {
            public Guid ip_id { get; set; }
            public decimal custid { get; set; }
            public Guid? booking_id { get; set; }
            public Guid? op_id { get; set; }
            public int dcode { get; set; }
            public int? referring_dcode { get; set; }
            public int? department_code { get; set; }
            public string admission_type { get; set; } = "PLANNED";
            public string? admission_reason { get; set; }
            public DateTime? admitdate { get; set; }
            public DateTime? expected_dischargedate { get; set; }

            public bool isinsurancepatient { get; set; } = false;
            public bool isreimbursementpatient { get; set; } = false;
            public string? insurance_company { get; set; }
            public string? policyno { get; set; }
            public string? authorizationno { get; set; }
            public string? tpa_name { get; set; }
            public double? insurance_approved_amount { get; set; }
            public string? insurance_status { get; set; }

            public string? guardian_name { get; set; }
            public string? guardian_relation { get; set; }
            public string? guardian_contact { get; set; }
            public int? billing_rmtcode { get; set; }
            public string? billing_type { get; set; }
            public string? id_proof_name { get; set; }
            public string? id_proof_id { get; set; }
            public string? identification_mark { get; set; }
            public string? notes { get; set; }
            public string? patient_status { get; set; }
            public int? usercode { get; set; }
        }

        public class CancelAdmissionRequest
        {
            public Guid ip_id { get; set; }
            public string? reason { get; set; }
        }

        // ─── Admitted patients list (with money summary) ───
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

        // ─── Discharged patients list (final money summary) ───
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

        public class IpRegistrationSummaryResponse
        {
            public string? summary_year { get; set; }
            public string? summary_period { get; set; }
            public string? from_date { get; set; }
            public string? to_date { get; set; }
            public string? ip_status { get; set; }
            public int? dcode { get; set; }
            public IpRegistrationSummaryTotals? totals { get; set; }
            public List<IpRegistrationPeriodSummary>? period_summary { get; set; }
        }

        public class IpRegistrationSummaryTotals
        {
            public int total_admissions { get; set; }
            public int admitted_count { get; set; }
            public int discharged_count { get; set; }
            public int cancelled_count { get; set; }
            public int insurance_count { get; set; }
            public int planned_count { get; set; }
            public int emergency_count { get; set; }
        }

        public class IpRegistrationPeriodSummary
        {
            public DateTime? period_start { get; set; }
            public string? period_label { get; set; }
            public int total_count { get; set; }
            public int admitted_count { get; set; }
            public int discharged_count { get; set; }
            public int cancelled_count { get; set; }
            public int insurance_count { get; set; }
            public int planned_count { get; set; }
            public int emergency_count { get; set; }
        }
    }
}