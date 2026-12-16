namespace MyFurionApi.Application.Entity;

/// <summary>
/// 采购申请
/// </summary>
[FsTable()]
public class PurchaseRequest : BaseEntityStandard
{
    /// <summary>
    /// 申请编号
    /// </summary>
    [FsColumn(50)]
    public string Code { get; set; }

    /// <summary>
    /// 标题
    /// </summary>
    [FsColumn(200)]
    public string Title { get; set; }

    /// <summary>
    /// 原料分类
    /// </summary>
    [FsColumn(100)]
    public string RawCategory { get; set; }

    /// <summary>
    /// 原料编号
    /// </summary>
    [FsColumn(50)]
    public string RawCode { get; set; }

    /// <summary>
    /// 型号规格
    /// </summary>
    [FsColumn(200)]
    public string Spec { get; set; }

    /// <summary>
    /// 采购数量
    /// </summary>
    [FsColumn()]
    public decimal Quantity { get; set; }

    /// <summary>
    /// 单位
    /// </summary>
    [FsColumn(50)]
    public string Unit { get; set; }

    /// <summary>
    /// 关联原料Id（可选，用于自动匹配库存）
    /// </summary>
    [FsColumn()]
    public int? MaterialInfoId { get; set; }

    /// <summary>
    /// 采购预算（元）
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal Budget { get; set; }

    /// <summary>
    /// 采购方式
    /// </summary>
    [FsColumn(IsNullable = false)]
    public PurchaseMethodEnum PurchaseMethod { get; set; } = PurchaseMethodEnum.自采;

    /// <summary>
    /// 采购方式名称
    /// </summary>
    [FsColumn(true)]
    public string PurchaseMethodName => PurchaseMethod.GetEnumDescription();

    /// <summary>
    /// 供应商Id
    /// </summary>
    [FsColumn()]
    public int? SupplierId { get; set; }

    /// <summary>
    /// 供应商名称
    /// </summary>
    [FsColumn(200)]
    public string SupplierName { get; set; }

    /// <summary>
    /// 申请人Id
    /// </summary>
    [FsColumn()]
    public int? ApplicantId { get; set; }

    /// <summary>
    /// 申请人姓名
    /// </summary>
    [FsColumn(50)]
    public string ApplicantName { get; set; }

    /// <summary>
    /// 申请时间
    /// </summary>
    [FsColumn()]
    public DateTime? ApplyTime { get; set; } = DateTime.Now;

    /// <summary>
    /// 备注
    /// </summary>
    [FsColumn(500)]
    public string Remark { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    [FsColumn(IsNullable = false)]
    public PurchaseStatusEnum Status { get; set; } = PurchaseStatusEnum.审批中;

    /// <summary>
    /// 状态名称
    /// </summary>
    [FsColumn(true)]
    public string StatusName => Status.GetEnumDescription();

    /// <summary>
    /// 审批人Id
    /// </summary>
    [FsColumn()]
    public int? ApproverId { get; set; }

    /// <summary>
    /// 审批人姓名
    /// </summary>
    [FsColumn(50)]
    public string ApproverName { get; set; }

    /// <summary>
    /// 审批时间
    /// </summary>
    [FsColumn()]
    public DateTime? ApproveTime { get; set; }

    /// <summary>
    /// 审批意见
    /// </summary>
    [FsColumn(500)]
    public string ApproveOpinion { get; set; }
}


/// <summary>
/// 采购方式枚举
/// </summary>
public enum PurchaseMethodEnum
{
    [Description("自采")]
    自采 = 1,

    [Description("供应")]
    供应
}


/// <summary>
/// 采购申请状态枚举
/// </summary>
public enum PurchaseStatusEnum
{
    [Description("审批中")]
    审批中 = 1,

    [Description("审批通过")]
    审批通过,

    [Description("审批不通过")]
    审批不通过,

    [Description("已删除")]
    已删除
}