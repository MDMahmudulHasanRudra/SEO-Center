namespace Seo.Api.Autopilot.Finder;

/// <summary>A kind of business the owner can look for, and the words the open business data uses for it.</summary>
/// <param name="Words">Matched against a place's basic category and every step of its taxonomy.</param>
public record PlaceKind(string Id, string Label, string Group, string[] Words);

public static class PlaceKinds
{
    static PlaceKind K(string group, string id, string label, params string[] words) => new(id, label, group, words);

    public static readonly PlaceKind[] All =
    [
        K("Health", "dentist", "Dentists", "dental_clinic", "general_dentistry", "cosmetic_dentistry", "orthodontist"),
        K("Health", "doctor", "Doctors and clinics", "doctors_office", "primary_care_or_general_clinic", "specialized_health_care", "outpatient_care_facility", "pediatric_clinic", "medical_service"),
        K("Health", "hospital", "Hospitals", "hospital"),
        K("Health", "lab", "Medical labs and diagnostic centres", "diagnostics_imaging_or_lab_service", "laboratory_testing"),
        K("Health", "pharmacy", "Pharmacies", "pharmacy_and_drug_store"),
        K("Health", "physio", "Physiotherapists and therapists", "physical_medicine_and_rehabilitation", "complementary_and_alternative_medicine"),
        K("Health", "eye", "Eye care and opticians", "vision_or_eye_care_clinic", "eyewear_store"),
        K("Health", "vet", "Vets and pet shops", "veterinarian", "animal_or_pet_service", "animal_and_pet_store"),

        K("Beauty and fitness", "salon", "Beauty salons", "beauty_salon", "personal_or_beauty_service", "skin_care_and_makeup"),
        K("Beauty and fitness", "hair", "Hairdressers and barbers", "hair_salon", "barber"),
        K("Beauty and fitness", "spa", "Spas and wellness", "spa", "health_spa", "wellness_service"),
        K("Beauty and fitness", "gym", "Gyms and fitness studios", "gym", "fitness_studio", "sport_or_fitness_facility", "martial_arts_club"),

        K("Food and drink", "restaurant", "Restaurants", "restaurant"),
        K("Food and drink", "cafe", "Cafes and coffee shops", "cafe", "coffee_shop", "tea_room", "bubble_tea_shop"),
        K("Food and drink", "fastfood", "Fast food", "fast_food_restaurant"),
        K("Food and drink", "bakery", "Bakeries and sweet shops", "bakery", "dessert_shop", "candy_store", "ice_cream_shop"),
        K("Food and drink", "caterer", "Caterers and food delivery", "caterer", "food_delivery_service"),
        K("Food and drink", "grocery", "Grocery and food shops", "food_and_beverage_store", "convenience_store"),

        K("Shops", "clothes", "Clothing and fashion shops", "clothing_store", "womens_clothing_store", "mens_clothing_store", "childrens_clothing_store", "fashion_boutique", "bridal_shop", "shoe_store", "fashion_accessories_store"),
        K("Shops", "jewelry", "Jewellers", "jewelry_store"),
        K("Shops", "furniture", "Furniture and home shops", "furniture_store", "home_goods_store", "mattress_store", "lighting_store", "linen_store", "appliance_store"),
        K("Shops", "electronics", "Electronics, phone and computer shops", "electronics_store"),
        K("Shops", "hardware", "Hardware and building supplies", "hardware_store", "building_supply_store", "home_improvement_store"),
        K("Shops", "books", "Book and stationery shops", "books_music_and_video_store", "office_supply_store"),
        K("Shops", "gifts", "Flower, gift and toy shops", "flowers_and_gifts_store", "toys_and_games_store"),
        K("Shops", "sports", "Sports and bicycle shops", "sporting_goods_store"),
        K("Shops", "mall", "Shopping centres and department stores", "shopping_mall", "department_store", "warehouse_club_store", "superstore"),

        K("Cars and motorbikes", "cardealer", "Car and motorbike dealers", "auto_dealer", "vehicle_dealer"),
        K("Cars and motorbikes", "carrepair", "Garages and car services", "automotive_service", "vehicle_service"),
        K("Cars and motorbikes", "carparts", "Vehicle parts shops", "vehicle_parts_store"),
        K("Cars and motorbikes", "carrental", "Car rental", "car_rental_service"),

        K("Home and building", "builder", "Builders and engineers", "building_or_construction_service", "contractor"),
        K("Home and building", "interior", "Interior designers and architects", "interior_design", "architectural_designer"),
        K("Home and building", "realestate", "Real estate and developers", "real_estate_service"),
        K("Home and building", "homeservice", "Electricians, plumbers and home repairs", "electrician", "plumber", "hvac_service", "appliance_repair_service", "home_cleaning", "home_security", "solar_installation"),
        K("Home and building", "cleaning", "Laundry and cleaning", "laundry_service", "home_cleaning"),

        K("Professional services", "lawyer", "Lawyers", "attorney_or_law_firm", "legal_service"),
        K("Professional services", "accountant", "Accountants and financial advisers", "accountant", "financial_service"),
        K("Professional services", "insurance", "Insurance agencies", "insurance_agency"),
        K("Professional services", "marketing", "Marketing and advertising agencies", "advertising_agency", "marketing_agency", "social_media_agency", "public_relations", "internet_marketing_service"),
        K("Professional services", "designer", "Web and graphic designers", "web_designer", "graphic_designer"),
        K("Professional services", "it", "Software and IT companies", "software_development", "information_technology_company", "it_service_and_computer_repair"),
        K("Professional services", "consultant", "Consultants and professional services", "professional_service"),
        K("Professional services", "recruiter", "Recruitment and career services", "employment_agency", "career_counseling"),
        K("Professional services", "printing", "Printers and sign makers", "printing_service", "sign_making"),

        K("Education", "school", "Schools", "school", "private_school", "preschool", "elementary_school", "middle_school", "high_school", "day_care_preschool"),
        K("Education", "college", "Colleges and universities", "college_university"),
        K("Education", "training", "Coaching and training centres", "specialty_school", "tutoring_service", "educational_service", "test_preparation"),

        K("Travel and events", "travel", "Travel agencies and tour operators", "travel_service", "travel_company", "tour_operator", "passport_and_visa_service"),
        K("Travel and events", "hotel", "Hotels and guest houses", "hotel", "lodging", "resort", "bed_and_breakfast", "inn", "hostel"),
        K("Travel and events", "events", "Event planners and venues", "event_or_party_service", "event_venue", "wedding_planning"),
        K("Travel and events", "photo", "Photographers and media production", "event_photography_service", "broadcasting_media_production", "movie_television_studio"),

        K("Business and industry", "manufacturer", "Manufacturers and factories", "manufacturer"),
        K("Business and industry", "wholesaler", "Wholesalers and suppliers", "supplier_or_distributor", "wholesaler", "b2b_service"),
        K("Business and industry", "transport", "Transport, shipping and storage", "freight_and_cargo_service", "shipping_or_delivery_service", "b2b_transportation_and_storage_service", "storage_facility"),
        K("Business and industry", "agriculture", "Farms and agriculture", "farm", "agricultural_service", "nursery_and_gardening_store"),
        K("Business and industry", "company", "Company offices", "corporate_or_business_office"),

        K("Community", "ngo", "Charities and associations", "civic_organization", "non_governmental_association", "charity_organization"),
        K("Community", "culture", "Museums, galleries and arts", "museum", "art_gallery", "cultural_center", "theatre_venue"),
    ];

    public static PlaceKind? Find(string id) => All.FirstOrDefault(k => k.Id == id);

    /// <summary>The label of the first of <paramref name="wanted"/> (or of all kinds) that the place's words fit.</summary>
    public static PlaceKind? Of(IEnumerable<string> words, IEnumerable<string>? wanted = null)
    {
        var mine = words.ToHashSet();
        var from = wanted is null ? All : wanted.Select(Find).OfType<PlaceKind>();
        return from.FirstOrDefault(k => k.Words.Any(mine.Contains));
    }

    public static string[] WordsOf(IEnumerable<string> kinds) => kinds.Select(Find).OfType<PlaceKind>().SelectMany(k => k.Words).Distinct().ToArray();
}
