using ApiKiteo.API.Configuration;
using ApiKiteo.API.Infrastructure.Database;
using ApiKiteo.API.Repositories.Interfaces;
using Dapper;
using Microsoft.Extensions.Options;
using System.Data;

namespace ApiKiteo.API.Repositories.Implementations;

public sealed class LiberacionRepository : ILiberacionRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly StoredProceduresOptions _sp;

    public LiberacionRepository(
        IDbConnectionFactory db,
        IOptions<StoredProceduresOptions> sp)
    {
        _db = db;
        _sp = sp.Value;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> GetSemanasAsync(
        string estatus = "PendienteCorte", string cliente = "TODOS",
        bool incluirSinCargaActual = false,
        CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.LiberacionSemanas,
            // El nombre del parametro es el del SP, no el de C#: Dapper mapea
            // por nombre y un @incluir_sin_carga_actual que no llega se queda
            // en su default 0 sin avisar.
            new { estatus, cliente,
                  incluir_sin_carga_actual = incluirSinCargaActual },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> CrearLoteAsync(
        string jsonWknames, string username, bool sobreescribir,
        CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.LiberacionCrear,
            new { username, jsonwks = jsonWknames, sobreescribir },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<dynamic> Resumen, IEnumerable<dynamic> Detalle)> GetMaterialAsync(
        string jsonWknames, string username, string cliente,
        CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();

        // El SP ahora SIEMPRE devuelve 2 result sets — GridReader requerido.
        // Timeout generoso — incluye carga del lado TBB (CombinedOverlays).
        using var grid = await conn.QueryMultipleAsync(
            _sp.WksLiberacion,
            new { username, jsonwks = jsonWknames, cliente },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 120);

        var resumen = await grid.ReadAsync<dynamic>();
        var detalle = await grid.ReadAsync<dynamic>();

        return (resumen, detalle);
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<dynamic> Lote, IEnumerable<dynamic> Semanas)> GetLoteAsync(
        int loteId, CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();

        using var grid = await conn.QueryMultipleAsync(
            _sp.LiberacionGet,
            new { lote_id = loteId },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);

        var lote = await grid.ReadAsync<dynamic>();
        var semanas = await grid.ReadAsync<dynamic>();

        return (lote, semanas);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> IngresarCorteAsync(
        int loteId, string wkname, int semana, int anio, string username,
        CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        // MF 22/12/2026 (0053) — el SP solo registra lo que SI guarda
        // (IngresoCorte); cuando rechaza (400/409: SEMANA_NO_COINCIDE,
        // SEMANA_EN_PAPELERA, CORTE_NO_ES_DEL_LOTE...) no quedaba rastro y Corte
        // solo lo veia en rojo en lblStatus. Ahora queda en la bitacora. Antes:
        //   return await conn.QueryAsync(...);
        var rows = (await conn.QueryAsync(
            _sp.CorteIngresar,                              // ← _sp.CorteIngresar
            new { lote_id = loteId, wkname, semana, anio, username },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30)).ToList();

        var primera = rows.Select(r => (IDictionary<string, object?>)r).FirstOrDefault();
        if (primera is not null)
        {
            primera.TryGetValue("http_status", out var st);
            var status = st is null ? 500 : Convert.ToInt32(st);
            if (status != 200)
            {
                primera.TryGetValue("code", out var code);
                primera.TryGetValue("message", out var message);
                await BitacoraAsync("Kit_vin_corte_ingresar", "CORTE_RECHAZADO", username, wkname,
                    $"lote {loteId} | {wkname} | semana {semana}/{anio} | {status} {code} | {message}");
            }
        }
        return rows;
    }

    /// <summary>
    /// MF 22/12/2026 (0053) — anota en Boss_transactions (Kit_bitacora_registrar,
    /// script 304). Conexion propia, y la bitacora nunca tumba al que llama.
    /// </summary>
    // MF 22/12/2026 (0053) — nombre fijo A PROPOSITO, no en StoredProcedures:
    // asi no hay que tocar el appsettings del servidor para que funcione.
    private const string BitacoraSp = "dbo.Kit_bitacora_registrar";   // script 304

    private async Task BitacoraAsync(string tabla, string transaccion, string? usuario,
        string? valor, string? comentario)
    {
        try
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                BitacoraSp,
                new { tabla, transaccion, usuario, valor, comentario },
                commandType: CommandType.StoredProcedure,
                commandTimeout: 15);
        }
        catch
        {
            /* la bitacora nunca tumba al que llama */
        }
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> WkRenombrarAsync(
        string wkname, string username, bool confirmar,
        int? semana = null,
        CancellationToken ct = default,
        bool expeditado = false)
    {
        using var conn = _db.CreateConnection();
        // MF 27/11/2026 (0033) - @semana solo se manda cuando viene: asi esta
        // API funciona tambien contra el SP de antes del 258 (que no la tiene).
        // MF 08/12/2026 (0049) - igual @expeditado: solo cuando es true, para no
        // romper contra el SP de antes del 283. Antes:
        //   object parametros = semana is null
        //       ? new { wkname, usuario = username, confirmar }
        //       : new { wkname, usuario = username, confirmar, semana };
        var parametros = new DynamicParameters(new { wkname, usuario = username, confirmar });
        if (semana is not null) parametros.Add("semana", semana);
        if (expeditado) parametros.Add("expeditado", true);
        return await conn.QueryAsync(
            _sp.WkRenombrar,
            parametros,
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> WkPapeleraAsync(
        string wkname, string username, string? motivo, string accion,
        bool confirmar, CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.WkPapelera,
            new { wkname, usuario = username, motivo, accion, confirmar },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> WkPremergeAsync(
        string wkBase, string wkMerge, string username, bool confirmar,
        CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        // 60 y no 30: repunta Vines de TODAS las cargas de las dos semanas.
        return await conn.QueryAsync(
            _sp.WkPremerge,
            new { wkBase, wkMerge, usuario = username, confirmar },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 60);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> WkSacarCortadosAsync(
        string wkname, string username, bool confirmar,
        CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.WkSacarCortados,
            new { wkname, usuario = username, confirmar },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 60);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> WkMoverAsync(
        string origen, string ids, string username, string? destino,
        string? semanaNueva, bool porCamion, bool incluirHermanas, bool confirmar,
        CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.WkMover,
            new
            {
                origen, ids, usuario = username, destino,
                semana_nueva = semanaNueva, por_camion = porCamion,
                incluir_hermanas = incluirHermanas, confirmar
            },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 60);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> WkCamionesAsync(
        string wkname, CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.WkCamiones,
            new { wkname },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> WkLiberarPisoAsync(
        string wkname, string username, bool confirmar, bool forzar, string? motivo,
        CancellationToken ct = default)
    {
        // MF 02/12/2026 (0037) — nombre vacio = falta la llave en el appsettings
        // del servidor. Se dice asi y no como un error de Dapper.
        if (string.IsNullOrWhiteSpace(_sp.WkLiberarPiso))
            throw new InvalidOperationException(
                "Falta StoredProcedures:WkLiberarPiso en appsettings.json (Kit_vin_wk_liberar_piso).");

        using var conn = _db.CreateConnection();
        // 180 y no 30: el guard de completitud pregunta a SytelineOut arnes por
        // arnes (mismo criterio que el bloque 5b2 del merge).
        return await conn.QueryAsync(
            _sp.WkLiberarPiso,
            new { wkname, usuario = username, confirmar, forzar, motivo },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 180);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> WkRetirarPisoAsync(
        string wkname, string username, bool confirmar, string? motivo,
        CancellationToken ct = default)
    {
        // MF 02/12/2026 (0037)
        if (string.IsNullOrWhiteSpace(_sp.WkRetirarPiso))
            throw new InvalidOperationException(
                "Falta StoredProcedures:WkRetirarPiso en appsettings.json (Kit_vin_wk_retirar_piso).");

        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.WkRetirarPiso,
            new { wkname, usuario = username, confirmar, motivo },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<IReadOnlyList<dynamic>>> WkMergeAsync(
        string wkBase, string wkMerge, string username, string? wknameFinal, bool confirmar,
        CancellationToken ct = default)
    {
        // MF 02/12/2026 (0039)
        if (string.IsNullOrWhiteSpace(_sp.WkMerge))
            throw new InvalidOperationException(
                "Falta StoredProcedures:WkMerge en appsettings.json (Kit_vin_wk_merge).");

        using var conn = _db.CreateConnection();
        // 300: el merge regenera las dos mitades con crea_db (30-45 s medido el
        // 2/12 en las wk52 de BB) y el guard de completitud consulta SytelineOut.
        // QueryMultiple y no Query: crea_db puede dejar result sets antes del
        // del merge, y Query solo lee el primero.
        using var multi = await conn.QueryMultipleAsync(
            _sp.WkMerge,
            new { wkBase, wkMerge, usuario = username, wknameFinal, confirmar },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 300);

        var grids = new List<IReadOnlyList<dynamic>>();
        while (!multi.IsConsumed)
            grids.Add((await multi.ReadAsync()).ToList());
        return grids;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> WkMoverMacroAsync(
        string origen, string ids, string username, string? destino,
        string? semanaNueva, bool porCamion, bool confirmar,
        CancellationToken ct = default)
    {
        // MF 02/12/2026 (0041)
        if (string.IsNullOrWhiteSpace(_sp.WkMoverMacro))
            throw new InvalidOperationException(
                "Falta StoredProcedures:WkMoverMacro en appsettings.json (Kit_vin_wk_mover_macro).");

        using var conn = _db.CreateConnection();
        // 180: al confirmar renumera grupos y locaciones de las dos semanas y
        // revisa completitud con Kit_vin_wk_liberar_piso (~11 s por semana).
        return await conn.QueryAsync(
            _sp.WkMoverMacro,
            new
            {
                origen, ids, usuario = username, destino,
                semana_nueva = semanaNueva, por_camion = porCamion, confirmar
            },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 180);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> UltimaCargaAsync(CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.UltimaCarga,
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 15);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> BuscarVinAsync(string q, CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.BuscarVin,
            new { q },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> LiberacionListAsync(
        string cliente = "TODOS", CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.LiberacionList,
            new { cliente },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);
    }

    public async Task<DateOnly?> GetFechaCorteAsync(
        int semana, int anio, CancellationToken ct = default)
    {
        // Inline SQL — BuildPlan.dbo.SytelineOut está en el mismo SQL Server.
        // Blank4 formato: [semana sin cero][año 4 dígitos]
        // "272026" = semana 27 año 2026 | "82026" = semana 8 año 2026
        // Fecha DOMINANTE (día con más registros = corte real), no MAX:
        // un ajuste tardío de pocos registros no debe mover la fechacorte.
        const string sql = @"SELECT TOP 1 CAST(DateFetch AS DATE)
FROM BuildPlan.dbo.SytelineOut
WHERE LTRIM(RTRIM(Blank4)) = @blank4
GROUP BY CAST(DateFetch AS DATE)
ORDER BY COUNT(*) DESC;";

        // Blank4 = semana SIN cero a la izquierda + año 4 dígitos
        var blank4 = semana.ToString() + anio.ToString();   // 31 + 2026 = "312026", 8 + 2026 = "82026"

        using var conn = _db.CreateConnection();
        var result = await conn.QueryFirstOrDefaultAsync<DateTime?>(
            sql,
            new { blank4 },                                  // ← ahora sí pasa @blank4
            commandTimeout: 15);

        if (result is null) return null;
        return DateOnly.FromDateTime(result.Value);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> GuardarSnapshotAsync(
        int loteId, string username, string jsonResumen,
        string? destinatarios, string? wkEtiqueta, string? cliente, string? archivo,
        CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.LiberacionSnapshotGuardar,
            new
            {
                lote_id     = loteId,
                username,
                jsonresumen = jsonResumen,
                destinatarios,
                wk_etiqueta = wkEtiqueta,
                cliente,
                archivo
            },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);
    }

    /// <inheritdoc/>
    public async Task<(IEnumerable<dynamic> Lote, IEnumerable<dynamic> Resumen, IEnumerable<dynamic> Semanas)>
        GetSnapshotAsync(int loteId, CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();

        using var grid = await conn.QueryMultipleAsync(
            _sp.LiberacionSnapshotGet,
            new { lote_id = loteId },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);

        var lote = (await grid.ReadAsync<dynamic>()).ToList();

        // Si el SP hizo RETURN temprano (404) no existen RS2 ni RS3 — leerlos
        // lanzaría excepción. Mismo patrón que AdminRepository.PreviewSemanaAsync.
        var primera = lote.Count > 0 ? (IDictionary<string, object?>)lote[0] : null;
        if (primera?.ContainsKey("http_status") == true)
            return (lote, Enumerable.Empty<dynamic>(), Enumerable.Empty<dynamic>());

        var resumen = (await grid.ReadAsync<dynamic>()).ToList();
        var semanas = (await grid.ReadAsync<dynamic>()).ToList();

        return (lote, resumen, semanas);
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<dynamic>> HistorialAsync(
        string cliente = "TODOS", int top = 50, CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(
            _sp.LiberacionHistorial,
            new { cliente, top },
            commandType: System.Data.CommandType.StoredProcedure,
            commandTimeout: 30);
    }
}