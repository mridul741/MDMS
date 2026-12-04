using System.ComponentModel.DataAnnotations;

namespace MDMS.Frontend.Models;

public sealed record ApiWriteResult<T>(
    bool Success,
    T? Data = default,
    string? ErrorMessage = null,
    IReadOnlyDictionary<string, string[]>? ValidationErrors = null);

public sealed record ApiWriteResult(
    bool Success,
    string? ErrorMessage = null,
    IReadOnlyDictionary<string, string[]>? ValidationErrors = null);

public sealed record StatusChangeResponseDto(
    int Id,
    string Status,
    int AffectedCount,
    string Message);

public sealed class CreateZoneModel
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Location { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Pincode { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public int? AssignedAdminId { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public sealed class UpdateZoneModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Location { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Pincode { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public int? AssignedAdminId { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public sealed class CreateMeterModel
{
    [Required, MaxLength(40)]
    public string MeterNumber { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid customer owner.")]
    public int OwnerId { get; set; }

    public int? ZoneId { get; set; }

    [Required, MaxLength(300)]
    public string Address { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string TariffCategory { get; set; } = "Residential-A";
}

public sealed class UpdateMeterModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid customer owner.")]
    public int OwnerId { get; set; }

    [Range(1, int.MaxValue)]
    public int ZoneId { get; set; }

    [Required, MaxLength(300)]
    public string Address { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string TariffCategory { get; set; } = "Residential-A";
}

public sealed class CreateCustomerModel
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Phone { get; set; } = string.Empty;
}

public sealed class UpdateCustomerModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Phone { get; set; } = string.Empty;
}

public sealed class UpdateUserModel
{
    [Range(1, int.MaxValue)]
    public int Id { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;

    public int? ZoneId { get; set; }
}

public sealed class UpdateProfileModel
{
    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    public bool EmailNotificationsEnabled { get; set; }
    public bool SmsNotificationsEnabled { get; set; }
}

public sealed class ChangePasswordModel
{
    [Required]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MinLength(8)]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required, Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class UpdateZoneSettingModel
{
    public int? ZoneId { get; set; }

    [Range(1, 100000)]
    public decimal HighConsumptionThreshold { get; set; }

    [Range(0, 10000)]
    public decimal LowConsumptionThreshold { get; set; }

    [Range(1, 168)]
    public int AbnormalReadingFrequencyHours { get; set; }

    [Range(1, 365)]
    public int InactiveMeterDurationDays { get; set; }

    public bool EmailEnabled { get; set; }
    public bool SmsEnabled { get; set; }
}

public sealed class UpdateEnterpriseSettingModel
{
    [Range(30, 3650)]
    public int DataRetentionDays { get; set; }

    [Range(5, 1440)]
    public int AutoLogoutMinutes { get; set; }

    [Range(30, 3650)]
    public int AuditLogRetentionDays { get; set; }

    [Required, MaxLength(80)]
    public string TimeZone { get; set; } = "Asia/Kolkata";

    [Required, MaxLength(20)]
    public string DefaultLanguage { get; set; } = "en-IN";

    [Required, MaxLength(10)]
    public string Currency { get; set; } = "INR";

    public bool DefaultEmailNotifications { get; set; }
    public bool DefaultSmsNotifications { get; set; }
}
