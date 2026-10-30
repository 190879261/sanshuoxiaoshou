using ClosedXML.Excel;

namespace MyFurionApi.Application.Controller;

/// <summary>
/// 销售单
/// </summary>
[PermissionHandler("销售管理", "销售单", "OrderSale", 0)]
public class OrderSaleController : BaseApiController
{
    private readonly ILogger<OrderSaleController> _logger;
    private readonly ISysDirectoryService _sysDirectoryService;
    private readonly SqlSugarRepository<OrderSale> _orderSaleRepository;
    private readonly string _logPath = "销售管理 - 销售单";
    private readonly string _logHandler = "销售单";

    public OrderSaleController(ILogger<OrderSaleController> logger, ISysDirectoryService sysDirectoryService,
        SqlSugarRepository<OrderSale> orderSaleRepository)
    {
        _logger = logger;
        _sysDirectoryService = sysDirectoryService;
        _orderSaleRepository = orderSaleRepository;
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<OrderSale>> GetPageList(OrderSalePageInput req)
    {
        var data = await _orderSaleRepository.ToPageListAsync(req);
        return data;
    }

    /// <summary>
    /// 构建枚举列表
    /// </summary>
    /// <returns></returns>
    async Task<List<dynamic>> BuildEnums()
    {
        var enums = new List<dynamic>
        {
            //new { Name = "BusType", Options = new List<dynamic>
            //            {
            //                new { Label = "送货", Value = "送货" },
            //                new { Label = "拉货", Value = "拉货" },
            //                new { Label = "内倒", Value = "内倒" },
            //                new { Label = "其他", Value = "其他" },
            //            }
            //},
            //new { Name = "ApplyFlag", Options = typeof(OrderBookApplyFlagEnum).GetEnumOptions() },
        };
        var dny = await _sysDirectoryService.BuildEnumList("order_pre_delivery_man", "order_pre_sign_man", "order_pre_delivery_mode");
        return [enums, .. dny];
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("get/info")]
    public async Task<OrderSale> GetInfo(int id)
    {
        UnifyContext.Fill(new
        {
            Enums = await BuildEnums()
        });
        var entity = await _orderSaleRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) entity = new OrderSale();
        return entity;
    }

    /// <summary>
    /// 更新
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(OrderSale req)
    {
        await _orderSaleRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()), "Code");

        return "修改成功";
    }

    /// <summary>
    /// 删除
    /// </summary>
    /// <param name="ids"></param>
    /// <returns></returns>
    [HttpDelete, UnitOfWork, Permission("删除", "delete")]
    public async Task<string> Delete(string ids)
    {
        var idList = ids.SplitWithComma().ConvertIntList();
        await _orderSaleRepository.DeleteWithSoftAuditAsync(idList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "删除成功";
    }

    /// <summary>
    /// 修改状态
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("switch/status")]
    public async Task<string> ChangeStatus(int id)
    {
        var model = await _orderSaleRepository.FirstOrDefaultAsync(x => x.Id == id) ?? throw Oops.Bah("数据不存在");
        var newStatus = !model.Status;
        var newStatusText = newStatus ? "已启用" : "已禁用";

        await _orderSaleRepository.UpdateAuditAsync(x => new OrderSale()
        {
            Status = newStatus,

            UpdatedTime = DateTime.Now,
            UpdatedUserId = CurrentUserId,
            UpdatedUserName = CurrentUserName
        }, x => x.Id == id, new LogAction()
        {
            Local = _logPath,
            ExtraHandler = _logHandler,
            ExtraInfo = $"更新后的状态：{newStatusText}",
            ClientType = CommonHelper.GetClientType(),
        });

        return newStatusText;
    }

    /// <summary>
    /// 导出销售单
    /// </summary>
    [Permission("导出销售单", "export")]
    public void Export() { }

    #region

    /// <summary>
    /// 导出预销售单
    /// </summary>
    /// <param name="exportService"></param>
    /// <param name="req"></param>
    /// <returns></returns>
    [HttpPost, Route("export2"), Permission("导出发货单", "export2")]
    public async Task<string> Export2([FromServices] IExportService exportService, OrderSalePreExport2OptionInput req)
    {
        OrderSale model = await _orderSaleRepository.FirstOrDefaultAsync(x => x.Id == req.Id) ?? throw Oops.Bah("数据不存在，无法导出");
        model.Name = req.Title ?? model.Name;
        model.Remark = req.Remark;
        if (model.Remark.IsNotNull()) model.Remark = "备注：" + model.Remark;
        if (model.ItemList == null || model.ItemList.Count == 0) throw Oops.Bah("数据项为空，无法导出");
        for (int i = 0; i < model.ItemList.Count; i++)
        {
            model.ItemList[i].Index = i + 1;

            for (int j = 0; j < model.ItemList[i].ItemList.Count; j++)
            {
                model.ItemList[i].ItemList[j].Index = j + 1;
            }
        }

        return await exportService.Export("发货单模板.xlsx", $"Delivery-{DateTime.Now.ToFileTime()}", req.Format, workbook =>
        {
            var ws = workbook.Worksheet(1);
            ws.Cell(2, 1).Value = model.Name;
            ws.Cell(3, 1).Value = $"购货单位：{model.CustomerName}";
            ws.Cell(3, 3).Value = $"交货地点：{model.DeliveryAddress}";
            ws.Cell(4, 1).Value = $"联系电话：{model.CustomerContactPhone}";
            ws.Cell(4, 3).Value = $"订单编号：{model.Code}";
            ws.Cell(5, 1).Value = $"出库人：{req.Outbound}";
            ws.Cell(5, 3).Value = $"日期：{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}";
            ws.Cell(6, 1).Value = $"配送方式：{model.DeliveryMode}";
            ws.Cell(6, 3).Value = $"单号：{req.ExpressNo}";


            //从第三行开始写入数据
            var rowIndex = 8;
            var categoryIndex = 1;
            foreach (var product in model.ItemList)
            {
                ws.Cell(rowIndex, "A").Value = $"{product.IndexChineseText}、{product.Name}";
                //A-H，1-5列合并
                var categoryMergeCell = ws.Range(rowIndex, 1, rowIndex, 5).Merge();
                exportService.SetCellStyle(cell: categoryMergeCell, horizontal: XLAlignmentHorizontalValues.Left);
                ws.Row(rowIndex).Height = 23;//exportService.GetRowHeightByLength(product.Name);

                //指针移动到下一行
                rowIndex++;
                //循环每个产品
                foreach (var item in product.ItemList)
                {
                    ws.Cell(rowIndex, "A").Value = $"{item.Index}、";
                    exportService.SetCellStyle(ws.Cell(rowIndex, "A"));

                    ws.Cell(rowIndex, "B").Value = item.Name;
                    exportService.SetCellStyle(ws.Cell(rowIndex, "B"));

                    ws.Cell(rowIndex, "C").Value = item.Spec;
                    exportService.SetCellStyle(ws.Cell(rowIndex, "C"));

                    ws.Cell(rowIndex, "D").Value = item.Unit;
                    exportService.SetCellStyle(ws.Cell(rowIndex, "D"));

                    ws.Cell(rowIndex, "E").Value = item.Amount;
                    exportService.SetCellStyle(ws.Cell(rowIndex, "E"));

                    ws.Row(rowIndex).Height = 20;//exportService.GetRowHeightByLength(product.Spec);
                    //整体行高根据技术参数这一列内容来确定
                    //ws.Row(rowIndex).Height = exportService.GetRowHeightByLength(item.TechParam, extraPerChar: 0.6);
                    rowIndex++;
                }

                //每个产品下面再加一行统计列
                //{
                //    //ws.Cell(rowIndex, "A").Value = "小计";
                //    ws.Cell(rowIndex, "G").Value = product.TotalPrice.FormatMoney();
                //    exportService.SetCellStyle(ws.Cell(rowIndex, "F"));
                //    //合并
                //    var cell = ws.Range(rowIndex, 1, rowIndex, 6).Merge();
                //    exportService.SetCellStyle(cell: cell, horizontal: XLAlignmentHorizontalValues.Left, vertical: XLAlignmentVerticalValues.Center, fontSize: 11, wapText: true, bold: true);

                //    //给预留行增加边框
                //    exportService.SetCellStyle(ws.Cell(rowIndex, "H"));

                //    ws.Row(rowIndex).Height = 30;

                //    rowIndex++;
                //}

                categoryIndex++;
            }

            ////合计行
            //{
            //    ws.Cell(rowIndex, "A").Value = $"合计：￥{model.IncludedTaxValue.FormatMoney()}";
            //    var cell = ws.Range(rowIndex, 1, rowIndex, 6).Merge();
            //    exportService.SetCellStyle(cell: cell, fontSize: 20, bold: true, bgColor: "#eeece1");

            //    ws.Row(rowIndex).Height = 60;
            //}

            //rowIndex++;

            //rowIndex++;

            //人员名行
            ws.Cell(rowIndex, 1).Value = "制单人";
            var cellAA = ws.Range(rowIndex, 1, rowIndex, 2).Merge();
            exportService.SetCellStyle(cell: cellAA);

            ws.Cell(rowIndex, 3).Value = "发货人";
            exportService.SetCellStyle(ws.Cell(rowIndex, "C"), horizontal: XLAlignmentHorizontalValues.Left);

            ws.Cell(rowIndex, 4).Value = "签收";
            var cellBB = ws.Range(rowIndex, 4, rowIndex, 5).Merge();
            exportService.SetCellStyle(cell: cellBB, horizontal: XLAlignmentHorizontalValues.Left);

            ws.Row(rowIndex).Height = 20;//exportService.GetRowHeightByLength("制单人");
            rowIndex++;

            //备注行
            if (model.Remark.IsNotNull())
            {
                ws.Cell(rowIndex, "A").Value = model.Remark;
                var cell = ws.Range(rowIndex, 1, rowIndex, 5).Merge();
                exportService.SetCellStyle(cell: cell, horizontal: XLAlignmentHorizontalValues.Left, vertical: XLAlignmentVerticalValues.Center, fontSize: 11, wapText: true);

                ws.Row(rowIndex).Height = exportService.GetRowHeightByLength(model.Remark, 20, 50, 0.7);

            }
        });
    }

    #endregion

}