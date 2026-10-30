namespace MyFurionApi.Application.Dto;

/// <summary>
/// 原料信息分页查询
/// </summary>
public class MaterialInfoPageInput : BasePageQueryModel<MaterialInfo>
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
    /// SupplierName
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string SupplierName { get; set; }

    /// <summary>
    /// 分类Id（包含该分类下的所有子分类）
    /// <code>不使用 [PageQuery] 自动拼接，改由 BuildPageSearchWhere 按分类树展开</code>
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// Brand
    /// </summary>
    [PageQuery(PageQueryOperatorType.CharIndex)]
    public string Brand { get; set; }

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
    /// 构建查询条件
    /// <code>CategoryId 需要命中该分类及其全部子分类，故单独处理</code>
    /// </summary>
    public override string BuildPageSearchWhere()
    {
        var where = base.BuildPageSearchWhere();

        if (CategoryId > 0)
        {
            // 分类树用 FullId 表示从根开始的完整路径，形如 |12|45|46|；
            // 以点击分类自身的 FullId 作为前缀匹配，即可包含它以及所有层级的子分类
            where += $" and `CategoryId` in (select c.`Id` from `materialcategory` c inner join `materialcategory` p on p.`Id` = {CategoryId} where (c.`FullId` like concat(p.`FullId`, '%') or c.`Id` = p.`Id`) and c.`IsDeleted` = 0 and p.`IsDeleted` = 0)";
        }

        return where;
    }
}

