namespace MyFurionApi.Application.Entity;

/// <summary>
/// 销售单
/// </summary>
[FsTable]
public class OrderSale : BaseEntityStandard
{
    /// <summary>
    /// 订单类型
    /// </summary>
    [FsColumn()]
    public OrderSaleType OrderType { get; set; } = OrderSaleType.预销售单;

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
    /// 规格型号
    /// </summary>
    [FsColumn(50)]
    public string Spec { get; set; }

    /// <summary>
    /// 客户Id
    /// </summary>
    [FsColumn]
    public int CustomerId { get; set; }

    /// <summary>
    /// 客户名称
    /// </summary>
    [FsColumn(200)]
    public string CustomerName { get; set; }

    /// <summary>
    /// 客户联系人
    /// </summary>
    [FsColumn(50)]
    public string CustomerContactName { get; set; }

    /// <summary>
    /// 客户联系电话
    /// </summary>
    [FsColumn(20)]
    public string CustomerContactPhone { get; set; }

    /// <summary>
    /// 送货方式
    /// </summary>
    [FsColumn(50)]
    public string DeliveryMode { get; set; }

    /// <summary>
    /// 送货地址
    /// </summary>
    [FsColumn(200)]
    public string DeliveryAddress { get; set; }

    /// <summary>
    /// 日期
    /// </summary>
    [FsColumn(IsNullable = false)]
    public DateTime OrderDate { get; set; } = DateTime.Now;

    /// <summary>
    /// 数量
    /// </summary>
    [FsColumn(IsNullable = false)]
    public int Amount { get; set; } = 1;

    /// <summary>
    /// 合计
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal TotalPrice { get; set; }

    /// <summary>
    /// 优惠金额
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal Balance { get; set; }

    /// <summary>
    /// 订单金额
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal OrderPrice { get; set; }

    /// <summary>
    /// 税率
    /// </summary>
    [FsColumn()]
    public int TaxRate { get; set; }

    /// <summary>
    /// 税额
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal TaxValue { get; set; }

    /// <summary>
    /// 含税金额
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal IncludedTaxValue { get; set; }

    /// <summary>
    /// 送货人
    /// </summary>
    [FsColumn(50)]
    public string DeliveryMan { get; set; }

    /// <summary>
    /// 签收人
    /// </summary>
    [FsColumn(50)]
    public string SignMan { get; set; }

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

    #region 预销售单转为销售单时的记录信息

    /// <summary>
    /// 转换时间
    /// </summary>
    [FsColumn()]
    public DateTime? ConvertTime { get; set; }

    /// <summary>
    /// 转换人Id
    /// </summary>
    [FsColumn()]
    public int? ConvertUserId { get; set; }

    /// <summary>
    /// 转换人姓名
    /// </summary>
    [FsColumn(50)]
    public string ConvertUserName { get; set; }

    #endregion

    /// <summary>
    /// 成套产品列表
    /// </summary>
    [FsColumn(IsJson = true)]
    public List<ProductInfoItem> ItemList { get; set; } = [];
}

/// <summary>
/// 产品明细
/// </summary>
public class ProductInfoItem : ProductInfo
{
    /// <summary>
    /// 序号
    /// </summary>
    public int Index { get; set; }

    /// <summary>
    /// 序号-大写
    /// </summary>
    public string IndexChineseText => CommonHelper.ToChineseNumber(Index);
}

/// <summary>
/// 销售单类型
/// </summary>
public enum OrderSaleType
{
    [Description("预销售单")]
    预销售单 = 1,

    [Description("销售单")]
    销售单,
}