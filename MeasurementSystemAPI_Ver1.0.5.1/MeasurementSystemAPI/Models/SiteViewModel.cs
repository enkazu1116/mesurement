public partial class SiteViewModel
{
    public int Id { get; set; }

    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    /// <summary>
    /// 完工フラグ（true: 完工, false: 進行中）
    /// </summary>
    public bool Complete { get; set; }

    public String? UpdateDateTime { get; set; }
}
