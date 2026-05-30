using System.ComponentModel.DataAnnotations;

namespace ITInventorySystem.Models;

public enum AssetCategory
{
    [Display(Name = "PC")]
    PC,
    [Display(Name = "Notebook")]
    Laptop,
    [Display(Name = "Impresora")]
    Printer,
    [Display(Name = "Monitor")]
    Monitor,
    [Display(Name = "Equipo de red")]
    NetworkDevice,
    [Display(Name = "Otro")]
    Other
}

public enum AssetStatus
{
    [Display(Name = "Activo")]
    Active,
    [Display(Name = "Inactivo")]
    Inactive,
    [Display(Name = "En mantencion")]
    UnderMaintenance,
    [Display(Name = "Danado")]
    Damaged,
    [Display(Name = "Baja")]
    Retired,
    [Display(Name = "Perdido")]
    Lost
}

public enum MaintenanceType
{
    [Display(Name = "Preventiva")]
    Preventive,
    [Display(Name = "Correctiva")]
    Corrective,
    [Display(Name = "Emergencia")]
    Emergency,
    [Display(Name = "Upgrade")]
    Upgrade
}

public enum MaintenanceStatus
{
    [Display(Name = "Ingresada")]
    Logged,
    [Display(Name = "En proceso")]
    InProgress,
    [Display(Name = "Cerrada")]
    Completed
}

public enum DocumentKind
{
    [Display(Name = "Acta de entrega")]
    DeliveryReceipt,
    [Display(Name = "Evidencia de mantencion")]
    MaintenanceEvidence,
    [Display(Name = "Factura")]
    Invoice,
    [Display(Name = "Garantia")]
    Warranty,
    [Display(Name = "Foto")]
    Photo,
    [Display(Name = "Otro")]
    Other
}

public enum BillingCycle
{
    [Display(Name = "Mensual")]
    Monthly,
    [Display(Name = "Anual")]
    Annual,
    [Display(Name = "Unica vez")]
    OneTime
}

public enum BudgetRequestStatus
{
    [Display(Name = "Borrador")]
    Draft,
    [Display(Name = "Solicitado")]
    Requested,
    [Display(Name = "Aprobado")]
    Approved,
    [Display(Name = "Rechazado")]
    Rejected,
    [Display(Name = "Comprado")]
    Purchased
}

public enum BudgetItemType
{
    [Display(Name = "Activo")]
    Asset,
    [Display(Name = "Licencia")]
    License,
    [Display(Name = "Servicio")]
    Service,
    [Display(Name = "Consumible")]
    Consumable,
    [Display(Name = "Otro")]
    Other
}

public enum AssignmentKind
{
    [Display(Name = "Asignacion fija")]
    Standard,
    [Display(Name = "Prestamo temporal")]
    TemporaryLoan,
    [Display(Name = "Equipo compartido")]
    SharedDevice,
    [Display(Name = "Uso por turno")]
    ShiftShared,
    [Display(Name = "Uso por area")]
    DepartmentShared,
    [Display(Name = "Devolucion")]
    Return
}

public enum AccessAccountType
{
    [Display(Name = "Cuenta individual")]
    IndividualUser,
    [Display(Name = "Buzon compartido")]
    SharedMailbox,
    [Display(Name = "Cuenta del equipo")]
    DeviceAccount,
    [Display(Name = "Cuenta de servicio")]
    ServiceAccount,
    [Display(Name = "Cuenta externa")]
    ExternalAccount
}

public enum AccessUsageMode
{
    [Display(Name = "Uso individual")]
    Individual,
    [Display(Name = "Equipo compartido")]
    SharedDevice,
    [Display(Name = "Contraturno")]
    ShiftShared,
    [Display(Name = "Uso por area")]
    DepartmentShared
}

public enum RenewalKind
{
    [Display(Name = "Garantia")]
    Warranty,
    [Display(Name = "SLA / soporte")]
    SupportSla,
    [Display(Name = "Dominio")]
    Domain,
    [Display(Name = "Certificado SSL")]
    SslCertificate,
    [Display(Name = "Contrato de mantencion")]
    MaintenanceContract,
    [Display(Name = "Otro")]
    Other
}
