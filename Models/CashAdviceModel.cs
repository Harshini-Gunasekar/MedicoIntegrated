using Dapper.Contrib.Extensions;

public class DoctorCashAdviceModel
    {
        [Key]
        public long advise_id { get; set; }

        public int dcode { get; set; }

        public decimal amount { get; set; }

        public int? pmc1 { get; set; }

        public int? pmc2 { get; set; }

        public int? pmc3 { get; set; }

        public decimal pmc1_amount { get; set; }

        public decimal pmc2_amount { get; set; }

        public decimal pmc3_amount { get; set; }

        public bool deleted { get; set; } = false;

        public string? tenant_code { get; set; }

        public int usercode { get; set; } = 1;

        public DateTime entereddate { get; set; }

        public DateTime ibsdate { get; set; }

        public string? notes { get; set; }
    }