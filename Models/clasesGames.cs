#nullable disable
namespace PF_Entorn2.Models;

public class AddedByStatusJuego
{
    public int yet { get; set; }
    public int owned { get; set; }
    public int beaten { get; set; }
    public int toplay { get; set; }
    public int dropped { get; set; }
    public int playing { get; set; }
}

public class EsrbRatingJuego
{
    public int id { get; set; }
    public string name { get; set; }
    public string slug { get; set; }
}

public class FiltersJuego
{
    public List<YearJuego> years { get; set; }
}

public class GenreJuego
{
    public int id { get; set; }
    public string name { get; set; }
    public string slug { get; set; }
    public int games_count { get; set; }
    public string image_background { get; set; }
}

public class ParentPlatformJuego
{
    public PlatformJuego platform { get; set; }
}

public class PlatformWrapperJuego
{
    public PlatformJuego platform { get; set; }
    public string released_at { get; set; }
    public RequirementsEnJuego requirements_en { get; set; }
    public RequirementsRuJuego requirements_ru { get; set; }
}

public class PlatformJuego
{
    public int id { get; set; }
    public string name { get; set; }
    public string slug { get; set; }
    public object image { get; set; }
    public object year_end { get; set; }
    public Nullable<int> year_start { get; set; }
    public int games_count { get; set; }
    public string image_background { get; set; }
}

public class RatingJuego
{
    public int id { get; set; }
    public string title { get; set; }
    public int count { get; set; }
    public double percent { get; set; }
}

public class RequirementsEnJuego
{
    public string minimum { get; set; }
    public string recommended { get; set; }
}

public class RequirementsRuJuego
{
    public string minimum { get; set; }
    public string recommended { get; set; }
}

public class ResultJuego
{
    public int id { get; set; }
    public string slug { get; set; }
    public string name { get; set; }
    public string released { get; set; }
    public bool tba { get; set; }
    public string background_image { get; set; }
    public double rating { get; set; }
    public int rating_top { get; set; }
    public List<RatingJuego> ratings { get; set; }
    public int ratings_count { get; set; }
    public int reviews_text_count { get; set; }
    public int added { get; set; }
    public AddedByStatusJuego added_by_status { get; set; }
    public Nullable<int> metacritic { get; set; }
    public int playtime { get; set; }
    public int suggestions_count { get; set; }
    public DateTime updated { get; set; }
    public object user_game { get; set; }
    public int reviews_count { get; set; }
    public string saturated_color { get; set; }
    public string dominant_color { get; set; }
    public List<PlatformWrapperJuego> platforms { get; set; }
    public List<ParentPlatformJuego> parent_platforms { get; set; }
    public List<GenreJuego> genres { get; set; }
    public List<StoreWrapperJuego> stores { get; set; }
    public object clip { get; set; }
    public List<TagJuego> tags { get; set; }
    public EsrbRatingJuego esrb_rating { get; set; }
    public List<ShortScreenshotJuego> short_screenshots { get; set; }
}

public class RootJuego
{
    public int count { get; set; }
    public string next { get; set; }
    public object previous { get; set; }
    public List<ResultJuego> results { get; set; }
    public string seo_title { get; set; }
    public string seo_description { get; set; }
    public string seo_keywords { get; set; }
    public string seo_h1 { get; set; }
    public bool noindex { get; set; }
    public bool nofollow { get; set; }
    public string description { get; set; }
    public FiltersJuego filters { get; set; }
    public List<object> nofollow_collections { get; set; }
}

public class ShortScreenshotJuego
{
    public int id { get; set; }
    public string image { get; set; }
}

public class StoreWrapperJuego
{
    public int id { get; set; }
    public StoreJuego store { get; set; }
}

public class StoreJuego
{
    public int id { get; set; }
    public string name { get; set; }
    public string slug { get; set; }
    public string domain { get; set; }
    public int games_count { get; set; }
    public string image_background { get; set; }
}

public class TagJuego
{
    public int id { get; set; }
    public string name { get; set; }
    public string slug { get; set; }
    public string language { get; set; }
    public int games_count { get; set; }
    public string image_background { get; set; }
}

public class YearJuego
{
    public int from { get; set; }
    public int to { get; set; }
    public string filter { get; set; }
    public int decade { get; set; }
    public List<YearJuego> years { get; set; }
    public bool nofollow { get; set; }
    public int count { get; set; }
    public int year { get; set; }
}

public class GameDetailJuego
{
    public int id { get; set; }
    public string slug { get; set; }
    public string name { get; set; }
    public string name_original { get; set; }
    public string description_raw { get; set; }
    public string description_es { get; set; }
    public string background_image { get; set; }
    public string released { get; set; }
    public Nullable<double> rating { get; set; }
    public Nullable<int> rating_top { get; set; }
    public Nullable<int> metacritic { get; set; }
    public Nullable<int> playtime { get; set; }
    public string website { get; set; }
    public List<PlatformWrapperJuego> platforms { get; set; }
    public List<GenreJuego> genres { get; set; }
    public List<DeveloperJuego> developers { get; set; }
    public List<PublisherJuego> publishers { get; set; }
    public EsrbRatingJuego esrb_rating { get; set; }
}

public class MyMemoryTranslationResponse
{
    public MyMemoryResponseData responseData { get; set; }
}

public class MyMemoryResponseData
{
    public string translatedText { get; set; }
}

public class DeveloperJuego
{
    public int id { get; set; }
    public string name { get; set; }
    public string slug { get; set; }
    public int games_count { get; set; }
    public string image_background { get; set; }
}

public class PublisherJuego
{
    public int id { get; set; }
    public string name { get; set; }
    public string slug { get; set; }
    public int games_count { get; set; }
    public string image_background { get; set; }
}
