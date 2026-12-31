namespace Booking.Components.Pages.Dashboard;

public sealed class DashboardWidgetSlot
{
    public string WidgetId { get; set; } = string.Empty;
    public bool IsWide { get; set; }
}

public sealed record DashboardWidgetDefinition(
    string WidgetId,
    string Module,
    string Title,
    string Description,
    bool DefaultWide = false);

public static class DashboardWidgetRegistry
{
    public static readonly IReadOnlyList<DashboardWidgetDefinition> All =
    [
        // OP
        new("op-overview", "OP", "OP Overview", "Total, Completed, Waiting & Booked donut chart"),
        new("op-doctors-bar", "OP", "Doctors OP & Appointments", "Doctor-wise Completed, Waiting & Booked stacked bars"),
        new("op-upcoming-appointments", "OP", "Upcoming Appointments", "Next scheduled OP appointments & arrival status"),
        new("op-doctors-live", "OP", "Doctors Live & Inactive", "Live active and inactive/off-duty doctors with activity popup"),

        // IP
        new("ip-bed-status", "IP", "IP Bed Status", "Bed occupancy gauge, total/occupied & discharged today"),
        new("ip-severity", "IP", "Patient Severity", "Critical vs Stable inpatient split bar"),
        new("ip-visited-doctors", "IP", "Visited Doctors", "Doctor rounds progress ring & visited list"),

        // OT
        new("ot-schedule", "OT", "OT Schedule Today", "Completed, In Progress & Scheduled surgery timeline"),
        new("ot-anesthesia", "OT", "Anesthesia Waiting Time", "Live waiting timer with current patient details"),
        new("ot-rooms", "OT", "OT Rooms", "Live OT room status, surgeon & scheduled team"),

        // Pharmacy
        new("pharmacy-sales", "Pharmacy", "Sales & Purchases", "7-day Sales/Discount/Purchase bars, sparkline & payable"),
        new("pharmacy-expiry", "Pharmacy", "Expiry Alert", "Expired, <=30d, <=60d & <=90d stock counts"),

        // Lab
        new("lab-cases", "Lab", "Lab Cases", "Total, Completed & Pending cases segmented bar"),
        new("lab-outlab-samples", "Lab", "Outlab Samples", "Issue, Receive & Pending outlab samples donut")
    ];

    public static List<DashboardWidgetSlot> GetDefaultLayout() =>
    [
        new() { WidgetId = "op-overview" },
        new() { WidgetId = "ip-bed-status" },
        new() { WidgetId = "ot-schedule" },
        new() { WidgetId = "pharmacy-sales" },
        new() { WidgetId = "op-doctors-bar" },
        new() { WidgetId = "op-upcoming-appointments" },
        new() { WidgetId = "ip-severity" },
        new() { WidgetId = "ot-anesthesia" },
        new() { WidgetId = "op-doctors-live" },
        new() { WidgetId = "ip-visited-doctors" },
        new() { WidgetId = "ot-rooms" },
        new() { WidgetId = "pharmacy-expiry" },
        new() { WidgetId = "lab-cases", IsWide = true },
        new() { WidgetId = "lab-outlab-samples", IsWide = true }
    ];
}

public sealed class MedicoBentoData
{
    // OP
    public int OpTotal { get; set; }
    public int OpCompleted { get; set; }
    public int OpWaiting { get; set; }
    public int OpBooked { get; set; }
    public int OpRescheduled { get; set; }
    public int OpAvgWaitMins { get; set; }
    public int OpWalkIn { get; set; }
    public List<OpStatusItem> OpStatuses { get; set; } = new();
    public int UpcomingNext2Hours { get; set; }
    public int UpcomingRemaining { get; set; }
    public int UpcomingArrived { get; set; }
    public List<UpcomingAppointmentRow> UpcomingAppointments { get; set; } = new();
    public int DoctorsLiveCount { get; set; }
    public int DoctorsInactiveCount { get; set; }
    public int OpdDoctorsCount { get; set; }
    public int RoundsDoctorsCount { get; set; }
    public int OtDoctorsCount { get; set; }
    public List<DoctorOpRow> DoctorOpRows { get; set; } = new();

    // IP
    public int IpTotalBeds { get; set; }
    public int IpOccupiedBeds { get; set; }
    public int IpDischargedToday { get; set; }
    public int IpVipCount { get; set; }
    public List<BentoDetailRow> IpVipRows { get; set; } = new();
    public string IpIcuBeds { get; set; } = "0/0";
    public string IpGeneralBeds { get; set; } = "0/0";
    public string IpDeluxeBeds { get; set; } = "0/0";
    public List<RoomTypeBedCount> IpRoomTypes { get; set; } = new();
    public int IpCriticalPercent { get; set; }
    public int IpStablePercent { get; set; } = 100;
    public int IpCriticalCount { get; set; }
    public int IpVeryHighAlertCount { get; set; }
    public int IpHighAlertCount { get; set; }
    public int IpVeryHighAlertPercent { get; set; }
    public int IpHighAlertPercent { get; set; }
    public int IpStableCount { get; set; }
    public string IpCriticalWardSummary { get; set; } = "All patients stable / normal";
    public List<BentoDetailRow> IpSeverityRows { get; set; } = new();
    public int IpVisitedRounds { get; set; }
    public int IpTotalRounds { get; set; }
    public int IpInHospitalVisited { get; set; }
    public int IpOutsideVisited { get; set; }
    public int IpVisitingTotalEntries { get; set; }
    public List<VisitedDoctorRow> VisitedDoctors { get; set; } = new();
    public List<BentoDetailRow> VisitedDoctorPatients { get; set; } = new();
    public List<BentoDetailRow> IpDetailRows { get; set; } = new();

    // OT
    public string OtCompletedTime { get; set; } = "-";
    public string OtInProgressTime { get; set; } = "-";
    public string OtScheduledTime { get; set; } = "-";
    public int OtCompletedCount { get; set; }
    public int OtInProgressCount { get; set; }
    public int OtScheduledCount { get; set; }
    public string OtCurrentProcedure { get; set; } = "No active surgery";
    public int OtAnesthesiaWaitSeconds { get; set; }
    public string OtAnesthesiaSeverity { get; set; } = "Normal";
    public string OtAnesthesiaPatient { get; set; } = "No waiting patient";
    public string OtAnesthetistName { get; set; } = "-";
    public string OtRoomName { get; set; } = "OT";
    public string OtRoomStatus { get; set; } = "Idle";
    public string OtRoomSurgeon { get; set; } = "-";
    public string OtRoomTeam { get; set; } = "0 Inside • 0 Scheduled";
    public List<OtRoomInfo> OtRooms { get; set; } = new();
    public List<BentoDetailRow> OtDetailRows { get; set; } = new();

    // Pharmacy
    public List<PharmacyDayBar> PharmacyDays { get; set; } = new();
    public string Pharmacy7DaySales { get; set; } = "₹0";
    public string PharmacyPayable { get; set; } = "₹0";
    public int PharmacyPurchaseCount { get; set; }
    public int PharmacyExpired { get; set; }
    public int PharmacyExp30 { get; set; }
    public int PharmacyExp60 { get; set; }
    public int PharmacyExp90 { get; set; }
    public List<BentoDetailRow> PharmacyDetailRows { get; set; } = new();

    // Lab
    public int LabTotalCases { get; set; }
    public int LabCompleted { get; set; }
    public int LabPending { get; set; }
    public int LabHematology { get; set; }
    public int LabBiochemistry { get; set; }
    public int LabMicrobiology { get; set; }
    public List<LabDepartmentCount> LabDepartments { get; set; } = new();
    public int OutlabIssued { get; set; }
    public int OutlabReceived { get; set; }
    public int OutlabPending { get; set; }
    public List<BentoDetailRow> LabDetailRows { get; set; } = new();

    public List<LiveDoctorDetail> LiveDoctors { get; set; } = new();
}

public sealed record BentoDetailRow(string Col1, string Col2, string Col3, string Col4, string BadgeColor);

public sealed record UpcomingAppointmentRow(
    string SlotTime,
    string PatientName,
    string Uhid,
    string DoctorName,
    string Status,
    string BadgeColor);

public sealed record LiveDoctorDetail(
    string Name,
    string Specialty,
    string Zone,
    string CurrentLocation,
    string CurrentActivity,
    string CurrentPatient,
    string ElapsedText,
    int CompletedCount,
    int WaitingCount,
    string PhotoPath,
    string[] NextQueue);

public sealed record DoctorOpRow(string Name, int Completed, int Waiting, int Booked)
{
    public int Total => Completed + Waiting + Booked;
}

public sealed record OpStatusItem(string Key, string Label, int Count, string Color);

public sealed record VisitedDoctorRow(string Name, string Color, string Status);

public sealed record RoomTypeBedCount(string Name, int Occupied, int Total);

public sealed record OtRoomInfo(string Name, string Status, string Surgeon, string Procedure, string PatientName, int TotalCount, int CompletedCount);

public sealed record LabDepartmentCount(string Name, int Count);

public sealed record PharmacyDayBar(string Day, int SalesPct, int DiscountPct, int PurchasePct);
