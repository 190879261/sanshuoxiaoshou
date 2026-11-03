﻿﻿﻿﻿﻿﻿﻿namespace MyFurionApi.Application.Dto;

/// <summary>
/// 导出选项基类
/// </summary>
public class BaseFormExportOption : BaseFormPostModel
{
    /// <summary>
    /// 格式，excel/pdf
    /// </summary>
    public string Format { get; set; }

}


/// <summary>
/// 预销售单导出选项
/// </summary>
public class OrderSalePreExportOptionInput : BaseFormExportOption
{
    /// <summary>
    /// 显示品牌
    /// </summary>
    public bool ShowBrand { get; set; }

    /// <summary>
    /// 显示规格
    /// </summary>
    public bool ShowSpec { get; set; }

    /// <summary>
    /// 是否显示价格
    /// </summary>
    public bool ShowPrice { get; set; }

    /// <summary>
    /// 自定义标题
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// 自定义备注
    /// </summary>
    public string Remark { get; set; }

}

/// <summary>
/// 采购列表导出选项
/// </summary>
public class PurchaseRequestExportOptionInput : BaseFormExportOption
{
    /// <summary>
    /// 选定的Id集合，逗号分隔，为空则导出全部审批通过的数据
    /// </summary>
    public string Ids { get; set; }
}

/// <summary>
/// 预销售单导出选项
/// </summary>
public class OrderSalePreExport2OptionInput : BaseFormExportOption
{
    /// <summary>
    /// 出库人
    /// </summary>
    public string Outbound { get; set; }

    /// <summary>
    /// 快递单号
    /// </summary>
    public string ExpressNo { get; set; }

    /// <summary>
    /// 自定义标题
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// 自定义备注
    /// </summary>
    public string Remark { get; set; }

}