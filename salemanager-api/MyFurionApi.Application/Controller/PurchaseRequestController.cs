namespace MyFurionApi.Application.Controller;

/// <summary>
/// 采购申请
/// </summary>
[PermissionHandler("采购管理", "采购申请", "PurchaseRequest", 0)]
public class PurchaseRequestController : BaseApiController
{
    private readonly ILogger<PurchaseRequestController> _logger;
    private readonly ICommonFuncService _commonFuncService;
    private readonly SqlSugarRepository<PurchaseRequest> _purchaseRequestRepository;
    private readonly string _logPath = "采购管理 - 采购申请";
    private readonly string _logHandler = "采购申请";

    public PurchaseRequestController(ILogger<PurchaseRequestController> logger, ICommonFuncService commonFuncService,
        SqlSugarRepository<PurchaseRequest> purchaseRequestRepository)
    {
        _logger = logger;
        _commonFuncService = commonFuncService;
        _purchaseRequestRepository = purchaseRequestRepository;
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<PurchaseRequest>> GetPageList(PurchaseRequestPageInput req)
    {
        var data = await _purchaseRequestRepository.ToPageListAsync(req);
        return data;
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("get/info")]
    public async Task<PurchaseRequest> GetInfo(int id)
    {
        var entity = await _purchaseRequestRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) entity = new PurchaseRequest();
        return entity;
    }

    /// <summary>
    /// 添加
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("add")]
    [Permission("添加", "add")]
    [UnitOfWork]
    public async Task<string> Add(PurchaseRequest req)
    {
        var now = DateTime.Now;
        var dateStr = now.ToString("yyMMdd");
        req.Code = $"BUY{dateStr}{await _commonFuncService.GenerateNextCodeAsync(typeof(PurchaseRequest), "Code", 3, $"and Code like 'BUY{dateStr}%'", false)}";

        req.ApplicantId = CurrentUserId;
        req.ApplicantName = CurrentUserName;
        req.ApplyTime = now;

        if (req.Status == PurchaseStatusEnum.审批通过)
        {
            req.ApproverId = CurrentUserId;
            req.ApproverName = CurrentUserName;
            req.ApproveTime = now;
            req.ApproveOpinion = "超级管理员直接审批";
        }
        else
        {
            req.Status = PurchaseStatusEnum.审批中;
        }

        var id = await _purchaseRequestRepository.InsertReturnIdentityAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));

        return "添加成功";
    }

    /// <summary>
    /// 更新
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(PurchaseRequest req)
    {
        await _purchaseRequestRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()), "Code");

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
        await _purchaseRequestRepository.DeleteWithSoftAuditAsync(idList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "删除成功";
    }

    /// <summary>
    /// 审批通过
    /// </summary>
    /// <param name="id"></param>
    /// <param name="opinion"></param>
    /// <returns></returns>
    [HttpGet, Route("approve/pass")]
    [Permission("审批通过", "approve-pass")]
    [UnitOfWork]
    public async Task<string> ApprovePass(int id, string opinion = "")
    {
        var model = await _purchaseRequestRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) throw Oops.Bah("数据不存在");
        if (model.Status != PurchaseStatusEnum.审批中) throw Oops.Bah("只有审批中的申请才能审批");

        await _purchaseRequestRepository.UpdateAuditAsync(x => new PurchaseRequest()
        {
            Status = PurchaseStatusEnum.审批通过,
            ApproverId = CurrentUserId,
            ApproverName = CurrentUserName,
            ApproveTime = DateTime.Now,
            ApproveOpinion = opinion,

            UpdatedTime = DateTime.Now,
            UpdatedUserId = CurrentUserId,
            UpdatedUserName = CurrentUserName
        }, x => x.Id == id, new LogAction()
        {
            Local = _logPath,
            ExtraHandler = _logHandler,
            ExtraInfo = $"审批通过，审批意见：{opinion}",
            ClientType = CommonHelper.GetClientType(),
        });

        return "审批通过";
    }

    /// <summary>
    /// 审批不通过
    /// </summary>
    /// <param name="id"></param>
    /// <param name="opinion"></param>
    /// <returns></returns>
    [HttpGet, Route("approve/reject")]
    [Permission("审批不通过", "approve-reject")]
    [UnitOfWork]
    public async Task<string> ApproveReject(int id, string opinion = "")
    {
        var model = await _purchaseRequestRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) throw Oops.Bah("数据不存在");
        if (model.Status != PurchaseStatusEnum.审批中) throw Oops.Bah("只有审批中的申请才能审批");

        await _purchaseRequestRepository.UpdateAuditAsync(x => new PurchaseRequest()
        {
            Status = PurchaseStatusEnum.审批不通过,
            ApproverId = CurrentUserId,
            ApproverName = CurrentUserName,
            ApproveTime = DateTime.Now,
            ApproveOpinion = opinion,

            UpdatedTime = DateTime.Now,
            UpdatedUserId = CurrentUserId,
            UpdatedUserName = CurrentUserName
        }, x => x.Id == id, new LogAction()
        {
            Local = _logPath,
            ExtraHandler = _logHandler,
            ExtraInfo = $"审批不通过，审批意见：{opinion}",
            ClientType = CommonHelper.GetClientType(),
        });

        return "审批不通过";
    }

    #region 导出

    /// <summary>
    /// 导出采购列表
    /// </summary>
    /// <param name="exportService"></param>
    /// <param name="format">格式：excel/pdf</param>
    /// <param name="ids">选定的Id集合，为空则导出全部审批通过的数据</param>
    /// <returns>文件下载地址</returns>
    [HttpPost, Route("export")]
    public async Task<string> Export([FromServices] IExportService exportService, PurchaseRequestExportOptionInput req)
    {
        List<PurchaseRequest> data;
        if (!string.IsNullOrWhiteSpace(req.Ids))
        {
            var idList = req.Ids.SplitWithComma().ConvertIntList();
            data = await _purchaseRequestRepository.ToListAsync(x => idList.Contains(x.Id) && x.Status == PurchaseStatusEnum.审批通过);
        }
        else
        {
            data = await _purchaseRequestRepository.ToListAsync(x => x.Status == PurchaseStatusEnum.审批通过);
        }
        if (data.Count == 0) throw Oops.Bah("数据为空，无法导出");

        var fileName = $"采购列表-{DateTime.Now.ToFileTime()}";
        var webRootPath = App.WebHostEnvironment.WebRootPath;
        var saveFolderIO = System.IO.Path.Combine(webRootPath, "uploads", "export", "excel");
        if (!Directory.Exists(saveFolderIO)) Directory.CreateDirectory(saveFolderIO);
        var newFileIOPath = System.IO.Path.Combine(webRootPath, "uploads", "export", "excel", $"{fileName}.xlsx");

        using var workbook = new ClosedXML.Excel.XLWorkbook();
        var sheet = workbook.Worksheets.Add("采购列表");

        string[] headers = { "申请编号", "标题", "采购预算(元)", "采购数量", "采购方式", "供应商", "原料分类", "型号规格", "申请人", "申请时间", "审批人", "审批时间", "备注", "状态" };
        for (int c = 0; c < headers.Length; c++)
        {
            var cell = sheet.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
        }

        for (int i = 0; i < data.Count; i++)
        {
            var item = data[i];
            int row = i + 2;
            sheet.Cell(row, 1).Value = item.Code ?? "";
            sheet.Cell(row, 2).Value = item.Title ?? "";
            sheet.Cell(row, 3).Value = item.Budget;
            sheet.Cell(row, 4).Value = item.Quantity;
            sheet.Cell(row, 5).Value = item.PurchaseMethodName ?? "";
            sheet.Cell(row, 6).Value = item.SupplierName ?? "";
            sheet.Cell(row, 7).Value = item.RawCategory ?? "";
            sheet.Cell(row, 8).Value = item.Spec ?? "";
            sheet.Cell(row, 9).Value = item.ApplicantName ?? "";
            sheet.Cell(row, 10).Value = item.ApplyTime?.ToString("yyyy-MM-dd HH:mm") ?? "";
            sheet.Cell(row, 11).Value = item.ApproverName ?? "";
            sheet.Cell(row, 12).Value = item.ApproveTime?.ToString("yyyy-MM-dd HH:mm") ?? "";
            sheet.Cell(row, 13).Value = item.Remark ?? "";
            sheet.Cell(row, 14).Value = item.StatusName ?? "";
        }

        workbook.SaveAs(newFileIOPath);

        var domain = App.GetConfig<string>("DomainUrl", true);
        if (req.Format != null && req.Format.Equals("pdf", StringComparison.OrdinalIgnoreCase))
        {
            var saveFolderPdf = System.IO.Path.Combine(webRootPath, "uploads", "export", "pdf");
            if (!Directory.Exists(saveFolderPdf)) Directory.CreateDirectory(saveFolderPdf);
            var pdfRelative = System.IO.Path.Combine("uploads", "export", "pdf", $"{fileName}.pdf");
            var pdfIOPath = System.IO.Path.Combine(webRootPath, pdfRelative);
            if (await exportService.ExcelToPdf(newFileIOPath, pdfIOPath))
                return domain + "/" + pdfRelative.Replace(System.IO.Path.DirectorySeparatorChar, '/');
        }

        var excelRelative = System.IO.Path.Combine("uploads", "export", "excel", $"{fileName}.xlsx");
        return domain + "/" + excelRelative.Replace(System.IO.Path.DirectorySeparatorChar, '/');
    }

    #endregion
}