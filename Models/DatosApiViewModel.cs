#nullable disable
namespace PF_Entorn2.Models;

public class DatosApiViewModel
{
    public PlatformResponse plataformas { get; set; }
    public GenreResponse generos { get; set; }
    public RootJuego games { get; set; }
    public List<ResultJuego> busqueda { get; set; } = new List<ResultJuego>();
    public string nombreConsola { get; set; } = string.Empty;
    public string nombreGenero { get; set; } = string.Empty;
    public string nombreJuego { get; set; } = string.Empty;
    public int? plataformaId { get; set; }
    public int? generoId { get; set; }
}
