using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ApiKiteo.API.Models.Requests;

// ─── Auth ────────────────────────────────────────────────────────────────────

/// <summary>POST /auth/login</summary>
public sealed record AuthLoginRequest(
    [Required] string Username,
    [Required] string Password
);

// ─── Semanas ──────────────────────────────────────────────────────────────────

// GET /semanas?cliente=TBB&tipo=CEA   (query params, no body)
// GET /semanas_pendientes              (sin parámetros)

/// <summary>POST /semana_grp_faltantes</summary>
public sealed record SemanaGrpFaltantesRequest(
    string Wkname,
    IReadOnlyList<string> Grupos,
    string? Det,
    string? Descripcion   // NUEVO: "BodyCVZC" | "BodyCVZD" | null
);

// ─── Escaneo ──────────────────────────────────────────────────────────────────

/// <summary>POST /vin_to_adjust</summary>
public sealed record VinToAdjustRequest(
    [Required] string Wkname,
    [Required] string Item,
    [Required] string Empleado
);

/// <summary>POST /escanear_ajuste</summary>
public sealed record EscanearAjusteRequest(
    [Required] string Wkname,
    [Required] string Item,
    [Required] string Empleado,
    [Required] List<string> Vines
);

/// <summary>POST /escanear</summary>
public sealed record EscanearRequest(
    [Required] string Wkname,
    [Required] string Item,
    [Required] int Cantidad,
    [Required] string Empleado
);

/// <summary>POST /semana_vines_entrega</summary>
public sealed record SemanaVinesEntregaRequest(
    [Required] string Wkname,
    [Required] string Empleado,
    [Required] List<string> Vines,
    string? Comentario,
    string? Supervisor
);

// ─── Admin ────────────────────────────────────────────────────────────────────

/// <summary>POST /api/semanas/aprobar</summary>
public sealed record AprobarSemanaRequest(
    [Required] string Wkname,
    [Required] string AprobadoPor
);

/// <summary>
/// POST /api/semanas/crear
/// wknamerename es opcional — si viene, el SP renombra el wkname después de insertar.
/// usuario registra quién ejecutó kit_vin_crea_db.
/// </summary>
public sealed record CrearDbRequest(
    [Required] string Wkname,
    string? Wknamerename,
    string? Usuario
);

/// <summary>
/// GET /api/macro/export
/// Todos los filtros son opcionales.
/// Sin filtros → últimas 4 semanas por recorddate.
/// wknames: lista separada por comas — ej: wk22_196_CEA,wk21_142_CEA
/// </summary>
public sealed record MacroExportRequest(
    string? Wknames,    // CSV string → se parsea en el controller
    string? Tipo,
    string? Cliente,
    DateOnly? Desde,
    DateOnly? Hasta
);

/// <summary>POST /escanear_bulk — uso temporal para carga masiva</summary>
public sealed record EscanearBulkRequest(
    [Required] string Wkname,
    [Required] string Empleado,
    [Required] List<EscanearBulkItem> Items
);

public sealed record EscanearBulkItem(
    [Required] string Item,
    [Required] int Cantidad
);

// ─── Admin — Roles ────────────────────────────────────────────────────────────

/// <summary>POST /api/roles</summary>
public sealed record RoleAddRequest(
    [Required] string Username,
    [Required] string FullName,
    [Required] string Access,   // LPaccess | FAaccess | IPaccess | SCHaccess
    [Required] string Site,
    [Required] string CreatedBy
);

/// <summary>DELETE /api/roles/{id}</summary>
public sealed record RoleRemoveRequest(
    [Required] string RemovedBy
);

/// <summary>PUT /api/roles/{id}</summary>
public sealed record RoleUpdateRequest(
    [Required] string Access,   // LPaccess | FAaccess | IPaccess | SCHaccess
    [Required] string UpdatedBy
);


// ─── MandarFinal ──────────────────────────────────────────────────────────────


/// POST /mandar_final/add
/// sitio opcional — si viene, el SP valida items contra CNDetalle
/// usando el lunes de producción calculado internamente.
public sealed record MandarFinalAddRequest(
    [Required] List<string> Items,
    [Required] string Usuario,
    string? Sitio
);

/// POST /mandar_final/remove
public sealed record MandarFinalRemoveRequest(
    [Required] List<string> Items,
    [Required] string Usuario
);

// ─── Wks ──────────────────────────────────────────────────────────────────────

/// <summary>
/// POST /wks/status_board
/// El SP espera {"wkname": ["wk20_108_CEA", "wk20_111_ZC/ZD", ...]}.
/// Cada wkname tiene formato: {semana}_{vinCant}_{tipo}.
/// Un wkname con tipo compuesto (ZC/ZD) se expande internamente en 2 filas por el SP.
/// </summary>
public sealed record WksStatusBoardRequest(
    [Required][MinLength(1)] List<string> Wknames
);


// ─── Wks — cache cleanup ──────────────────────────────────────────────────────

/// <summary>POST /wks/cache/cleanup</summary>
public sealed record WksCacheCleanupRequest(
    int SemanasRetener = 8,   // cuántas semanas retener en cache
    int HorasCompletadas = 48   // horas antes de borrar semanas al 100%
);
/// <summary>GET /api/liberacion/semanas y POST /api/liberacion/resumen y /detalle</summary>
public sealed record LiberacionRequest(
    [Required][MinLength(1)] List<string> Wknames,
    [Required] string Username,
    string Cliente = "TODOS"   // TODOS | TBB | BB
);
/// <summary>POST /api/liberacion/corte/ingresar</summary>
public sealed record CorteIngresarRequest(
    [Required] int LoteId,
    [Required] string Wkname,
    [Required] int Semana,    // 1-53 — el WinForms lo pre-llena del wkname
    [Required] int Anio,      // ej. 2026
    [Required] string Username
);

/// <summary>
/// POST /api/liberacion/wk/renombrar
///
/// NO lleva nombre nuevo, y es a proposito: el numero del wkname es un dato
/// DERIVADO (camiones distintos de la semana), no un dato de negocio. Si el
/// front mandara el nombre, cada correccion seria una oportunidad de teclear
/// otro numero equivocado. El SP lo recalcula con la misma formula del loader.
///
/// Confirmar=false → el SP simula y devuelve code=SIMULACION con el nombre que
/// pondria. Confirmar=true → escribe. El WinForm hace las dos llamadas.
/// </summary>
public sealed record WkRenombrarRequest(
    [Required] string Wkname,
    [Required] string Username,
    bool Confirmar = false,
    // MF 27/11/2026 (0033) - numero de semana nuevo (1-53). El cambio de anio
    // (1/1/2027 en viernes) nombra wk1/wk2 lo que Scheduling necesita como
    // wk52/wk1. Este SI lo escribe Scheduling: es un dato de negocio (su
    // calendario), no derivado. El conteo de camiones lo sigue calculando el SP.
    // null = como antes: solo se corrige el conteo.
    int? Semana = null,
    // MF 08/12/2026 (0049) - "Marcar como expeditado" (Renombrar de Pre-Corte):
    // el SP (283) le agrega _EXP<n> al nombre. Caso wk53_1_SP: Scheduling
    // escribia semana 0 para decir expeditado.
    bool Expeditado = false
);

/// <summary>
/// POST /api/liberacion/wk/papelera
///
/// Accion = MOVER → estatus IGNORADA | RESTAURAR → estatus PendienteCorte.
/// Nunca borra y nunca toca el wkname, asi que no deja Vines huerfanas.
/// Confirmar funciona igual que en renombrar, con una vuelta de mas: si la
/// semana tiene macro generada, la primera llamada regresa code=TIENE_MACRO
/// con requiere_confirmacion_fuerte=1 y el WinForm tiene que preguntar otra vez.
/// </summary>
public sealed record WkPapeleraRequest(
    [Required] string Wkname,
    [Required] string Username,
    string? Motivo = null,
    string Accion = "MOVER",   // MOVER | RESTAURAR
    bool Confirmar = false
);

/// <summary>
/// POST /api/liberacion/wk/premerge — 6/11/2026 MF, compuerta 1.
///
/// Junta dos semanas de Pre-Corte ANTES de liberarlas: repunta sus Vines a un
/// solo nombre y deja un header; el otro queda IGNORADA, sin borrarse.
///
/// WkBase decide el numero de semana del nombre final (wk45 + wk46 → wk45_N
/// si la base es la 45). El numero de camiones NO se manda: lo calcula el SP,
/// igual que en renombrar. Confirmar=false simula y devuelve el nombre final.
/// </summary>
public sealed record WkPremergeRequest(
    [Required] string WkBase,
    [Required] string WkMerge,
    [Required] string Username,
    bool Confirmar = false
);

/// <summary>
/// POST /api/liberacion/wk/sacar-cortados — 6/11/2026 MF, compuerta 1.
///
/// Saca de una semana de Pre-Corte los VINs que ya tienen macro en otra
/// semana; regresan a donde se cortaron. Confirmar=false simula.
/// </summary>
public sealed record WkSacarCortadosRequest(
    [Required] string Wkname,
    [Required] string Username,
    bool Confirmar = false
);

/// <summary>
/// POST /api/liberacion/wk/mover — 9/11/2026 MF, compuerta 1 (merge parcial).
///
/// Pasa camiones (o masters, con PorCamion=false) de una semana de Pre-Corte
/// a otra existente del mismo tipo (Destino) o a una nueva (SemanaNueva =
/// "wk46"; el nombre lo calcula el SP). Uno de los dos, no ambos.
/// IncluirHermanas=true mueve tambien las semanas hermanas que trae la
/// simulacion. Confirmar=false simula.
/// </summary>
public sealed record WkMoverRequest(
    [Required] string Origen,
    [Required] IReadOnlyList<string> Ids,
    [Required] string Username,
    string? Destino = null,
    string? SemanaNueva = null,
    bool PorCamion = true,
    bool IncluirHermanas = false,
    bool Confirmar = false
);

/// <summary>
/// POST /api/liberacion/wk/liberar-piso — MF 02/12/2026 (0037), compuerta 2.
///
/// APROBADA (con macro) -> LiberadaAPiso: desde ese momento el piso la ve en
/// su combo. Confirmar=false simula. Si a la macro le faltan arneses o algun
/// grupo pide material de mas de un kit, el SP contesta 409 MACRO_INCOMPLETA /
/// GRUPO_MEZCLADO; para liberarla de todos modos se manda Forzar=true con el
/// Motivo, que queda en la bitacora (decision de la junta del 11/11).
/// </summary>
public sealed record WkLiberarPisoRequest(
    [Required] string Wkname,
    [Required] string Username,
    bool Confirmar = false,
    bool Forzar = false,
    string? Motivo = null
);

/// <summary>
/// POST /api/liberacion/wk/retirar-piso — MF 02/12/2026 (0037), compuerta 2.
///
/// LiberadaAPiso -> APROBADA (vuelve a "por liberar"), solo si la semana no
/// tiene un solo escaneo. Confirmar=false simula.
/// </summary>
public sealed record WkRetirarPisoRequest(
    [Required] string Wkname,
    [Required] string Username,
    bool Confirmar = false,
    string? Motivo = null
);

/// <summary>
/// POST /api/liberacion/wk/merge — MF 02/12/2026 (0039), ventana pre-piso.
///
/// Junta dos semanas que YA tienen macro y siguen en Por liberar (Juntar de
/// Pre-Corte es /wk/premerge). Kit_vin_wk_merge regenera cada mitad con su
/// corte, renumera grupos por firma y revierte todo si falta material
/// (MERGE_INCOMPLETO). WkBase decide la semana del nombre final.
/// WknameFinal = null deja el nombre de la base; el front manda el sugerido
/// por la simulacion. Confirmar=false simula (siempre explicito: el default
/// del SP es 1).
/// </summary>
public sealed record WkMergeRequest(
    [Required] string WkBase,
    [Required] string WkMerge,
    [Required] string Username,
    string? WknameFinal = null,
    bool Confirmar = false
);
/// <summary>
/// POST /api/liberacion/crear
/// Si sobreescribir=false y hay lote activo → SP devuelve 400 DUPLICADA.
/// El WinForm pregunta al usuario y re-llama con sobreescribir=true.
/// </summary>
public sealed record LiberacionCrearRequest(
    [Required] string Username,
    [Required] List<string> Wknames,
    bool Sobreescribir = false
);

/// <summary>Una fila del resumen que se envio a Corte.</summary>
public sealed record LiberacionSnapshotItemRequest(
    [Required] string Hoja,
    string? Tipo,
    [Required] string Item,
    int Cant,
    [Required] string Cliente
);

/// <summary>
/// POST /api/liberacion/{loteId}/snapshot
/// Lo manda el WinForm despues de que el correo sale, con el MISMO resumen que
/// uso para armar el Excel. No se recalcula del lado del servidor a proposito:
/// lo que se congela es lo que Corte recibio, no lo que la query diria ahora.
/// El ORDEN de Items es el orden de las filas del Excel y se conserva.
/// </summary>
public sealed record LiberacionSnapshotRequest(
    [Required] string Username,
    [Required] List<LiberacionSnapshotItemRequest> Items,
    string? Destinatarios = null,
    string? WkEtiqueta = null,
    string? Cliente = null,
    string? Archivo = null
);
public sealed record WksCacheRefreshRequest(
    [Required] string Wkname
);

public sealed record DescanBuscarRequest(
    string? Wkname,
    string? Vin,
    string? Item,
    string? Operador,
    string? Cliente,
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    byte Modo = 1
);

public sealed record DescaneoAplicarRequest(
    [Required] int Id,
    [Required] string Username,
    [Required] string Motivo
);

// ─── Listas de prioridad ──────────────────────────────────────────────────
// Nivel 1: kit_lista_prioridad · Nivel 2: kit_lista · Nivel 3: kit_lista_item

// Los [StringLength] no son decorado: SQL Server TRUNCA un parametro
// demasiado largo SIN error. Una nota de 700 caracteres se guardaba a 500
// y la API devolvia 200. Peor con VARCHAR(20): un usuario de dominio largo
// quedaba truncado en asignado_a y ya no cruzaba contra Central_Access.

/// <summary>Un circuito. `Grupo` es lo que permite pintar la tarjeta del panel F6.</summary>
public sealed record ListaItemInput(
    [Required][StringLength(100)] string Item,
    [StringLength(50)]  string? Locacion,
    [StringLength(50)]  string? Grupo = null,
    [StringLength(100)] string? Etiqueta = null
);

/// <summary>POST /listas/prioridades — crea el contenedor de la semana.</summary>
public sealed record ListaPrioridadCrearRequest(
    [Required][StringLength(50)]  string Wkname,
    [Required][StringLength(10)]  string Cliente,
    [Required][StringLength(50)]  string Tipo,
    [Required][StringLength(100)] string Nombre,
    [Required][StringLength(20)]  string CreadoPor
);

/// <summary>POST /listas — crea una lista de prioridad dentro del contenedor.</summary>
public sealed record ListaCrearRequest(
    [Required] int PrioridadId,
    [Required][StringLength(100)] string Nombre,
    // '#RRGGBB'. El SP lo valida con un CHECK; aqui se valida antes de viajar.
    [Required]
    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "El color debe ser #RRGGBB.")]
    string ColorHex,
    [Required][StringLength(20)] string CreadoPor,
    // Como se armo: grupos, det, filtroLoc, texto, chips. Se guarda tal cual.
    string? FiltrosJson = null,
    [StringLength(20)] string? AsignadoA = null,
    // 1 = mas prioridad. null = al final. 0 empujaba TODAS las listas y
    // dejaba una "Prioridad 0" con un hueco que ya no se podia cerrar.
    [Range(1, int.MaxValue, ErrorMessage = "El orden empieza en 1. Omítelo para ir al final.")]
    int? Orden = null,
    List<ListaItemInput>? Items = null
);

/// <summary>PATCH /listas/{id} — cualquier campo en null se deja como está.</summary>
public sealed record ListaActualizarRequest(
    [Required][StringLength(20)] string Username,
    [StringLength(100)] string? Nombre = null,
    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "El color debe ser #RRGGBB.")]
    string? ColorHex = null,
    // Cadena vacia borra el asignado; null lo deja igual.
    [StringLength(20)] string? AsignadoA = null
);

/// <summary>POST /listas/{id}/reordenar — -1 sube (más prioridad), 1 baja.</summary>
public sealed record ListaReordenarRequest(
    [Required] short Direccion,
    [Required][StringLength(20)] string Username
);

/// <summary>
/// POST /listas/{id}/items. `Etiqueta` es solo el DEFAULT para los items que
/// no traen la suya — cada ListaItemInput puede llevar la propia.
/// </summary>
public sealed record ListaAgregarRequest(
    [Required] List<ListaItemInput> Items,
    [StringLength(100)] string? Etiqueta = null,
    [StringLength(20)]  string? CreadoPor = null,
    /// <summary>
    /// Los GRUPOS del filtro con que se agregaron estos circuitos. Se SUMAN al
    /// alcance de la lista.
    ///
    /// Sin esto, agregar un grupo nuevo a una lista existente mete los
    /// circuitos pero deja `kit_lista_grupo` igual: los conteos de esos
    /// circuitos quedan fuera del alcance y — lo que se ve — el grupo nunca
    /// se colorea en el panel F6.
    /// </summary>
    IReadOnlyList<string>? Grupos = null
);

public sealed record ListaNotaRequest(
    [StringLength(500)] string? NotaArea,
    // Quien la escribio. Va a Boss_transactions.
    [StringLength(20)] string? Username = null
);

public sealed record ListaEliminarRequest(
    [Required] string Username
);

/// <summary>POST /api/expeditados/mover — crea semana EXP con los VINs seleccionados.</summary>
public sealed record ExpeditadosMoverRequest(
    [Required] IReadOnlyList<int> Ids,      // ids de Kit_vin_expeditados
    [Required] string Username
);

/// <summary>POST /api/expeditados/ignorar — descarta sin mover.</summary>
public sealed record ExpeditadosIgnorarRequest(
    [Required] IReadOnlyList<int> Ids,
    [Required] string Username,
    string? Motivo = null
);
