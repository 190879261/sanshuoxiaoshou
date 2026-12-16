namespace MyFurionApi.Application.Entity;

/// <summary>
/// 原料库存流水
/// </summary>
[FsTable()]
public class MaterialStockFlow : BaseEntityStandard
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
    public string MaterialName { get; set; }

    /// <summary>
    /// 原料编号
    /// </summary>
    [FsColumn(50)]
    public string MaterialCode { get; set; }

    /// <summary>
    /// 规格型号
    /// </summary>
    [FsColumn(200)]
    public string MaterialSpec { get; set; }

    /// <summary>
    /// 单位
    /// </summary>
    [FsColumn(50)]
    public string Unit { get; set; }

    /// <summary>
    /// 变动数量（正数，方向由流水类型决定）
    /// </summary>
    [FsColumn(IsNullable = false)]
    public decimal Quantity { get; set; }

    /// <summary>
    /// 变动后的库存数量
    /// </summary>
    [FsColumn(IsNullable = false)]
    public decimal BalanceQuantity { get; set; }

    /// <summary>
    /// 流水类型（入库/出库）
    /// </summary>
    [FsColumn(IsNullable = false)]
    public StockFlowTypeEnum FlowType { get; set; } = StockFlowTypeEnum.入库;

    /// <summary>
    /// 流水类型名称
    /// </summary>
    [FsColumn(true)]
    public string FlowTypeName => FlowType.GetEnumDescription();

    /// <summary>
    /// 来源类型
    /// </summary>
    [FsColumn(IsNullable = false)]
    public StockFlowSourceEnum SourceType { get; set; } = StockFlowSourceEnum.采购入库;

    /// <summary>
    /// 来源类型名称
    /// </summary>
    [FsColumn(true)]
    public string SourceTypeName => SourceType.GetEnumDescription();

    /// <summary>
    /// 关联单据Id（采购申请Id / 销售单Id）
    /// </summary>
    [FsColumn()]
    public int SourceId { get; set; }

    /// <summary>
    /// 关联单据编号（采购申请编号 / 销售单编号）
    /// </summary>
    [FsColumn(50)]
    public string SourceCode { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    [FsColumn(500)]
    public string Remark { get; set; }
}

/// <summary>
/// 库存流水类型
/// </summary>
public enum StockFlowTypeEnum
{
    [Description("入库")]
    入库 = 1,

    [Description("出库")]
    出库
}

/// <summary>
/// 库存流水来源类型
/// </summary>
public enum StockFlowSourceEnum
{
    [Description("采购入库")]
    采购入库 = 1,

    [Description("销售出库")]
    销售出库,

    [Description("销售单冲销")]
    销售单冲销,

    [Description("库存清理")]
    库存清理
}