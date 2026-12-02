namespace ApiKiteo.API.Configuration;

/// <summary>
/// Nombres de los Stored Procedures configurados en appsettings.json
/// sección "StoredProcedures". Nunca hardcodeados en código.
/// </summary>
public sealed class StoredProceduresOptions
{
    public const string SectionName = "StoredProcedures";

    // ── Auth ──────────────────────────────────────────────────────────────────
    public string GetUserAccess { get; init; } = string.Empty;

    // ── Semanas ───────────────────────────────────────────────────────────────
    public string GetSemanas { get; init; } = string.Empty;
    public string GetSemanasPendientes { get; init; } = string.Empty;

    // ── Empleados ─────────────────────────────────────────────────────────────
    public string CheckEmpleado { get; init; } = string.Empty;

    // ── VINs ──────────────────────────────────────────────────────────────────
    public string GetSemanaLoc { get; init; } = string.Empty;
    public string GetSemanaGrpStatus { get; init; } = string.Empty;
    public string GetSemanaGrpFaltantes { get; init; } = string.Empty;
    public string GetSemanaVinStatus { get; init; } = string.Empty;

    // ── Escaneo ───────────────────────────────────────────────────────────────
    public string GetVinToAdjust { get; init; } = string.Empty;
    public string EscanearAjuste { get; init; } = string.Empty;
    public string Escanear { get; init; } = string.Empty;
    public string EntregarVines { get; init; } = string.Empty;

    // ── Admin ─────────────────────────────────────────────────────────────────
    public string AprobarSemana { get; init; } = string.Empty;

    // ── Admin — Roles ─────────────────────────────────────────────────────────
    public string GetAdminRolesList { get; init; } = string.Empty;
    public string AdminRoleAdd { get; init; } = string.Empty;
    public string AdminRoleRemove { get; init; } = string.Empty;
    public string AdminRoleUpdate { get; init; } = string.Empty;
    // ── MandarFinal ────────────────────────────────────────────────────────────
    public string MandarFinalList { get; init; } = string.Empty;
    public string MandarFinalAdd { get; init; } = string.Empty;
    public string MandarFinalRemove { get; init; } = string.Empty;
    public string MandarFinalParents { get; init; } = string.Empty;
    public string MandarFinalPorParent { get; init; } = string.Empty;
    // ── Wks ────────────────────────────────────────────────────────────────────
    public string WksStatusBoard { get; init; } = string.Empty;

    public string BuscarCircuito { get; init; } = string.Empty;
    public string PreviewSemana { get; init; } = string.Empty;
    public string CrearDb { get; init; } = string.Empty;
    // ── liberacion ─────────────────────────────────────────────────────────────────
    public string LiberacionSemanas { get; init; } = string.Empty;
    public string WksLiberacion { get; init; } = string.Empty;  // Kit_vin_wks_liberacion
    public string LiberacionCrear { get; init; } = string.Empty;  // Kit_vin_liberacion_crear
    public string LiberacionGet { get; init; } = string.Empty;  // Kit_vin_liberacion_get
    public string CorteIngresar { get; init; } = string.Empty;  // Kit_vin_corte_ingresar
    public string LiberacionList { get; init; } = string.Empty;
    public string LiberacionSnapshotGuardar { get; init; } = string.Empty;  // Kit_vin_liberacion_snapshot_guardar
    public string LiberacionSnapshotGet { get; init; } = string.Empty;  // Kit_vin_liberacion_snapshot_get
    public string LiberacionHistorial { get; init; } = string.Empty;  // Kit_vin_liberacion_historial

    // ── MF 4/11/2026 · compuerta 1 ──────────────────────────────────────
    // Objetos NUEVOS: no reemplazan nada, asi que se crearon con su nombre
    // final (script 174) sin el baile del _V2 y el sp_rename.
    public string WkRenombrar { get; init; } = string.Empty;  // Kit_vin_wk_renombrar
    public string WkPapelera { get; init; } = string.Empty;  // Kit_vin_wk_papelera
    public string WkPremerge { get; init; } = string.Empty;  // Kit_vin_wk_premerge (script 206)
    public string WkSacarCortados { get; init; } = string.Empty;  // Kit_vin_wk_sacar_cortados (script 211)
    public string WkMover { get; init; } = string.Empty;  // Kit_vin_wk_mover (script 223a)
    public string WkCamiones { get; init; } = string.Empty;  // Kit_vin_wk_camiones (script 224)
    public string UltimaCarga { get; init; } = string.Empty;  // Kit_vin_ultima_carga (script 228)
    public string BuscarVin { get; init; } = string.Empty;  // Kit_vin_buscar_vin (script 230)

    // ── MF 02/12/2026 · compuerta 2 (scripts 268/269, parche 0037) ──────
    // Objetos NUEVOS, igual que los de la compuerta 1. Como todos, el nombre
    // va en appsettings (seccion StoredProcedures): agregar las dos llaves al
    // del servidor SIN reemplazar el archivo (trae la conexion).
    public string WkLiberarPiso { get; init; } = string.Empty;  // Kit_vin_wk_liberar_piso (script 268)
    public string WkRetirarPiso { get; init; } = string.Empty;  // Kit_vin_wk_retirar_piso (script 268)
    public string WkMerge { get; init; } = string.Empty;  // Kit_vin_wk_merge (Juntar en Por liberar, 0039)
    public string WkMoverMacro { get; init; } = string.Empty;  // Kit_vin_wk_mover_macro (script 275, 0041)

    public string Scheduling { get; init; } = string.Empty;

    // ── Descaneo ──────────────────────────────────────────────────────────────────
    public string DescanBuscar { get; init; } = string.Empty;  // Kit_vin_descan_buscar
    public string DescaneoAplicar { get; init; } = string.Empty;  // Kit_vin_descaneo_aplicar

    //── Listas de prioridad — modelo de 3 niveles ─────────────────────────────
    // Nivel 1: el contenedor. Nivel 2: la lista con color y orden. Nivel 3: items.
    public string ListaPrioridadCrear { get; init; } = string.Empty;  // Kit_lista_prioridad_crear
    public string ListaPrioridadList { get; init; } = string.Empty;  // Kit_lista_prioridad_list
    public string ListasActivas { get; init; } = string.Empty;  // Kit_listas_activas
    public string ListaCrear { get; init; } = string.Empty;  // Kit_lista_crear
    public string ListaActualizar { get; init; } = string.Empty;  // Kit_lista_actualizar
    public string ListaReordenar { get; init; } = string.Empty;  // Kit_lista_reordenar
    public string ListaDetalle { get; init; } = string.Empty;  // Kit_lista_detalle
    public string ListaAgregar { get; init; } = string.Empty;  // Kit_lista_agregar
    public string ListaNota { get; init; } = string.Empty;  // Kit_lista_nota
    public string ListaQuitarItem { get; init; } = string.Empty;  // Kit_lista_quitar_item
    public string ListaEliminar { get; init; } = string.Empty;  // Kit_lista_eliminar
    public string ListaGruposMarcados { get; init; } = string.Empty;  // Kit_lista_grupos_marcados
    public string ListaPiezas { get; init; } = string.Empty;  // Kit_lista_piezas

    // ── Expeditados ───────────────────────────────────────────────────────────
    public string ExpeditadosDetectar { get; init; } = string.Empty;
    public string ExpeditadosMover { get; init; } = string.Empty;
    public string ExpeditadosIgnorar { get; init; } = string.Empty;

}