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
    public async Task<IActionResult> Index(string nombreConsola, string nombreGenero, string nombreJuego, Nullable<int> plataformaId, Nullable<int> generoId)
    {
        var modelo = await CargarDatosApi(plataformaId, generoId);

        modelo.plataformaId = plataformaId;
        modelo.generoId = generoId;

        if (plataformaId.HasValue)
        {
            var plataformaSeleccionada = modelo.plataformas.results.FirstOrDefault(plataforma => plataforma.id == plataformaId);

            if (plataformaSeleccionada != null)
            {
                modelo.nombreConsola = plataformaSeleccionada.name;
            }
            else
            {
                modelo.nombreConsola = string.Empty;
            }
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(nombreConsola))
            {
                modelo.nombreConsola = nombreConsola;
            }
            else
            {
                modelo.nombreConsola = string.Empty;
            }
        }

        if (generoId.HasValue)
        {
            var generoSeleccionado = modelo.generos.results.FirstOrDefault(genero => genero.id == generoId);

            if (generoSeleccionado != null)
            {
                modelo.nombreGenero = generoSeleccionado.name;
            }
            else
            {
                modelo.nombreGenero = string.Empty;
            }
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(nombreGenero))
            {
                modelo.nombreGenero = nombreGenero;
            }
            else
            {
                modelo.nombreGenero = string.Empty;
            }
        }

        if (!string.IsNullOrWhiteSpace(nombreJuego))
        {
            modelo.nombreJuego = nombreJuego;
        }
        else
        {
            modelo.nombreJuego = string.Empty;
        }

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
    public IActionResult IndexPost(string nombreConsola, string nombreGenero, string nombreJuego, Nullable<int> plataformaId, Nullable<int> generoId)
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
        var requestId = HttpContext.TraceIdentifier;

        if (Activity.Current != null && !string.IsNullOrWhiteSpace(Activity.Current.Id))
        {
            requestId = Activity.Current.Id;
        }

        return View(new ErrorViewModel { RequestId = requestId });
    }

    private async Task<DatosApiViewModel> CargarDatosApi(Nullable<int> plataformaId = null, Nullable<int> generoId = null)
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
            var coincideJuego = false;

            if (string.IsNullOrWhiteSpace(modelo.nombreJuego))
            {
                coincideJuego = true;
            }
            else if (!string.IsNullOrWhiteSpace(juego.name))
            {
                coincideJuego = juego.name.Contains(modelo.nombreJuego, StringComparison.OrdinalIgnoreCase);
            }

            var coincideConsola = false;

            if (modelo.plataformaId.HasValue || string.IsNullOrWhiteSpace(modelo.nombreConsola))
            {
                coincideConsola = true;
            }
            else
            {
                if (juego.parent_platforms != null)
                {
                    foreach (var consola in juego.parent_platforms)
                    {
                        if (consola.platform != null &&
                            !string.IsNullOrWhiteSpace(consola.platform.name) &&
                            consola.platform.name.Contains(modelo.nombreConsola, StringComparison.OrdinalIgnoreCase))
                        {
                            coincideConsola = true;
                            break;
                        }
                    }
                }

                if (!coincideConsola && juego.platforms != null)
                {
                    foreach (var consola in juego.platforms)
                    {
                        if (consola.platform != null &&
                            !string.IsNullOrWhiteSpace(consola.platform.name) &&
                            consola.platform.name.Contains(modelo.nombreConsola, StringComparison.OrdinalIgnoreCase))
                        {
                            coincideConsola = true;
                            break;
                        }
                    }
                }
            }

            var coincideGenero = false;

            if (modelo.generoId.HasValue || string.IsNullOrWhiteSpace(modelo.nombreGenero))
            {
                coincideGenero = true;
            }
            else if (juego.genres != null)
            {
                foreach (var genero in juego.genres)
                {
                    if (!string.IsNullOrWhiteSpace(genero.name) &&
                        genero.name.Contains(modelo.nombreGenero, StringComparison.OrdinalIgnoreCase))
                    {
                        coincideGenero = true;
                        break;
                    }
                }
            }

            if (coincideJuego && coincideConsola && coincideGenero)
            {
                modelo.busqueda.Add(juego);
            }
        }
    }

    private async Task<GameDetailJuego> CargarDetalleJuego(int id)
    {
        string url = $"https://api.rawg.io/api/games/{id}?key={RawgApiKey}";
        string jsonResponse = await _httpClient.GetStringAsync(url);
        var detalle = JsonConvert.DeserializeObject<GameDetailJuego>(jsonResponse);
        return detalle!;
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
            var texto = descripcion;

            if (descripcion.Length > limiteCaracteres)
            {
                texto = descripcion[..limiteCaracteres];
            }

            var segmentos = DividirParaTraduccion(texto);
            var traducciones = new List<string>();

            foreach (var segmento in segmentos)
            {
                var traduccion = await TraducirSegmento(segmento);

                if (string.IsNullOrWhiteSpace(traduccion))
                {
                    traducciones.Add(segmento);
                }
                else
                {
                    traducciones.Add(traduccion);
                }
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

        if (respuesta != null &&
            respuesta.responseData != null &&
            !string.IsNullOrWhiteSpace(respuesta.responseData.translatedText))
        {
            return respuesta.responseData.translatedText;
        }

        return texto;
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
            var candidato = frase.Trim();

            if (actual.Length > 0)
            {
                candidato = $"{actual} {frase.Trim()}";
            }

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
            var candidato = palabra;

            if (actual.Length > 0)
            {
                candidato = $"{actual} {palabra}";
            }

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
