namespace ApiKiteo.API.Models.Responses;

// ─── Auth ─────────────────────────────────────────────────────────────────────


/// Respuesta de /auth/login.
/// Contrato fijo con KiteoApp WPF — no cambiar nombres de propiedades.

public sealed record AuthLoginResponse(
    bool Ok,
    string Username,
    string Access           // "LPaccess" | "FAaccess"
);


/// Row interno devuelto por Kit_vin_User_Access.

public sealed record UserAccessRow
{
    public string? Access { get; init; }
    public bool? LPaccess { get; init; }
    public bool? FAaccess { get; init; }
}

// ─── Semanas ──────────────────────────────────────────────────────────────────

public sealed record SemanaItem
{
    public string Clave { get; init; } = string.Empty;
    public string? Estatus { get; init; }
}

public sealed record SemanaPendienteItem
{
    public string Wkname { get; init; } = string.Empty;
    public string? Estatus { get; init; }   // "PendienteCorte" | "Pendiente" | "APROBADA"
    public string? AprobadoPor { get; init; }   // null si está pendiente
    public string? CreadoPor { get; init; }     // null hasta que kit_vin_crea_db corre

    /// <summary>
    /// Fecha de corte del header, "yyyy-MM-dd" o null si Corte no la ha
    /// capturado (típico en PendienteCorte).
    ///
    /// MF 1/9/2026 — antes no existía y por eso la columna FechaCorte del grid
    /// de SemanasForm salía siempre vacía: el dato vive en Kit_vin_wk_header y
    /// lo usan crea_db y Kit_vin_corte_ingresar, pero Kit_vin_wk_pend no lo
    /// seleccionaba, así que nunca subía. Requiere el ALTER del SP.
    /// </summary>
    public string? FechaCorte { get; init; }

    // MF 02/12/2026 (0037) — solo los filtros 5 (por liberar) y 6 (en piso)
    // de Kit_vin_wk_pend las traen; en los filtros 0-4 salen null.
    public int? LoteId { get; init; }
    public int? Vins { get; init; }
    public int? Escaneados { get; init; }
    public bool? PuedeRetirar { get; init; }   // filtro 6: 1 = sin un solo escaneo
}

// ─── Empleados ────────────────────────────────────────────────────────────────

public sealed record EmpleadoResponse(string Nombre);

// ─── VINs — semana_loc ────────────────────────────────────────────────────────

public sealed record SemanaLocItem
{
    public string? Vin { get; init; }
    public int? Locacion { get; init; }
    public string? Grupo { get; init; }
    public string? Item { get; init; }
    public string? Descripcion { get; init; }
}

public sealed record SemanaLocResponse(
    bool Ok,
    string Wkname,
    int Total,
    IReadOnlyList<SemanaLocItem> Resultados
);

// ─── VINs — semana_grp_status ─────────────────────────────────────────────────

public sealed record SemanaGrpStatusItem
{
    public string Grupo { get; init; } = string.Empty;
    public string? Vindesc { get; init; }
    public int Vines { get; init; }
    public decimal Porcentaje { get; init; }
    public string? Descripcion { get; init; }  // "BodyCVZC"/"BodyCVZD"/null
    public string? Motherharness { get; init; }  // "10056355BB"/null
    public int TotalCircuitos { get; init; }  // totlinecnt del SP
    public int EscaneadosCircuitos { get; init; }  // escaneados_circuitos del SP
}

public sealed record SemanaGrpStatusResponse(
    bool Ok,
    string Wkname,
    int Total,
    IReadOnlyList<SemanaGrpStatusItem> Resultados
);

// ─── VINs — semana_grp_faltantes ─────────────────────────────────────────────

// El SP devuelve columnas dinámicas (det="1" = resumen, det="CEA" = detalle),
// se usan Dictionary<string,object?> para no romper ante cambios de schema.
public sealed record SemanaGrpFaltantesResponse(
    bool Ok,
    string Wkname,
    string Det,
    int Total,
    IReadOnlyList<Dictionary<string, object?>> Resultados
);

// ─── VINs — semana_vin_status ─────────────────────────────────────────────────

public sealed record SemanaVinStatusItem
{
    public int? Locacion { get; init; }
    public string? Vin { get; init; }
    public string? Vindesc { get; init; }
    public string? Sequence { get; init; }   // NUEVO — secuencia de Vines
    public decimal Porcentaje { get; init; }
    public string? Entregado { get; init; }
    public string? EntregadoPor { get; init; }
}
public sealed record SemanaVinStatusResponse(
    bool Ok,
    string Wkname,
    int Total,
    IReadOnlyList<SemanaVinStatusItem> Resultados
);

// ─── Escaneo — vin_to_adjust ──────────────────────────────────────────────────

public sealed record VinItem
{
    public string? Vin { get; init; }
    public object? Loc { get; init; }   // puede ser int o string según SP
    public string? Grupo { get; init; }
    public string? Item { get; init; }
}

public sealed record VinToAdjustResponse(
    bool Ok,
    string Wkname,
    string Item,
    int Total,
    IReadOnlyList<VinItem> Vines
);

// ─── Escaneo — escanear / escanear_ajuste ─────────────────────────────────────


/// Fila de evento devuelta por el SP con Tipo = "EvtData".

public sealed record EscaneoEvento
{
    public string? Mensaje { get; init; }
    public int? Actualizados { get; init; }
    public int? Pendientes { get; init; }
    public int? Requested { get; init; }
    public int? TotalItem { get; init; }
    public int? Excedente { get; init; }
    public int? Faltante { get; init; }
    public string? LocacionesAjustadas { get; init; }
}

public sealed record EscanearAjusteResponse(
    bool Ok,
    string Wkname,
    string Item,
    int Total,
    EscaneoEvento? Evento,
    IReadOnlyList<VinItem> Vines
);

public sealed record EscanearResponse(
    bool Ok,
    string Wkname,
    string Item,
    int Total,
    EscaneoEvento? Evento,
    IReadOnlyList<VinItem> Vines,
    IReadOnlyList<Dictionary<string, object?>> GruposProgreso,
    decimal? WeekPerc       // % total de la semana para este item
);

// ─── Escaneo — semana_vines_entrega ──────────────────────────────────────────

public sealed record SemanaVinesEntregaResponse(
    bool Ok,
    string Wkname,
    string Empleado,
    int TotalActualizados,
    IReadOnlyList<Dictionary<string, object?>> VinesActualizados
);

// ─── Admin — semanas ──────────────────────────────────────────────────────────

public sealed record AprobarSemanaResponse(
    bool Ok,
    string Mensaje
);

/// <summary>
/// Respuesta de POST /api/semanas/crear.
/// Solo devuelve conteos — no los datos completos para evitar timeout.
/// WknameEfectivo = wknamerename si hubo renombre, si no = wkname original.
/// </summary>
public sealed record CrearDbResponse(
    bool Ok,
    string Wkname,
    string WknameEfectivo,   // el wkname final después del posible renombre
    string? Wknamedata,       // sufijo del wkname: CEA, ZC/ZD, C2, etc.
    string? Descripcion,      // p.ej "BodyCVZC ,BodyCVZD" para ZC/ZD, null para CEA/C2
    string? Cliente,          // "TBB" | "BB"
    string? Tipo,             // "CEA" | "ZC/ZD" | "ZACV" | "T3" | "C2" | "BODYHDX"
    int TotalVins,        // COUNT(DISTINCT VIN) de las filas insertadas
    int TotalLineas       // COUNT(*) total de filas insertadas en VinBusiness_DB_macro
);

public sealed record EscanearBulkResponse(
    bool Ok,
    string Wkname,
    int Total,
    int Exitosos,
    int Fallidos,
    IReadOnlyList<EscanearBulkItemResult> Resultados
);

public sealed record EscanearBulkItemResult(
    string Item,
    int Cantidad,
    bool Ok,
    string? Mensaje,
    int? Actualizados,
    int? Pendientes
);
// ─── Admin — Roles ────────────────────────────────────────────────────────────


/// Fila devuelta por Kit_vin_admin_roles_list.
/// Mapea directamente desde Central_Access.

public sealed record RoleItem
{
    public int IdNum { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Access { get; init; } = string.Empty;
    public string Site { get; init; } = string.Empty;
    public int Estatus { get; init; }
    public string? CreatedAt { get; init; }
    public string? LastUpdated { get; init; }
}

public sealed record RolesListResponse(
    bool Ok,
    int Total,
    IReadOnlyList<RoleItem> Resultados
);


/// Respuesta de Kit_vin_admin_role_add cuando http_status = 200.

public sealed record RoleAddResponse(
    bool Ok,
    string Mensaje,
    int IdNum,
    string Username,
    string FullName,
    string Access,
    string Site
);


/// Respuesta de Kit_vin_admin_role_remove cuando http_status = 200.

public sealed record RoleRemoveResponse(
    bool Ok,
    string Mensaje,
    int IdNum,
    string Username,
    string Access
);


/// Respuesta de Kit_vin_admin_role_update cuando http_status = 200.

public sealed record RoleUpdateResponse(
    bool Ok,
    string Mensaje,
    int IdNum,
    string Username,
    string AccessAnterior,
    string AccessNuevo
);

// ─── MandarFinal — candidatos ─────────────────────────────────────────────────



/// Fila devuelta por Kit_vin_mandar_final_candidatos.
/// El SP hace UNION ALL de dos fuentes:
///   - Fuente "CNDetalle"   : items de la semana actual para el sitio dado.
///   - Fuente "MandarFinal" : items activos en la lista que ya no están en CNDetalle esta semana.

public sealed record MandarFinalCandidatoItem
{
    public string ParentItem { get; init; } = string.Empty;
    public string Item { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Circuits { get; init; }
    public string? Splices { get; init; }
    public string? Twists { get; init; }
    public string? FechaSemana { get; init; }   // lunes calculado por el SP (yyyy-MM-dd)
    public bool YaEnLista { get; init; }
    public string? AgregadoPor { get; init; }
    public string? FechaAgregado { get; init; }   // DateTime → string ISO
    public string? Origen { get; init; }   // "CNDetalle" | "MandarFinal"
}


// ─── MandarFinal — parents ────────────────────────────────────────────────────


/// Fila devuelta por Kit_vin_mandar_final_parents.
/// TOP 20 ParentItems de CNDetalle para la semana en curso.

public sealed record MandarFinalParentItem
{
    public string ParentItem { get; init; } = string.Empty;
    public int TotalCircuitos { get; init; }
    public bool TieneActivosEnLista { get; init; }
    public string? FechaSemana { get; init; }   // lunes calculado (yyyy-MM-dd)
}

public sealed record MandarFinalParentsResponse(
    bool Ok,
    string Sitio,
    string? Search,
    int Total,
    IReadOnlyList<MandarFinalParentItem> Resultados
);

// ─── MandarFinal — por_parent ─────────────────────────────────────────────────


/// Fila devuelta por Kit_vin_mandar_final_por_parent.
/// Items hijo de un ParentItem con datos de circuito y flag de lista.

public sealed record MandarFinalPorParentItem
{
    public string ParentItem { get; init; } = string.Empty;
    public string Item { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Circuits { get; init; }
    public string? Splices { get; init; }
    public string? Twists { get; init; }
    public string? Overlay { get; init; }   // overlay real desde VinBusiness_DB_macro
    public string? FechaSemana { get; init; }   // lunes calculado (yyyy-MM-dd)
    public bool YaEnLista { get; init; }
    public string? AgregadoPor { get; init; }
    public string? FechaAgregado { get; init; }   // DateTime → string ISO
}

public sealed record MandarFinalPorParentResponse(
    bool Ok,
    string Sitio,
    string ParentItem,
    int Total,
    IReadOnlyList<MandarFinalPorParentItem> Resultados
);

// ─── MandarFinal — list ───────────────────────────────────────────────────────


/// Fila devuelta por Kit_vin_mandar_final_list.

public sealed record MandarFinalListItem
{
    public int Id { get; init; }
    public string Item { get; init; } = string.Empty;
    public string? Usuario { get; init; }
    public string? Recorddate { get; init; }   // DateTime → string ISO
    public int Estatus { get; init; }
}

public sealed record MandarFinalListResponse(
    bool Ok,
    int Total,
    IReadOnlyList<MandarFinalListItem> Resultados
);

// ─── MandarFinal — add ────────────────────────────────────────────────────────


/// Respuesta de Kit_vin_mandar_final_add.
/// ya_activos y fecha_semana eliminados — el SP ya no los devuelve.

public sealed record MandarFinalAddResponse(
    bool Ok,
    string Mensaje,
    int Solicitados,
    int Insertados,
    int Reactivados
);

// ─── MandarFinal — remove ─────────────────────────────────────────────────────


/// Respuesta de Kit_vin_mandar_final_remove.
/// Columna renombrada: no_encontrados_o_ya_inactivos → no_encontrados.

public sealed record MandarFinalRemoveResponse(
    bool Ok,
    string Mensaje,
    int Solicitados,
    int Removidos,
    int NoEncontrados
);

// ─── Wks — status board ───────────────────────────────────────────────────────

/// <summary>
/// Fila devuelta por kit_vin_wks_status_board.
/// Un wkname con tipo compuesto (ZC/ZD) produce 2 filas — una por tipo.
/// Los nombres de columna respetan exactamente los del SP para evitar confusión.
/// </summary>
public sealed record WksStatusBoardRow
{
    /// <summary>Semana de producción. Ejemplo: "wk20", "wk21".</summary>
    public string Wk { get; init; } = string.Empty;

    /// <summary>Tipo de circuito. Ejemplo: "CEA", "ZC", "ZD", "C2", "BodyT3".</summary>
    public string Tipo { get; init; } = string.Empty;

    /// <summary>Cliente de producción. Ejemplo: "TBB", "BB".</summary>
    public string Cliente { get; init; } = string.Empty;

    /// <summary>Cantidad de VINs programados para esta semana/tipo.</summary>
    public int VinCant { get; init; }

    /// <summary>Kits completos kiteados pero aún NO entregados.</summary>
    public int KitsComp { get; init; }

    /// <summary>Kits completos kiteados Y entregados.</summary>
    public int KitCompFinal { get; init; }

    /// <summary>KitsComp + KitCompFinal.</summary>
    public int KitsCompTot { get; init; }

    /// <summary>Porcentaje de VINs escaneados (0–100). Dos decimales.</summary>
    public decimal Porc { get; init; }
}

public sealed record WksStatusBoardResponse(
    bool Ok,
    int Total,
    IReadOnlyList<WksStatusBoardRow> Resultados
);

// ─── Admin — semana preview ───────────────────────────────────────────────────

/// <summary>
/// Result set 1: resumen general de la semana (1 fila).
/// estatus_header: "SIN_HEADER" | "Pendiente" | "APROBADA"
/// ya_cargada: true si el Job ya corrió crea_db para esta semana.
/// </summary>
public sealed record WkPreviewResumen
{
    public string Wkname { get; init; } = string.Empty;
    public string? Tipo { get; init; }
    public string? FechaSemana { get; init; }   // date → string ISO yyyy-MM-dd
    public int TotalVins { get; init; }
    public int TotalGrupos { get; init; }
    public string? DueDateMin { get; init; }   // date → string ISO yyyy-MM-dd
    public string? DueDateMax { get; init; }
    public string? EstatusHeader { get; init; }   // "SIN_HEADER" | "Pendiente" | "APROBADA"
    public bool YaCargada { get; init; }   // ya existe en VinBusiness_DB_macro
}

/// <summary>
/// Result set 2: detalle por grupo (1 fila por grupo), ordenado por total_vins DESC.
/// </summary>
public sealed record WkPreviewGrupo
{
    public string? Grupo { get; init; }
    public int TotalVins { get; init; }
    public string? Descripcion { get; init; }
    public string? Modelo { get; init; }
    public string? Motherharness { get; init; }
    public string? DueDateMin { get; init; }   // date → string ISO yyyy-MM-dd
    public string? DueDateMax { get; init; }
    public decimal HorasPromedio { get; init; }
}

public sealed record WkPreviewResponse(
    bool Ok,
    string Wkname,
    WkPreviewResumen Resumen,
    IReadOnlyList<WkPreviewGrupo> Detalle
);

/// <summary>
/// Fila devuelta por Kit_vin_buscar_circuito.
/// Busca por item exacto, overlay completo o coincidencia parcial en ambos campos.
/// estado: "PENDIENTE" | "KITEADO" | "ENTREGADO"
/// </summary>
public sealed record BuscarCircuitoItem
{
    public int? Locacion { get; init; }
    public string? Vin { get; init; }
    public string? Grupo { get; init; }
    public string? Vindesc { get; init; }
    public string? Overlay { get; init; }
    public string? Item { get; init; }
    public string? Descripcion { get; init; }
    public string? Estado { get; init; }   // "PENDIENTE" | "KITEADO" | "ENTREGADO"
    public string? Operador { get; init; }
    public string? EscaneadoEn { get; init; }   // NUEVO — fecha de escaneo (v.[update])
    public string? Entregado { get; init; }   // DateTime → string ISO, null si no entregado
    public string? EntregadoPor { get; init; }
    public bool EsMandarAFinal { get; init; }   // Locacion = 0
}

public sealed record BuscarCircuitoResponse(
    bool Ok,
    string Wkname,
    string Circuito,
    bool SoloFaltantes,
    int Total,
    IReadOnlyList<BuscarCircuitoItem> Resultados
);

// ─── Admin — preview vins ─────────────────────────────────────────────────────

/// <summary>
/// Fila devuelta por GET /api/semanas/preview/vins.
/// SQL inline sobre Vines — sin SP (query simple de lectura).
/// </summary>
public sealed record WkPreviewVinItem
{
    public string? Vin { get; init; }
    public string? Semana { get; init; }   // wkname
    public string? Grupo { get; init; }
    public string? Descripcion { get; init; }
    public string? Modelo { get; init; }
    public string? Motherharness { get; init; }  // arnés madre del VIN
    public string? Tipo { get; init; }
    public string? DueDate { get; init; }   // date → string ISO yyyy-MM-dd
    public decimal Horas { get; init; }   // HORASTOT
}

public sealed record WkPreviewVinsResponse(
    bool Ok,
    string Wkname,
    int Total,
    IReadOnlyList<WkPreviewVinItem> Resultados
);
// ─── Wks — cache cleanup ──────────────────────────────────────────────────────

public sealed record WksCacheCleanupResponse(
    bool Ok,
    int TotalEliminadas,
    int SemanasRetener,
    int HorasCompletadas
);

/// <summary>GET /api/liberacion/semanas</summary>
public sealed record LiberacionSemanaItem
{
    public string Wkname { get; init; } = string.Empty;
    public string Estatus { get; init; } = string.Empty;
    public string Cliente { get; init; } = string.Empty;
    public string? CreadoEn { get; init; }

    // ── 3/11/2026 MF — lo que el SP ya devolvia y aqui se estaba tirando ──────
    //
    // El selector mostraba semanas YA LIBERADAS mezcladas con las disponibles
    // y nada las distinguia. Eso es el lote 61: Adriana vio wk46_29_ZA y
    // wk46_29_ZA_EXP1 una debajo de otra, las dos diciendo 29, y no tenia con
    // que diferenciarlas. No era un dato que ella debiera recordar.

    /// <summary>Lote al que ya esta ligada la semana. NULL = sigue disponible.</summary>
    public int? LoteId { get; init; }

    /// <summary>Atajo de LoteId != null, para que el cliente no repita la regla.</summary>
    public bool Liberada { get; init; }

    /// <summary>
    /// La ventana pre-crea completa, resuelta en el back:
    /// PendienteCorte + sin lote + sin fechacorte.
    /// </summary>
    public bool EnVentana { get; init; }

    /// <summary>
    /// Camiones reales de la semana. El numero del NOMBRE es texto y puede
    /// mentir — ya puso 58 en una semana de 29. Este viene del dato.
    /// </summary>
    public int? Camiones { get; init; }

    /// <summary>Filas en Vines. En ZC/ZD es el doble de camiones: un renglon por lado.</summary>
    public int? Filas { get; init; }

    /// <summary>Si ya paso por Corte. Es varchar(20) en la base, con formatos mezclados.</summary>
    public string? Fechacorte { get; init; }

    // Tres columnas y no una: una semana PUEDE tener varios due_date
    // (wk44_1_ZA trae tres). Si el cliente asume uno solo, muestra el primero
    // que llegue y nadie lo nota hasta que importa.
    public string? DueDateMin { get; init; }
    public string? DueDateMax { get; init; }
    public int? DueDatesDistintos { get; init; }

    /// <summary>
    /// Fecha de la carga con la que se midieron Camiones y Filas. NULL = la
    /// semana no tiene carga y los conteos vienen vacios.
    /// </summary>
    public string? CargaFecha { get; init; }

    /// <summary>
    /// Dias desde esa carga. Existe para que el cliente pueda decir "estos
    /// numeros son de hace 97 dias" en vez de enseñarlos como si fueran de hoy.
    /// </summary>
    public int? DiasDesdeCarga { get; init; }

    // ── 6/11/2026 MF — compuerta 1, punto 3: la bandera de Pre-Corte ─────────
    //
    // El guard YA_CORTADOS de Kit_vin_liberacion_crear impide liberar una
    // semana fantasma, pero Adriana se enteraba hasta intentar liberarla. El
    // selector V4 calcula lo mismo, con la misma regla, para cada fila.

    /// <summary>VINs distintos de la carga de referencia. NULL = sin carga.</summary>
    public int? Vins { get; init; }

    /// <summary>
    /// De esos VINs, cuantos ya tienen macro activa con OTRO nombre (sin contar
    /// _RE). Igual a Vins = fantasma, va a la papelera. Entre cero y Vins =
    /// parcial, hay que sacar esos camiones antes de liberar. Es exactamente lo
    /// que el guard de liberacion va a rechazar.
    /// </summary>
    public int? YaCortados { get; init; }

    /// <summary>En que semanas estan ya cortados, separadas por coma.</summary>
    public string? YaCortadosEn { get; init; }

    /// <summary>El numero que dice el nombre (wk45_171_ZA → 171). NULL si no trae.</summary>
    public int? NumNombre { get; init; }

    /// <summary>
    /// true si el numero del nombre es igual a Camiones o a Filas (la regla de
    /// Loader_vines_wkname). NULL cuando no se puede medir.
    /// </summary>
    public bool? NombreCuadra { get; init; }
}

/// <summary>POST /api/liberacion — resumen (det=0)</summary>
public sealed record LiberacionResumenItem
{
    public string Hoja { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public string Item { get; init; } = string.Empty;
    public decimal Cant { get; init; }
    public string Cliente { get; init; } = string.Empty;
}

/// <summary>POST /api/liberacion — detalle (det=1)</summary>
public sealed record LiberacionDetalleItem
{
    public string Wkname { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public string Item { get; init; } = string.Empty;
    public decimal QtyOrdered { get; init; }
    public string Cliente { get; init; } = string.Empty;
    public string Vin { get; init; } = string.Empty;
    public string Hoja { get; init; } = string.Empty;
}
public sealed record LiberacionSemanasResponse(
    bool Ok,
    int Total,
    IReadOnlyList<LiberacionSemanaItem> Resultados
);




/// <summary>RS1 de Kit_vin_liberacion_get — resumen del lote.</summary>
public sealed record LoteResumenItem
{
    public int LoteId { get; init; }
    public string LiberadoPor { get; init; } = string.Empty;
    public string? LiberadoEn { get; init; }
    public string Cliente { get; init; } = string.Empty;
    public int TotalSemanas { get; init; }
    public int Pendientes { get; init; }
    public string Estatus { get; init; } = string.Empty;

    // ── 3/11/2026 MF — la bandera de lote desactualizado ─────────────────────
    //
    // Se escribe desde el merge desde las 12:39 del 3/11 y hasta ahora nadie la
    // leia. Pasa a NULL cuando el lote sigue valiendo.
    //
    // `DesactualizadoEn` ES la bandera; el bit aparte se desincronizaria.

    /// <summary>Cuando dejo de ser cierto el papel. NULL = sigue valiendo.</summary>
    public string? DesactualizadoEn { get; init; }

    /// <summary>El PRIMER motivo, el que lo invalido. Los posteriores solo cuentan.</summary>
    public string? DesactualizadoMotivo { get; init; }

    public string? DesactualizadoPor { get; init; }

    /// <summary>Cuantas veces se toco despues de salir. 0 = ninguna.</summary>
    public int DesactualizadoVeces { get; init; }
}

/// <summary>RS2 de Kit_vin_liberacion_get — semanas del lote.</summary>
public sealed record WkLoteItem
{
    public string Wkname { get; init; } = string.Empty;
    public string Estatus { get; init; } = string.Empty;
    public string? Fechacorte { get; init; }
    public string Cliente { get; init; } = string.Empty;   // ← NUEVO
    public bool Ingresado { get; init; }
}

public sealed record LiberacionGetResponse(
    bool Ok,
    LoteResumenItem? Lote,
    IReadOnlyList<WkLoteItem> Semanas
);

/// <summary>POST /api/liberacion/corte/ingresar</summary>
public sealed record CorteIngresarResponse(
    bool Ok,
    string Mensaje,
    int SemanasPendientes,
    string? Fechacorte   // fecha derivada por el SP — el WinForms la muestra en la columna
);

/// <summary>
/// POST /api/liberacion/wk/renombrar
///
/// Code se pasa tal cual del SP — igual que LiberacionCrearResponse pasa
/// DUPLICADA — porque el WinForm NO reacciona igual a todos:
///   SIMULACION      → enseña NombreNuevo y pide confirmar
///   OK | SIN_CAMBIO → refresca la rejilla
///   DESTINO_OCUPADO → Detalle trae quien ocupa el nombre: ofrece papelera/merge
///   FUERA_DE_VENTANA | MACRO_ACTIVA | SIN_CARGA | NOMBRE_RARO → solo explica
///
/// Ninguna de las dos respuestas trae fecha, y eso es deliberado: la trampa de
/// la casa es GetStr sobre un DateTime, que sale con la cultura DEL SERVIDOR
/// ("21/08/2026 11:16:00 p. m."). Si alguien agrega una fecha aqui, va con el
/// helper ListasService.Fecha(...), no con GetStr.
/// </summary>
public sealed record WkRenombrarResponse(
    bool Ok,
    string Code,
    string Mensaje,
    string? Wkname,
    string? NombreNuevo,
    string? Detalle,
    // MF 27/11/2026 (0033) - semanas de la misma carga, con los mismos camiones
    // y el mismo numero de semana (ZA <-> ZC/ZD, BodyT3/EPT3/IPT3), separadas
    // por coma. BOSS pregunta si se renombran tambien. null si no hay.
    string? Hermanas = null
);

/// <summary>
/// POST /api/liberacion/wk/papelera
///
/// RequiereConfirmacionFuerte=true llega con Code=TIENE_MACRO y http 200: NO es
/// un error, es un alto. El piso puede estar trabajando con esa macro y la
/// papelera esconde la semana de la pantalla.
/// </summary>
public sealed record WkPapeleraResponse(
    bool Ok,
    string Code,
    string Mensaje,
    string? Wkname,
    string? EstatusNuevo,
    string? Detalle,
    bool RequiereConfirmacionFuerte
);

/// <summary>
/// POST /api/liberacion/wk/premerge
///
/// Code: SIMULACION | OK (200). Las negativas llegan como error con su codigo:
/// PARAM_INVALIDO (400), NO_EXISTE (404), FUERA_DE_VENTANA, YA_GENERADA,
/// YA_CORTADOS, TIPO_DISTINTO, SIN_CARGA, CARGAS_DISTINTAS, TRASLAPE,
/// NOMBRE_RARO, NOMBRE_OCUPADO (409).
/// </summary>
public sealed record WkPremergeResponse(
    bool Ok,
    string Code,
    string Mensaje,
    string? WknameFinal,
    string? Detalle
);

/// <summary>
/// POST /api/liberacion/wk/sacar-cortados
///
/// Code: SIMULACION | OK | SIN_CAMBIO (200). Negativas como error con su
/// codigo: PARAM_INVALIDO (400), NO_EXISTE (404), FUERA_DE_VENTANA,
/// YA_GENERADA, SIN_CARGA, ES_FANTASMA (409).
/// </summary>
public sealed record WkSacarCortadosResponse(
    bool Ok,
    string Code,
    string Mensaje,
    string? Wkname,
    string? Detalle
);

/// <summary>
/// POST /api/liberacion/wk/mover
///
/// Code: SIMULACION | OK (200). Negativas como error con su codigo:
/// PARAM_INVALIDO (400), NO_EXISTE (404), FUERA_DE_VENTANA, YA_GENERADA,
/// SIN_CARGA, NOMBRE_RARO, TIPO_DISTINTO, CARGAS_DISTINTAS, NO_ENCONTRADO,
/// TODA_LA_SEMANA, HERMANA_AMBIGUA, YA_CORTADOS, NOMBRE_OCUPADO (409).
/// Hermanas: texto con las otras semanas que traen esos camiones y a donde
/// irian (o por que no se pueden mover).
/// </summary>
public sealed record WkMoverResponse(
    bool Ok,
    string Code,
    string Mensaje,
    string? WknameOrigen,
    string? WknameDestino,
    string? Hermanas,
    string? Detalle
);

/// <summary>
/// POST /api/liberacion/wk/liberar-piso y /wk/retirar-piso — MF 02/12/2026 (0037).
///
/// Code (200): SIMULACION, OK, YA_LIBERADA (liberar), NO_LIBERADA (retirar).
/// Las negativas llegan como error con su codigo: PARAM_INVALIDO,
/// MOTIVO_REQUERIDO (400); NO_EXISTE (404); ESTADO_INVALIDO, SIN_MACRO,
/// GRUPO_MEZCLADO, MACRO_INCOMPLETA, YA_ESCANEADA, CAMBIO_CONCURRENTE (409).
/// MACRO_INCOMPLETA y GRUPO_MEZCLADO se pueden forzar con motivo.
/// Hermanas: semanas del mismo lote que siguen sin liberar.
/// </summary>
public sealed record WkPisoResponse(
    bool Ok,
    string Code,
    string Mensaje,
    string? Wkname,
    string? EstatusNuevo,
    string? Detalle,
    string? Hermanas,
    int Faltantes,
    int GruposMezclados,
    bool RequiereMotivo
);

/// <summary>
/// POST /api/liberacion/wk/merge — MF 02/12/2026 (0039).
///
/// Code (200): SIMULACION (WknameFinal = el sugerido), OK (WknameFinal = el
/// que quedo). Negativas como error con su codigo: PARAM_INVALIDO (400),
/// NOT_FOUND (404), TIPO_DISTINTO, NOMBRE_OCUPADO, YA_ESCANEADA, YA_LIBERADA,
/// SEMANA_CAMBIADA_TRAS_CORTE (409); BASE_NO_GENERO, MERGE_NO_GENERO,
/// MERGE_INCOMPLETO (con los arneses que faltan en el mensaje), GRUPO_MEZCLADO,
/// ERROR (500).
/// </summary>
public sealed record WkMergeResponse(
    bool Ok,
    string Code,
    string Mensaje,
    string? WkBase,
    string? WkMerge,
    string? WknameFinal,
    string? Detalle
);

/// <summary>Un master de una semana: GET /api/liberacion/wk/camiones.</summary>
public sealed record WkCamionItem
{
    public string Camion { get; init; } = string.Empty;
    public string Vin { get; init; } = string.Empty;
    /// <summary>yyyy-MM-dd, ya formateado por el SP (no se usa la cultura del servidor).</summary>
    public string? DueDate { get; init; }
    public string? Modelo { get; init; }
    public string? Grupo { get; init; }
}

/// <summary>GET /api/liberacion/wk/camiones?wkname= — la ultima carga de la semana.</summary>
public sealed record WkCamionesResponse(
    bool Ok,
    string Wkname,
    int Total,
    IReadOnlyList<WkCamionItem> Resultados
);

/// <summary>
/// Un renglon de GET /api/liberacion/buscar-vin — 10/11/2026 MF (script 230).
/// Fuente MACRO = generada (el piso la ve); PRECORTE = cargada sin macro.
/// Fechas ya como texto yyyy-MM-dd.
/// </summary>
public sealed record BuscarVinItem
{
    public string Fuente { get; init; } = string.Empty;
    public string Wkname { get; init; } = string.Empty;
    public string Vin { get; init; } = string.Empty;
    public string? Estatus { get; init; }
    public int? Lote { get; init; }
    public string? Fechacorte { get; init; }
    public string? Grupo { get; init; }
    public string? Locacion { get; init; }
    public string? LocacionDesc { get; init; }
    public int? Arneses { get; init; }
    public int? Escaneados { get; init; }
    public int? Entregados { get; init; }
    public string? Carga { get; init; }
    public string? DueDate { get; init; }
    public string? Modelo { get; init; }
    public string Texto { get; init; } = string.Empty;
}

/// <summary>GET /api/liberacion/buscar-vin?q= — donde esta un camion.</summary>
public sealed record BuscarVinResponse(
    bool Ok,
    string Q,
    int Total,
    IReadOnlyList<BuscarVinItem> Resultados
);

/// <summary>
/// GET /api/liberacion/ultima-carga — 9/11/2026 MF, compuerta 1 punto 7.
/// Quien y cuando cargo DevTest: el job semanal (Update_DevTest) y el
/// microservicio (Loader_Job). Fechas ya como texto (yyyy-MM-dd HH:mm).
/// Texto: lo que pinta Pre-Corte.
/// </summary>
public sealed record UltimaCargaResponse(
    bool Ok,
    string Texto,
    string? JobEn,
    string? JobSemana,
    string? JobDetalle,
    string? MicroEn,
    string? MicroEstado,
    string? MicroUsuario,
    int? MicroVines,
    string? MicroMensaje
);
/// POST /api/liberacion/crear
/// loteId = 0 si http_status != 200.
/// </summary>
public sealed record LiberacionCrearResponse(
    bool Ok,
    string Code,       // OK | DUPLICADA | PARAM_INVALIDO | ERROR
    string Mensaje,
    int LoteId      // 0 si error
);
/// POST /api/liberacion — material de liberación.
/// Resumen: item | Cant | cliente
/// Detalle: wkname | tipo | item | qty_ordered | cliente | vin
/// </summary>
public sealed record LiberacionMaterialResponse(
    bool Ok,
    int TotalResumen,
    int TotalDetalle,
    IReadOnlyList<LiberacionResumenItem> Resumen,
    IReadOnlyList<LiberacionDetalleItem> Detalle
);

// NUEVO — respuesta de GET /api/liberacion/list:
public sealed record LiberacionListResponse(
    bool Ok,
    int Total,
    IReadOnlyList<LoteResumenItem> Resultados
);

// ─── Liberación — snapshot / trazabilidad ─────────────────────────────────────

/// <summary>POST /api/liberacion/{loteId}/snapshot</summary>
public sealed record LiberacionSnapshotGuardarResponse(
    bool Ok,
    string Code,
    string Mensaje,
    int TotalItems
);

/// <summary>Una fila del resumen congelado. Es exactamente lo que fue al Excel.</summary>
public sealed record LiberacionSnapshotItem
{
    public string Hoja { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public string Item { get; init; } = string.Empty;
    public int Cant { get; init; }
    public string Cliente { get; init; } = string.Empty;
}

/// <summary>Cabecera del lote enviado.</summary>
public sealed record LiberacionSnapshotCabecera
{
    public int LoteId { get; init; }
    public string LiberadoPor { get; init; } = string.Empty;
    public string? LiberadoEn { get; init; }
    public string? EnviadoEn { get; init; }
    public string? EnviadoPor { get; init; }
    public string? Destinatarios { get; init; }
    public string? WkEtiqueta { get; init; }
    public string? Cliente { get; init; }
    public string? Archivo { get; init; }
    public int TotalItems { get; init; }
    public string Estatus { get; init; } = string.Empty;   // Creado | Enviado | Reemplazado
    public int TotalSemanas { get; init; }

    // ── 3/11/2026 MF — la bandera de lote desactualizado ─────────────────────
    //
    // Se escribe desde el merge desde las 12:39 del 3/11 y hasta ahora nadie la
    // leia. Pasa a NULL cuando el lote sigue valiendo.
    //
    // `DesactualizadoEn` ES la bandera; el bit aparte se desincronizaria.

    /// <summary>Cuando dejo de ser cierto el papel. NULL = sigue valiendo.</summary>
    public string? DesactualizadoEn { get; init; }

    /// <summary>El PRIMER motivo, el que lo invalido. Los posteriores solo cuentan.</summary>
    public string? DesactualizadoMotivo { get; init; }

    public string? DesactualizadoPor { get; init; }

    /// <summary>Cuantas veces se toco despues de salir. 0 = ninguna.</summary>
    public int DesactualizadoVeces { get; init; }
}

/// <summary>Semana del lote, tal como quedó al momento del envío.</summary>
public sealed record LiberacionSnapshotSemana
{
    public string Wkname { get; init; } = string.Empty;
    public string Estatus { get; init; } = string.Empty;
    public string? Fechacorte { get; init; }
}

/// <summary>GET /api/liberacion/{loteId}/snapshot</summary>
public sealed record LiberacionSnapshotGetResponse(
    bool Ok,
    LiberacionSnapshotCabecera? Lote,
    IReadOnlyList<LiberacionSnapshotItem> Resumen,
    IReadOnlyList<LiberacionSnapshotSemana> Semanas
);

/// <summary>Fila del selector de reimpresión.</summary>
public sealed record LiberacionHistorialItem
{
    public int LoteId { get; init; }
    public string? WkEtiqueta { get; init; }
    public string? Cliente { get; init; }
    public string? EnviadoEn { get; init; }
    public string? EnviadoPor { get; init; }
    public int TotalItems { get; init; }
    public string? Archivo { get; init; }
    public string Estatus { get; init; } = string.Empty;
    public int TotalSemanas { get; init; }

    // ── 3/11/2026 MF — la bandera de lote desactualizado ─────────────────────
    //
    // Se escribe desde el merge desde las 12:39 del 3/11 y hasta ahora nadie la
    // leia. Pasa a NULL cuando el lote sigue valiendo.
    //
    // `DesactualizadoEn` ES la bandera; el bit aparte se desincronizaria.

    /// <summary>Cuando dejo de ser cierto el papel. NULL = sigue valiendo.</summary>
    public string? DesactualizadoEn { get; init; }

    /// <summary>El PRIMER motivo, el que lo invalido. Los posteriores solo cuentan.</summary>
    public string? DesactualizadoMotivo { get; init; }

    public string? DesactualizadoPor { get; init; }

    /// <summary>Cuantas veces se toco despues de salir. 0 = ninguna.</summary>
    public int DesactualizadoVeces { get; init; }
}

/// <summary>GET /api/liberacion/historial</summary>
public sealed record LiberacionHistorialResponse(
    bool Ok,
    int Total,
    IReadOnlyList<LiberacionHistorialItem> Resultados
);

public sealed record SchedulingSemanaItem
{
    public string Wkname { get; init; } = string.Empty;
    public string Cliente { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public int TotalVins { get; init; }
    public int TotalItems { get; init; }
    public int ItemsEntregados { get; init; }
    public int ItemsPendientes { get; init; }
    public decimal PctEntregado { get; init; }
    public string? CreadoEn { get; init; }
}
// <summary>RS2 — detalle de una semana específica (solo si se pasó @wkname).</summary>
public sealed record SchedulingDetalleItem
{
    public string Wkname { get; init; } = string.Empty;
    public string Vin { get; init; } = string.Empty;
    public string VinDesc { get; init; } = string.Empty;
    public string Overlay { get; init; } = string.Empty;
    public string Grupo { get; init; } = string.Empty;
    public string Item { get; init; } = string.Empty;
    public string ItemDescripcion { get; init; } = string.Empty;
    public int? Locacion { get; init; }
    public string? LocacionDescripcion { get; init; }
    public int? CntVines { get; init; }
    public string? Operador { get; init; }
    public string? EscaneadoEn { get; init; }
    public string? Entregado { get; init; }
    public string? EntregadoPor { get; init; }
    public string? EntregadoIncSup { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public string Cliente { get; init; } = string.Empty;
}

public sealed record SchedulingResponse(
    bool Ok,
    int TotalSemanas,
    IReadOnlyList<SchedulingSemanaItem> Semanas,
    // Null cuando no se pasó @wkname
    IReadOnlyList<SchedulingDetalleItem>? Detalle
);


public sealed record DescanBuscarItem
{
    public int Id { get; init; }
    public string Wkname { get; init; } = string.Empty;
    public string Cliente { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public string Vin { get; init; } = string.Empty;
    public string? Modelo { get; init; }
    public string? CoNum { get; init; }
    public string? Secuencia { get; init; }
    public string? Grupo { get; init; }
    public string? Vindesc { get; init; }
    public int? Locacion { get; init; }
    public string? LocacionDesc { get; init; }
    public string Item { get; init; } = string.Empty;
    public string? ItemDescripcion { get; init; }
    public string? Operador { get; init; }   // null = sin escanear
    public string? EscaneadoEn { get; init; }
    public string? Entregado { get; init; }
    public string? EntregadoPor { get; init; }
    public bool Bloqueado { get; init; }   // true = ya entregado, no descaneable
}

public sealed record DescanBuscarResponse(
    bool Ok,
    int Total,
    IReadOnlyList<DescanBuscarItem> Resultados
);

public sealed record DescaneoAplicarResponse(
    bool Ok,
    string Message,
    int Id,
    string Wkname,
    string Vin,
    string Item,
    int? Locacion,
    string? OperadorRemovido,
    string? EscaneadoEn
);
// ─── Listas de prioridad ──────────────────────────────────────────────────

/// <summary>NIVEL 1 — el contenedor de la semana.</summary>
public sealed record ListaPrioridadItem
{
    public int Id { get; init; }
    public string Wkname { get; init; } = string.Empty;
    public string Cliente { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? CreadoPor { get; init; }
    public string? CreatedAt { get; init; }
    public int TotalListas { get; init; }
    public int TotalItems { get; init; }
}

public sealed record ListaPrioridadListResponse(
    bool Ok,
    IReadOnlyList<ListaPrioridadItem> Prioridades
);

public sealed record ListaPrioridadCrearResponse(bool Ok, int PrioridadId);

/// <summary>NIVEL 2 — la lista con su color y su prioridad.</summary>
public sealed record ListaActivaItem
{
    public int Id { get; init; }
    public int PrioridadId { get; init; }
    /// <summary>1 = va primero. Esta es la prioridad.</summary>
    public int Orden { get; init; }
    public string Nombre { get; init; } = string.Empty;
    /// <summary>'#RRGGBB' — el color que eligió el operador.</summary>
    public string ColorHex { get; init; } = string.Empty;
    public string? FiltrosJson { get; init; }
    public string? AsignadoA { get; init; }
    public string? CreadoPor { get; init; }
    public string? CreatedAt { get; init; }
    /// <summary>CIRCUITOS en la lista.</summary>
    public int TotalItems { get; init; }
    /// <summary>Circuitos que esta lista comparte con una de mayor prioridad.</summary>
    public int ItemsCedidos { get; init; }
    /// <summary>
    /// VINs pendientes que de verdad le tocan a esta lista (sin los cedidos).
    /// OJO: son VINs, no circuitos. NO lo dividas entre TotalItems — esa es
    /// exactamente la mezcla de unidades que producia el 245.6% en
    /// Kit_vin_wk_grp_status. Para el porcentaje usa CircuitosPendientes.
    /// </summary>
    public int PendienteEfectivo { get; init; }
    /// <summary>
    /// CIRCUITOS con al menos 1 VIN pendiente. Esto es lo comparable contra
    /// TotalItems: "faltan 8 de 10".
    /// </summary>
    public int CircuitosPendientes { get; init; }
    /// <summary>
    /// PIEZAS (VINs DISTINTOS) que le faltan a esta lista. Tercera unidad, y
    /// la unica que coincide con lo que cuenta la operadora en el piso.
    /// 0 si la instancia todavia no tiene el SQL v2.
    /// </summary>
    public int PiezasPendientes { get; init; }
}

public sealed record ListasActivasResponse(
    bool Ok,
    IReadOnlyList<ListaActivaItem> Listas
);

public sealed record ListaCrearResponse(bool Ok, int ListaId, int Orden, int ItemsInsertados);

/// <summary>
/// JSON: { ok, insertados, movidos, yaEnPrioridadMayor }.
/// `Movidos` NO mueve nada de otra lista: cuenta los circuitos que YA estaban
/// en ESTA lista y cambiaron de etiqueta. El nombre es historico.
/// `YaEnPrioridadMayor` si mira las otras listas del contenedor — es el aviso
/// "12 de 47 ya estan en Prioridad 1".
/// </summary>
public sealed record ListaAgregarResponse(
    bool Ok, int Insertados, int Movidos = 0, int YaEnPrioridadMayor = 0);
public sealed record ListaOkResponse(bool Ok);
public sealed record ListaReordenarResponse(bool Ok, int Orden);

public sealed record ListaHeaderItem
{
    public int Id { get; init; }
    public int PrioridadId { get; init; }
    public int Orden { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string ColorHex { get; init; } = string.Empty;
    public string? FiltrosJson { get; init; }
    public string? AsignadoA { get; init; }
    public string? CreadoPor { get; init; }
    public string? CreatedAt { get; init; }
    public string Wkname { get; init; } = string.Empty;
    public string Cliente { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public string? PrioridadNombre { get; init; }
}

/// <summary>NIVEL 3 — el circuito.</summary>
public sealed record ListaDetalleItem
{
    public int Id { get; init; }
    public string Item { get; init; } = string.Empty;
    public string? Locacion { get; init; }
    /// <summary>De qué grupo salió — alimenta la franja del panel F6.</summary>
    public string? Grupo { get; init; }
    /// <summary>El label dentro de la lista.</summary>
    public string? Etiqueta { get; init; }
    public string? CreadoPor { get; init; }
    public string? CreatedAt { get; init; }
    public string? NotaArea { get; init; }
    public int PendienteActual { get; init; }
    public int TrabajadoActual { get; init; }
    /// <summary>
    /// LA ORDEN DE LA SEMANA para este circuito: todo lo que trae la semana,
    /// de TODOS los grupos, kiteado y pendiente.
    ///
    /// Alcance distinto a PendienteActual a proposito. La operadora surte
    /// contra la orden, no contra el faltante: si le faltan 76 y la orden trae
    /// 100, va por los 100. No lo compares ni lo dividas con los otros dos.
    /// 0 si el servidor todavia no tiene el parche 2.
    /// </summary>
    public int OrdenSemana { get; init; }
    /// <summary>
    /// null = el circuito es de esta lista. Con valor = pertenece a esa
    /// prioridad mayor, y aquí sale solo como referencia.
    /// </summary>
    public int? CedidoAOrden { get; init; }
}

public sealed record ListaDetalleResponse(
    bool Ok,
    ListaHeaderItem Lista,
    IReadOnlyList<ListaDetalleItem> Items
);

/// <summary>Lo que pinta la franja de color del panel F6: una fila por (grupo, lista).</summary>
public sealed record GrupoMarcadoItem
{
    public string Grupo { get; init; } = string.Empty;
    public int ListaId { get; init; }
    public int Orden { get; init; }
    public string ListaNombre { get; init; } = string.Empty;
    public string ColorHex { get; init; } = string.Empty;
    public int Circuitos { get; init; }
}

public sealed record GruposMarcadosResponse(
    bool Ok,
    IReadOnlyList<GrupoMarcadoItem> Grupos
);

/// <summary>
/// Una PIEZA pendiente: un VIN con los circuitos que le faltan.
///
/// Es la unidad que cuenta la operadora ("me deberian salir 43") y la que la
/// pantalla nunca mostraba: enseñaba CIRCUITOS y no decia de que unidad
/// hablaba. Una lista de 53 circuitos puede ser 45 piezas.
/// </summary>
public sealed record ListaPiezaItem
{
    public string Vin { get; init; } = string.Empty;
    public string? Grupo { get; init; }
    /// <summary>Locacion real del VIN (el rack). int en VinBusiness_DB_macro.</summary>
    public int? Locacion { get; init; }
    public string? VinDesc { get; init; }
    /// <summary>sequence_vin — el orden en que sale de produccion.</summary>
    public string? Secuencia { get; init; }
    /// <summary>Cuantos circuitos de ESTA lista le faltan a esta pieza.</summary>
    public int CircuitosFaltan { get; init; }
    /// <summary>De esos, cuantos le tocan a una lista de mayor prioridad.</summary>
    public int CircuitosCedidos { get; init; }
    /// <summary>Los circuitos, separados por coma. La UI los parte.</summary>
    public string Circuitos { get; init; } = string.Empty;
}

public sealed record ListaPiezasResponse(
    bool Ok,
    int Total,
    IReadOnlyList<ListaPiezaItem> Piezas
);
public sealed record FechaCorteDerivadaResponse(
    bool Ok,
    int Semana,
    int Anio,
    string? Fechacorte,  // null si el corte aún no ocurrió
    string Mensaje
);

/// <summary>
/// Un VIN que requiere atención, detectado por Kit_vin_expeditados_detectar.
/// Motivos: FUERA_MACRO (llegó tarde) · RE_REPEDIDO (re-pedido) ·
/// SIN_WKNAME (sin semana, no entra a ninguna macro).
/// </summary>
public sealed record ExpeditadoItem
{
    public int Id { get; init; }
    public string Vin { get; init; } = string.Empty;

    /// <summary>
    /// NULL cuando el motivo es SIN_WKNAME: ese VIN no tiene semana asignada.
    /// El front lo usa para deshabilitar Mover — el destino EXP se deriva de la
    /// semana origen, así que sin ella no se puede armar.
    /// </summary>
    public string? WknameOrigen { get; init; }

    public string? Tipo { get; init; }
    public string? DueDate { get; init; }
    public string? DetectadoEn { get; init; }
    public string Resolucion { get; init; } = string.Empty;

    // ── Detector v2 (8/2026) ────────────────────────────────────────────────

    /// <summary>FUERA_MACRO · RE_REPEDIDO · SIN_WKNAME</summary>
    public string? MotivoDeteccion { get; init; }

    /// <summary>Días transcurridos desde el due_date. NULL si no está vencido.</summary>
    public int? DiasVencido { get; init; }

    /// <summary>Días que lleva sin resolverse desde que se detectó.</summary>
    public int? DiasPendiente { get; init; }
}

/// <summary>GET /api/expeditados</summary>
public sealed record ExpeditadosListResponse(
    bool Ok,
    int Total,
    IReadOnlyList<ExpeditadoItem> Resultados
);

/// <summary>POST /api/expeditados/mover</summary>
public sealed record ExpeditadosMoverResponse(
    bool Ok,
    string Mensaje,
    string? WknameDestino,          // wk29_3_Body_EXP1
    IReadOnlyList<string> Vins
);

/// <summary>POST /api/expeditados/ignorar</summary>
public sealed record ExpeditadosIgnorarResponse(
    bool Ok,
    string Mensaje,
    int Afectados
);