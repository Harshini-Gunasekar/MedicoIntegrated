public class schedule_master
{
    public long scheduleid { get; set; }
    public string schedulename { get; set; } = string.Empty;
    public string? schedulecode { get; set; }
    public string? description { get; set; }
    public bool isdeleted { get; set; } = false;
    public int? usercode { get; set; }
    public string? tenantcode { get; set; }
    public DateTime entereddate { get; set; }
    public DateTime ibsdate { get; set; }
}