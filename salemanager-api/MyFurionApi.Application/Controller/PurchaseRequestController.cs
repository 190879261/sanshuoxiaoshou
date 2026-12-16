namespace MyFurionApi.Application.Controller;

/// <summary>
/// 采购申请
/// </summary>
[PermissionHandler("OA办公", "采购申请", "PurchaseRequest", 0)]
public class PurchaseRequestController : BaseApiController
{
    private readonly ILogger<PurchaseRequestController> _logger;
    private readonly ICommonFuncService _commonFuncService;
    private readonly IStockService _stockService;
    private readonly SqlSugarRepository<PurchaseRequest> _purchaseRequestRepository;
    private readonly SqlSugarRepository<PurchaseApproveHistory> _historyRepository;
    private readonly string _logPath = "采购管理 - 采购申请";
    private readonly string _logHandler = "采购申请";

    public PurchaseRequestController(
        ILogger<PurchaseRequestController> logger,
        ICommonFuncService commonFuncService,
        IStockService stockService,
        SqlSugarRepository<PurchaseRequest> purchaseRequestRepository,
        SqlSugarRepository<PurchaseApproveHistory> historyRepository)
    {
        _logger = logger;
        _commonFuncService = commonFuncService;
        _stockService = stockService;
        _purchaseRequestRepository = purchaseRequestRepository;
        _historyRepository = historyRepository;
    }

    private void EnsureTableMigration()
    {
        try
        {
            var columns = _purchaseRequestRepository.Ado.GetDataTable("SHOW COLUMNS FROM purchaserequest");
            var colNames = new HashSet<string>(columns.Rows.Cast<System.Data.DataRow>().Select(r => r["Field"].ToString()), StringComparer.OrdinalIgnoreCase);
            if (!colNames.Contains("RawCode"))
                _purchaseRequestRepository.Ado.ExecuteCommand("ALTER TABLE purchaserequest ADD COLUMN RawCode NVARCHAR(50) NULL AFTER RawCategory");
            if (!colNames.Contains("Unit"))
                _purchaseRequestRepository.Ado.ExecuteCommand("ALTER TABLE purchaserequest ADD COLUMN Unit NVARCHAR(50) NULL AFTER Quantity");
            if (!colNames.Contains("MaterialInfoId"))
                _purchaseRequestRepository.Ado.ExecuteCommand("ALTER TABLE purchaserequest ADD COLUMN MaterialInfoId INT NULL AFTER Unit");
        }
        catch { }
    }

    /// <summary>
    /// 确保审批历史表已创建（幂等）
    /// </summary>
    private static bool _historyTableReady;
    private void EnsureHistoryTable()
    {
        if (_historyTableReady) return;
        var createSql = @"
CREATE TABLE IF NOT EXISTS purchaseapprovehistory (
    Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    CreatedTime DATETIME NULL,
    UpdatedTime DATETIME NULL,
    IsDeleted TINYINT NOT NULL DEFAULT 0,
    CreatedUserId INT NULL,
    CreatedUserName NVARCHAR(50) NULL,
    UpdatedUserId INT NULL,
    UpdatedUserName NVARCHAR(50) NULL,
    PurchaseRequestId INT NOT NULL DEFAULT 0,
    ActionName NVARCHAR(50) NULL,
    Status INT NOT NULL DEFAULT 1,
    ApproverName NVARCHAR(50) NULL,
    ApproveTime DATETIME NULL,
    ApproveOpinion NVARCHAR(500) NULL,
    Remark NVARCHAR(500) NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
        _historyRepository.Ado.ExecuteCommand(createSql);
        _historyTableReady = true;
    }

    /// <summary>
    /// 写入一条审批历史
    /// </summary>
    private async Task AddApproveHistoryAsync(int purchaseRequestId, string actionName, PurchaseStatusEnum status,
        string approverName, DateTime? approveTime, string opinion, string remark = null)
    {
        EnsureHistoryTable();
        await _historyRepository.InsertAsync(new PurchaseApproveHistory
        {
            PurchaseRequestId = purchaseRequestId,
            ActionName = actionName,
            Status = status,
            ApproverName = approverName,
            ApproveTime = approveTime,
            ApproveOpinion = opinion,
            Remark = remark,
            CreatedTime = DateTime.Now,
            CreatedUserId = CurrentUserId,
            CreatedUserName = CurrentUserName,
        });
    }

    private static string MySqlEscape(string val)
    {
        if (string.IsNullOrEmpty(val)) return "";
        return val.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\"", "\\\"");
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<PurchaseRequest>> GetPageList(PurchaseRequestPageInput req)
    {
        EnsureTableMigration();

        // 已审批单删除后不消失，仅标记为"已删除"，因此这里需要跳过软删除过滤器
        var query = _purchaseRequestRepository.AsQueryable()
            .ClearFilter()
            .Where(x => x.IsDeleted == false || x.Status == PurchaseStatusEnum.已删除);

        if (!string.IsNullOrWhiteSpace(req.Code))
            query = query.Where(x => x.Code.Contains(req.Code));
        if (!string.IsNullOrWhiteSpace(req.Title))
            query = query.Where(x => x.Title.Contains(req.Title));
        if (!string.IsNullOrWhiteSpace(req.RawCategory))
            query = query.Where(x => x.RawCategory.Contains(req.RawCategory));
        if (!string.IsNullOrWhiteSpace(req.RawCode))
            query = query.Where(x => x.RawCode.Contains(req.RawCode));
        if (req.SupplierId.HasValue && req.SupplierId.Value > 0)
            query = query.Where(x => x.SupplierId == req.SupplierId.Value);
        if (!string.IsNullOrWhiteSpace(req.SupplierName))
            query = query.Where(x => x.SupplierName.Contains(req.SupplierName));
        if (req.PurchaseMethod.HasValue && req.PurchaseMethod.Value > 0)
            query = query.Where(x => x.PurchaseMethod == (PurchaseMethodEnum)req.PurchaseMethod.Value);
        if (req.Status.HasValue && req.Status.Value > 0)
            query = query.Where(x => x.Status == (PurchaseStatusEnum)req.Status.Value);
        if (!string.IsNullOrWhiteSpace(req.ApplicantName))
            query = query.Where(x => x.ApplicantName.Contains(req.ApplicantName));

        if (req.CategoryId > 0)
        {
            query = query.Where($@"(
                RawCategory IN (
                    SELECT Name FROM materialcategory 
                    WHERE IsDeleted=0 
                    AND (FullId LIKE CONCAT((SELECT FullId FROM materialcategory WHERE Id={req.CategoryId}), '%') OR Id={req.CategoryId})
                )
                OR MaterialInfoId IN (
                    SELECT m.Id FROM materialinfo m
                    INNER JOIN materialcategory c ON c.Name = m.CategoryName AND c.IsDeleted=0
                    WHERE m.IsDeleted=0
                    AND (c.FullId LIKE CONCAT((SELECT FullId FROM materialcategory WHERE Id={req.CategoryId}), '%') OR c.Id={req.CategoryId})
                )
            )");
        }

        query = query.OrderByDescending(x => x.CreatedTime);

        var pageIndex = req.PageInfo?.PageIndex ?? 1;
        var pageSize = req.PageInfo?.PageSize ?? 20;

        RefAsync<int> totalCount = 0;
        var items = await query.ToPageListAsync(pageIndex, pageSize, totalCount);

        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        return new SqlSugarPagedList<PurchaseRequest>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            Items = items,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasNextPages = pageIndex < totalPages,
            HasPrevPages = pageIndex - 1 > 0,
        };
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    [HttpGet, Route("get/info")]
    public async Task<PurchaseRequest> GetInfo(int id)
    {
        EnsureTableMigration();
        var entity = await _purchaseRequestRepository.AsQueryable().ClearFilter().FirstAsync(x => x.Id == id);
        if (entity == null) entity = new PurchaseRequest();
        return entity;
    }

    /// <summary>
    /// 添加
    /// </summary>
    [HttpPost, Route("add")]
    [Permission("添加", "add")]
    [UnitOfWork]
    public async Task<string> Add(PurchaseRequest req)
    {
        EnsureTableMigration();

        var now = DateTime.Now;
        var dateStr = now.ToString("yyMMdd");
        req.Code = $"BUY{dateStr}{await _commonFuncService.GenerateNextCodeAsync(typeof(PurchaseRequest), "Code", 3, $"and Code like 'BUY{dateStr}%'", false)}";

        req.ApplicantId = CurrentUserId;
        req.ApplicantName = CurrentUserName;
        req.ApplyTime = now;

        if (CurrentUserIsSuperAdmin)
        {
            req.Status = PurchaseStatusEnum.审批通过;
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

        if (req.Status == PurchaseStatusEnum.审批通过)
        {
            req.Id = id;
            await _stockService.SyncPurchaseStockAsync(req);
            await AddApproveHistoryAsync(id, "添加并审批通过", PurchaseStatusEnum.审批通过,
                CurrentUserName, now, "超级管理员直接审批");
        }

        return "添加成功";
    }

    /// <summary>
    /// 更新（已审批的单据修改后会保存历史审批记录，并重新回到审批中状态）
    /// </summary>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(PurchaseRequest req)
    {
        EnsureTableMigration();

        var old = await _purchaseRequestRepository.FirstOrDefaultAsync(x => x.Id == req.Id);
        if (old == null) throw Oops.Bah("数据不存在");

        var needReApprove = old.Status == PurchaseStatusEnum.审批通过 || old.Status == PurchaseStatusEnum.审批不通过;

        if (needReApprove)
        {
            // 保存修改前的审批记录
            await AddApproveHistoryAsync(old.Id, "修改前审批记录", old.Status,
                old.ApproverName, old.ApproveTime, old.ApproveOpinion,
                $"单据被 {CurrentUserName} 修改，原审批信息已归档");

            req.Status = PurchaseStatusEnum.审批中;
            req.ApproverId = 0;
            req.ApproverName = "";
            req.ApproveTime = null;
            req.ApproveOpinion = "";
        }

        await _purchaseRequestRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()), "Code");

        // 原本已入库的单据被修改，按新数量重新同步库存
        if (old.Status == PurchaseStatusEnum.审批通过)
            await _stockService.SyncPurchaseStockAsync(req);

        return "修改成功";
    }

    /// <summary>
    /// 删除（已审批的单据删除后仍然展示，状态标记为"已删除"）
    /// </summary>
    [HttpDelete, UnitOfWork, Permission("删除", "delete")]
    public async Task<string> Delete(string ids)
    {
        var idList = ids.SplitWithComma().ConvertIntList();

        var existList = await _purchaseRequestRepository.ToListAsync(x => idList.Contains(x.Id));
        foreach (var req in existList)
        {
            await _stockService.RevertPurchaseStockAsync(req);
        }

        var approvedList = existList.Where(x => x.Status == PurchaseStatusEnum.审批通过).ToList();

        if (approvedList.Count > 0)
        {
            var approvedIds = approvedList.Select(x => x.Id).ToList();
            await _purchaseRequestRepository.UpdateAuditAsync(x => new PurchaseRequest()
            {
                Status = PurchaseStatusEnum.已删除,
                UpdatedTime = DateTime.Now,
                UpdatedUserId = CurrentUserId,
                UpdatedUserName = CurrentUserName
            }, x => approvedIds.Contains(x.Id), new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        }

        await _purchaseRequestRepository.DeleteWithSoftAuditAsync(idList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "删除成功";
    }

    /// <summary>
    /// 审批通过
    /// </summary>
    [HttpGet, Route("approve/pass")]
    [Permission("审批通过", "approve-pass")]
    [UnitOfWork]
    public async Task<string> ApprovePass(int id, string opinion = "")
    {
        EnsureTableMigration();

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

        await _stockService.SyncPurchaseStockAsync(model);
        await AddApproveHistoryAsync(id, "审批通过", PurchaseStatusEnum.审批通过,
            CurrentUserName, DateTime.Now, opinion);

        return "审批通过";
    }

    /// <summary>
    /// 审批不通过
    /// </summary>
    [HttpGet, Route("approve/reject")]
    [Permission("审批不通过", "approve-reject")]
    [UnitOfWork]
    public async Task<string> ApproveReject(int id, string opinion = "")
    {
        EnsureTableMigration();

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

        await AddApproveHistoryAsync(id, "审批不通过", PurchaseStatusEnum.审批不通过,
            CurrentUserName, DateTime.Now, opinion);

        await _stockService.RevertPurchaseStockAsync(model);

        return "审批不通过";
    }

    /// <summary>
    /// 根据原料库存信息查询关联的采购申请列表（用于库存详情查看关联采购）
    /// </summary>
    [HttpPost, Route("get/listbymaterial")]
    [Permission("查看", "show")]
    public async Task<List<PurchaseRequest>> GetListByMaterial([FromBody] MaterialStockQueryInput input)
    {
        EnsureTableMigration();

        var query = _purchaseRequestRepository.AsQueryable()
            .Where(x => x.IsDeleted == false && x.Status == PurchaseStatusEnum.审批通过);

        if (input.MaterialInfoId.HasValue && input.MaterialInfoId.Value > 0)
        {
            query = query.Where(x => x.MaterialInfoId == input.MaterialInfoId.Value);
        }
        else
        {
            if (!string.IsNullOrEmpty(input.Name))
                query = query.Where(x => x.Title.Contains(input.Name) || x.RawCategory.Contains(input.Name));
            if (!string.IsNullOrEmpty(input.Spec))
                query = query.Where(x => x.Spec == input.Spec);
        }

        return await query.OrderByDescending(x => x.ApproveTime).Take(50).ToListAsync();
    }

    /// <summary>
    /// 历史数据一次性同步：将所有已审批通过的采购申请补写到库存列表（幂等，可多次执行）
    /// </summary>
    [HttpGet, Route("sync/history-to-stocks")]
    [Permission("查看", "show")]
    public async Task<string> SyncHistoryToStocks()
    {
        EnsureTableMigration();

        var approvedList = await _purchaseRequestRepository.ToListAsync(
            x => x.IsDeleted == false && x.Status == PurchaseStatusEnum.审批通过);

        if (approvedList.Count == 0) return "没有已审批通过的采购申请";

        int matched = 0, unmatched = 0;
        foreach (var req in approvedList)
        {
            var matchedMaterial = await _stockService.MatchMaterialAsync(req);
            if (matchedMaterial != null)
                matched++;
            else
                unmatched++;

            await _stockService.SyncPurchaseStockAsync(req);
        }

        var stockList = _purchaseRequestRepository.Ado.SqlQuery<decimal>("SELECT IFNULL(SUM(Quantity),0) FROM materialstock WHERE IsDeleted=0");
        var totalQty = stockList.FirstOrDefault();
        return $"同步完成：共处理 {approvedList.Count} 条审批通过的采购申请，其中 {matched} 条匹配到原料、{unmatched} 条归入杂物。库存总数量：{totalQty}";
    }

    /// <summary>
    /// 查询单据的审批历史记录
    /// </summary>
    [HttpGet, Route("get/approve-history")]
    [Permission("查看", "show")]
    public async Task<List<PurchaseApproveHistory>> GetApproveHistory(int purchaseRequestId)
    {
        EnsureHistoryTable();
        var list = await _historyRepository.ToListAsync(x => x.PurchaseRequestId == purchaseRequestId && x.IsDeleted == false);
        return list.OrderByDescending(x => x.CreatedTime).ToList();
    }

    #region 导出

    /// <summary>
    /// 导出采购列表
    /// </summary>
    [HttpPost, Route("export")]
    public async Task<string> Export([FromServices] IExportService exportService, PurchaseRequestExportOptionInput req)
    {
        _logger.LogInformation("{LogPath} - 开始导出采购列表", _logPath);
        EnsureTableMigration();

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
        _logger.LogInformation("{LogPath} - 查询到 {Count} 条数据", _logPath, data.Count);
        if (data.Count == 0) throw Oops.Bah("数据为空，无法导出");

        var fileName = $"采购列表-{DateTime.Now.ToFileTime()}";
        var webRootPath = App.WebHostEnvironment.WebRootPath;
        var saveFolderIO = System.IO.Path.Combine(webRootPath, "uploads", "export", "excel");
        if (!Directory.Exists(saveFolderIO)) Directory.CreateDirectory(saveFolderIO);
        var newFileIOPath = System.IO.Path.Combine(webRootPath, "uploads", "export", "excel", $"{fileName}.xlsx");
        _logger.LogInformation("{LogPath} - 文件路径: {FilePath}", _logPath, newFileIOPath);

        var projectTempPath = Path.Combine(webRootPath, "temp");
        if (!Directory.Exists(projectTempPath)) Directory.CreateDirectory(projectTempPath);

        var originalTemp = Environment.GetEnvironmentVariable("TEMP");
        var originalTmp = Environment.GetEnvironmentVariable("TMP");
        Environment.SetEnvironmentVariable("TEMP", projectTempPath);
        Environment.SetEnvironmentVariable("TMP", projectTempPath);

        try
        {
            _logger.LogInformation("{LogPath} - 开始创建 Excel 工作簿", _logPath);
            using (var workbook = new ClosedXML.Excel.XLWorkbook())
            {
                var sheet = workbook.Worksheets.Add("采购列表");

                string[] headers = { "申请编号", "标题", "原料分类", "原料编号", "型号规格", "采购数量", "单位", "采购预算(元)", "采购方式", "供应商", "申请人", "申请时间", "审批人", "审批时间", "备注", "状态" };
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
                    sheet.Cell(row, 3).Value = item.RawCategory ?? "";
                    sheet.Cell(row, 4).Value = item.RawCode ?? "";
                    sheet.Cell(row, 5).Value = item.Spec ?? "";
                    sheet.Cell(row, 6).Value = item.Quantity;
                    sheet.Cell(row, 7).Value = item.Unit ?? "";
                    sheet.Cell(row, 8).Value = item.Budget;
                    sheet.Cell(row, 9).Value = item.PurchaseMethodName ?? "";
                    sheet.Cell(row, 10).Value = item.SupplierName ?? "";
                    sheet.Cell(row, 11).Value = item.ApplicantName ?? "";
                    sheet.Cell(row, 12).Value = item.ApplyTime?.ToString("yyyy-MM-dd HH:mm") ?? "";
                    sheet.Cell(row, 13).Value = item.ApproverName ?? "";
                    sheet.Cell(row, 14).Value = item.ApproveTime?.ToString("yyyy-MM-dd HH:mm") ?? "";
                    sheet.Cell(row, 15).Value = item.Remark ?? "";
                    sheet.Cell(row, 16).Value = item.StatusName ?? "";
                }

                _logger.LogInformation("{LogPath} - 开始保存文件", _logPath);
                workbook.SaveAs(newFileIOPath);
                _logger.LogInformation("{LogPath} - 文件保存成功", _logPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "{LogPath} - 导出 Excel 失败: {Message}", _logPath, ex.Message);
            throw;
        }
        finally
        {
            Environment.SetEnvironmentVariable("TEMP", originalTemp);
            Environment.SetEnvironmentVariable("TMP", originalTmp);
        }

        if (req.Format != null && req.Format.Equals("pdf", StringComparison.OrdinalIgnoreCase))
        {
            var saveFolderPdf = System.IO.Path.Combine(webRootPath, "uploads", "export", "pdf");
            if (!Directory.Exists(saveFolderPdf)) Directory.CreateDirectory(saveFolderPdf);
            var pdfRelative = System.IO.Path.Combine("uploads", "export", "pdf", $"{fileName}.pdf");
            var pdfIOPath = System.IO.Path.Combine(webRootPath, pdfRelative);
            if (await exportService.ExcelToPdf(newFileIOPath, pdfIOPath))
                return "/" + pdfRelative.Replace(System.IO.Path.DirectorySeparatorChar, '/');
        }

        var excelRelative = System.IO.Path.Combine("uploads", "export", "excel", $"{fileName}.xlsx");
        return "/" + excelRelative.Replace(System.IO.Path.DirectorySeparatorChar, '/');
    }

    #endregion
}

/// <summary>
/// 库存查询输入（根据原料信息查询关联的采购申请）
/// </summary>
public class MaterialStockQueryInput
{
    public int? MaterialInfoId { get; set; }
    public string Name { get; set; }
    public string Spec { get; set; }
}