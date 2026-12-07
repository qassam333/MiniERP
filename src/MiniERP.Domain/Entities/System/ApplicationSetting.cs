using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.System;

/// <summary>
/// Global application setting. Sensitive values are flagged for UI masking and audit caution.
/// </summary>
public sealed class ApplicationSetting : AuditableEntity
{
    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsSensitive { get; private set; }

    private ApplicationSetting() { }

    public ApplicationSetting(string key, string value, string? description = null, bool isSensitive = false)
    {
        Update(value, description, isSensitive);
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Setting key is required.", nameof(key));
        Key = key.Trim();
    }

    public void Update(string value, string? description, bool isSensitive)
    {
        Value = value ?? string.Empty;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsSensitive = isSensitive;
    }
}
