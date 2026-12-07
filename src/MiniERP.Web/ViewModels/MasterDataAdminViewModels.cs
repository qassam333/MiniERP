using System.ComponentModel.DataAnnotations;

namespace MiniERP.Web.ViewModels;

public sealed class CurrencyListViewModel
{
    public IReadOnlyList<CurrencyRowViewModel> Currencies { get; set; } = Array.Empty<CurrencyRowViewModel>();
}

public sealed class CurrencyRowViewModel
{
    public long RecId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int DecimalPlaces { get; set; }
    public bool IsActive { get; set; }
    public bool IsBaseCurrency { get; set; }
}

public sealed class CurrencyEditViewModel
{
    public long? RecId { get; set; }
    public bool IsNew => !RecId.HasValue;

    [Required, StringLength(3, MinimumLength = 3)]
    [Display(Name = "ISO code")]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(10)]
    public string Symbol { get; set; } = string.Empty;

    [Range(0, 8)]
    [Display(Name = "Decimal places")]
    public int DecimalPlaces { get; set; } = 3;

    public bool IsActive { get; set; } = true;

    [Display(Name = "Base currency")]
    public bool IsBaseCurrency { get; set; }
}

public sealed class SettingListViewModel
{
    public IReadOnlyList<SettingRowViewModel> Settings { get; set; } = Array.Empty<SettingRowViewModel>();
}

public sealed class SettingRowViewModel
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSensitive { get; set; }
}

public sealed class SettingEditViewModel
{
    public bool IsNew { get; set; }

    [Required, StringLength(200)]
    public string Key { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Value { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Display(Name = "Sensitive value")]
    public bool IsSensitive { get; set; }
}
