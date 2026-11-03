﻿﻿﻿﻿﻿﻿﻿namespace MyFurionApi.Application.Entity;

/// <summary>
/// 原料信息
/// </summary>
[FsTable()]
public class MaterialInfo : BaseEntityStandard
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
    /// 供应商Id
    /// </summary>
    [FsColumn]
    public int SupplierId { get; set; }

    /// <summary>
    /// 供应商名称
    /// </summary>
    [FsColumn(200)]
    public string SupplierName { get; set; }

    /// <summary>
    /// 规格型号
    /// </summary>
    [FsColumn(50)]
    public string Spec { get; set; }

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
    /// 单位
    /// </summary>
    [FsColumn(50)]
    public string Unit { get; set; }

    /// <summary>
    /// 品牌
    /// </summary>
    [FsColumn(50)]
    public string Brand { get; set; }

    /// <summary>
    /// 技术参数
    /// </summary>
    [FsColumn(9999)]
    public string TechParam { get; set; }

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
    /// 进货价格
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal PurchasePrice { get; set; }

    /// <summary>
    /// 批发价
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal WholesalePrice { get; set; }

    /// <summary>
    /// 零售价
    /// </summary>
    [FsColumn(IsNullable = false, ColumnDataType = DBColumnDataType.Money)]
    public decimal RetailPrice { get; set; }

    /// <summary>
    /// 附件列表
    /// </summary>
    [FsColumn(IsJson = true)]
    public List<CommonAttach> AttachList { get; set; } = [];
}