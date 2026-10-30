namespace MyFurionApi.Application.Entity;

/// <summary>
/// 客户信息
/// </summary>
[FsTable()]
public class CustomerInfo : BaseEntityStandard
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
    /// 客户等级
    /// </summary>
    [FsColumn(50)]
    public string LevelName { get; set; }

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
    /// 职务
    /// </summary>
    [FsColumn(50)]
    public string ContactDuty { get; set; }

    /// <summary>
    /// 地址
    /// </summary>
    [FsColumn(200)]
    public string Address { get; set; }

    /// <summary>
    /// 电话
    /// </summary>
    [FsColumn(20)]
    public string Phone { get; set; }

    /// <summary>
    /// 经营内容
    /// </summary>
    [FsColumn(1000)]
    public string BusinessContent { get; set; }

    /// <summary>
    /// 微信
    /// </summary>
    [FsColumn(50)]
    public string Wechat { get; set; }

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
}
