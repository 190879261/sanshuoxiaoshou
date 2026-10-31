namespace MyFurionApi.Application.Dto;

/// <summary>
/// 原料库存分页查询
/// </summary>
public class MaterialStockPageInput : BasePageQueryModel<MaterialStock>
{
    /// <summary>
    /// 原料名称
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string Name { get; set; }

    /// <summary>
    /// 原料编号
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string Code { get; set; }

    /// <summary>
    /// 规格型号
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string Spec { get; set; }

    /// <summary>
    /// 品牌
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string Brand { get; set; }

    /// <summary>
    /// 分类Id（命中该分类及其全部子分类）
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    [PageQuery(PageQueryOperatorType.Equal)]
    public bool? Status { get; set; }

    public override string BuildPageSearchWhere()
    {
        var where = base.BuildPageSearchWhere();

        if (CategoryId > 0)
        {
            // 库存表已存 FullId，直接用当前分类 FullId 前缀匹配即可包含所有子分类
            where += $" and `CategoryId` in (select c.`Id` from `materialcategory` c inner join `materialcategory` p on p.`Id` = {CategoryId} where (c.`FullId` like concat(p.`FullId`, '%') or c.`Id` = p.`Id`) and c.`IsDeleted` = 0 and p.`IsDeleted` = 0)";
        }

        return where;
    }
}