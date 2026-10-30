namespace MyFurionApi.Application.Dto;

/// <summary>
/// 销售单分页查询
/// </summary>
public class OrderSalePageInput : BasePageQueryModel<OrderSale>
{
    /// <summary>
    /// OrderType
    /// </summary>
    [PageQuery(PageQueryOperatorType.IntEqualWhenGreaterZero)]
    public int OrderType { get; set; }

    /// <summary>
    /// Name
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string Name { get; set; }

    /// <summary>
    /// Code
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string Code { get; set; }

    /// <summary>
    /// Spec
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string Spec { get; set; }

    /// <summary>
    /// CustomerName
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string CustomerName { get; set; }

    /// <summary>
    /// Status
    /// </summary>
    [PageQuery(PageQueryOperatorType.Equal)]
    public bool? Status { get; set; }

    /// <summary>
    /// 添加时间
    /// </summary>
    [PageQuery(PageQueryOperatorType.BetweenDate)]
    public string CreatedTime { get; set; }

    /// <summary>
    /// OrderDate
    /// </summary>
    [PageQuery(PageQueryOperatorType.BetweenDate)]
    public string OrderDate { get; set; }
}

