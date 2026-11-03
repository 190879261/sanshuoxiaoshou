﻿﻿﻿﻿﻿﻿﻿using ClosedXML.Excel;

namespace MyFurionApi.Application.Controller;

/// <summary>
/// 产品信息
/// </summary>
[PermissionHandler("ERP", "产品信息", "ProductInfo", 0)]
public class ProductInfoController : BaseApiController
{
    private readonly ILogger<ProductInfoController> _logger;
    private readonly ICommonFuncService _commonFuncService;
    private readonly SqlSugarRepository<ProductInfo> _productInfoRepository;
    private readonly string _logPath = "产品管理 - 产品信息";
    private readonly string _logHandler = "产品信息";

    public ProductInfoController(ILogger<ProductInfoController> logger, ICommonFuncService commonFuncService,
        SqlSugarRepository<ProductInfo> productInfoRepository)
    {
        _logger = logger;
        _commonFuncService = commonFuncService;
        _productInfoRepository = productInfoRepository;
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<ProductInfo>> GetPageList(ProductInfoPageInput req)
    {
        var data = await _productInfoRepository.ToPageListAsync(req);
        return data;
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("get/info")]
    public async Task<ProductInfo> GetInfo(int id)
    {
        var entity = await _productInfoRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) entity = new ProductInfo();
        return entity;
    }

    /// <summary>
    /// 添加
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("add")]
    [Permission("添加", "add")]
    [UnitOfWork]
    public async Task<string> Add(ProductInfo req)
    {
        req.Code = await _commonFuncService.GenerateNextCodeAsync(typeof(ProductInfo), "Code", 3, "", false);
        var id = await _productInfoRepository.InsertReturnIdentityAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "添加成功";
    }


    /// <summary>
    /// 更新
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(ProductInfo req)
    {
        await _productInfoRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()), "Code");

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
        await _productInfoRepository.DeleteWithSoftAuditAsync(idList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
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
        var model = await _productInfoRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) throw Oops.Bah("数据不存在");
        var newStatus = !model.Status;
        var newStatusText = newStatus ? "已启用" : "已禁用";

        await _productInfoRepository.UpdateAuditAsync(x => new ProductInfo()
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
    /// 导出单个产品
    /// </summary>
    /// <param name="exportService"></param>
    /// <param name="format">格式</param>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("export"), Permission("导出", "export")]
    public async Task<string> Export([FromServices] IExportService exportService, string format, int id)
    {
        var model = await _productInfoRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) throw Oops.Bah("数据不存在，无法导出");
        if (model.ItemList == null || model.ItemList.Count == 0) throw Oops.Bah("数据项为空，无法导出");
        for (int i = 0; i < model.ItemList.Count; i++)
        {
            model.ItemList[i].Index = i + 1;
        }

        var webRootPath = App.WebHostEnvironment.WebRootPath;
        return await exportService.Export("单个产品模板.xlsx", $"Product-{DateTime.Now.ToFileTime()}", format, workbook =>
        {
            var ws = workbook.Worksheet(1);
            ws.Cell(1, 1).Value = model.Name;

            //从第三行开始写入数据
            var rowIndex = 3;
            var categoryIndex = 1;
            foreach (var item in model.ItemList)
            {
                ws.Cell(rowIndex, "A").Value = item.Index;
                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "A"));

                ws.Cell(rowIndex, "B").Value = item.Name;
                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "B"));

                ws.Cell(rowIndex, "C").Value = item.TechParam;
                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "C"), wapText: true);

                ws.Cell(rowIndex, "D").Value = item.Unit;
                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "D"));

                ws.Cell(rowIndex, "E").Value = item.Amount;
                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "E"));

                ws.Cell(rowIndex, "F").Value = item.Price;
                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "F"));


                ws.Cell(rowIndex, "G").Value = item.Value;
                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "G"));

                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "H"));

                //设置行高
                ws.Row(rowIndex).Height = exportService.GetRowHeightByLength(item.TechParam, extraPerChar: 0.6);


                rowIndex++;
                categoryIndex++;
            }

            //H列合并后插入图片
            var hCell = ws.Range(ws.Cell(3, "H"), ws.Cell(categoryIndex + 2, "H")).Merge();

            var picIndex = 1;
            foreach (var item in model.AttachList)
            {
                var fileIOPath = exportService.GetAbsolutePath(item.FilePath);
                if (fileIOPath != null)
                {
                    var pic = ws.AddPicture(fileIOPath).MoveTo(ws.Cell("H3")).Scale(0.6);
                    pic.MoveTo(ws.Cell("H3"), picIndex * 10, picIndex * 20);

                    picIndex++;
                }
            }


            //合计行
            {
                ws.Cell(rowIndex, "A").Value = "合计";
                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "A"), bold: true);

                IXLRange cell = ws.Range(rowIndex, 2, rowIndex, 6).Merge();
                exportService.SetCellStyle(cell: cell);

                ws.Cell(rowIndex, "G").Value = model.TotalPrice.FormatMoney();
                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "G"), bold: true);

                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "H"));

                ws.Row(rowIndex).Height = 38;
            }

            rowIndex++;

            //备注行
            {
                ws.Cell(rowIndex, "A").Value = model.Remark;
                var cell = ws.Range(rowIndex, 1, rowIndex, 7).Merge();
                exportService.SetCellStyle(cell: cell, horizontal: XLAlignmentHorizontalValues.Left, bold: true, wapText: true);

                exportService.SetCellStyle(cell: ws.Cell(rowIndex, "H"));

                ws.Row(rowIndex).Height = exportService.GetRowHeightByLength(model.Remark, 40, 40, 1.2);
            }

        });
    }

    #endregion

    #region 分类权限


    [Permission("分类-添加", "tree-add")]
    public void AAA() { }

    [Permission("分类-编辑", "tree-edit")]
    public void BBB() { }

    [Permission("分类-删除", "tree-delete")]
    public void BCC() { }

    #endregion
}