namespace MyFurionApi.Application.Entity;

/// <summary>
/// 供应商信息
/// </summary>
[FsTable()]
public class SupplierInfo : BaseEntityStandard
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
    /// 联系人
    /// </summary>
    [FsColumn(50)]
    public string ContactName { get; set; }

    /// <summary>
    /// 联系电话
    /// </summary>
    [FsColumn(20)]
    public string ContactPhone { get; set; }

    /// <summary>
    /// 经营内容
    /// </summary>
    [FsColumn(1000)]
    public string BusinessContent { get; set; }

    /// <summary>
    /// 地址
    /// </summary>
    [FsColumn(200)]
    public string Address { get; set; }

    /// <summary>
    /// 是否默认
    /// </summary>
    [FsColumn(IsNullable = false)]
    public bool IsDefault { get; set; }

    /// <summary>
    /// 状态
    /// </summary>
    [FsColumn(IsNullable = false)]
    public bool Status { get; set; } = true;

    /// <summary>
    /// 开户银行
    /// </summary>
    [FsColumn(50)]
    public string BankName { get; set; }

    /// <summary>
    /// 银行账号
    /// </summary>
    [FsColumn(50)]
    public string BankAccount { get; set; }

    /// <summary>
    /// 税号
    /// </summary>
    [FsColumn(50)]
    public string TaxNo { get; set; }

    /// <summary>
    /// 社交账号
    /// </summary>
    [FsColumn(50)]
    public string SocialAccount { get; set; }

    /// <summary>
    /// 邮箱
    /// </summary>
    [FsColumn(50)]
    public string Email { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    [FsColumn(200)]
    public string Remark { get; set; }
}
