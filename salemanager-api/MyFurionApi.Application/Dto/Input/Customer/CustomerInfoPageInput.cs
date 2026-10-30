namespace MyFurionApi.Application.Dto;

/// <summary>
/// 客户信息分页查询
/// </summary>
public class CustomerInfoPageInput : BasePageQueryModel<CustomerInfo>
{
    /// <summary>
    /// Code
    /// </summary>
    [PageQuery(PageQueryOperatorType.Like)]
    public string Code { get; set; }

    /// <summary>
    /// LevelName
    /// </summary>
    [PageQuery(PageQueryOperatorType.Like)]
    public string LevelName { get; set; }

    /// <summary>
    /// ContactName
    /// </summary>
    [PageQuery(PageQueryOperatorType.Like)]
    public string ContactName { get; set; }

    /// <summary>
    /// Name
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string Name { get; set; }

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

