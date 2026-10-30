namespace MyFurionApi.Application.Dto;

/// <summary>
/// 产品信息分页查询
/// </summary>
public class ProductInfoPageInput : BasePageQueryModel<ProductInfo>
{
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
    /// CategoryId
    /// </summary>
    [PageQuery(PageQueryOperatorType.IntEqualWhenGreaterZero)]
    public int CategoryId { get; set; }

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
}

