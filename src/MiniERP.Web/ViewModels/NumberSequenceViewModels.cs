namespace MiniERP.Web.ViewModels;

public sealed class NumberSequenceListViewModel
{
    public IReadOnlyList<NumberSequenceRowViewModel> Items { get; set; } = Array.Empty<NumberSequenceRowViewModel>();
}

public sealed class NumberSequenceRowViewModel
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = string.Empty;
    public string SequenceCode { get; set; } = string.Empty;
    public string Prefix { get; set; } = string.Empty;
    public int NextNumber { get; set; }
    public int NumberPadding { get; set; }
}

public sealed class NumberSequenceEditViewModel
{
    public long? RecId { get; set; }

    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(50)]
    public string SequenceCode { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.StringLength(20)]
    public string Prefix { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
    public int NextNumber { get; set; } = 1;

    [System.ComponentModel.DataAnnotations.Range(1, 12)]
    public int NumberPadding { get; set; } = 6;
}
