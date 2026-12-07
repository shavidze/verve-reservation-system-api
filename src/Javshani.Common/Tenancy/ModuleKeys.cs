namespace Javshani.Common.Tenancy;

/// <summary>
/// ჩართვადი მოდულების გასაღებები. ბირთვი (კალენდარი, კლიენტები, სპეციალისტები,
/// სერვისები, გადახდები, SMS, ანალიტიკა) ყოველთვის ჩართულია და აქ არ არის.
/// </summary>
public static class ModuleKeys
{
    public const string Products = "products";
    public const string Recall = "recall";
    public const string Discounts = "discounts";
    public const string Reviews = "reviews";
    public const string Commission = "commission";
    public const string TreatmentPlans = "treatment-plans";
    public const string Odontogram = "odontogram";
    public const string MedicalRecord = "medical-record";
    public const string Files = "files";
    public const string Consents = "consents";
    public const string LabOrders = "lab-orders";
    public const string OnlineBooking = "online-booking";
    public const string Waitlist = "waitlist";

    public static readonly IReadOnlyList<string> All =
    [
        Products, Recall, Discounts, Reviews, Commission, TreatmentPlans, Odontogram,
        MedicalRecord, Files, Consents, LabOrders, OnlineBooking, Waitlist
    ];
}
