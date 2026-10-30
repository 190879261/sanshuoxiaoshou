namespace MyFurionApi.Application.Entity;

/// <summary>
/// 产品信息
/// </summary>
[FsTable()]
public class ProductInfo : BaseEntityStandard
{
    /// <summary>
    /// 编号
    /// </summary>
    [FsColumn(50)]
    public string Code { get; set; }

    /// <summary>
    /// 名称
    /// </summary>
    [FsColumn(200)]
    public string Name { get; set; }

    /// <summary>
    /// 分类
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// 分类名称
    /// </summary>
    [FsColumn(50)]
    public string CategoryName { get; set; }

    /// <summary>
    /// 规格型号
    /// </summary>
    [FsColumn(50)]
    public string Spec { get; set; }

    /// <summary>
    /// 总金额
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal TotalPrice { get; set; }

    /// <summary>
    /// 附件列表
    /// </summary>
    [FsColumn(IsJson = true)]
    public List<CommonAttach> AttachList { get; set; } = [];

    /// <summary>
    /// 状态
    /// </summary>
    [FsColumn(IsNullable = false)]
    public bool Status { get; set; } = true;

    /// <summary>
    /// 备注
    /// </summary>
    [FsColumn(200)]
    public string Remark { get; set; }

    /// <summary>
    /// 产品项列表
    /// </summary>
    [FsColumn(IsJson = true)]
    public List<ProductItem> ItemList { get; set; } = [];
}

/// <summary>
/// 产品项信息，继承原料信息
/// </summary>
public class ProductItem : MaterialInfo
{
    /// <summary>
    /// 序号
    /// </summary>
    public int Index { get; set; }

    /// <summary>
    /// 数量
    /// </summary>
    public int Amount { get; set; }

    /// <summary>
    /// 单价
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// 小计
    /// </summary>
    public decimal Value { get; set; }
}