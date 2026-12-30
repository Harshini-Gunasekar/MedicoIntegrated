using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Booking.Models
{
    public class HmsEstimateMaster
    {
        public long estimateid { get; set; }
        public int estimatesno { get; set; }
        public int finyear { get; set; }
        public string? estimatesnoprint { get; set; }
        public DateTime estimatedate { get; set; }
        public DateTime? validupto { get; set; }
        public string status { get; set; } = "ACTIVE";
        public decimal? custid { get; set; }
        public Guid? ip_id { get; set; }
        public string? name { get; set; }
        public string? gender { get; set; }
        public string? ageyears { get; set; }
        public string? mobileno { get; set; }
        public int? dcode { get; set; }
        public double requestamount { get; set; }
        public double discountper { get; set; }
        public double discountamount { get; set; }
        public double specialdiscount { get; set; }
        public double ourdispercentage { get; set; }
        public double ourdiscount { get; set; }
        public string? referral_concession_reason { get; set; }
        public double totalamount { get; set; }
        public string? remarks { get; set; }
        public string? cancel_reason { get; set; }
        public string? requestguid { get; set; }
        public int? enteredbhcode { get; set; }
        public int? usercode { get; set; }
        public int? computercode { get; set; }
        public DateTime entereddate { get; set; }
        public DateTime ibsdate { get; set; }
        public bool deleted { get; set; }
        public string? tenant_code { get; set; }

        public List<HmsEstimateDetail> items { get; set; } = new();
        public double available_advance { get; set; }
        public double balance_payable { get; set; }
        public bool is_expired { get; set; }
    }

    public class HmsEstimateDetail
    {
        public long estimatedetailid { get; set; }
        public long estimateid { get; set; }
        public int testsno { get; set; }
        public decimal? tcode { get; set; }
        public string? item_ref_id { get; set; }
        public string? chargetype { get; set; }
        public string? item_name { get; set; }
        public double qty { get; set; }
        public double? testrate { get; set; }
        public double? testamount { get; set; }
        public double? discount { get; set; }
        public double? discountper { get; set; }
        public double? newamount { get; set; }
        public double? gstper { get; set; }
        public double? gstamount { get; set; }
        public int? ttid { get; set; }
        public int? usercode { get; set; }
        public int? computercode { get; set; }
        public DateTime entereddate { get; set; }
        public DateTime ibsdate { get; set; }
        public bool deleted { get; set; }
        public string? tenant_code { get; set; }
    }

    public class HmsEstimateLineItemDto
    {
        public int sno { get; set; }
        public string charge_type { get; set; } = "SERVICE";
        public string? item_name { get; set; }
        public decimal? tcode { get; set; }
        public string? item_ref_id { get; set; }
        public decimal unit_rate { get; set; }
        public decimal qty { get; set; } = 1;
        public decimal amount { get; set; }
        public decimal discount { get; set; }
        [JsonPropertyName("discount_per")]
        public decimal discountper { get; set; }
        public decimal gst_per { get; set; }
        public int? ttid { get; set; }
        public string? requestdetailsid { get; set; }
    }

    public class SaveHmsEstimateRequest
    {
        public long? estimateid { get; set; }
        public decimal? custid { get; set; }
        public Guid? ip_id { get; set; }
        public string? patient_name { get; set; }
        public string? gender { get; set; }
        public string? ageyears { get; set; }
        public string? mobileno { get; set; }
        public int? dcode { get; set; }
        public int validdays { get; set; } = 15;
        public double? discountper { get; set; }
        public double? discountamount { get; set; }
        public double? specialdiscount { get; set; }
        public double? ourdispercentage { get; set; }
        public double? ourdiscount { get; set; }
        public string? referral_concession_reason { get; set; }
        public string? remarks { get; set; }
        public int? enteredbhcode { get; set; }
        public int? usercode { get; set; }
        public int? computercode { get; set; }
        public List<HmsEstimateLineItemDto> items { get; set; } = new();
    }

    public class HmsEstimateFilterRequest
    {
        public Guid? ip_id { get; set; }
        public decimal? custid { get; set; }
        public string? status { get; set; }
        public string? search { get; set; }
        public DateTime? fromdate { get; set; }
        public DateTime? todate { get; set; }
        public int page { get; set; } = 1;
        public int pagesize { get; set; } = 20;
    }

    public class CancelHmsEstimateRequest
    {
        public long estimateid { get; set; }
        public string? reason { get; set; }
        public int? usercode { get; set; }
    }

    public class ConvertHmsEstimateRequest
    {
        public long estimateid { get; set; }
        public string? requestguid { get; set; }
        public int? enteredbhcode { get; set; }
        public int? cntcode { get; set; }
        public int? usercode { get; set; }
        public double? paidamount { get; set; }
        public string? collection_type { get; set; }
        public bool? iscashbill { get; set; }
        public bool? iscreditbill { get; set; }
    }

    public class HmsEstimateListResponse
    {
        public int total { get; set; }
        public int page { get; set; }
        public int pagesize { get; set; }
        public List<HmsEstimateMaster> data { get; set; } = new();
    }

    public class HmsEstimateLogItem
    {
        public long? logid { get; set; }
        public long? estimateid { get; set; }
        public string? action { get; set; }
        public string? details { get; set; }
        public string? remarks { get; set; }
        public string? old_status { get; set; }
        public string? new_status { get; set; }
        public int? usercode { get; set; }
        public string? username { get; set; }
        public DateTime? created_at { get; set; }
        public DateTime? logdate { get; set; }
        public DateTime? entereddate { get; set; }
        public string? raw_json { get; set; }
    }
}
