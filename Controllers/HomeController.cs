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
    // Clave necesaria para poder consultar la API RAWG.
    private const string RawgApiKey = "032ab31e248442b68758358aa766d32f";

    // Guarda traducciones ya hechas para no repetir llamadas a la API de traduccion.
    private static readonly ConcurrentDictionary<int, string> TraduccionesCache = new();

    // Servicios que usa el controlador: logs, peticiones HTTP y configuracion.
    private readonly ILogger<HomeController> _logger;
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public HomeController(ILogger<HomeController> logger, IHttpClientFactory httpClientFactory, IConfiguration configuration)
    {
        _logger = logger;

        // HttpClient permite llamar APIs externas desde C#.
        _httpClient = httpClientFactory.CreateClient();

        // IConfiguration lee valores de appsettings.json, como Translation:Enabled.
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string nombreConsola, string nombreGenero, string nombreJuego, Nullable<int> plataformaId, Nullable<int> generoId)
    {
        // Carga plataformas, generos y juegos desde RAWG antes de pintar la pagina principal.
        var modelo = await CargarDatosApi(plataformaId, generoId);

        // Guarda en el modelo los filtros recibidos desde la URL o desde los enlaces.
        modelo.plataformaId = plataformaId;
        modelo.generoId = generoId;

        // Si viene un id de plataforma, busca su nombre real en la lista de plataformas.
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
            // Si no viene id, usa el texto escrito por el usuario en el buscador.
            if (!string.IsNullOrWhiteSpace(nombreConsola))
            {
                modelo.nombreConsola = nombreConsola;
            }
            else
            {
                modelo.nombreConsola = string.Empty;
            }
        }

        // Si viene un id de genero, busca su nombre real en la lista de generos.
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
            // Si no viene id, usa el texto escrito por el usuario.
            if (!string.IsNullOrWhiteSpace(nombreGenero))
            {
                modelo.nombreGenero = nombreGenero;
            }
            else
            {
                modelo.nombreGenero = string.Empty;
            }
        }

        // Guarda el nombre del juego si el usuario ha escrito algo en el buscador.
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
            // Filtra la lista de juegos segun consola, genero o nombre.
            CargarBusqueda(modelo);
        }

        return View(modelo);
    }

    [HttpPost]
    [ActionName("Index")]
    public IActionResult IndexPost(string nombreConsola, string nombreGenero, string nombreJuego, Nullable<int> plataformaId, Nullable<int> generoId)
    {
        // Redirige el formulario a una URL GET para que los filtros queden en la direccion.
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
        // Carga desde RAWG la informacion completa de un juego concreto.
        var detalle = await CargarDetalleJuego(id);

        if (detalle == null)
        {
            return NotFound();
        }

        // Traduce la descripcion del juego antes de enviarla a la vista Details.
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
        // Identificador tecnico de la peticion, util para diagnosticar errores.
        var requestId = HttpContext.TraceIdentifier;

        if (Activity.Current != null && !string.IsNullOrWhiteSpace(Activity.Current.Id))
        {
            requestId = Activity.Current.Id;
        }

        return View(new ErrorViewModel { RequestId = requestId });
    }

    private async Task<DatosApiViewModel> CargarDatosApi(Nullable<int> plataformaId = null, Nullable<int> generoId = null)
    {
        // Endpoint de RAWG para obtener plataformas/consolas.
        string url = $"https://api.rawg.io/api/platforms?key={RawgApiKey}";

        // Endpoint de RAWG para obtener generos.
        string url2 = $"https://api.rawg.io/api/genres?key={RawgApiKey}";

        // Parametros base para la llamada de juegos: clave de API y cantidad de resultados.
        var juegosQuery = new List<string>
        {
            $"key={RawgApiKey}",
            "page_size=40"
        };

        // Si el usuario filtra por plataforma, se anade el parametro platforms a la URL.
        if (plataformaId.HasValue)
        {
            juegosQuery.Add($"platforms={plataformaId.Value}");
        }

        // Si el usuario filtra por genero, se anade el parametro genres a la URL.
        if (generoId.HasValue)
        {
            juegosQuery.Add($"genres={generoId.Value}");
        }

        // Une los parametros con &, que es el separador que usan las URLs.
        string url3 = $"https://api.rawg.io/api/games?{string.Join("&", juegosQuery)}";

        // Llama a RAWG, recibe JSON y lo convierte en objetos C# de plataformas.
        string jsonResponse = await _httpClient.GetStringAsync(url);
        var plataformas = JsonConvert.DeserializeObject<PlatformResponse>(jsonResponse);

        // Llama a RAWG, recibe JSON y lo convierte en objetos C# de generos.
        string jsonResponse2 = await _httpClient.GetStringAsync(url2);
        var generos = JsonConvert.DeserializeObject<GenreResponse>(jsonResponse2);

        // Llama a RAWG, recibe JSON y lo convierte en objetos C# de juegos.
        string jsonResponse3 = await _httpClient.GetStringAsync(url3);
        var games = JsonConvert.DeserializeObject<RootJuego>(jsonResponse3);

        // Agrupa todo en un ViewModel para que la vista Index pueda usarlo.
        return new DatosApiViewModel
        {
            plataformas = plataformas,
            generos = generos,
            games = games
        };
    }

    private static void CargarBusqueda(DatosApiViewModel modelo)
    {
        // Recorre los juegos cargados desde RAWG y comprueba cuales cumplen los filtros.
        foreach (var juego in modelo.games.results)
        {
            var coincideJuego = false;

            // Si no se escribio nombre de juego, este filtro se considera cumplido.
            if (string.IsNullOrWhiteSpace(modelo.nombreJuego))
            {
                coincideJuego = true;
            }
            else if (!string.IsNullOrWhiteSpace(juego.name))
            {
                // Si se escribio nombre, comprueba si el nombre del juego lo contiene.
                coincideJuego = juego.name.Contains(modelo.nombreJuego, StringComparison.OrdinalIgnoreCase);
            }

            var coincideConsola = false;

            // Si viene plataforma por id o no se escribio consola, el filtro de consola se cumple.
            if (modelo.plataformaId.HasValue || string.IsNullOrWhiteSpace(modelo.nombreConsola))
            {
                coincideConsola = true;
            }
            else
            {
                // Comprueba plataformas principales, como PC, PlayStation, Xbox, etc.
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

                // Si no coincide por plataforma principal, comprueba plataformas concretas.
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

            // Si viene genero por id o no se escribio genero, el filtro de genero se cumple.
            if (modelo.generoId.HasValue || string.IsNullOrWhiteSpace(modelo.nombreGenero))
            {
                coincideGenero = true;
            }
            else if (juego.genres != null)
            {
                // Comprueba si algun genero del juego contiene el texto buscado.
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
                // Si cumple todos los filtros, se anade a la lista de resultados.
                modelo.busqueda.Add(juego);
            }
        }
    }

    private async Task<GameDetailJuego> CargarDetalleJuego(int id)
    {
        // Endpoint de RAWG para obtener un juego concreto usando su id.
        string url = $"https://api.rawg.io/api/games/{id}?key={RawgApiKey}";

        // Descarga el JSON del detalle y lo convierte al modelo GameDetailJuego.
        string jsonResponse = await _httpClient.GetStringAsync(url);
        var detalle = JsonConvert.DeserializeObject<GameDetailJuego>(jsonResponse);
        return detalle!;
    }

    private async Task<string> TraducirDescripcion(int juegoId, string descripcion)
    {
        // Si RAWG no trae descripcion, no hay nada que traducir.
        if (string.IsNullOrWhiteSpace(descripcion))
        {
            return string.Empty;
        }

        // Lee appsettings.json. Si Translation:Enabled esta en false, devuelve el texto original.
        if (!_configuration.GetValue("Translation:Enabled", true))
        {
            return descripcion;
        }

        // Antes de llamar a la API, revisa si este juego ya tiene traduccion guardada en memoria.
        if (TraduccionesCache.TryGetValue(juegoId, out var traduccionGuardada))
        {
            return traduccionGuardada;
        }

        try
        {
            // Lee el limite maximo de caracteres que se permite traducir.
            // Si no existe en appsettings.json, usa 3500 como valor por defecto.
            var limiteCaracteres = _configuration.GetValue("Translation:MaxCharacters", 3500);
            var texto = descripcion;

            // Si la descripcion es demasiado larga, se corta para evitar errores en la API.
            if (descripcion.Length > limiteCaracteres)
            {
                texto = descripcion[..limiteCaracteres];
            }

            // Divide el texto en fragmentos pequenos antes de llamar a MyMemory.
            // Asi se evitan peticiones demasiado grandes.
            var segmentos = DividirParaTraduccion(texto);
            var traducciones = new List<string>();

            // Traduce cada fragmento por separado y lo guarda en la lista de traducciones.
            foreach (var segmento in segmentos)
            {
                var traduccion = await TraducirSegmento(segmento);

                // Si la API devuelve vacio, se conserva el segmento original como respaldo.
                if (string.IsNullOrWhiteSpace(traduccion))
                {
                    traducciones.Add(segmento);
                }
                else
                {
                    traducciones.Add(traduccion);
                }
            }

            // Junta los fragmentos traducidos en un unico texto final.
            var resultado = string.Join(" ", traducciones).Trim();

            // Guarda la traduccion en cache usando el id del juego como clave.
            TraduccionesCache[juegoId] = resultado;
            return resultado;
        }
        catch (Exception ex)
        {
            // Si falla la traduccion, se registra el error y se muestra la descripcion original.
            _logger.LogWarning(ex, "No se pudo traducir la descripcion del juego {JuegoId}.", juegoId);
            return descripcion;
        }
    }

    private async Task<string> TraducirSegmento(string texto)
    {
        // URL de MyMemory. q contiene el texto a traducir y langpair indica ingles a español.
        // Uri.EscapeDataString prepara el texto para que sea valido dentro de una URL.
        var url = "https://api.mymemory.translated.net/get" +
            $"?q={Uri.EscapeDataString(texto)}" +
            "&langpair=en%7Ces";

        // Llama a MyMemory y recibe una respuesta JSON.
        var jsonResponse = await _httpClient.GetStringAsync(url);

        // Convierte el JSON en clases C# para poder leer responseData.translatedText.
        var respuesta = JsonConvert.DeserializeObject<MyMemoryTranslationResponse>(jsonResponse);

        // Si la API trae texto traducido, lo devuelve.
        if (respuesta != null &&
            respuesta.responseData != null &&
            !string.IsNullOrWhiteSpace(respuesta.responseData.translatedText))
        {
            return respuesta.responseData.translatedText;
        }

        // Si la API no devuelve traduccion valida, mantiene el texto original.
        return texto;
    }

    private static List<string> DividirParaTraduccion(string texto)
    {
        // Limite aproximado para cada fragmento enviado a la API de traduccion.
        const int bytesMaximos = 460;

        // Aqui se guardan los fragmentos finales que luego se traduciran.
        var segmentos = new List<string>();

        // Divide el texto en frases usando puntos, exclamaciones o interrogaciones como referencia.
        var frases = Regex.Split(texto, @"(?<=[.!?])\s+")
            .Where(frase => !string.IsNullOrWhiteSpace(frase));

        // StringBuilder permite ir construyendo un fragmento sin crear muchos strings nuevos.
        var actual = new StringBuilder();

        foreach (var frase in frases)
        {
            // Candidato es la frase actual sola o unida al fragmento que se estaba formando.
            var candidato = frase.Trim();

            if (actual.Length > 0)
            {
                candidato = $"{actual} {frase.Trim()}";
            }

            // Si el candidato cabe en el limite, se guarda temporalmente en actual.
            if (Encoding.UTF8.GetByteCount(candidato) <= bytesMaximos)
            {
                actual.Clear();
                actual.Append(candidato);
                continue;
            }

            // Si no cabe, se cierra el fragmento actual y se empieza otro.
            if (actual.Length > 0)
            {
                segmentos.Add(actual.ToString());
                actual.Clear();
            }

            // Si la frase sola cabe, se deja preparada para el siguiente ciclo.
            if (Encoding.UTF8.GetByteCount(frase) <= bytesMaximos)
            {
                actual.Append(frase.Trim());
            }
            else
            {
                // Si una frase es demasiado larga, se divide por palabras.
                segmentos.AddRange(DividirTextoLargo(frase, bytesMaximos));
            }
        }

        // Al terminar, anade el ultimo fragmento que haya quedado pendiente.
        if (actual.Length > 0)
        {
            segmentos.Add(actual.ToString());
        }

        // Devuelve todos los fragmentos listos para traducirse.
        return segmentos;
    }

    private static IEnumerable<string> DividirTextoLargo(string texto, int bytesMaximos)
    {
        // Divide una frase larga en palabras para poder crear fragmentos mas pequenos.
        var palabras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var actual = new StringBuilder();

        foreach (var palabra in palabras)
        {
            // Prueba si la siguiente palabra cabe dentro del fragmento actual.
            var candidato = palabra;

            if (actual.Length > 0)
            {
                candidato = $"{actual} {palabra}";
            }

            // Si cabe, la anade al fragmento que se esta construyendo.
            if (Encoding.UTF8.GetByteCount(candidato) <= bytesMaximos)
            {
                actual.Clear();
                actual.Append(candidato);
            }
            else
            {
                // Si no cabe, devuelve el fragmento anterior y empieza otro con la palabra actual.
                if (actual.Length > 0)
                {
                    yield return actual.ToString();
                }

                actual.Clear();
                actual.Append(palabra);
            }
        }

        // Devuelve el ultimo fragmento si queda texto pendiente.
        if (actual.Length > 0)
        {
            yield return actual.ToString();
        }
    }
}
