using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using ITInventorySystem.Models;

namespace ITInventorySystem.Helpers;

/// <summary>
/// Provides static observable collections of enum values for binding to ComboBoxes.
/// </summary>
public static class EnumHelper
{
    /// <summary>
    /// All asset categories including a null sentinel for "All Categories" (used in filter dropdowns).
    /// </summary>
    public static ObservableCollection<AssetCategory?> AssetCategories { get; } =
    [
        null,           // represents "All"
        AssetCategory.PC,
        AssetCategory.Laptop,
        AssetCategory.Printer,
        AssetCategory.Monitor,
        AssetCategory.NetworkDevice,
        AssetCategory.Other
    ];

    /// <summary>
    /// Non-null asset categories for the detail form (no "All" option).
    /// </summary>
    public static ObservableCollection<AssetCategory> AssetCategoriesNonNull { get; } =
    [
        AssetCategory.PC,
        AssetCategory.Laptop,
        AssetCategory.Printer,
        AssetCategory.Monitor,
        AssetCategory.NetworkDevice,
        AssetCategory.Other
    ];

    /// <summary>
    /// All asset statuses including a null sentinel for "All Statuses" (used in filter dropdowns).
    /// </summary>
    public static ObservableCollection<AssetStatus?> AssetStatuses { get; } =
    [
        null,           // represents "All"
        AssetStatus.Active,
        AssetStatus.Inactive,
        AssetStatus.UnderMaintenance,
        AssetStatus.Damaged,
        AssetStatus.Retired,
        AssetStatus.Lost
    ];

    /// <summary>
    /// Non-null asset statuses for the detail form (no "All" option).
    /// </summary>
    public static ObservableCollection<AssetStatus> AssetStatusesNonNull { get; } =
    [
        AssetStatus.Active,
        AssetStatus.Inactive,
        AssetStatus.UnderMaintenance,
        AssetStatus.Damaged,
        AssetStatus.Retired,
        AssetStatus.Lost
    ];

    public static ObservableCollection<BillingCycle> BillingCycles { get; } =
    [
        BillingCycle.Monthly,
        BillingCycle.Annual,
        BillingCycle.OneTime
    ];

    public static ObservableCollection<BudgetRequestStatus> BudgetStatuses { get; } =
    [
        BudgetRequestStatus.Draft,
        BudgetRequestStatus.Requested,
        BudgetRequestStatus.Approved,
        BudgetRequestStatus.Rejected,
        BudgetRequestStatus.Purchased
    ];

    public static ObservableCollection<BudgetItemType> BudgetItemTypes { get; } =
    [
        BudgetItemType.Asset,
        BudgetItemType.License,
        BudgetItemType.Service,
        BudgetItemType.Consumable,
        BudgetItemType.Other
    ];

    public static ObservableCollection<MaintenanceType> MaintenanceTypes { get; } =
    [
        MaintenanceType.Preventive,
        MaintenanceType.Corrective,
        MaintenanceType.Emergency,
        MaintenanceType.Upgrade
    ];

    public static ObservableCollection<MaintenanceStatus> MaintenanceStatuses { get; } =
    [
        MaintenanceStatus.Logged,
        MaintenanceStatus.InProgress,
        MaintenanceStatus.Completed
    ];

    public static ObservableCollection<AssignmentKind> AssignmentKinds { get; } =
    [
        AssignmentKind.Standard,
        AssignmentKind.TemporaryLoan,
        AssignmentKind.SharedDevice,
        AssignmentKind.ShiftShared,
        AssignmentKind.DepartmentShared,
        AssignmentKind.Return
    ];

    public static ObservableCollection<AccessAccountType> AccessAccountTypes { get; } =
    [
        AccessAccountType.IndividualUser,
        AccessAccountType.SharedMailbox,
        AccessAccountType.DeviceAccount,
        AccessAccountType.ServiceAccount,
        AccessAccountType.ExternalAccount
    ];

    public static ObservableCollection<AccessUsageMode> AccessUsageModes { get; } =
    [
        AccessUsageMode.Individual,
        AccessUsageMode.SharedDevice,
        AccessUsageMode.ShiftShared,
        AccessUsageMode.DepartmentShared
    ];

    public static ObservableCollection<RenewalKind> RenewalKinds { get; } =
    [
        RenewalKind.Warranty,
        RenewalKind.SupportSla,
        RenewalKind.Domain,
        RenewalKind.SslCertificate,
        RenewalKind.MaintenanceContract,
        RenewalKind.Other
    ];

    /// <summary>
    /// Returns the Display Name attribute value for an enum, or its ToString() as fallback.
    /// </summary>
    public static string GetDisplayName(Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        var attr = field?.GetCustomAttribute<DisplayAttribute>();
        return attr?.Name ?? value.ToString();
    }

    public static string GetCategoryPrefix(AssetCategory category)
    {
        return category switch
        {
            AssetCategory.PC => "PC",
            AssetCategory.Laptop => "LTP",
            AssetCategory.Printer => "PRN",
            AssetCategory.Monitor => "MON",
            AssetCategory.NetworkDevice => "NET",
            _ => "OTH"
        };
    }
}
