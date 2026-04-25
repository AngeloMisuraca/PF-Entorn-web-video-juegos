#nullable disable
namespace PF_Entorn2.Models;

public class GenreResponse
{
    public int count { get; set; }
    public List<Result2> results { get; set; }
}

public class Game
{
    public int id { get; set; }
    public string slug { get; set; }
    public string name { get; set; }
    public int added { get; set; }
}

public class Result2
{
    public int id { get; set; }
    public string name { get; set; }
    public string slug { get; set; }
    public int games_count { get; set; }
    public string image_background { get; set; }
    public List<Game> games { get; set; }
}

public class Root2
{
    public int count { get; set; }
    public object next { get; set; }
    public object previous { get; set; }
    public List<Result> results { get; set; }
}

