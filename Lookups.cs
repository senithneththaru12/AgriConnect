namespace AgriConnect.Shared;

/// <summary>Reference data shared by the services and the client UI (drop-downs, validation).</summary>
public static class Lookups
{
    public static readonly string[] Regions =
        ["Anuradhapura", "Polonnaruwa", "Kurunegala", "Nuwara Eliya", "Badulla", "Hambantota", "Jaffna", "Kandy"];

    public static readonly string[] SupplyCategories =
        ["Seeds", "Fertilizer", "Pesticide", "Equipment", "Irrigation", "Animal Feed"];

    public static readonly string[] Units = ["kg", "g", "L", "bags", "units", "packets"];

    public static readonly string[] RecommendationCategories =
        ["Crop Management", "Pest Control", "Soil Health", "Irrigation", "Market Advice", "Weather Alert"];
}
