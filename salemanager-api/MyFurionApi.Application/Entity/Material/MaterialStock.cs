namespace MyFurionApi.Application.Entity;

/// <summary>
/// 原料库存
/// </summary>
[FsTable()]
public class MaterialStock : BaseEntityStandard
{
    /// <summary>
    /// 原料Id（关联 MaterialInfo）
    /// </summary>
    [FsColumn()]
    public int MaterialInfoId { get; set; }

    /// <summary>
    /// 原料名称
    /// </summary>
    [FsColumn(200)]
    public string Name { get; set; }

    /// <summary>
    /// 原料编号
    /// </summary>
    [FsColumn(50)]
    public string Code { get; set; }

    /// <summary>
    /// 规格型号
    /// </summary>
    [FsColumn(200)]
    public string Spec { get; set; }

    /// <summary>
    /// 原料分类Id
    /// </summary>
    [FsColumn()]
    public int CategoryId { get; set; }

    /// <summary>
    /// 原料分类名称
    /// </summary>
    [FsColumn(100)]
    public string CategoryName { get; set; }

    /// <summary>
    /// 分类FullId（用于树筛选）
    /// </summary>
    [FsColumn(500)]
    public string FullId { get; set; }

    /// <summary>
    /// 数量（库存）
    /// </summary>
    [FsColumn(IsNullable = false)]
    public decimal Quantity { get; set; }

    /// <summary>
    /// 单位
    /// </summary>
    [FsColumn(50)]
    public string Unit { get; set; }

    /// <summary>
    /// 品牌
    /// </summary>
    [FsColumn(50)]
    public string Brand { get; set; }

    /// <summary>
    /// 金额（进货价）
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal PurchasePrice { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    [FsColumn(IsNullable = false)]
    public bool Status { get; set; } = true;

    /// <summary>
    /// 备注
    /// </summary>
    [FsColumn(500)]
    public string Remark { get; set; }

    /// <summary>
    /// 库存总金额（数量 × 进货价）
    /// </summary>
    [FsColumn(true)]
    public decimal TotalAmount => Math.Round(Quantity * PurchasePrice, 2);
}