using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Dapper.Contrib.Extensions;
using Booking.Helpers;

namespace Booking.Models
{
    public class OPRegistrationModel
    {
        [Dapper.Contrib.Extensions.Table("op_registration")]
        public class OpRegistrationModel
        {
            [ExplicitKey]
            [JsonConverter(typeof(FlexibleGuidConverter))]
            public Guid op_id { get; set; } = Guid.NewGuid();
            public string op_no { get; set; } = string.Empty;

            [JsonConverter(typeof(FlexibleNullableGuidConverter))]
            public Guid? booking_id { get; set; }
            public string? booking_no { get; set; }

            [JsonConverter(typeof(FlexibleNullableGuidConverter))]
            public Guid? slot_detail_id { get; set; }   
            public decimal custid { get; set; }
            public int dcode { get; set; }
            public int? department_code { get; set; }
            public string visit_type { get; set; } = "NEWVISIT";
            public string reg_type { get; set; } = "WALKIN";    

            [JsonConverter(typeof(FlexibleDateOnlyConverter))]
            public DateOnly visit_date { get; set; }
            public string? token_no { get; set; }   
            public int? queue_no { get; set; }
            public string? walkin_time { get; set; }
            public string visit_status { get; set; } = "WAITING";
            public string? notes { get; set; }
            public string? tenant_code { get; set; }

            [JsonConverter(typeof(FlexibleBoolConverter))]
            public bool isdeleted { get; set; } = false;

            [JsonConverter(typeof(FlexibleDateTimeConverter))]
            public DateTime created_at { get; set; } =
                DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);

            [JsonConverter(typeof(FlexibleDateTimeConverter))]
            public DateTime updated_at { get; set; } =
                DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);

            [JsonConverter(typeof(FlexibleBoolConverter))]
            public bool is_direct_walkin { get; set; } = false;

            public int? duty_dcode { get; set; }
            public int? transferred_to_dcode { get; set; }
            public string? transfer_reason { get; set; }

            [JsonConverter(typeof(FlexibleBoolConverter))]
            public bool is_dressing { get; set; } = false;

            public int? service_id { get; set; }
            public int? serviceid { get; set; }
            public int? usercode { get; set; }

            [Write(false)]
            public string? service_name { get; set; }

            [Write(false)]
            public string? patient_name { get; set; }

            [Write(false)]
            public string? custcode { get; set; }

            [Write(false)]
            public string? mobile { get; set; }

            [Write(false)]
            public string? gender { get; set; }

            [Write(false)]
            public int? ageyears { get; set; }

            [Write(false)]
            public DateTime? dateofbirth { get; set; }

            [Write(false)]
            [JsonConverter(typeof(FlexibleNullableBoolConverter))]
            public bool? isvip { get; set; }

            [Write(false)]
            [JsonConverter(typeof(FlexibleNullableBoolConverter))]
            public bool? is_vip { get; set; }

            [Write(false)]
            public string? viprole { get; set; }

            [Write(false)]
            [JsonConverter(typeof(FlexibleBoolConverter))]
            public bool refer_to_ip { get; set; } = false;

            [Write(false)]
            public string? doctor_name { get; set; }

            [Write(false)]
            public string? billed_status { get; set; }

            [Write(false)]
            [JsonConverter(typeof(FlexibleNullableBoolConverter))]
            public bool? unbilled_status { get; set; }

            [Write(false)]
            [JsonConverter(typeof(FlexibleNullableBoolConverter))]
            public bool? paid_status { get; set; }

            [Write(false)]
            public TimeOnly? slot_start_time { get; set; }

            [Write(false)]
            public TimeOnly? slot_end_time { get; set; }
        }

        public class OpServiceItemModel
        {
            public string? unbilledid { get; set; }
            public string? op_id { get; set; }
            public string? entrytype { get; set; }
            public int? tcode { get; set; }
            public string? service_name { get; set; }
            public double? rate { get; set; }
            public double? amount { get; set; }
            public double? quantity { get; set; }
            public bool billed_status { get; set; }
            public string? billid { get; set; }
            public DateTime? chargedate { get; set; }
        }

        public class OpServicesResponse
        {
            public Guid op_id { get; set; }
            public string? op_no { get; set; }
            public string? visit_status { get; set; }
            public int total_items { get; set; }
            public double total_amount { get; set; }
            public double unbilled_amount { get; set; }
            public List<OpServiceItemModel> items { get; set; } = new();
        }

        [Dapper.Contrib.Extensions.Table("patient_vitals")]
        public class PatientVitalsModel
        {
            [ExplicitKey]
            [JsonConverter(typeof(FlexibleGuidConverter))]
            public Guid vital_id { get; set; } = Guid.NewGuid();

            [JsonConverter(typeof(FlexibleNullableGuidConverter))]
            public Guid? op_id { get; set; }          
            public string? op_no { get; set; }        

            [JsonConverter(typeof(FlexibleNullableGuidConverter))]
            public Guid? ip_id { get; set; }          
            public string? ip_no { get; set; }
            public decimal custid { get; set; }
            public int dcode { get; set; }

            // ── Basic Vitals ─────────────────────────────
            public decimal? height_cm { get; set; }
            public decimal? weight_kg { get; set; }
            public decimal? bmi { get; set; }               // auto calculated
            public decimal? temperature_f { get; set; }
            public int? pulse_rate { get; set; }
            public int? respiratory_rate { get; set; }
            public int? bp_systolic { get; set; }
            public int? bp_diastolic { get; set; }
            public decimal? spo2 { get; set; }

            // ── Additional Measurements ───────────────────
            public decimal? sugar_level { get; set; }
            public int? pain_scale { get; set; }
            public decimal? waist_cm { get; set; }          
            public decimal? hip_cm { get; set; }            

            // ── Clinical Examination ──────────────────────
            public string? pedal_oedema { get; set; }       
            public string? jvp { get; set; }               
            public string? cvs { get; set; }               
            public string? rs { get; set; }                 
            public string? cns { get; set; }                
            public string? abdomen { get; set; }            

            // ── Investigations ────────────────────────────
            public string? cardiac_monitor { get; set; }    
            public string? cd_echo { get; set; }            
            public string? blood_chemistry { get; set; }    
            public string? allergy_notes { get; set; }

            // ── Special Dept ──────────────────────────────
            public decimal? hba1c { get; set; }
            public string? ecg_notes { get; set; }
            public decimal? head_circumference_cm { get; set; }

            public string? entered_by { get; set; }
            public string? tenant_code { get; set; }

            [JsonConverter(typeof(FlexibleBoolConverter))]
            public bool isdeleted { get; set; } = false;

            public int? usercode { get; set; }

            [JsonConverter(typeof(FlexibleDateTimeConverter))]
            public DateTime created_at { get; set; } =
                DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);

            [JsonConverter(typeof(FlexibleDateTimeConverter))]
            public DateTime updated_at { get; set; } =
                DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);
        }

        public class UpdateVisitStatusRequest
        {
            [JsonConverter(typeof(FlexibleGuidConverter))]
            public Guid op_id { get; set; }
            public string visit_status { get; set; } = string.Empty;
        }

        // Direct walk-in — no booking needed
        public class DirectWalkinDoctorRequest
        {
            public int dcode { get; set; }
            public int? department_code { get; set; }

            [JsonConverter(typeof(FlexibleNullableGuidConverter))]
            public Guid? slot_detail_id { get; set; }
        }

        public class DirectWalkinRequest
        {
            public decimal custid { get; set; }
            public string? patient_name { get; set; }
            public int? dcode { get; set; }           // null if patient doesn't know which doctor
            public int? duty_dcode { get; set; }      // assigned at reception if no dcode
            public int? department_code { get; set; }

            [JsonConverter(typeof(FlexibleNullableGuidConverter))]
            public Guid? slot_detail_id { get; set; }
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public List<DirectWalkinDoctorRequest>? doctors { get; set; }
            public string visit_type { get; set; } = "NEWVISIT";
            public string? notes { get; set; }
            public int? serviceid { get; set; }
            public int? service_id { get; set; }
            public string? tenant_code { get; set; }
            public string? walkin_time { get; set; }
            public int? usercode { get; set; }
        }

        public class DirectWalkinDcodesPayload
        {
            public decimal custid { get; set; }
            public List<int> dcodes { get; set; } = new();
            public int? department_code { get; set; }
            public string visit_type { get; set; } = "NEWVISIT";
            public string? notes { get; set; }
            public int? usercode { get; set; }
            public string? walkin_time { get; set; }
        }

        public class DirectWalkinDoctorsPayload
        {
            public decimal custid { get; set; }
            public List<DirectWalkinDoctorRequest> doctors { get; set; } = new();
            public string visit_type { get; set; } = "NEWVISIT";
            public int? usercode { get; set; }
            public string? walkin_time { get; set; }
        }

        // Transfer to another doctor after duty doctor consultation
        public class TransferDoctorRequest
        {
            [JsonConverter(typeof(FlexibleGuidConverter))]
            public Guid op_id { get; set; }
            public int transfer_to_dcode { get; set; }
            public string? transfer_reason { get; set; }

            [JsonConverter(typeof(FlexibleNullableGuidConverter))]
            public Guid? slot_detail_id { get; set; }
            public DateOnly? visit_date { get; set; }
            public int? usercode { get; set; }
        }

        public class DoctorBookingListModel
        {
            [JsonConverter(typeof(FlexibleGuidConverter))]
            public Guid booking_id { get; set; }
            public string? booking_no { get; set; }
            public string? op_no { get; set; }
            public decimal custid { get; set; }

            public string? patient_name { get; set; }

            public int dcode { get; set; }

            [JsonConverter(typeof(FlexibleDateOnlyConverter))]
            public DateOnly appointment_date { get; set; }

            [JsonConverter(typeof(FlexibleTimeOnlyConverter))]
            public TimeOnly slot_start_time { get; set; }

            [JsonConverter(typeof(FlexibleTimeOnlyConverter))]
            public TimeOnly slot_end_time { get; set; }

            public int token_no { get; set; }

            public string? booking_status { get; set; }
            public string? booking_type { get; set; }

            public string? notes { get; set; }

            [JsonConverter(typeof(FlexibleBoolConverter))]
            public bool refer_to_ip { get; set; } = false;

            public int? usercode { get; set; }
        }

        public class DressingRegistrationRequest
        {
            public decimal custid { get; set; }
            public string? patient_name { get; set; }
            public int dcode { get; set; }
            public int? department_code { get; set; }

            [JsonConverter(typeof(FlexibleNullableGuidConverter))]
            public Guid? slot_detail_id { get; set; }
            public string? notes { get; set; }
            public string? walkin_time { get; set; }
            public int? usercode { get; set; }
        }

        public class CancelOpRequest
        {
            [JsonConverter(typeof(FlexibleGuidConverter))]
            public Guid op_id { get; set; }
            public string? cancel_reason { get; set; }
        }

        public class CancelOpRegistrationRequest
        {
            [JsonConverter(typeof(FlexibleGuidConverter))]
            public Guid op_id { get; set; }
            public string? cancel_reason { get; set; }
        }

        public class ServiceRegistrationRequest
        {
            public decimal custid { get; set; }
            public int dcode { get; set; }
            public int service_id { get; set; }
            public int? department_code { get; set; }

            [JsonConverter(typeof(FlexibleNullableGuidConverter))]
            public Guid? slot_detail_id { get; set; }
            public string? notes { get; set; }
            public string? walkin_time { get; set; }
            public int? usercode { get; set; }
        }

        public class ComboRegistrationItemRequest
        {
            public string item_type { get; set; } = "SERVICE"; // "SERVICE" | "DRESSING"
            public int? service_id { get; set; }   
            public double? amount { get; set; }             // required when item_type = SERVICE
        }

        public class ComboRegistrationRequest
        {
            public decimal custid { get; set; }
            public string? patient_name { get; set; }
            public int dcode { get; set; }
            public int? department_code { get; set; }

            [JsonConverter(typeof(FlexibleNullableGuidConverter))]
            public Guid? slot_detail_id { get; set; }

            // What the single op_registration row itself represents
            public string primary_type { get; set; } = "CONSULTATION"; // "CONSULTATION" | "SERVICE" | "DRESSING"
            public int? primary_service_id { get; set; }               // required when primary_type = SERVICE/DRESSING

            public string? notes { get; set; }
            public int? enteredbhcode { get; set; }

            [JsonPropertyName("bhcode")]
            [Newtonsoft.Json.JsonProperty("bhcode")]
            public int? bhcode { get => enteredbhcode; set => enteredbhcode = value; }

            public int? cntcode { get; set; }

            // Everything else gets billed onto the SAME op_id, no separate token
            public List<ComboRegistrationItemRequest> additional_items { get; set; } = new();
            public string? walkin_time { get; set; }
            public int? usercode { get; set; }
        }

        // Add services (and/or dressing) to an ALREADY-REGISTERED op visit.
        // No new op_registration row, no token — purely billing line items
        // attached to the existing op_id, same as combo's "additional_items".
        public class AddServicesToOpRequest
        {
            [JsonConverter(typeof(FlexibleGuidConverter))]
            public Guid op_id { get; set; }
            public string? op_no { get; set; }              // optional cross-check against op_id
            public List<ComboRegistrationItemRequest> items { get; set; } = new();
            public int? enteredbhcode { get; set; }
            public int? cntcode { get; set; }
            public int? usercode { get; set; }               // who added it — logged in notes only
        }

        public class AddDoctorsToOpRequest
        {
            [JsonConverter(typeof(FlexibleGuidConverter))]
            public Guid op_id { get; set; }
            public List<int> dcodes { get; set; } = new();
            public string visit_type { get; set; } = "NEWVISIT";
            public string? notes { get; set; }
            public int? usercode { get; set; }
        }
    } 
}
