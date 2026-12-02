using System.Data;
using Dapper;
using Microsoft.Extensions.Options;
using ApiKiteo.API.Configuration;
using ApiKiteo.API.Infrastructure.Database;
using ApiKiteo.API.Repositories.Interfaces;

namespace ApiKiteo.API.Repositories.Implementations;

public sealed class ExpeditadosRepository : IExpeditadosRepository
{
    private readonly IDbConnectionFactory _db;
    private readonly StoredProceduresOptions _sp;

    public ExpeditadosRepository(
        IDbConnectionFactory db,
        IOptions<StoredProceduresOptions> sp)
    {
        _db = db;
        _sp = sp.Value;
    }

    public async Task<(IEnumerable<dynamic>, IEnumerable<dynamic>)> DetectarAsync(
        bool soloReportar, CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();

        // MF 02/12/2026 (0045) — GET /api/expeditados (soloReportar) ya NO corre
        // el detector. Con solo_reportar=1 el SP no escribe nada y lo que regresa
        // en el RS2 son los PENDIENTE de la tabla, pero antes recorre toda la
        // carga: medido hoy 22-25 s. El BOSS (SemanasForm) espera 15 s y, si no
        // llega, esconde el aviso amarillo sin decir nada: Scheduling se quedaba
        // sin forma de resolver los expeditados (wk50_1_ZA y wk50_1_ZC/ZD, que
        // crea_db rechazaba por el BLOQUE 2d). Ahora se lee la tabla directo, con
        // las mismas columnas y formatos que el SELECT final del SP. Detectar y
        // registrar sigue siendo POST /api/expeditados/detectar (solo_reportar=0).
        if (soloReportar)
        {
            const string sql = """
                SELECT  e.id, e.vin, e.wkname_origen, e.tipo,
                        due_date       = CONVERT(varchar(10), e.due_date, 120),
                        detectado_en   = CONVERT(varchar(19), e.detectado_en, 120),
                        e.resolucion, e.motivo_deteccion,
                        dias_vencido   = CASE WHEN e.due_date < CAST(GETDATE() AS date)
                                              THEN DATEDIFF(day, e.due_date, CAST(GETDATE() AS date)) END,
                        dias_pendiente = DATEDIFF(day, e.detectado_en, GETDATE())
                FROM    dbo.Kit_vin_expeditados e WITH (NOLOCK)
                WHERE   e.resolucion = 'PENDIENTE'
                ORDER BY CASE e.motivo_deteccion WHEN 'SIN_WKNAME' THEN 1 WHEN 'FUERA_MACRO' THEN 2 ELSE 3 END,
                         e.wkname_origen, e.vin
                """;
            var lista = await conn.QueryAsync(new CommandDefinition(
                sql, commandTimeout: 30, cancellationToken: ct));
            return (Enumerable.Empty<dynamic>(), lista);
        }
        using var grid = await conn.QueryMultipleAsync(new CommandDefinition(
            _sp.ExpeditadosDetectar,
            new { solo_reportar = soloReportar ? 1 : 0 },
            commandType: CommandType.StoredProcedure,
            commandTimeout: 60, cancellationToken: ct));

        var resumen = await grid.ReadAsync();
        var pendientes = await grid.ReadAsync();
        return (resumen, pendientes);
    }

    public async Task<(IEnumerable<dynamic>, IEnumerable<dynamic>)> MoverAsync(
        string ids, string username, CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        using var grid = await conn.QueryMultipleAsync(new CommandDefinition(
            _sp.ExpeditadosMover,
            new { ids, username },
            commandType: CommandType.StoredProcedure,
            commandTimeout: 60, cancellationToken: ct));

        var resultado = await grid.ReadAsync();

        // RS2 (vins) solo existe si http_status = 200 — el SP hace RETURN en los errores
        IEnumerable<dynamic> vins = Array.Empty<dynamic>();
        if (!grid.IsConsumed)
        {
            try { vins = await grid.ReadAsync(); }
            catch (ObjectDisposedException) { /* sin RS2: fue error */ }
        }

        return (resultado, vins);
    }

    public async Task<IEnumerable<dynamic>> IgnorarAsync(
        string ids, string username, string? motivo, CancellationToken ct = default)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryAsync(new CommandDefinition(
            _sp.ExpeditadosIgnorar,
            new { ids, username, motivo },
            commandType: CommandType.StoredProcedure,
            commandTimeout: 30, cancellationToken: ct));
    }
}