using System.Diagnostics;
using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using PF_Entorn2.Models;

namespace PF_Entorn2.Controllers;

public class HomeController : Controller
{
    private const string RawgApiKey = "032ab31e248442b68758358aa766d32f";
    private static readonly ConcurrentDictionary<int, string> TraduccionesCache = new();
    private readonly ILogger<HomeController> _logger;
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public HomeController(ILogger<HomeController> logger, IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _logger = logger;
        _httpClient = httpClientFactory.CreateClient();
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string nombreConsola, string nombreGenero, string nombreJuego, int? plataformaId, int? generoId)
    {
        var modelo = await CargarDatosApi(plataformaId, generoId);

        modelo.plataformaId = plataformaId;
        modelo.generoId = generoId;
        modelo.nombreConsola = plataformaId.HasValue
            ? modelo.plataformas.results.FirstOrDefault(plataforma => plataforma.id == plataformaId)?.name ?? string.Empty
            : nombreConsola ?? string.Empty;
        modelo.nombreGenero = generoId.HasValue
            ? modelo.generos.results.FirstOrDefault(genero => genero.id == generoId)?.name ?? string.Empty
            : nombreGenero ?? string.Empty;
        modelo.nombreJuego = nombreJuego ?? string.Empty;

        if (modelo.plataformaId.HasValue ||
            modelo.generoId.HasValue ||
            !string.IsNullOrWhiteSpace(modelo.nombreConsola) ||
            !string.IsNullOrWhiteSpace(modelo.nombreGenero) ||
            !string.IsNullOrWhiteSpace(modelo.nombreJuego))
        {
            CargarBusqueda(modelo);
        }

        return View(modelo);
    }

    [HttpPost]
    [ActionName("Index")]
    public IActionResult IndexPost(string nombreConsola, string nombreGenero, string nombreJuego, int? plataformaId, int? generoId)
    {
        return RedirectToAction(nameof(Index), new
        {
            nombreConsola,
            nombreGenero,
            nombreJuego,
            plataformaId,
            generoId
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var detalle = await CargarDetalleJuego(id);

        if (detalle == null)
        {
            return NotFound();
        }

        detalle.description_es = await TraducirDescripcion(detalle.id, detalle.description_raw);

        return View(detalle);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    private async Task<DatosApiViewModel> CargarDatosApi(int? plataformaId = null, int? generoId = null)
    {
        string url = $"https://api.rawg.io/api/platforms?key={RawgApiKey}";
        string url2 = $"https://api.rawg.io/api/genres?key={RawgApiKey}";
        var juegosQuery = new List<string>
        {
            $"key={RawgApiKey}",
            "page_size=40"
        };

        if (plataformaId.HasValue)
        {
            juegosQuery.Add($"platforms={plataformaId.Value}");
        }

        if (generoId.HasValue)
        {
            juegosQuery.Add($"genres={generoId.Value}");
        }

        string url3 = $"https://api.rawg.io/api/games?{string.Join("&", juegosQuery)}";

        string jsonResponse = await _httpClient.GetStringAsync(url);
        var plataformas = JsonConvert.DeserializeObject<PlatformResponse>(jsonResponse);

        string jsonResponse2 = await _httpClient.GetStringAsync(url2);
        var generos = JsonConvert.DeserializeObject<GenreResponse>(jsonResponse2);

        string jsonResponse3 = await _httpClient.GetStringAsync(url3);
        var games = JsonConvert.DeserializeObject<RootJuego>(jsonResponse3);

        return new DatosApiViewModel
        {
            plataformas = plataformas,
            generos = generos,
            games = games
        };
    }

    private static void CargarBusqueda(DatosApiViewModel modelo)
    {
        foreach (var juego in modelo.games.results)
        {
            var coincideJuego = string.IsNullOrWhiteSpace(modelo.nombreJuego) ||
                juego.name?.Contains(modelo.nombreJuego, StringComparison.OrdinalIgnoreCase) == true;

            var coincideConsola = modelo.plataformaId.HasValue ||
                string.IsNullOrWhiteSpace(modelo.nombreConsola) ||
                juego.parent_platforms?.Any(consola =>
                    consola.platform.name?.Contains(modelo.nombreConsola, StringComparison.OrdinalIgnoreCase) == true) == true ||
                juego.platforms?.Any(consola =>
                    consola.platform.name?.Contains(modelo.nombreConsola, StringComparison.OrdinalIgnoreCase) == true) == true;

            var coincideGenero = modelo.generoId.HasValue ||
                string.IsNullOrWhiteSpace(modelo.nombreGenero) ||
                juego.genres?.Any(genero =>
                    genero.name?.Contains(modelo.nombreGenero, StringComparison.OrdinalIgnoreCase) == true) == true;

            if (coincideJuego && coincideConsola && coincideGenero)
            {
                modelo.busqueda.Add(juego);
            }
        }
    }

    private async Task<GameDetailJuego?> CargarDetalleJuego(int id)
    {
        string url = $"https://api.rawg.io/api/games/{id}?key={RawgApiKey}";
        string jsonResponse = await _httpClient.GetStringAsync(url);
        return JsonConvert.DeserializeObject<GameDetailJuego>(jsonResponse);
    }

    private async Task<string> TraducirDescripcion(int juegoId, string descripcion)
    {
        if (string.IsNullOrWhiteSpace(descripcion))
        {
            return string.Empty;
        }

        if (!_configuration.GetValue("Translation:Enabled", true))
        {
            return descripcion;
        }

        if (TraduccionesCache.TryGetValue(juegoId, out var traduccionGuardada))
        {
            return traduccionGuardada;
        }

        try
        {
            var limiteCaracteres = _configuration.GetValue("Translation:MaxCharacters", 3500);
            var texto = descripcion.Length > limiteCaracteres
                ? descripcion[..limiteCaracteres]
                : descripcion;
            var segmentos = DividirParaTraduccion(texto);
            var traducciones = new List<string>();

            foreach (var segmento in segmentos)
            {
                var traduccion = await TraducirSegmento(segmento);
                traducciones.Add(string.IsNullOrWhiteSpace(traduccion) ? segmento : traduccion);
            }

            var resultado = string.Join(" ", traducciones).Trim();
            TraduccionesCache[juegoId] = resultado;
            return resultado;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo traducir la descripcion del juego {JuegoId}.", juegoId);
            return descripcion;
        }
    }

    private async Task<string> TraducirSegmento(string texto)
    {
        var url = "https://api.mymemory.translated.net/get" +
            $"?q={Uri.EscapeDataString(texto)}" +
            "&langpair=en%7Ces";
        var jsonResponse = await _httpClient.GetStringAsync(url);
        var respuesta = JsonConvert.DeserializeObject<MyMemoryTranslationResponse>(jsonResponse);
        return respuesta?.responseData?.translatedText ?? texto;
    }

    private static List<string> DividirParaTraduccion(string texto)
    {
        const int bytesMaximos = 460;
        var segmentos = new List<string>();
        var frases = Regex.Split(texto, @"(?<=[.!?])\s+")
            .Where(frase => !string.IsNullOrWhiteSpace(frase));
        var actual = new StringBuilder();

        foreach (var frase in frases)
        {
            var candidato = actual.Length == 0 ? frase.Trim() : $"{actual} {frase.Trim()}";

            if (Encoding.UTF8.GetByteCount(candidato) <= bytesMaximos)
            {
                actual.Clear();
                actual.Append(candidato);
                continue;
            }

            if (actual.Length > 0)
            {
                segmentos.Add(actual.ToString());
                actual.Clear();
            }

            if (Encoding.UTF8.GetByteCount(frase) <= bytesMaximos)
            {
                actual.Append(frase.Trim());
            }
            else
            {
                segmentos.AddRange(DividirTextoLargo(frase, bytesMaximos));
            }
        }

        if (actual.Length > 0)
        {
            segmentos.Add(actual.ToString());
        }

        return segmentos;
    }

    private static IEnumerable<string> DividirTextoLargo(string texto, int bytesMaximos)
    {
        var palabras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var actual = new StringBuilder();

        foreach (var palabra in palabras)
        {
            var candidato = actual.Length == 0 ? palabra : $"{actual} {palabra}";

            if (Encoding.UTF8.GetByteCount(candidato) <= bytesMaximos)
            {
                actual.Clear();
                actual.Append(candidato);
            }
            else
            {
                if (actual.Length > 0)
                {
                    yield return actual.ToString();
                }

                actual.Clear();
                actual.Append(palabra);
            }
        }

        if (actual.Length > 0)
        {
            yield return actual.ToString();
        }
    }
}
