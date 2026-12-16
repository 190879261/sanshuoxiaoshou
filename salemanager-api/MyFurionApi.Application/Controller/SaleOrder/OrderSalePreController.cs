﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿using ClosedXML.Excel;
using DocumentFormat.OpenXml.Spreadsheet;

namespace MyFurionApi.Application.Controller;

/// <summary>
/// 预销售单
/// </summary>
[PermissionHandler("ERP", "预销售", "OrderSalePre", 0)]
public class OrderSalePreController : BaseApiController
{
    private readonly SqlSugarRepository<OrderSale> _orderSaleRepository;
    private readonly ICommonFuncService _commonFuncService;
    private readonly IStockService _stockService;
    private readonly string _logPath = "销售管理 - 预销售";
    private readonly string _logHandler = "预销售";

    public OrderSalePreController(SqlSugarRepository<OrderSale> orderSaleRepository, ICommonFuncService commonFuncService,
        IStockService stockService)
    {
        _orderSaleRepository = orderSaleRepository;
        _commonFuncService = commonFuncService;
        _stockService = stockService;
    }

    /// <summary>
    /// 查看
    /// </summary>
    [Permission("查看", "show"), SwaggerIgnore]
    public void A() { }

    /// <summary>
    /// 将预售单转为销售单
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("convert")]
    [Permission("转为销售单", "convert")]
    public async Task<string> SetConvert(int id)
    {
        var model = await _orderSaleRepository.FirstOrDefaultAsync(x => x.Id == id) ?? throw Oops.Bah("数据不存在");
        if (model.OrderType != OrderSaleType.预销售单) throw Oops.Bah("非预售单状态，无法转为销售单");

        await _orderSaleRepository.UpdateAuditAsync(x => new OrderSale()
        {
            OrderType = OrderSaleType.销售单,
            ConvertTime = DateTime.Now,
            ConvertUserId = CurrentUserId,
            ConvertUserName = CurrentUserName,

            UpdatedTime = DateTime.Now,
            UpdatedUserId = CurrentUserId,
            UpdatedUserName = CurrentUserName
        }, x => x.Id == id, new LogAction()
        {
            Local = _logPath,
            ExtraHandler = _logHandler,
            ExtraInfo = $"预售单转为销售单",
            ClientType = CommonHelper.GetClientType(),
        });

        model.OrderType = OrderSaleType.销售单;
        await _stockService.DeductBySaleOrderAsync(model);

        return "操作成功";
    }

    /// <summary>
    /// 添加
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("add")]
    [Permission("添加", "add")]
    [UnitOfWork]
    public async Task<string> Add(OrderSale req)
    {
        // 单号规则：Sale + 年月日 + 当日序号，如 Sale261211001
        var now = DateTime.Now;
        var dateStr = now.ToString("yyMMdd");
        req.Code = $"Sale{dateStr}{await _commonFuncService.GenerateNextCodeAsync(typeof(OrderSale), "Code", 3, $"and Code like 'Sale{dateStr}%'", false)}";
        var id = await _orderSaleRepository.InsertReturnIdentityAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));

        // 直接新增为销售单时，立即扣减对应原料库存
        if (req.OrderType == OrderSaleType.销售单)
        {
            req.Id = id;
            await _stockService.DeductBySaleOrderAsync(req);
        }

        return "添加成功";
    }

    /// <summary>
    /// 更新
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(OrderSale req)
    {
        var old = await _orderSaleRepository.FirstOrDefaultAsync(x => x.Id == req.Id);
        await _orderSaleRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()), "Code");

        // 已是销售单的单据被修改，重新计算库存（冲销旧出库记录后按新明细扣减）
        if (old != null && old.OrderType == OrderSaleType.销售单)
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

        // 已扣减库存的销售单删除时，把库存补回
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

    #region 导出

    /// <summary>
    /// 导出预销售单
    /// </summary>
    /// <param name="exportService"></param>
    /// <param name="req"></param>
    /// <returns></returns>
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

        return await exportService.Export("预销售单模板.xlsx", $"OrderSalePre-{DateTime.Now.ToFileTime()}", req.Format, workbook =>
        {
            var ws = workbook.Worksheet(1);
            //第一行显示标题
            ws.Cell(1, 1).Value = model.Name;

            //第二行是各个列名，定义列（动态列号）
            int colIndex = 1;

            int colSerial = colIndex++;      //序号列，固定显示
            int colName = colIndex++;        //名称列，固定显示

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

            int colTechParam = colIndex++;   //技术参数列，固定显示
            int colUnit = colIndex++;        //单位列，固定显示
            int colAmount = colIndex++;      //数量列，固定显示

            int colPrice = 0;
            int colValue = 0;
            if (req.ShowPrice)
            {
                colPrice = colIndex++;
                colValue = colIndex++;
            }

            //最后一列的列号，后面合并单元格要用
            int lastColumn = colIndex - 1;

            //写表头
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

            //第一行重新合并到最后一行
            ws.Range(firstCellRow: 1, firstCellColumn: 1, lastCellRow: 1, lastCellColumn: lastColumn).Merge();//var titleMergeCell = 

            //从第三行开始写入数据
            var rowIndex = 3;
            foreach (var product in model.ItemList)
            {
                ws.Cell(rowIndex, colSerial).Value = $"{product.IndexChineseText}、{product.Name}";
                //分组的标题，需要合并到最后一列
                var categoryMergeCell = ws.Range(firstCellRow: rowIndex, firstCellColumn: 1, lastCellRow: rowIndex, lastCellColumn: lastColumn).Merge();
                exportService.SetCellStyle(cell: categoryMergeCell, horizontal: XLAlignmentHorizontalValues.Left, fontSize: 14, bold: true);
                ws.Row(rowIndex).Height = exportService.GetRowHeightByLength(product.Name);

                //指针移动到下一行
                rowIndex++;
                //循环每个产品
                foreach (var item in product.ItemList)
                {
                    //序号列，固定显示
                    ws.Cell(rowIndex, colSerial).Value = $"{item.Index}、";
                    exportService.SetCellStyle(ws.Cell(rowIndex, colSerial));

                    //名称列，固定显示
                    ws.Cell(rowIndex, colName).Value = item.Name;
                    exportService.SetCellStyle(ws.Cell(rowIndex, colName));

                    //如果显示品牌，则这一列显示品牌
                    if (req.ShowBrand)
                    {
                        ws.Cell(rowIndex, colBrand).Value = item.Brand;
                        exportService.SetCellStyle(ws.Cell(rowIndex, colBrand));
                    }

                    //如果显示规格，则这一列显示规格
                    if (req.ShowSpec)
                    {
                        ws.Cell(rowIndex, colSpec).Value = item.Spec;
                        exportService.SetCellStyle(ws.Cell(rowIndex, colSpec));
                    }

                    //技术参数列，固定显示
                    ws.Cell(rowIndex, colTechParam).Value = item.TechParam;
                    exportService.SetCellStyle(ws.Cell(rowIndex, colTechParam), wapText: true);

                    //单位列，固定显示
                    ws.Cell(rowIndex, colUnit).Value = item.Unit;
                    exportService.SetCellStyle(ws.Cell(rowIndex, colUnit));

                    //数量列，固定显示
                    ws.Cell(rowIndex, colAmount).Value = item.Amount;
                    exportService.SetCellStyle(ws.Cell(rowIndex, colAmount));

                    //如果显示价格，则显示后面两列价格相关的
                    if (req.ShowPrice)
                    {
                        ws.Cell(rowIndex, colPrice).Value = item.Price.FormatMoney();
                        exportService.SetCellStyle(ws.Cell(rowIndex, colPrice));

                        ws.Cell(rowIndex, colValue).Value = item.Value.FormatMoney();
                        exportService.SetCellStyle(ws.Cell(rowIndex, colValue));
                    }

                    //整体行高根据技术参数这一列内容来确定
                    ws.Row(rowIndex).Height = exportService.GetRowHeightByLength(item.TechParam, extraPerChar: 0.6);
                    rowIndex++;
                }
            }

            //如果显示价格，则增加显示 合计行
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

                //大写
                var price2Chinese = CommonHelper.MoneyToChinese(model.OrderPrice);
                ws.Cell(rowIndex, 1).Value = $"合计金额： 小写： ￥{model.OrderPrice.FormatMoney()}    大写：{price2Chinese}  ";
                var cellPrice2 = ws.Range(firstCellRow: rowIndex, firstCellColumn: 1, lastCellRow: rowIndex, lastCellColumn: lastColumn).Merge();
                exportService.SetCellStyle(cell: cellPrice2, fontSize: 16, bold: true, horizontal: XLAlignmentHorizontalValues.Right);
                ws.Row(rowIndex).Height = 40;

                rowIndex++;
            }


            //备注行
            if (model.Remark.IsNotNull())
            {
                ws.Cell(rowIndex, 1).Value = model.Remark;
                var cell = ws.Range(firstCellRow: rowIndex, firstCellColumn: 1, lastCellRow: rowIndex, lastCellColumn: lastColumn).Merge();
                exportService.SetCellStyle(cell: cell, horizontal: XLAlignmentHorizontalValues.Left, vertical: XLAlignmentVerticalValues.Center, fontSize: 11, wapText: true, bold: true);

                ws.Row(rowIndex).Height = exportService.GetRowHeightByLength(model.Remark, 28, 50, 0.7);
            }
        });

    }


    ///// <summary>
    ///// 导出预销售单
    ///// </summary>
    ///// <param name="exportService"></param>
    ///// <param name="format">格式</param>
    ///// <param name="id"></param>
    ///// <returns></returns>
    //[HttpGet, Route("export"), Permission("导出", "export")]
    //public async Task<string> Export([FromServices] IExportService exportService, string format, int id)
    //{
    //    OrderSalePre model = await _orderSalePreRepository.FirstOrDefaultAsync(x => x.Id == id);
    //    if (model == null) throw Oops.Bah("数据不存在，无法导出");
    //    if (model.ItemList == null || model.ItemList.Count == 0) throw Oops.Bah("数据项为空，无法导出");
    //    for (int i = 0; i < model.ItemList.Count; i++)
    //    {
    //        model.ItemList[i].Index = i + 1;

    //        for (int j = 0; j < model.ItemList[i].ItemList.Count; j++)
    //        {
    //            model.ItemList[i].ItemList[j].Index = j + 1;
    //        }

    //    }

    //    var templateName = "预销售单模板.xlsx";
    //    var fileName = $"OrderSalePre-{DateTime.Now.ToFileTime()}";

    //    #region 文件准备

    //    var webRootPath = App.WebHostEnvironment.WebRootPath;
    //    var templatePath = Path.Combine(webRootPath, "template", templateName);
    //    if (!File.Exists(templatePath)) throw Oops.Oh("模板文件不存在");
    //    var domain = _config.Get<string>(AppSettingsConst.DomainUrl);

    //    var saveFolder = Path.Combine("uploads", "export", "excel");
    //    var saveFolderPdf = Path.Combine("uploads", "export", "pdf");
    //    var saveFolderIO = Path.Combine(webRootPath, saveFolder);
    //    var saveFolderPdfIO = Path.Combine(webRootPath, saveFolderPdf);

    //    if (!Directory.Exists(saveFolderIO)) Directory.CreateDirectory(saveFolderIO);
    //    if (!Directory.Exists(saveFolderPdfIO)) Directory.CreateDirectory(saveFolderPdfIO);

    //    var newFileRelative = Path.Combine("uploads", "export", "excel", $"{fileName}.xlsx");
    //    var newFileIOPath = Path.Combine(webRootPath, newFileRelative);
    //    if (File.Exists(newFileIOPath)) File.Delete(newFileIOPath);

    //    #endregion

    //    var workbook = new XLWorkbook(templatePath);
    //    var ws = workbook.Worksheet(1);
    //    ws.Cell(1, 1).Value = model.Name;

    //    //从第三行开始写入数据
    //    var rowIndex = 3;
    //    var categoryIndex = 1;
    //    foreach (var product in model.ItemList)
    //    {
    //        ws.Cell(rowIndex, "A").Value = $"{product.IndexChineseText}、{product.Name}";
    //        //A-F，1-6列合并
    //        ws.Range(rowIndex, 1, rowIndex, 6).Merge();
    //        //设置大标题样式，加粗、居左
    //        SetCategoryNameStyle(ws.Cell(rowIndex, 1));
    //        //设置行高
    //        ws.Row(rowIndex).Height = GetRowHeightByLength(product.Name);

    //        //指针移动到下一行
    //        rowIndex++;
    //        //循环每个产品
    //        foreach (var item in product.ItemList)
    //        {
    //            ws.Cell(rowIndex, "A").Value = $"{item.Index}、";
    //            SetNormalCenterStyle(ws.Cell(rowIndex, 1));

    //            ws.Cell(rowIndex, "B").Value = item.Name;
    //            SetNormalCenterStyle(ws.Cell(rowIndex, 2));

    //            ws.Cell(rowIndex, "C").Value = item.TechParam;
    //            SetNormalLeftStyle(ws.Cell(rowIndex, 3));

    //            ws.Cell(rowIndex, "D").Value = item.Unit;
    //            SetNormalCenterStyle(ws.Cell(rowIndex, 4));

    //            ws.Cell(rowIndex, "E").Value = item.Amount;
    //            SetNormalCenterStyle(ws.Cell(rowIndex, 5));

    //            //最后一列预留的
    //            SetNormalCenterStyle(ws.Cell(rowIndex, 6));

    //            //整体行高根据技术参数这一列内容来确定
    //            ws.Row(rowIndex).Height = GetRowHeightByLength(item.TechParam, 28, 50, 0.7);

    //            rowIndex++;
    //        }

    //        categoryIndex++;
    //    }

    //    //合计行
    //    {
    //        ws.Cell(rowIndex, "A").Value = $"合计：￥{model.IncludedTaxValue.FormatMoney()}";
    //        var cell = ws.Range(rowIndex, 1, rowIndex, 6).Merge();
    //        {

    //            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
    //            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    //            cell.Style.Font.FontSize = 20;
    //            cell.Style.Font.Bold = true;
    //            cell.Style.Font.FontColor = XLColor.FromArgb(0, 0, 0);
    //            cell.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
    //            cell.Style.Border.SetOutsideBorderColor(XLColor.Black);
    //            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#eeece1");
    //        }
    //        ws.Row(rowIndex).Height = 60;
    //    }

    //    rowIndex++;

    //    //备注行
    //    {
    //        ws.Cell(rowIndex, "A").Value = model.Remark;
    //        var cell = ws.Range(rowIndex, 1, rowIndex, 6).Merge();
    //        {

    //            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
    //            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
    //            cell.Style.Alignment.WrapText = true;
    //            cell.Style.Font.FontSize = 11;
    //            cell.Style.Font.Bold = true;
    //            cell.Style.Font.FontColor = XLColor.FromArgb(0, 0, 0);
    //            cell.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
    //            cell.Style.Border.SetOutsideBorderColor(XLColor.Black);
    //        }
    //        ws.Row(rowIndex).Height = GetRowHeightByLength(model.Remark, 28, 50, 0.7);

    //    }

    //    workbook.SaveAs(newFileIOPath);

    //    #region 最后输出

    //    if (format.Equals("excel"))
    //    {
    //        return domain + "/" + newFileRelative.Replace(Path.DirectorySeparatorChar, '/');
    //    }
    //    else
    //    {
    //        var pdfRelative = Path.Combine("uploads", "export", "pdf", $"{fileName}.pdf");
    //        var pdfIOPath = Path.Combine(webRootPath, pdfRelative);

    //        if (await exportService.ExcelToPdf(newFileIOPath, pdfIOPath))
    //            return domain + "/" + pdfRelative.Replace(Path.DirectorySeparatorChar, '/');
    //        else
    //            return domain + "/" + newFileRelative.Replace(Path.DirectorySeparatorChar, '/');
    //    }

    //    #endregion
    //}

    #endregion

}
