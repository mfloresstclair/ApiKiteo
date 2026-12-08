using System.Globalization;
using System.Text.Json;
using ApiKiteo.API.Common;
using ApiKiteo.API.Models.Requests;
using ApiKiteo.API.Models.Responses;
using ApiKiteo.API.Repositories.Interfaces;
using ApiKiteo.API.Services.Interfaces;

namespace ApiKiteo.API.Services.Implementations;

public sealed class LiberacionService : ILiberacionService
{
    private readonly ILiberacionRepository _repo;
    private readonly ILogger<LiberacionService> _logger;

    public LiberacionService(
        ILiberacionRepository repo,
        ILogger<LiberacionService> logger)
    {
        _repo = repo;
        _logger = logger;
    }

    // ── GET /api/liberacion/semanas ───────────────────────────────────────────

    public async Task<ServiceResult<LiberacionSemanasResponse>> GetSemanasAsync(
        string estatus, string cliente, bool incluirSinCargaActual = false,
        CancellationToken ct = default)
    {
        try
        {
            var rows = await _repo.GetSemanasAsync(
                estatus, cliente, incluirSinCargaActual, ct);
            var resultados = rows
                .Select(r => (IDictionary<string, object?>)r)
                .Select(d => new LiberacionSemanaItem
                {
                    Wkname = d.GetStr("wkname") ?? string.Empty,
                    Estatus = d.GetStr("estatus") ?? string.Empty,
                    Cliente = d.GetStr("cliente") ?? string.Empty,
                    // 3/11/2026 MF — era GetValueOrDefault(...).ToString(), que son
                    // las dos trampas de la casa en una linea: GetValueOrDefault
                    // distingue mayusculas (SQL Server no) y ToString() sobre un
                    // DateTime usa la cultura DEL SERVIDOR.
                    CreadoEn = Fecha(d, "creado_en"),

                    // ── lo que el SP ya devolvia y aqui se tiraba ───────────────
                    LoteId = d.GetInt("lote_id"),
                    Liberada = (d.GetInt("liberada") ?? 0) == 1,
                    EnVentana = (d.GetInt("en_ventana") ?? 0) == 1,
                    Camiones = d.GetInt("camiones"),
                    Filas = d.GetInt("filas"),
                    Fechacorte = FechaCorte(d),
                    DueDateMin = Fecha(d, "due_date_min"),
                    DueDateMax = Fecha(d, "due_date_max"),
                    DueDatesDistintos = d.GetInt("due_dates_distintos"),

                    // MF 4/11/2026 — las dos que el V3 agrego y nadie leia.
                    // Con incluirSinCargaActual=1 los conteos pueden ser de una
                    // carga de julio y se ven igual que los de hoy. Un numero
                    // viejo que parece actual es peor que ningun numero.
                    CargaFecha = Fecha(d, "carga_fecha"),
                    DiasDesdeCarga = d.GetInt("dias_desde_carga"),

                    // 6/11/2026 MF — selector V4. Con el SP de antes las cinco
                    // llegan nulas y el BOSS no marca nada: no truena.
                    Vins = d.GetInt("vins"),
                    YaCortados = d.GetInt("ya_cortados"),
                    YaCortadosEn = d.GetStr("ya_cortados_en"),
                    NumNombre = d.GetInt("num_nombre"),
                    NombreCuadra = d.GetInt("nombre_cuadra") is int nc ? (bool?)(nc == 1) : null
                })
                .ToList();

            return ServiceResult<LiberacionSemanasResponse>.Ok(
                new LiberacionSemanasResponse(true, resultados.Count, resultados));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error GetSemanas liberación cliente={C}", cliente);
            return ServiceResult<LiberacionSemanasResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    /// <summary>
    /// ISO 8601 invariante. Mismo helper que ListasService y por el mismo
    /// motivo: `ToString()` sobre un DateTime usa la cultura DEL SERVIDOR, y en
    /// un Windows es-MX sale "21/08/2026 11:16:00 p. m." — el cliente delgado
    /// revienta al parsear eso.
    /// </summary>
    private static string? Fecha(IDictionary<string, object?> d, string key)
    {
        var raw = d.GetValueOrDefault(key);
        return raw switch
        {
            null => null,
            DateTime dt => dt.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            DateTimeOffset o => o.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
            _ => DateTime.TryParse(raw.ToString(), CultureInfo.InvariantCulture,
                                   DateTimeStyles.None, out var parsed)
                 ? parsed.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)
                 : raw.ToString()
        };
    }

    /// <summary>
    /// fechacorte es varchar(20) en el header y en Kit_vin_corte_ingresar, y
    /// desde el 155 viene como 'yyyy-MM-dd': ese texto pasa tal cual. Si algun
    /// SP la devuelve como date/datetime, GetStr la formatearia con la cultura
    /// DEL SERVIDOR ("04/11/2026 12:00:00 a. m."); aqui sale 'yyyy-MM-dd'.
    /// No usa Fecha(...) a proposito: esa le pegaria 'T00:00:00' al texto.
    /// </summary>
    private static string? FechaCorte(IDictionary<string, object?> d, string key = "fechacorte")
    {
        object? raw = null;
        foreach (var kv in d)
            if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase)) { raw = kv.Value; break; }

        return raw switch
        {
            null or DBNull => null,
            DateTime dt => dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTimeOffset o => o.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateOnly dd => dd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            string t => string.IsNullOrWhiteSpace(t) ? null : t.Trim(),
            _ => raw.ToString()
        };
    }

    // ── POST /api/liberacion/crear ────────────────────────────────────────────

    public async Task<ServiceResult<LiberacionCrearResponse>> CrearLoteAsync(
        LiberacionCrearRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Liberación crear | usuario={U} semanas={N} sobreescribir={S}",
                request.Username, request.Wknames.Count, request.Sobreescribir);

            var json = JsonSerializer.Serialize(new { wkname = request.Wknames });
            var rows = await _repo.CrearLoteAsync(json, request.Username, request.Sobreescribir, ct);

            var primera = rows.Select(r => (IDictionary<string, object?>)r).FirstOrDefault();
            if (primera is null)
                return ServiceResult<LiberacionCrearResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var httpStatus = Convert.ToInt32(primera.GetValueOrDefault("http_status") ?? 500);
            var code = primera.GetStr("code") ?? string.Empty;
            var mensaje = primera.GetStr("message") ?? string.Empty;
            var loteId = Convert.ToInt32(primera.GetValueOrDefault("lote_id") ?? 0);

            if (httpStatus != 200)
            {
                _logger.LogWarning(
                    "Liberación crear {Code} | usuario={U}", code, request.Username);
                return ServiceResult<LiberacionCrearResponse>.Fail(httpStatus, mensaje, code);
            }

            _logger.LogInformation(
                "Liberación crear OK | lote_id={L} usuario={U}", loteId, request.Username);

            return ServiceResult<LiberacionCrearResponse>.Ok(
                new LiberacionCrearResponse(true, code, mensaje, loteId));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error Liberación crear usuario={U}", request.Username);
            return ServiceResult<LiberacionCrearResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion ──────────────────────────────────────────────────

    public async Task<ServiceResult<LiberacionMaterialResponse>> GetMaterialAsync(
        LiberacionRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Liberación material | usuario={U} semanas={N} cliente={C}",
                request.Username, request.Wknames.Count, request.Cliente);

            var json = JsonSerializer.Serialize(new { wkname = request.Wknames });
            var (resumenRows, detalleRows) = await _repo.GetMaterialAsync(
                json, request.Username, request.Cliente, ct);

            var resumen = resumenRows
                .Select(r => (IDictionary<string, object?>)r)
.Select(d => new LiberacionResumenItem
{
    Hoja = d.GetStr("hoja") ?? string.Empty,     // ← NUEVO
    Tipo = d.GetStr("tipo") ?? string.Empty,     // ← NUEVO
    Item = d.GetStr("item") ?? string.Empty,
    Cant = GetDecimal(d.GetValueOrDefault("Cant")),
    Cliente = d.GetStr("cliente") ?? string.Empty
})
                .ToList();

            var detalle = detalleRows
                .Select(r => (IDictionary<string, object?>)r)
                .Select(d => new LiberacionDetalleItem
                {
                    Wkname = d.GetStr("wkname") ?? string.Empty,
                    Tipo = d.GetStr("tipo") ?? string.Empty,
                    Item = d.GetStr("item") ?? string.Empty,
                    QtyOrdered = GetDecimal(d.GetValueOrDefault("qty_ordered")),
                    Cliente = d.GetStr("cliente") ?? string.Empty,
                    Vin = d.GetStr("vin") ?? string.Empty,
                    Hoja = d.GetStr("hoja") ?? string.Empty
                })
                .ToList();

            return ServiceResult<LiberacionMaterialResponse>.Ok(
                new LiberacionMaterialResponse(
                    Ok: true,
                    TotalResumen: resumen.Count,
                    TotalDetalle: detalle.Count,
                    Resumen: resumen,
                    Detalle: detalle));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error Liberación material usuario={U}", request.Username);
            return ServiceResult<LiberacionMaterialResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── GET /api/liberacion/{loteId} ──────────────────────────────────────────

    public async Task<ServiceResult<LiberacionGetResponse>> GetLoteAsync(
        int loteId, CancellationToken ct = default)
    {
        try
        {
            var (loteRows, semanaRows) = await _repo.GetLoteAsync(loteId, ct);

            var loteLista = loteRows.Select(r => (IDictionary<string, object?>)r).ToList();
            var primeraFila = loteLista.FirstOrDefault();

            if (primeraFila is not null && primeraFila.ContainsKey("http_status"))
                return ServiceResult<LiberacionGetResponse>.Fail(
                    404, "Liberación no encontrada.", "LIB_404");

            LoteResumenItem? lote = null;
            if (primeraFila is not null)
            {
                lote = new LoteResumenItem
                {
                    LoteId = Convert.ToInt32(primeraFila.GetValueOrDefault("lote_id") ?? 0),
                    LiberadoPor = primeraFila.GetStr("liberado_por") ?? string.Empty,
                    // 3/11/2026 MF — salia de un .ToString() suelto, que depende
                    // del locale del servidor. Mismo arreglo que CreadoEn.
                    LiberadoEn = Fecha(primeraFila, "liberado_en"),
                    Cliente = primeraFila.GetStr("cliente") ?? string.Empty,
                    TotalSemanas = Convert.ToInt32(primeraFila.GetValueOrDefault("total_semanas") ?? 0),
                    Pendientes = Convert.ToInt32(primeraFila.GetValueOrDefault("pendientes") ?? 0),
                    Estatus = primeraFila.GetStr("estatus") ?? string.Empty,

                    DesactualizadoEn     = Fecha(primeraFila, "desactualizado_en"),
                    DesactualizadoMotivo = primeraFila.GetStr("desactualizado_motivo"),
                    DesactualizadoPor    = primeraFila.GetStr("desactualizado_por"),
                    DesactualizadoVeces  = primeraFila.GetInt("desactualizado_veces") ?? 0
                };
            }

            var semanas = semanaRows
                .Select(r => (IDictionary<string, object?>)r)
                .Select(d => new WkLoteItem
                {
                    Wkname = d.GetStr("wkname") ?? string.Empty,
                    Estatus = d.GetStr("estatus") ?? string.Empty,
                    Fechacorte = FechaCorte(d),
                    Cliente = d.GetStr("cliente") ?? string.Empty,
                    Ingresado = Convert.ToInt32(d.GetValueOrDefault("ingresado") ?? 0) == 1
                })
                .ToList();

            return ServiceResult<LiberacionGetResponse>.Ok(
                new LiberacionGetResponse(true, lote, semanas));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error GetLote lote_id={L}", loteId);
            return ServiceResult<LiberacionGetResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/corte/ingresar ───────────────────────────────────

    public async Task<ServiceResult<CorteIngresarResponse>> IngresarCorteAsync(
            CorteIngresarRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Corte ingresar | lote={L} wkname={W} semana={S} anio={A} usuario={U}",
                request.LoteId, request.Wkname,
                request.Semana, request.Anio, request.Username);

            // El SP Kit_vin_liberacion_ingresar_corte recibe @semana + @anio
            // y consulta SytelineOut (Blank4='312026') internamente
            var rows = await _repo.IngresarCorteAsync(
                request.LoteId, request.Wkname,
                request.Semana, request.Anio,
                request.Username, ct);

            var primera = rows
                .Select(r => (IDictionary<string, object?>)r)
                .FirstOrDefault();

            if (primera is null)
                return ServiceResult<CorteIngresarResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var httpStatus = Convert.ToInt32(primera.GetValueOrDefault("http_status") ?? 500);
            var mensaje = primera.GetStr("message") ?? string.Empty;

            if (httpStatus != 200)
                return ServiceResult<CorteIngresarResponse>.Fail(httpStatus, mensaje, "CORTE_ERR");

            var pendientes = Convert.ToInt32(primera.GetValueOrDefault("semanas_pendientes") ?? -1);
            var fechaDerivada = FechaCorte(primera); // el SP la devuelve si quieres

            return ServiceResult<CorteIngresarResponse>.Ok(
                new CorteIngresarResponse(
                    Ok: true,
                    Mensaje: mensaje,
                    SemanasPendientes: pendientes,
                    Fechacorte: fechaDerivada));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error IngresarCorte lote={L} wkname={W}", request.LoteId, request.Wkname);
            return ServiceResult<CorteIngresarResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/wk/renombrar ──────────────────────────

    public async Task<ServiceResult<WkRenombrarResponse>> WkRenombrarAsync(
            WkRenombrarRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Wk renombrar | wkname={W} usuario={U} confirmar={C} semana={S} expeditado={E}",
                request.Wkname, request.Username, request.Confirmar, request.Semana, request.Expeditado);

            // MF 27/11/2026 (0033) - semana fuera de 1..53: se rechaza aqui con el
            // mismo code que daria el SP, sin ir a la base.
            if (request.Semana is < 1 or > 53)
                return ServiceResult<WkRenombrarResponse>.Fail(
                    400, "La semana debe ser un numero del 1 al 53.", "PARAM_INVALIDO");

            var rows = await _repo.WkRenombrarAsync(
                request.Wkname, request.Username, request.Confirmar, request.Semana, ct,
                expeditado: request.Expeditado);   // MF 08/12/2026 (0049)

            var primera = rows
                .Select(r => (IDictionary<string, object?>)r)
                .FirstOrDefault();

            if (primera is null)
                return ServiceResult<WkRenombrarResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var httpStatus = Convert.ToInt32(primera.GetValueOrDefault("http_status") ?? 500);
            var code = primera.GetStr("code") ?? "ERROR";
            var mensaje = primera.GetStr("message") ?? string.Empty;
            var detalle = primera.GetStr("detalle");

            // El code del SP se pasa tal cual — mismo trato que DUPLICADA en
            // crear — porque el WinForm decide con el: DESTINO_OCUPADO ofrece
            // papelera o merge, FUERA_DE_VENTANA solo explica. Un "RENOMBRAR_ERR"
            // generico obligaria a leer el texto del mensaje para decidir.
            if (httpStatus != 200)
                return ServiceResult<WkRenombrarResponse>.Fail(
                    httpStatus,
                    string.IsNullOrWhiteSpace(detalle) ? mensaje : mensaje + "  ·  " + detalle,
                    code);

            return ServiceResult<WkRenombrarResponse>.Ok(
                new WkRenombrarResponse(
                    Ok: true,
                    Code: code,
                    Mensaje: mensaje,
                    Wkname: primera.GetStr("wkname"),
                    NombreNuevo: primera.GetStr("nombre_nuevo"),
                    Detalle: detalle,
                    Hermanas: primera.GetStr("hermanas")));   // MF 27/11/2026 (0033)
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error WkRenombrar wkname={W}", request.Wkname);
            return ServiceResult<WkRenombrarResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/wk/papelera ───────────────────────────

    public async Task<ServiceResult<WkPapeleraResponse>> WkPapeleraAsync(
            WkPapeleraRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Wk papelera | wkname={W} accion={A} usuario={U} confirmar={C}",
                request.Wkname, request.Accion, request.Username, request.Confirmar);

            var rows = await _repo.WkPapeleraAsync(
                request.Wkname, request.Username, request.Motivo,
                request.Accion, request.Confirmar, ct);

            var primera = rows
                .Select(r => (IDictionary<string, object?>)r)
                .FirstOrDefault();

            if (primera is null)
                return ServiceResult<WkPapeleraResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var httpStatus = Convert.ToInt32(primera.GetValueOrDefault("http_status") ?? 500);
            var code = primera.GetStr("code") ?? "ERROR";
            var mensaje = primera.GetStr("message") ?? string.Empty;
            var detalle = primera.GetStr("detalle");

            if (httpStatus != 200)
                return ServiceResult<WkPapeleraResponse>.Fail(
                    httpStatus,
                    string.IsNullOrWhiteSpace(detalle) ? mensaje : mensaje + "  ·  " + detalle,
                    code);

            // TIENE_MACRO viene con 200 a proposito: no es un error, es un alto
            // que el front tiene que volver a preguntar. Si saliera 409 el
            // WinForm lo pintaria como falla y nadie podria continuar.
            return ServiceResult<WkPapeleraResponse>.Ok(
                new WkPapeleraResponse(
                    Ok: true,
                    Code: code,
                    Mensaje: mensaje,
                    Wkname: primera.GetStr("wkname"),
                    EstatusNuevo: primera.GetStr("estatus_nuevo"),
                    Detalle: detalle,
                    // Convert.ToBoolean y NO GetInt: el helper de la casa esta
                    // probado sobre columnas int — en el selector, liberada y
                    // en_ventana salen de un CASE THEN 0 ELSE 1 — y esta
                    // columna es bit de verdad. Si GetInt no reconoce un bool
                    // devuelve null, el ?? 0 lo vuelve false y el alto por
                    // macro generada desaparece sin que nadie se entere: justo
                    // la bandera que no se puede perder en silencio.
                    RequiereConfirmacionFuerte: Convert.ToBoolean(
                        primera.GetValueOrDefault("requiere_confirmacion_fuerte") ?? false)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error WkPapelera wkname={W} accion={A}",
                request.Wkname, request.Accion);
            return ServiceResult<WkPapeleraResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/wk/premerge ───────────────────────────

    public async Task<ServiceResult<WkPremergeResponse>> WkPremergeAsync(
            WkPremergeRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Wk premerge | base={B} merge={M} usuario={U} confirmar={C}",
                request.WkBase, request.WkMerge, request.Username, request.Confirmar);

            var rows = await _repo.WkPremergeAsync(
                request.WkBase, request.WkMerge, request.Username, request.Confirmar, ct);

            var primera = rows
                .Select(r => (IDictionary<string, object?>)r)
                .FirstOrDefault();

            if (primera is null)
                return ServiceResult<WkPremergeResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var httpStatus = Convert.ToInt32(primera.GetValueOrDefault("http_status") ?? 500);
            var code = primera.GetStr("code") ?? "ERROR";
            var mensaje = primera.GetStr("message") ?? string.Empty;
            var detalle = primera.GetStr("detalle");

            // Mismo trato que renombrar: el code del SP pasa tal cual, porque
            // el WinForm decide con el (YA_CORTADOS y TRASLAPE mandan a la
            // papelera; CARGAS_DISTINTAS a revisar cual sobra).
            if (httpStatus != 200)
                return ServiceResult<WkPremergeResponse>.Fail(
                    httpStatus,
                    string.IsNullOrWhiteSpace(detalle) ? mensaje : mensaje + "  ·  " + detalle,
                    code);

            return ServiceResult<WkPremergeResponse>.Ok(
                new WkPremergeResponse(
                    Ok: true,
                    Code: code,
                    Mensaje: mensaje,
                    WknameFinal: primera.GetStr("wkname_final"),
                    Detalle: detalle));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error WkPremerge base={B} merge={M}",
                request.WkBase, request.WkMerge);
            return ServiceResult<WkPremergeResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/wk/sacar-cortados ─────────────────────

    public async Task<ServiceResult<WkSacarCortadosResponse>> WkSacarCortadosAsync(
            WkSacarCortadosRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Wk sacar cortados | wkname={W} usuario={U} confirmar={C}",
                request.Wkname, request.Username, request.Confirmar);

            var rows = await _repo.WkSacarCortadosAsync(
                request.Wkname, request.Username, request.Confirmar, ct);

            var primera = rows
                .Select(r => (IDictionary<string, object?>)r)
                .FirstOrDefault();

            if (primera is null)
                return ServiceResult<WkSacarCortadosResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var httpStatus = Convert.ToInt32(primera.GetValueOrDefault("http_status") ?? 500);
            var code = primera.GetStr("code") ?? "ERROR";
            var mensaje = primera.GetStr("message") ?? string.Empty;
            var detalle = primera.GetStr("detalle");

            if (httpStatus != 200)
                return ServiceResult<WkSacarCortadosResponse>.Fail(
                    httpStatus,
                    string.IsNullOrWhiteSpace(detalle) ? mensaje : mensaje + "  ·  " + detalle,
                    code);

            return ServiceResult<WkSacarCortadosResponse>.Ok(
                new WkSacarCortadosResponse(
                    Ok: true,
                    Code: code,
                    Mensaje: mensaje,
                    Wkname: primera.GetStr("wkname"),
                    Detalle: detalle));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error WkSacarCortados wkname={W}", request.Wkname);
            return ServiceResult<WkSacarCortadosResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/wk/mover ──────────────────────────────

    public async Task<ServiceResult<WkMoverResponse>> WkMoverAsync(
            WkMoverRequest request, CancellationToken ct = default)
    {
        try
        {
            // El SP recibe los ids separados por coma: se limpian aqui para
            // que un espacio o un renglon vacio no se vuelvan un id.
            var ids = string.Join(",", (request.Ids ?? Array.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .Distinct());

            _logger.LogInformation(
                "Wk mover | origen={O} destino={D} nueva={N} porCamion={P} hermanas={H} ids={I} usuario={U} confirmar={C}",
                request.Origen, request.Destino, request.SemanaNueva, request.PorCamion,
                request.IncluirHermanas, ids, request.Username, request.Confirmar);

            var rows = await _repo.WkMoverAsync(
                request.Origen, ids, request.Username, request.Destino, request.SemanaNueva,
                request.PorCamion, request.IncluirHermanas, request.Confirmar, ct);

            var primera = rows
                .Select(r => (IDictionary<string, object?>)r)
                .FirstOrDefault();

            if (primera is null)
                return ServiceResult<WkMoverResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var httpStatus = Convert.ToInt32(primera.GetValueOrDefault("http_status") ?? 500);
            var code = primera.GetStr("code") ?? "ERROR";
            var mensaje = primera.GetStr("message") ?? string.Empty;
            var hermanas = primera.GetStr("hermanas");
            var detalle = primera.GetStr("detalle");

            if (httpStatus != 200)
            {
                // Las negativas viajan como ErrorResponse (mensaje + codigo): lo
                // que explica el rechazo (las hermanas en HERMANA_AMBIGUA, los
                // VINs en YA_CORTADOS) va pegado al mensaje para no perderlo.
                var texto = mensaje;
                if (!string.IsNullOrWhiteSpace(hermanas)) texto += "  ·  hermanas: " + hermanas;
                if (!string.IsNullOrWhiteSpace(detalle)) texto += "  ·  " + detalle;
                return ServiceResult<WkMoverResponse>.Fail(httpStatus, texto, code);
            }

            return ServiceResult<WkMoverResponse>.Ok(
                new WkMoverResponse(
                    Ok: true,
                    Code: code,
                    Mensaje: mensaje,
                    WknameOrigen: primera.GetStr("wkname_origen"),
                    WknameDestino: primera.GetStr("wkname_destino"),
                    Hermanas: hermanas,
                    Detalle: detalle));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error WkMover origen={O}", request.Origen);
            return ServiceResult<WkMoverResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/wk/liberar-piso · MF 02/12/2026 (0037) ──

    public async Task<ServiceResult<WkPisoResponse>> WkLiberarPisoAsync(
            WkLiberarPisoRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Wk liberar piso | wkname={W} usuario={U} confirmar={C} forzar={F} motivo={M}",
                request.Wkname, request.Username, request.Confirmar, request.Forzar, request.Motivo);

            var rows = await _repo.WkLiberarPisoAsync(
                request.Wkname, request.Username, request.Confirmar,
                request.Forzar, request.Motivo, ct);

            return LeerRespuestaPiso(rows);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error WkLiberarPiso wkname={W}", request.Wkname);
            return ServiceResult<WkPisoResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/wk/retirar-piso · MF 02/12/2026 (0037) ──

    public async Task<ServiceResult<WkPisoResponse>> WkRetirarPisoAsync(
            WkRetirarPisoRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Wk retirar piso | wkname={W} usuario={U} confirmar={C} motivo={M}",
                request.Wkname, request.Username, request.Confirmar, request.Motivo);

            var rows = await _repo.WkRetirarPisoAsync(
                request.Wkname, request.Username, request.Confirmar, request.Motivo, ct);

            return LeerRespuestaPiso(rows);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error WkRetirarPiso wkname={W}", request.Wkname);
            return ServiceResult<WkPisoResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/wk/mover-macro · MF 02/12/2026 (0041) ──

    /// <summary>
    /// Igual que WkMoverAsync (mismo request, misma respuesta: asi el BOSS usa
    /// el mismo dialogo de Pre-Corte) pero contra Kit_vin_wk_mover_macro.
    /// IncluirHermanas no aplica: con macro las hermanas se mueven aparte, y el
    /// SP las reporta como "NO se puede mover junto".
    /// </summary>
    public async Task<ServiceResult<WkMoverResponse>> WkMoverMacroAsync(
            WkMoverRequest request, CancellationToken ct = default)
    {
        try
        {
            var ids = string.Join(",", (request.Ids ?? Array.Empty<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .Distinct());

            _logger.LogInformation(
                "Wk mover-macro | origen={O} destino={D} nueva={N} porCamion={P} ids={I} usuario={U} confirmar={C}",
                request.Origen, request.Destino, request.SemanaNueva, request.PorCamion,
                ids, request.Username, request.Confirmar);

            var rows = await _repo.WkMoverMacroAsync(
                request.Origen, ids, request.Username, request.Destino, request.SemanaNueva,
                request.PorCamion, request.Confirmar, ct);

            var primera = rows
                .Select(r => (IDictionary<string, object?>)r)
                .FirstOrDefault();

            if (primera is null)
                return ServiceResult<WkMoverResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var httpStatus = primera.GetInt("http_status") ?? 500;
            var code = primera.GetStr("code") ?? "ERROR";
            var mensaje = primera.GetStr("message") ?? string.Empty;
            var hermanas = primera.GetStr("hermanas");
            var detalle = primera.GetStr("detalle");

            if (httpStatus != 200)
            {
                var texto = mensaje;
                if (!string.IsNullOrWhiteSpace(detalle)) texto += "  ·  " + detalle;
                return ServiceResult<WkMoverResponse>.Fail(httpStatus, texto, code);
            }

            return ServiceResult<WkMoverResponse>.Ok(
                new WkMoverResponse(
                    Ok: true,
                    Code: code,
                    Mensaje: mensaje,
                    WknameOrigen: primera.GetStr("wkname_origen"),
                    WknameDestino: primera.GetStr("wkname_destino"),
                    Hermanas: hermanas,
                    Detalle: detalle));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error WkMoverMacro origen={O}", request.Origen);
            return ServiceResult<WkMoverResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/wk/merge · MF 02/12/2026 (0039) ─────────

    public async Task<ServiceResult<WkMergeResponse>> WkMergeAsync(
            WkMergeRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Wk merge | base={B} merge={M} final={F} usuario={U} confirmar={C}",
                request.WkBase, request.WkMerge, request.WknameFinal, request.Username, request.Confirmar);

            var grids = await _repo.WkMergeAsync(
                request.WkBase, request.WkMerge, request.Username,
                string.IsNullOrWhiteSpace(request.WknameFinal) ? null : request.WknameFinal.Trim(),
                request.Confirmar, ct);

            // La respuesta del merge es el PRIMER result set que trae http_status.
            // Lo de antes (si hay) es de crea_db; lo de despues, en
            // MERGE_INCOMPLETO, es la lista de arneses que faltan.
            int iEstado = -1;
            for (int i = 0; i < grids.Count; i++)
            {
                var f = grids[i].Select(r => (IDictionary<string, object?>)r).FirstOrDefault();
                if (f is not null && f.GetInt("http_status") is not null) { iEstado = i; break; }
            }

            if (iEstado < 0)
                return ServiceResult<WkMergeResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var primera = (IDictionary<string, object?>)grids[iEstado][0];
            var httpStatus = primera.GetInt("http_status") ?? 500;
            var code = primera.GetStr("code") ?? "ERROR";
            var mensaje = primera.GetStr("message") ?? string.Empty;
            var detalle = primera.GetStr("detalle");

            if (httpStatus != 200)
            {
                var texto = mensaje;
                if (!string.IsNullOrWhiteSpace(detalle)) texto += "  ·  " + detalle;

                // MERGE_INCOMPLETO: el siguiente result set dice que arneses
                // faltan y en cuantos camiones. Sin esto Scheduling veria "se
                // revirtio" sin saber que buscar.
                if (code == "MERGE_INCOMPLETO" && iEstado + 1 < grids.Count)
                {
                    var faltan = grids[iEstado + 1]
                        .Select(r => (IDictionary<string, object?>)r)
                        .Take(30)
                        .Select(d => $"{d.GetStr("arnes_faltante")} ({d.GetStr("semana_que_perdio")}, {d.GetInt("camiones_afectados") ?? 0} camiones)")
                        .ToList();
                    if (faltan.Count > 0) texto += "  ·  faltan: " + string.Join(", ", faltan);
                }
                return ServiceResult<WkMergeResponse>.Fail(httpStatus, texto, code);
            }

            string? wkFinal;
            if (code == "SIMULACION")
                wkFinal = primera.GetStr("wkname_final_sugerido");
            else
            {
                wkFinal = primera.GetStr("wkFinal");
                detalle = $"{primera.GetInt("total_vins") ?? 0} VINs · {primera.GetInt("total_camiones") ?? 0} camiones · "
                        + $"{primera.GetInt("grupos") ?? 0} grupos · {primera.GetInt("filas_de_base") ?? 0} + "
                        + $"{primera.GetInt("filas_de_merge") ?? 0} renglones · {primera.GetInt("vines_renombradas") ?? 0} Vines renombradas";
            }

            return ServiceResult<WkMergeResponse>.Ok(
                new WkMergeResponse(
                    Ok: true,
                    Code: code,
                    Mensaje: mensaje,
                    WkBase: primera.GetStr("wkBase") ?? request.WkBase,
                    WkMerge: primera.GetStr("wkMerge") ?? request.WkMerge,
                    WknameFinal: wkFinal,
                    Detalle: detalle));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error WkMerge base={B} merge={M}", request.WkBase, request.WkMerge);
            return ServiceResult<WkMergeResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    /// <summary>
    /// MF 02/12/2026 (0037) — los dos SPs regresan las mismas columnas en todas
    /// sus ramas. Falla cerrado: sin filas o sin http_status es 500, nunca un
    /// "liberada" inventado aqui (el error B6 de AprobarSemana: un falso OK
    /// aqui seria que el piso crea que tiene una semana que no tiene).
    /// </summary>
    private static ServiceResult<WkPisoResponse> LeerRespuestaPiso(IEnumerable<dynamic> rows)
    {
        var primera = rows
            .Select(r => (IDictionary<string, object?>)r)
            .FirstOrDefault();

        if (primera is null)
            return ServiceResult<WkPisoResponse>.Fail(
                500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

        var httpStatus = primera.GetInt("http_status") ?? 500;
        var code = primera.GetStr("code") ?? "ERROR";
        var mensaje = primera.GetStr("message") ?? string.Empty;
        var detalle = primera.GetStr("detalle");
        var hermanas = primera.GetStr("hermanas");

        if (httpStatus != 200)
        {
            // Lo que explica el rechazo (los arneses que faltan, los grupos
            // mezclados, los escaneos) va pegado al mensaje para no perderlo.
            // El front decide por el codigo si ofrece forzar con motivo.
            var texto = mensaje;
            if (!string.IsNullOrWhiteSpace(detalle)) texto += "  ·  " + detalle;
            return ServiceResult<WkPisoResponse>.Fail(httpStatus, texto, code);
        }

        return ServiceResult<WkPisoResponse>.Ok(
            new WkPisoResponse(
                Ok: true,
                Code: code,
                Mensaje: mensaje,
                Wkname: primera.GetStr("wkname"),
                EstatusNuevo: primera.GetStr("estatus_nuevo"),
                Detalle: detalle,
                Hermanas: hermanas,
                Faltantes: primera.GetInt("faltantes") ?? 0,
                GruposMezclados: primera.GetInt("grupos_mezclados") ?? 0,
                // Convert.ToBoolean y no GetInt: es bit de verdad (mismo caso
                // que requiere_confirmacion_fuerte de la papelera).
                RequiereMotivo: Convert.ToBoolean(
                    primera.GetValueOrDefault("requiere_motivo") ?? false)));
    }

    // ── GET /api/liberacion/wk/camiones ────────────────────────────

    public async Task<ServiceResult<WkCamionesResponse>> WkCamionesAsync(
            string wkname, CancellationToken ct = default)
    {
        try
        {
            var rows = await _repo.WkCamionesAsync(wkname, ct);
            var lista = rows
                .Select(r => (IDictionary<string, object?>)r)
                .Select(d => new WkCamionItem
                {
                    Camion = d.GetStr("camion") ?? string.Empty,
                    Vin = d.GetStr("vin") ?? string.Empty,
                    DueDate = d.GetStr("due_date"),   // ya viene como texto yyyy-MM-dd
                    Modelo = d.GetStr("modelo"),
                    Grupo = d.GetStr("grupo")
                })
                .ToList();

            return ServiceResult<WkCamionesResponse>.Ok(
                new WkCamionesResponse(true, wkname, lista.Count, lista));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error WkCamiones wkname={W}", wkname);
            return ServiceResult<WkCamionesResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── GET /api/liberacion/buscar-vin ─────────────────────────────

    public async Task<ServiceResult<BuscarVinResponse>> BuscarVinAsync(
            string q, CancellationToken ct = default)
    {
        try
        {
            var rows = await _repo.BuscarVinAsync(q, ct);
            var lista = rows
                .Select(r => (IDictionary<string, object?>)r)
                .Select(d => new BuscarVinItem
                {
                    Fuente = d.GetStr("fuente") ?? string.Empty,
                    Wkname = d.GetStr("wkname") ?? string.Empty,
                    Vin = d.GetStr("vin") ?? string.Empty,
                    Estatus = d.GetStr("estatus"),
                    Lote = d.GetInt("lote"),
                    Fechacorte = FechaCorte(d),
                    Grupo = d.GetStr("grupo"),
                    Locacion = d.GetStr("locacion"),
                    LocacionDesc = d.GetStr("locacion_desc"),
                    Arneses = d.GetInt("arneses"),
                    Escaneados = d.GetInt("escaneados"),
                    Entregados = d.GetInt("entregados"),
                    Carga = d.GetStr("carga"),        // ya viene como texto yyyy-MM-dd
                    DueDate = d.GetStr("due_date"),   // idem
                    Modelo = d.GetStr("modelo"),
                    Texto = d.GetStr("texto") ?? string.Empty
                })
                .ToList();

            _logger.LogInformation("BuscarVin | q={Q} resultados={N}", q, lista.Count);

            return ServiceResult<BuscarVinResponse>.Ok(
                new BuscarVinResponse(true, q, lista.Count, lista));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error BuscarVin q={Q}", q);
            return ServiceResult<BuscarVinResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── GET /api/liberacion/ultima-carga ───────────────────────────

    public async Task<ServiceResult<UltimaCargaResponse>> UltimaCargaAsync(CancellationToken ct = default)
    {
        try
        {
            var primera = (await _repo.UltimaCargaAsync(ct))
                .Select(r => (IDictionary<string, object?>)r)
                .FirstOrDefault();

            if (primera is null)
                return ServiceResult<UltimaCargaResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var vines = primera.GetValueOrDefault("micro_vines");
            return ServiceResult<UltimaCargaResponse>.Ok(
                new UltimaCargaResponse(
                    Ok: true,
                    Texto: primera.GetStr("texto") ?? string.Empty,
                    JobEn: primera.GetStr("job_en"),
                    JobSemana: primera.GetStr("job_semana"),
                    JobDetalle: primera.GetStr("job_detalle"),
                    MicroEn: primera.GetStr("micro_en"),
                    MicroEstado: primera.GetStr("micro_estado"),
                    MicroUsuario: primera.GetStr("micro_usuario"),
                    MicroVines: vines is null or DBNull ? null : Convert.ToInt32(vines),
                    MicroMensaje: primera.GetStr("micro_mensaje")));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error UltimaCarga");
            return ServiceResult<UltimaCargaResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }


    // ── GET /api/liberacion/list ──────────────────────────────────────────────

    public async Task<ServiceResult<LiberacionListResponse>> LiberacionListAsync(
        string cliente, CancellationToken ct = default)
    {
        try
        {
            var rows = await _repo.LiberacionListAsync(cliente, ct);
            var resultados = rows
                .Select(r => (IDictionary<string, object?>)r)
                .Select(d => new LoteResumenItem
                {
                    LoteId = Convert.ToInt32(d.GetValueOrDefault("lote_id") ?? 0),
                    LiberadoPor = d.GetStr("liberado_por") ?? string.Empty,
                    LiberadoEn = d.GetValueOrDefault("liberado_en")?.ToString(),
                    Cliente = d.GetStr("cliente") ?? string.Empty,
                    TotalSemanas = Convert.ToInt32(d.GetValueOrDefault("total_semanas") ?? 0),
                    Pendientes = Convert.ToInt32(d.GetValueOrDefault("pendientes") ?? 0),
                    Estatus = d.GetStr("estatus") ?? string.Empty
                })
                .ToList();

            return ServiceResult<LiberacionListResponse>.Ok(
                new LiberacionListResponse(true, resultados.Count, resultados));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error LiberacionList cliente={C}", cliente);
            return ServiceResult<LiberacionListResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── Helper ────────────────────────────────────────────────────────────────

    private static decimal GetDecimal(object? val)
    {
        if (val is null || val is DBNull) return 0m;
        return val switch
        {
            decimal d => d,
            double v => (decimal)v,
            float f => (decimal)f,
            _ => decimal.TryParse(val.ToString(), out var p) ? p : 0m
        };
    }
    // ── GET /api/liberacion/fechacorte ────────────────────────────────────────

    public async Task<ServiceResult<FechaCorteDerivadaResponse>> GetFechaCorteAsync(
        int semana, int anio, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "GetFechaCorte | semana={S} anio={A}", semana, anio);

            var fecha = await _repo.GetFechaCorteAsync(semana, anio, ct);

            if (fecha is null)
            {
                _logger.LogInformation(
                    "GetFechaCorte | Sin corte para semana={S} anio={A}", semana, anio);

                return ServiceResult<FechaCorteDerivadaResponse>.Ok(
                    new FechaCorteDerivadaResponse(
                        Ok: false,
                        Semana: semana,
                        Anio: anio,
                        Fechacorte: null,
                        Mensaje: $"Sin corte en SytelineOut para semana {semana} / {anio}. " +
                                    "El corte aún no ha ocurrido."));
            }

            string fechaStr = fecha.Value.ToString("yyyy-MM-dd");

            _logger.LogInformation(
                "GetFechaCorte OK | semana={S} anio={A} fecha={F}",
                semana, anio, fechaStr);

            return ServiceResult<FechaCorteDerivadaResponse>.Ok(
                new FechaCorteDerivadaResponse(
                    Ok: true,
                    Semana: semana,
                    Anio: anio,
                    Fechacorte: fechaStr,
                    Mensaje: $"FechaCorte derivada de SytelineOut: {fechaStr}"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error GetFechaCorte semana={S} anio={A}", semana, anio);

            return ServiceResult<FechaCorteDerivadaResponse>.Fail(
                500, "Error al consultar SytelineOut.", ErrorCodes.Kiteo500);
        }
    }

    // ── POST /api/liberacion/{loteId}/snapshot ────────────────────────────────

    public async Task<ServiceResult<LiberacionSnapshotGuardarResponse>> GuardarSnapshotAsync(
        int loteId, LiberacionSnapshotRequest request, CancellationToken ct = default)
    {
        try
        {
            _logger.LogInformation(
                "Snapshot liberación | lote={L} usuario={U} items={N}",
                loteId, request.Username, request.Items.Count);

            // El ORDEN del array ES el orden de las filas del Excel — el SP lo
            // conserva con el [key] de OPENJSON. No reordenar aquí.
            var json = JsonSerializer.Serialize(new
            {
                items = request.Items.Select(i => new
                {
                    hoja    = i.Hoja,
                    tipo    = i.Tipo ?? string.Empty,
                    item    = i.Item,
                    cant    = i.Cant,
                    cliente = i.Cliente
                })
            });

            var rows = await _repo.GuardarSnapshotAsync(
                loteId, request.Username, json,
                request.Destinatarios, request.WkEtiqueta,
                request.Cliente, request.Archivo, ct);

            var primera = rows.Select(r => (IDictionary<string, object?>)r).FirstOrDefault();
            if (primera is null)
                return ServiceResult<LiberacionSnapshotGuardarResponse>.Fail(
                    500, "El SP no devolvió respuesta.", ErrorCodes.Kiteo500);

            var httpStatus = Convert.ToInt32(primera.GetValueOrDefault("http_status") ?? 500);
            var code       = primera.GetStr("code") ?? string.Empty;
            var mensaje    = primera.GetStr("message") ?? string.Empty;
            var total      = Convert.ToInt32(primera.GetValueOrDefault("total_items") ?? 0);

            if (httpStatus != 200)
            {
                _logger.LogWarning(
                    "Snapshot {Code} | lote={L} usuario={U}", code, loteId, request.Username);
                return ServiceResult<LiberacionSnapshotGuardarResponse>.Fail(
                    httpStatus, mensaje, code);
            }

            _logger.LogInformation(
                "Snapshot OK | lote={L} items={N} archivo={A}",
                loteId, total, request.Archivo);

            return ServiceResult<LiberacionSnapshotGuardarResponse>.Ok(
                new LiberacionSnapshotGuardarResponse(true, code, mensaje, total));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error guardando snapshot lote={L}", loteId);
            return ServiceResult<LiberacionSnapshotGuardarResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── GET /api/liberacion/{loteId}/snapshot ─────────────────────────────────

    public async Task<ServiceResult<LiberacionSnapshotGetResponse>> GetSnapshotAsync(
        int loteId, CancellationToken ct = default)
    {
        try
        {
            var (loteRows, resumenRows, semanaRows) = await _repo.GetSnapshotAsync(loteId, ct);

            var primera = loteRows
                .Select(r => (IDictionary<string, object?>)r)
                .FirstOrDefault();

            if (primera is null || primera.ContainsKey("http_status"))
                return ServiceResult<LiberacionSnapshotGetResponse>.Fail(
                    404, "Lote no encontrado.", "LIB_404");

            var cabecera = new LiberacionSnapshotCabecera
            {
                LoteId        = Convert.ToInt32(primera.GetValueOrDefault("lote_id") ?? 0),
                LiberadoPor   = primera.GetStr("liberado_por") ?? string.Empty,
                LiberadoEn    = Fecha(primera, "liberado_en"),
                EnviadoEn     = Fecha(primera, "enviado_en"),
                EnviadoPor    = primera.GetStr("enviado_por"),
                Destinatarios = primera.GetStr("destinatarios"),
                WkEtiqueta    = primera.GetStr("wk_etiqueta"),
                Cliente       = primera.GetStr("cliente"),
                Archivo       = primera.GetStr("archivo"),
                TotalItems    = Convert.ToInt32(primera.GetValueOrDefault("total_items") ?? 0),
                Estatus       = primera.GetStr("estatus") ?? string.Empty,
                TotalSemanas  = Convert.ToInt32(primera.GetValueOrDefault("total_semanas") ?? 0),

                DesactualizadoEn     = Fecha(primera, "desactualizado_en"),
                DesactualizadoMotivo = primera.GetStr("desactualizado_motivo"),
                DesactualizadoPor    = primera.GetStr("desactualizado_por"),
                DesactualizadoVeces  = primera.GetInt("desactualizado_veces") ?? 0
            };

            var resumen = resumenRows
                .Select(r => (IDictionary<string, object?>)r)
                .Select(d => new LiberacionSnapshotItem
                {
                    Hoja    = d.GetStr("hoja") ?? string.Empty,
                    Tipo    = d.GetStr("tipo") ?? string.Empty,
                    Item    = d.GetStr("item") ?? string.Empty,
                    Cant    = Convert.ToInt32(d.GetValueOrDefault("cant") ?? 0),
                    Cliente = d.GetStr("cliente") ?? string.Empty
                })
                .ToList();

            var semanas = semanaRows
                .Select(r => (IDictionary<string, object?>)r)
                .Select(d => new LiberacionSnapshotSemana
                {
                    Wkname     = d.GetStr("wkname") ?? string.Empty,
                    Estatus    = d.GetStr("estatus") ?? string.Empty,
                    Fechacorte = FechaCorte(d)
                })
                .ToList();

            return ServiceResult<LiberacionSnapshotGetResponse>.Ok(
                new LiberacionSnapshotGetResponse(true, cabecera, resumen, semanas));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error leyendo snapshot lote={L}", loteId);
            return ServiceResult<LiberacionSnapshotGetResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }

    // ── GET /api/liberacion/historial ─────────────────────────────────────────

    public async Task<ServiceResult<LiberacionHistorialResponse>> HistorialAsync(
        string cliente, int top, CancellationToken ct = default)
    {
        try
        {
            var rows = await _repo.HistorialAsync(cliente, top, ct);

            var resultados = rows
                .Select(r => (IDictionary<string, object?>)r)
                .Select(d => new LiberacionHistorialItem
                {
                    LoteId       = Convert.ToInt32(d.GetValueOrDefault("lote_id") ?? 0),
                    WkEtiqueta   = d.GetStr("wk_etiqueta"),
                    Cliente      = d.GetStr("cliente"),
                    EnviadoEn    = Fecha(d, "enviado_en"),
                    EnviadoPor   = d.GetStr("enviado_por"),
                    TotalItems   = Convert.ToInt32(d.GetValueOrDefault("total_items") ?? 0),
                    Archivo      = d.GetStr("archivo"),
                    Estatus      = d.GetStr("estatus") ?? string.Empty,
                    TotalSemanas = Convert.ToInt32(d.GetValueOrDefault("total_semanas") ?? 0),

                    DesactualizadoEn     = Fecha(d, "desactualizado_en"),
                    DesactualizadoMotivo = d.GetStr("desactualizado_motivo"),
                    DesactualizadoPor    = d.GetStr("desactualizado_por"),
                    DesactualizadoVeces  = d.GetInt("desactualizado_veces") ?? 0
                })
                .ToList();

            return ServiceResult<LiberacionHistorialResponse>.Ok(
                new LiberacionHistorialResponse(true, resultados.Count, resultados));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en historial de liberaciones cliente={C}", cliente);
            return ServiceResult<LiberacionHistorialResponse>.Fail(
                500, "Error interno.", ErrorCodes.Kiteo500);
        }
    }
}