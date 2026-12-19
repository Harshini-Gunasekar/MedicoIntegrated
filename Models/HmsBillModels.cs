using System;
using System.Collections.Generic;

namespace Booking.Models
{
    public class HmsBillModel
    {
        public string? requestguid { get; set; }
        public string? bill_no { get; set; }
        public string? op_id { get; set; }
        public Guid? ip_id { get; set; }
        public string? sheet_id { get; set; }
        public decimal custid { get; set; }
        public string? patient_name { get; set; }
        public string? gender { get; set; }
        public string? dateofbirth { get; set; } // YYYY-MM-DD
        public string? ageyears { get; set; }
        public string? agemonths { get; set; }
        public string? agedays { get; set; }
        public string? mobileno { get; set; }
        public string? address { get; set; }
        public int? areacode { get; set; }
        public int dcode { get; set; }
        public int consultantdcode { get; set; }
        public int enteredbhcode { get; set; } = 1;
        public int cntcode { get; set; } = 2;
        public int usercode { get; set; } = 10;
        public int computercode { get; set; } = 1;
        public int ftcode { get; set; } = 1;
        public int pmcode { get; set; } = 1;
        public int ctcode { get; set; } = 2;
        public string? ricode { get; set; }
        public decimal discountper { get; set; }
        public decimal discountamount { get; set; }
        public decimal specialdiscount { get; set; }
        public decimal ourdispercentage { get; set; }
        public decimal ourdiscount { get; set; }
        public decimal paidamount { get; set; }
        public double? pmc1 { get; set; } // Paymode code 1
        public double? pmc2 { get; set; } // Paymode code 2
        public double? pmc3 { get; set; } // Paymode code 3
        public double? pmc1_amount { get; set; } // Paymode amount 1
        public double? pmc2_amount { get; set; } // Paymode amount 2
        public double? pmc3_amount { get; set; } // Paymode amount 3
        public string? collection_type { get; set; } = "CASH"; // CASH, CARD, GPAY, MULTI
        public bool iscashbill { get; set; } = true;
        public bool iscreditbill { get; set; } = false;
        public bool isinsurancepatient { get; set; } = false;
        public string? policyno { get; set; }
        public string? authorisationno { get; set; }
        public string? concessionreason { get; set; }
        public string? referral_concession_reason { get; set; }
        public string? card_refno { get; set; }
        public string reference_no { get; set; } = string.Empty;
        public string? bank_app { get; set; }
        public bool? revert_all_advance { get; set; }
        public double? revert_advance_amount { get; set; }
        public decimal? revert_pmcode { get; set; }
        public string? revert_reference_no { get; set; }
        public string? revert_reason { get; set; }
        public string? cancel_reason { get; set; }
        public List<string>? unbilled_charge_ids { get; set; } = new();

        public List<HmsBillItemModel> items { get; set; } = new();
    }

    public class HmsBillItemModel
    {
        public int sno { get; set; }
        public string charge_type { get; set; } = "INVESTIGATION";
        public string? item_name { get; set; }
        public decimal tcode { get; set; }
        public string? item_ref_id { get; set; }
        public decimal unit_rate { get; set; }
        public decimal amount { get; set; }
        public decimal qty { get; set; } = 1;
        public decimal discount { get; set; } // value
        [System.Text.Json.Serialization.JsonPropertyName("discount_per")]
        public decimal discountper { get; set; }
        public decimal gst_per { get; set; }
        public int ttid { get; set; } = 1;
        public string? requestdetailsid { get; set; }
    }

    public class UnbilledChargeSummary
    {
        public string? unbilledid { get; set; }
        public string? entrytype { get; set; }
        public string? entryid { get; set; }
        [System.Text.Json.Serialization.JsonConverter(typeof(FlexibleNullableDateTimeConverter))]
        public DateTime? chargedate { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("entered_date")]
        [Newtonsoft.Json.JsonProperty("entered_date")]
        [System.Text.Json.Serialization.JsonConverter(typeof(FlexibleNullableDateTimeConverter))]
        public DateTime? entered_date { get => chargedate; set { if (value.HasValue) chargedate = value; } }

        [System.Text.Json.Serialization.JsonPropertyName("entereddate")]
        [Newtonsoft.Json.JsonProperty("entereddate")]
        [System.Text.Json.Serialization.JsonConverter(typeof(FlexibleNullableDateTimeConverter))]
        public DateTime? entereddate { get => chargedate; set { if (value.HasValue) chargedate = value; } }

        [System.Text.Json.Serialization.JsonPropertyName("entrydate")]
        [Newtonsoft.Json.JsonProperty("entrydate")]
        [System.Text.Json.Serialization.JsonConverter(typeof(FlexibleNullableDateTimeConverter))]
        public DateTime? entrydate { get => chargedate; set { if (value.HasValue) chargedate = value; } }

        [System.Text.Json.Serialization.JsonPropertyName("created_at")]
        [Newtonsoft.Json.JsonProperty("created_at")]
        [System.Text.Json.Serialization.JsonConverter(typeof(FlexibleNullableDateTimeConverter))]
        public DateTime? created_at { get => chargedate; set { if (value.HasValue) chargedate = value; } }

        public int? tcode { get; set; }
        public double? quantity { get; set; }
        public double? rate { get; set; }
        public double? amount { get; set; }
        public string? item_name { get; set; }
        public string? particulars { get; set; }
        public decimal? custid { get; set; }
        public string? opvisitid { get; set; }
        public Guid? ip_id { get; set; }
        public int? bedcode { get; set; }
        public double? discount { get; set; }
        public double? charityamount { get; set; }
        public bool? billedstatus { get; set; }
    }

    public class AddUnbilledConsultationRequest
    {
        public string op_id { get; set; } = string.Empty;
        public decimal custid { get; set; }
        public int? tcode { get; set; }
        public double rate { get; set; }
        public double amount { get; set; }
        public double quantity { get; set; } = 1;
    }

    public class UpdateUnbilledChargeRequest
    {
        public string unbilledid { get; set; } = string.Empty;
        public double? rate { get; set; }
        public double? quantity { get; set; }
        public double? amount { get; set; }
        public double? discount { get; set; }
        public double? charityamount { get; set; }
        public string? tenant_code { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        public string? unbilled_id { get => unbilledid; set { if (!string.IsNullOrEmpty(value)) unbilledid = value; } }

        [System.Text.Json.Serialization.JsonIgnore]
        public double? qty { get => quantity; set { if (value.HasValue) quantity = value; } }

        [System.Text.Json.Serialization.JsonIgnore]
        public double? concession { get => discount; set { if (value.HasValue) discount = value; } }

        [System.Text.Json.Serialization.JsonIgnore]
        public double? charity { get => charityamount; set { if (value.HasValue) charityamount = value; } }

        [System.Text.Json.Serialization.JsonIgnore]
        public string? tenantcode { get => tenant_code; set { if (!string.IsNullOrEmpty(value)) tenant_code = value; } }

        public void SynchronizeAliases()
        {
        }
    }

    public class DiscardUnbilledChargesRequest
    {
        // Send one id or many. A single id is just a list of one.
        [System.Text.Json.Serialization.JsonPropertyName("unbilledids")]
        [Newtonsoft.Json.JsonProperty("unbilledids")]
        public List<string> unbilledids { get; set; } = new();
    }

    public class DiscardUnbilledResult
    {
        [System.Text.Json.Serialization.JsonPropertyName("requested")]
        [Newtonsoft.Json.JsonProperty("requested")]
        public int requested { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("discarded")]
        [Newtonsoft.Json.JsonProperty("discarded")]
        public int discarded { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("discarded_ids")]
        [Newtonsoft.Json.JsonProperty("discarded_ids")]
        public List<string> discarded_ids { get; set; } = new();

        [System.Text.Json.Serialization.JsonPropertyName("skipped")]
        [Newtonsoft.Json.JsonProperty("skipped")]
        public List<DiscardSkipped> skipped { get; set; } = new();
    }

    public class DiscardSkipped
    {
        [System.Text.Json.Serialization.JsonPropertyName("unbilledid")]
        [Newtonsoft.Json.JsonProperty("unbilledid")]
        public string unbilledid { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonPropertyName("reason")]
        [Newtonsoft.Json.JsonProperty("reason")]
        public string reason { get; set; } = string.Empty;
    }

    public class DiscardUnbilledResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("message")]
        [Newtonsoft.Json.JsonProperty("message")]
        public string? message { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("result")]
        [Newtonsoft.Json.JsonProperty("result")]
        public DiscardUnbilledResult? result { get; set; }
    }

    public class AutoBillOpRequest
    {
        public string op_id { get; set; } = string.Empty;   // op_registration.op_id (GUID text)
        public int? enteredbhcode { get; set; }              // branch of the cash counter
        public int? cntcode { get; set; }                    // cash counter code (must have an open shift)
        public int usercode { get; set; }
        public string? patient_name { get; set; }
    }

    public class HmsPayModeSourceRow
    {
        public string source { get; set; } = "";        // BILL | DUE | ADVANCE
        public string paymode { get; set; } = "";       // CASH | CARD | UPI | CHEQUE | BANK | MIXED
        public int receipt_count { get; set; }
        public int bill_count { get; set; }
        public double total_collected { get; set; }
    }

    public class HmsPayModeTotalRow
    {
        public string paymode { get; set; } = "";
        public double bill_amount { get; set; }
        public double due_amount { get; set; }
        public double advance_amount { get; set; }
        public double total { get; set; }
    }

    public class HmsPayModeCollectionRow
    {
        public decimal? pmcode { get; set; }
        public string? paymode_name { get; set; }
        public int receipt_count { get; set; }
        public int bill_count { get; set; }
        public double total_collected { get; set; }
        public double percentage { get; set; }          // filled in C#
    }

    public class HmsPayModeCollectionResponse
    {
        public DateTime fromdate { get; set; }
        public DateTime todate { get; set; }
        public int? bhcode { get; set; }
        public int? cntcode { get; set; }

        public double bill_total { get; set; }          // collected at billing
        public double due_total { get; set; }           // collected through due collection
        public double advance_total { get; set; }       // advance deposits
        public double grand_total { get; set; }         // bill + due + advance
        public double advance_refunded { get; set; }    // refunds paid out
        public double net_total { get; set; }           // grand_total - advance_refunded

        public List<HmsPayModeTotalRow> by_paymode { get; set; } = new();     // one row per paymode
        public List<HmsPayModeSourceRow> details { get; set; } = new();       // paymode x source

        public int total_receipts { get; set; }
        public List<HmsPayModeCollectionRow> items { get; set; } = new();
    }

    public class HmsOpPaymodeAmount
    {
        public string paymode { get; set; } = "";
        public decimal? pmcode { get; set; }
        public double amount { get; set; }
    }

    public class HmsCategoryPayModeItem : HmsOpPaymodeAmount { }

    public class HmsOpCategoryAmountRow
    {
        public string category { get; set; } = "";
        public int visit_count { get; set; }
        public int bill_count { get; set; }
        public int item_count { get; set; }
        public double gross_amount { get; set; }
        public double discount_amount { get; set; }
        public double roundoff { get; set; }
        public double discount { get; set; }
        public double gross { get; set; }
        public double net { get; set; }
        public double collected { get; set; }
        public double due { get; set; }
        public double net_amount { get; set; }
        public double collected_amount { get; set; }
        public double due_amount { get; set; }
        public double advance_adjusted { get; set; }
        public double? total_collected { get; set; }
        public double? due_collected { get; set; }
        public double? sales_return { get; set; }
        public double? cancelled_bill_total_amount { get; set; }
        public List<HmsOpPaymodeAmount> paymodes { get; set; } = new();

        public double CashAmount
        {
            get
            {
                if (paymodes != null && paymodes.Count > 0)
                {
                    return paymodes.Where(p => IsCash(p.paymode, p.pmcode)).Sum(p => p.amount);
                }
                return collected_amount;
            }
        }

        public double UpiAmount
        {
            get
            {
                if (paymodes != null && paymodes.Count > 0)
                {
                    return paymodes.Where(p => IsUpi(p.paymode, p.pmcode)).Sum(p => p.amount);
                }
                return 0;
            }
        }

        public double CardAmount
        {
            get
            {
                if (paymodes != null && paymodes.Count > 0)
                {
                    return paymodes.Where(p => IsCard(p.paymode, p.pmcode)).Sum(p => p.amount);
                }
                return 0;
            }
        }

        public double AdvanceAmount
        {
            get
            {
                if (advance_adjusted > 0) return advance_adjusted;
                if (paymodes != null && paymodes.Count > 0)
                {
                    return paymodes.Where(p => IsAdvance(p.paymode, p.pmcode)).Sum(p => p.amount);
                }
                return 0;
            }
        }

        public static bool IsCash(string? mode, decimal? pmcode)
        {
            if (string.IsNullOrWhiteSpace(mode))
            {
                return pmcode == 1;
            }
            var m = mode.Trim().ToUpperInvariant();
            if (m.Contains("GPAY") || m.Contains("UPI") || m.Contains("PAYTM") || m.Contains("PHONEPE") || m.Contains("ONLINE") || m.Contains("QR") || m.Contains("CARD") || m.Contains("ADVANCE"))
            {
                return false;
            }
            if (pmcode == 1) return true;
            return m.Contains("CASH");
        }

        public static bool IsUpi(string? mode, decimal? pmcode)
        {
            if (string.IsNullOrWhiteSpace(mode))
            {
                return pmcode == 3 || pmcode == 4;
            }
            var m = mode.Trim().ToUpperInvariant();
            return m.Contains("GPAY") || m.Contains("UPI") || m.Contains("PAYTM") || m.Contains("PHONEPE") || m.Contains("ONLINE") || m.Contains("QR") || pmcode == 3;
        }

        public static bool IsCard(string? mode, decimal? pmcode)
        {
            if (string.IsNullOrWhiteSpace(mode)) return pmcode == 2;
            var m = mode.Trim().ToUpperInvariant();
            return m.Contains("CARD") || pmcode == 2;
        }

        public static bool IsAdvance(string? mode, decimal? pmcode)
        {
            if (string.IsNullOrWhiteSpace(mode)) return pmcode == 99;
            var m = mode.Trim().ToUpperInvariant();
            return m.Contains("ADVANCE") || m.Contains("ADV") || pmcode == 99;
        }
    }

    public class HmsOpServiceAmountRow
    {
        public int? service_id { get; set; }
        public string service_name { get; set; } = "";
        public int visit_count { get; set; }
        public int item_count { get; set; }
        public string tokens { get; set; } = "";
        public double gross_amount { get; set; }
        public double discount_amount { get; set; }
        public double discount { get; set; }
        public double gross { get; set; }
        public double net { get; set; }
        public double collected { get; set; }
        public double due { get; set; }
        public double net_amount { get; set; }
        public double collected_amount { get; set; }
        public double due_amount { get; set; }
        public double advance_adjusted { get; set; }
        public List<HmsOpPaymodeAmount> paymodes { get; set; } = new();
    }

    public class HmsOpVisitCategoryRow
    {
        public string op_id { get; set; } = "";
        public string? op_no { get; set; }
        public string? token_no { get; set; }
        public DateTime? visit_date { get; set; }
        public decimal? custid { get; set; }
        public string? patient_name { get; set; }
        public string bill_nos { get; set; } = "";
        public Dictionary<string, double> net_by_category { get; set; } = new();
        public Dictionary<string, double> collected_by_category { get; set; } = new();
        public Dictionary<string, double> collected_by_paymode { get; set; } = new();
        public double gross_amount { get; set; }
        public double discount_amount { get; set; }
        public double discount { get; set; }
        public double gross { get; set; }
        public double net { get; set; }
        public double collected { get; set; }
        public double due { get; set; }
        public double net_amount { get; set; }
        public double collected_amount { get; set; }
        public double due_amount { get; set; }
        public double advance_adjusted { get; set; }
    }

    public class HmsOldDueClearedBillRow
    {
        public string receipt_guid { get; set; } = "";
        public string? receipt_no { get; set; }
        public DateTime? receipt_date { get; set; }
        public string requestguid { get; set; } = "";
        public string? bill_no { get; set; }
        public string? dept { get; set; }
        public string? op_id { get; set; }
        public string? ip_id { get; set; }
        public DateTime? bill_date { get; set; }
        public decimal? custid { get; set; }
        public string? patient_name { get; set; }
        public string? mobileno { get; set; }
        public double bill_total { get; set; }
        public double amount_cleared { get; set; }
        public string paymode { get; set; } = "";
        public decimal? pmcode { get; set; }
        public string? reference_no { get; set; }
        public string? doctor_name { get; set; }
        public string? counter_name { get; set; }
        public string? user_name { get; set; }
    }

    public class HmsOldDueClearedDateSummary
    {
        public DateTime bill_date { get; set; }
        public string bill_date_str { get; set; } = "";
        public int bill_count { get; set; }
        public double total_cleared { get; set; }
        public List<HmsOpPaymodeAmount> paymodes { get; set; } = new();
    }

    public class HmsCancelledBillSummaryRow
    {
        public string requestguid { get; set; } = "";
        public string? bill_no { get; set; }
        public DateTime? bill_date { get; set; }
        public decimal? custid { get; set; }
        public string? patient_name { get; set; }
        public string? mobileno { get; set; }
        public double total_amount { get; set; }
        public double? net_amount { get; set; }
        public double? paid_amount { get; set; }
        public double gross_amount { get; set; }
        public double discount_amount { get; set; }
        public string? doctor_name { get; set; }
        public string? cancellation_reason { get; set; }
        public string? cancel_reason { get; set; }
        public string? cancelled_by { get; set; }
        public string? user_name { get; set; }
    }

    public class HmsOpCategoryCollectionResponse
    {
        public DateTime fromdate { get; set; }
        public DateTime todate { get; set; }
        public int? bhcode { get; set; }
        public int? cntcode { get; set; }
        public int? dcode { get; set; }
        public int total_visits { get; set; }
        public double total_gross { get; set; }
        public double total_discount { get; set; }
        public double total_net { get; set; }
        public double total_collected { get; set; }
        public double total_due { get; set; }
        public double total_ip_cost { get; set; }
        public double total_pharmacy_cost { get; set; }

        // ── IP Summary ────────────────────────────────────────────────
        public double total_ip_amount { get; set; }
        public double total_bill_amount { get; set; }
        public int ip_bill_count { get; set; }
        public double ip_advance_used { get; set; }
        public double ip_total_collected { get; set; }
        public double ip_advance_collected { get; set; }
        public double ip_cash_collected { get; set; }
        public double ip_upi_collected { get; set; }
        public double ip_other_collected { get; set; }
        public double ip_advance_refunded { get; set; }
        public double total_amount_refunded { get; set; }
        public List<HmsOpPaymodeAmount> ip_paymodes { get; set; } = new();

        // ── Advance summary ───────────────────────────────────────────
        public double advance_collected { get; set; }
        public double total_advance_collected { get; set; }
        public double advance_used { get; set; }
        public double total_advance_used { get; set; }
        public double advance_refunded { get; set; }
        public double total_advance_refunded { get; set; }
        public double total_advance_adjusted { get; set; }
        public List<HmsOpPaymodeAmount> advance_collected_by_paymode { get; set; } = new();

        // ── Old due cleared today ─────────────────────────────────────
        public double total_due_cleared { get; set; }
        public double due_cleared_today { get; set; }
        public List<HmsOpPaymodeAmount> due_cleared_by_paymode { get; set; } = new();
        public List<HmsOldDueClearedDateSummary> due_cleared_by_bill_date { get; set; } = new();
        public List<HmsOldDueClearedBillRow> due_cleared_bills { get; set; } = new();

        // ── Cancelled bills ───────────────────────────────────────────
        public int cancelled_bill_count { get; set; }
        public double cancelled_bill_total_amount { get; set; }
        public List<HmsCancelledBillSummaryRow> cancelled_bills { get; set; } = new();

        // ── Net Counter Cash Closing ──────────────────────────────────
        public double net_counter_collection { get; set; }

        public List<HmsOpPaymodeAmount> paymode_totals { get; set; } = new();
        public List<HmsOpCategoryAmountRow> categories { get; set; } = new();
        public List<HmsOpServiceAmountRow> services { get; set; } = new();
        public List<HmsOpVisitCategoryRow> visits { get; set; } = new();
    }

    public class HmsFastCollectionSummaryResponse
    {
        public DateTime fromdate { get; set; }
        public DateTime todate { get; set; }
        public HmsFastCollectionTotals totals { get; set; } = new();
        public List<HmsFastCollectionDepartmentSummary> department_summary { get; set; } = new();
        public List<HmsFastCollectionPaymode> paymode_wise { get; set; } = new();
        public List<HmsOpPaymodeAmount> advance_deposited_paymodes { get; set; } = new();
        public double? doctor_cash_advice_amount { get; set; }
        public HmsFastCollectionDoctorCashAdvice? doctor_cash_advice { get; set; }
    }

    public class HmsFastCollectionDoctorCashAdvice
    {
        public double? total_amount { get; set; }
        public double? cash_amount { get; set; }
        public double? card_amount { get; set; }
        public double? upi_amount { get; set; }
        public int? count { get; set; }
    }

    public class HmsFastCollectionTotals
    {
        public double gross_amount { get; set; }
        public double discount_amount { get; set; }
        public double net_amount { get; set; }
        public double bill_collected { get; set; }
        public double due_collected { get; set; }
        public double total_collected { get; set; }
        public double due_amount { get; set; }
        public double advance_used { get; set; }
        public double advance_deposited { get; set; }
        public double advance_refunded { get; set; }
        public double sales_return { get; set; }
        public double? cancelled_bill_total_amount { get; set; }
    }

    public class HmsFastCollectionDepartmentSummary
    {
        public string dept { get; set; } = "";
        public int visit_count { get; set; }
        public int bill_count { get; set; }
        public double gross_amount { get; set; }
        public double discount_amount { get; set; }
        public double roundoff { get; set; }
        public double net_amount { get; set; }
        public double collected_amount { get; set; }
        public double? due_collected { get; set; }
        public double? total_collected { get; set; }
        public double advance_used { get; set; }
        public double advance_deposited { get; set; }
        public double advance_refunded { get; set; }
        public double? sales_return { get; set; }
        public double due_amount { get; set; }
        public double? cancelled_bill_total_amount { get; set; }
    }

    public class HmsFastCollectionPaymode
    {
        public string dept { get; set; } = "";
        public string source { get; set; } = "";
        public string paymode { get; set; } = "";
        public double amount { get; set; }
    }

    // internal row used by the query
    public class HmsOpCategoryLine
    {
        public string op_id { get; set; } = "";
        public string? op_no { get; set; }
        public string? token_no { get; set; }
        public DateTime? visit_date { get; set; }
        public string? patient_name { get; set; }
        public decimal? custid { get; set; }
        public string requestguid { get; set; } = "";
        public string? bill_no { get; set; }
        public string? item_name { get; set; }
        public int? service_id { get; set; }
        public string? service_name { get; set; }
        public string category { get; set; } = "";
        public double gross { get; set; }
        public double discount { get; set; }
        public double net { get; set; }
        public double paid { get; set; }
        public double advance_adjusted { get; set; }
        public double ratio { get; set; }
    }

    public class HmsOpBillPayRow
    {
        public string requestguid { get; set; } = "";
        public string paymode { get; set; } = "";
        public decimal? pmcode { get; set; }
        public double amount { get; set; }
    }
}

