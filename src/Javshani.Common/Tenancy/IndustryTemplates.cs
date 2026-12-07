namespace Javshani.Common.Tenancy;

/// <summary>
/// დარგის შაბლონი: რა მოდულები ირთვება ნაგულისხმევად და რა ტერმინები ჩანს ინტერფეისში.
/// შაბლონი მხოლოდ საწყისი მდგომარეობაა, ორგანიზაციას შემდეგ ყველაფრის შეცვლა შეუძლია.
/// </summary>
public sealed record IndustryTemplate(
    Industry Industry,
    IReadOnlyList<string> DefaultModules,
    IReadOnlyDictionary<string, string> Terminology);

public static class IndustryTemplates
{
    public static readonly IndustryTemplate Aesthetics = new(
        Industry.Aesthetics,
        [ModuleKeys.Products, ModuleKeys.Recall, ModuleKeys.Discounts, ModuleKeys.Reviews, ModuleKeys.Commission],
        new Dictionary<string, string>
        {
            ["client"] = "კლიენტი",
            ["clients"] = "კლიენტები",
            ["specialist"] = "სპეციალისტი",
            ["specialists"] = "სპეციალისტები",
            ["service"] = "სერვისი",
            ["services"] = "სერვისები",
            ["resource"] = "კაბინეტი",
            ["resources"] = "კაბინეტები",
        });

    public static readonly IndustryTemplate Dental = new(
        Industry.Dental,
        // Recall ჯერ ეპილაციის 21-დღიან ლოგიკაზეა, ამიტომ სტომატოლოგიაში გამორთულია,
        // სანამ ზოგად (სერვისზე მიბმული ინტერვალის) ვერსიას არ გავაკეთებთ.
        [
            ModuleKeys.Discounts, ModuleKeys.Reviews, ModuleKeys.Commission,
            ModuleKeys.TreatmentPlans, ModuleKeys.Odontogram, ModuleKeys.MedicalRecord,
            ModuleKeys.Files, ModuleKeys.Consents, ModuleKeys.LabOrders
        ],
        new Dictionary<string, string>
        {
            ["client"] = "პაციენტი",
            ["clients"] = "პაციენტები",
            ["specialist"] = "ექიმი",
            ["specialists"] = "ექიმები",
            ["service"] = "პროცედურა",
            ["services"] = "პროცედურები",
            ["resource"] = "სავარძელი",
            ["resources"] = "სავარძლები",
        });

    public static IndustryTemplate For(Industry industry) => industry switch
    {
        Industry.Dental => Dental,
        _ => Aesthetics
    };
}
