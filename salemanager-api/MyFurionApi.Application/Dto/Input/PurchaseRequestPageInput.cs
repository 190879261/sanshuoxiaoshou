namespace MyFurionApi.Application.Dto;

/// <summary>
/// 采购申请分页查询
/// </summary>
public class PurchaseRequestPageInput : BasePageQueryModel<PurchaseRequest>
{
    /// <summary>
    /// 申请编号
    /// </summary>
    [PageQuery(PageQueryOperatorType.Like)]
    public string Code { get; set; }

    /// <summary>
    /// 标题
    /// </summary>
    [PageQuery(PageQueryOperatorType.Like)]
    public string Title { get; set; }

    /// <summary>
    /// 原料分类（字符串，前端传 CategoryId 时后端会转换为分类名列表过滤）
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string RawCategory { get; set; }

    /// <summary>
    /// 原料编号
    /// </summary>
    [PageQuery(PageQueryOperatorType.Like)]
    public string RawCode { get; set; }

    /// <summary>
    /// 分类树选中的 CategoryId（用于层级匹配子分类）
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// 供应商Id
    /// </summary>
    [PageQuery(PageQueryOperatorType.IntEqualWhenGreaterZero)]
    public int? SupplierId { get; set; }

    /// <summary>
    /// 供应商名称
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string SupplierName { get; set; }

    /// <summary>
    /// 采购方式
    /// </summary>
    [PageQuery(PageQueryOperatorType.IntEqualWhenGreaterZero)]
    public int? PurchaseMethod { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    [PageQuery(PageQueryOperatorType.IntEqualWhenGreaterZero)]
    public int? Status { get; set; }

    /// <summary>
    /// 申请人姓名
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string ApplicantName { get; set; }

    /// <summary>
    /// 申请时间
    /// </summary>
    [PageQuery(PageQueryOperatorType.BetweenDate)]
    public string ApplyTime { get; set; }

    /// <summary>
    /// 创建时间
    /// </summary>
    [PageQuery(PageQueryOperatorType.BetweenDate)]
    public string CreatedTime { get; set; }
}