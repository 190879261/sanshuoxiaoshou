﻿﻿﻿﻿﻿﻿﻿﻿﻿using ClosedXML.Excel;

namespace MyFurionApi.Application.Controller;

/// <summary>
/// 销售单
/// </summary>
[PermissionHandler("ERP", "销售单", "OrderSale", 0)]
public class OrderSaleController : BaseApiController
{
    private readonly ILogger<OrderSaleController> _logger;
    private readonly ISysDirectoryService _sysDirectoryService;
    private readonly IStockService _stockService;
    private readonly SqlSugarRepository<OrderSale> _orderSaleRepository;
    private readonly string _logPath = "销售管理 - 销售单";
    private readonly string _logHandler = "销售单";

    public OrderSaleController(ILogger<OrderSaleController> logger, ISysDirectoryService sysDirectoryService,
        IStockService stockService,
        SqlSugarRepository<OrderSale> orderSaleRepository)
    {
        _logger = logger;
        _sysDirectoryService = sysDirectoryService;
        _stockService = stockService;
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
    [HttpGet, Route("get/info"), Permission("详情", "info")]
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

        // 销售单被修改后重新计算库存（冲销旧出库记录，按新明细扣减）
        if (req.OrderType == OrderSaleType.销售单)
            await _stockService.ResyncSaleOrderAsync(req);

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

        // 销售单删除时把已扣减的库存补回
        var saleOrders = await _orderSaleRepository.ToListAsync(x => idList.Contains(x.Id) && x.OrderType == OrderSaleType.销售单);
        foreach (var order in saleOrders)
        {
            order.ItemList = [];
            await _stockService.ResyncSaleOrderAsync(order);
        }

        await _orderSaleRepository.DeleteWithSoftAuditAsync(idList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "删除成功";
    }

    /// <summary>
    /// 修改状态
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("switch/status"), Permission("切换状态", "switch-status")]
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

    #region 导出

    /// <summary>
    /// 导出销售单
    /// </summary>
    [HttpPost, Route("export"), Permission("导出", "export")]
    public async Task<string> Export([FromServices] IExportService exportService, OrderSalePreExportOptionInput req)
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

        return await exportService.Export("导出模板.xlsx", $"OrderSale-{DateTime.Now.ToFileTime()}", req.Format, workbook =>
        {
            var ws = workbook.Worksheet(1);
            ws.Cell(1, 1).Value = model.Name;

            int colIndex = 1;
            int colSerial = colIndex++;
            int colName = colIndex++;

            int colBrand = 0;
            if (req.ShowBrand)
            {
                colBrand = colIndex++;
            }

            int colSpec = 0;
            if (req.ShowSpec)
            {
                colSpec = colIndex++;
            }

            int colTechParam = colIndex++;
            int colUnit = colIndex++;
            int colAmount = colIndex++;

            int colPrice = 0;
            int colValue = 0;
            if (req.ShowPrice)
            {
                colPrice = colIndex++;
                colValue = colIndex++;
            }

            int lastColumn = colIndex - 1;

            ws.Cell(2, colSerial).Value = "序号";
            ws.Column(colSerial).Width = 14;

            ws.Cell(2, colName).Value = "设备名称";
            ws.Column(colName).Width = 25;

            if (req.ShowBrand)
            {
                ws.Cell(2, colBrand).Value = "品牌";
                ws.Column(colBrand).Width = 16;
            }

            if (req.ShowSpec)
            {
                ws.Cell(2, colSpec).Value = "规格型号";
                ws.Column(colSpec).Width = 18;
            }

            ws.Cell(2, colTechParam).Value = "技术参数";
            ws.Column(colTechParam).Width = 54;

            ws.Cell(2, colUnit).Value = "单位";
            exportService.SetCellStyle(ws.Cell(2, colUnit), horizontal: XLAlignmentHorizontalValues.Center, fontSize: 14, bold: true);

            ws.Cell(2, colAmount).Value = "数量";
            exportService.SetCellStyle(ws.Cell(2, colAmount), horizontal: XLAlignmentHorizontalValues.Center, fontSize: 14, bold: true);

            if (req.ShowPrice)
            {
                ws.Cell(2, colPrice).Value = "单价";
                exportService.SetCellStyle(ws.Cell(2, colPrice), horizontal: XLAlignmentHorizontalValues.Center, fontSize: 14, bold: true);

                ws.Cell(2, colValue).Value = "金额";
                exportService.SetCellStyle(ws.Cell(2, colValue), horizontal: XLAlignmentHorizontalValues.Center, fontSize: 14, bold: true);
            }

            ws.Range(firstCellRow: 1, firstCellColumn: 1, lastCellRow: 1, lastCellColumn: lastColumn).Merge();

            var rowIndex = 3;
            foreach (var product in model.ItemList)
            {
                ws.Cell(rowIndex, colSerial).Value = $"{product.IndexChineseText}、{product.Name}";
                var categoryMergeCell = ws.Range(firstCellRow: rowIndex, firstCellColumn: 1, lastCellRow: rowIndex, lastCellColumn: lastColumn).Merge();
                exportService.SetCellStyle(cell: categoryMergeCell, horizontal: XLAlignmentHorizontalValues.Left, fontSize: 14, bold: true);
                ws.Row(rowIndex).Height = exportService.GetRowHeightByLength(product.Name);

                rowIndex++;
                foreach (var item in product.ItemList)
                {
                    ws.Cell(rowIndex, colSerial).Value = $"{item.Index}、";
                    exportService.SetCellStyle(ws.Cell(rowIndex, colSerial));

                    ws.Cell(rowIndex, colName).Value = item.Name;
                    exportService.SetCellStyle(ws.Cell(rowIndex, colName));

                    if (req.ShowBrand)
                    {
                        ws.Cell(rowIndex, colBrand).Value = item.Brand;
                        exportService.SetCellStyle(ws.Cell(rowIndex, colBrand));
                    }

                    if (req.ShowSpec)
                    {
                        ws.Cell(rowIndex, colSpec).Value = item.Spec;
                        exportService.SetCellStyle(ws.Cell(rowIndex, colSpec));
                    }

                    ws.Cell(rowIndex, colTechParam).Value = item.TechParam;
                    exportService.SetCellStyle(ws.Cell(rowIndex, colTechParam), wapText: true);

                    ws.Cell(rowIndex, colUnit).Value = item.Unit;
                    exportService.SetCellStyle(ws.Cell(rowIndex, colUnit));

                    ws.Cell(rowIndex, colAmount).Value = item.Amount;
                    exportService.SetCellStyle(ws.Cell(rowIndex, colAmount));

                    if (req.ShowPrice)
                    {
                        ws.Cell(rowIndex, colPrice).Value = item.Price.FormatMoney();
                        exportService.SetCellStyle(ws.Cell(rowIndex, colPrice));

                        ws.Cell(rowIndex, colValue).Value = item.Value.FormatMoney();
                        exportService.SetCellStyle(ws.Cell(rowIndex, colValue));
                    }

                    ws.Row(rowIndex).Height = exportService.GetRowHeightByLength(item.TechParam, extraPerChar: 0.6);
                    rowIndex++;
                }
            }

            if (req.ShowPrice)
            {
                var price1 = $"金额：{model.TotalPrice.FormatMoney()}  ";
                if (model.TaxRate > 0)
                {
                    price1 += $"  税率：{model.TaxRate}  税额：{model.TaxValue.FormatMoney()}  含税金额：{model.IncludedTaxValue.FormatMoney()}  ";
                }
                ws.Cell(rowIndex, 1).Value = price1;
                var cellPrice1 = ws.Range(firstCellRow: rowIndex, firstCellColumn: 1, lastCellRow: rowIndex, lastCellColumn: lastColumn).Merge();
                exportService.SetCellStyle(cell: cellPrice1, fontSize: 12, bold: false, horizontal: XLAlignmentHorizontalValues.Right);
                ws.Row(rowIndex).Height = 30;
                rowIndex++;

                var price2Chinese = CommonHelper.MoneyToChinese(model.OrderPrice);
                ws.Cell(rowIndex, 1).Value = $"合计金额： 小写： ￥{model.OrderPrice.FormatMoney()}    大写：{price2Chinese}  ";
                var cellPrice2 = ws.Range(firstCellRow: rowIndex, firstCellColumn: 1, lastCellRow: rowIndex, lastCellColumn: lastColumn).Merge();
                exportService.SetCellStyle(cell: cellPrice2, fontSize: 16, bold: true, horizontal: XLAlignmentHorizontalValues.Right);
                ws.Row(rowIndex).Height = 40;
                rowIndex++;
            }

            if (model.Remark.IsNotNull())
            {
                ws.Cell(rowIndex, 1).Value = model.Remark;
                var cell = ws.Range(firstCellRow: rowIndex, firstCellColumn: 1, lastCellRow: rowIndex, lastCellColumn: lastColumn).Merge();
                exportService.SetCellStyle(cell: cell, horizontal: XLAlignmentHorizontalValues.Left, vertical: XLAlignmentVerticalValues.Center, fontSize: 11, wapText: true, bold: true);
                ws.Row(rowIndex).Height = exportService.GetRowHeightByLength(model.Remark, 28, 50, 0.7);
            }
        });
    }

    #endregion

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