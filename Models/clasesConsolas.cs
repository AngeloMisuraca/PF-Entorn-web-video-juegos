#nullable disable
namespace PF_Entorn2.Models;

public class PlatformResponse
{
    public int count { get; set; }
    public List<Platform2> results { get; set; }
}
public class EsrbRating
{
    public int id { get; set; }
    public string slug { get; set; }
    public string name { get; set; }
}

public class Platform
{
    public Platform platform { get; set; }
    public string released_at { get; set; }
    public Requirements requirements { get; set; }
}

public class Platform2
{
    public int id { get; set; }
    public string slug { get; set; }
    public string name { get; set; }
}
public class Requirements
{
    public string minimum { get; set; }
    public string recommended { get; set; }
}

public class Result
{
    public int id { get; set; }
    public string slug { get; set; }
    public string name { get; set; }
    public string released { get; set; }
    public bool tba { get; set; }
    public string background_image { get; set; }
    public int rating { get; set; }
    public int rating_top { get; set; }
    public int ratings_count { get; set; }
    public string reviews_text_count { get; set; }
    public int added { get; set; }
    public Nullable<int> metacritic { get; set; }
    public int playtime { get; set; }
    public int suggestions_count { get; set; }
    public DateTime updated { get; set; }
    public EsrbRating esrb_rating { get; set; }
    public List<Platform> platforms { get; set; }
}

public class Root
{
    public int count { get; set; }
    public string next { get; set; }
    public string previous { get; set; }
    public List<Result> results { get; set; }
}

