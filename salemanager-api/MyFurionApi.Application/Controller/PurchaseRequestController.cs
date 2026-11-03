namespace MyFurionApi.Application.Controller;

/// <summary>
/// 采购申请
/// </summary>
[PermissionHandler("OA办公", "采购申请", "PurchaseRequest", 0)]
public class PurchaseRequestController : BaseApiController
{
    private readonly ILogger<PurchaseRequestController> _logger;
    private readonly ICommonFuncService _commonFuncService;
    private readonly SqlSugarRepository<PurchaseRequest> _purchaseRequestRepository;
    private readonly SqlSugarRepository<MaterialStock> _stockRepository;
    private readonly SqlSugarRepository<MaterialInfo> _materialInfoRepository;
    private readonly SqlSugarRepository<MaterialCategory> _categoryRepository;
    private readonly string _logPath = "采购管理 - 采购申请";
    private readonly string _logHandler = "采购申请";

    public PurchaseRequestController(
        ILogger<PurchaseRequestController> logger,
        ICommonFuncService commonFuncService,
        SqlSugarRepository<PurchaseRequest> purchaseRequestRepository,
        SqlSugarRepository<MaterialStock> stockRepository,
        SqlSugarRepository<MaterialInfo> materialInfoRepository,
        SqlSugarRepository<MaterialCategory> categoryRepository)
    {
        _logger = logger;
        _commonFuncService = commonFuncService;
        _purchaseRequestRepository = purchaseRequestRepository;
        _stockRepository = stockRepository;
        _materialInfoRepository = materialInfoRepository;
        _categoryRepository = categoryRepository;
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

    private static string MySqlEscape(string val)
    {
        if (string.IsNullOrEmpty(val)) return "";
        return val.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\"", "\\\"");
    }

    /// <summary>
    /// 确保"杂物"分类存在于原料分类表中（匹配不到的采购归入此类）
    /// </summary>
    private async Task<int> EnsureZawuCategoryAsync()
    {
        var zawuCat = await _categoryRepository.FirstOrDefaultAsync(x => x.Name == "杂物" && x.IsDeleted == false);
        if (zawuCat != null) return zawuCat.Id;

        var rootCount = await _categoryRepository.CountAsync(x => x.ParentId == 0 && x.IsDeleted == false);
        var orderNo = (rootCount + 1).ToString("D2");
        var now = DateTime.Now;
        var uid = CurrentUserId;
        var uname = MySqlEscape(CurrentUserName ?? "system");

        var insertSql = $@"INSERT INTO materialcategory (
            Code, Name, OrderNo, ParentId, ParentName, FullId, FullName, FullOrderNo, LevelNo, Status,
            CreatedTime, IsDeleted, CreatedUserId, CreatedUserName
        ) VALUES (
            'ZAWU','杂物','{orderNo}',0,'','000{rootCount + 1}','杂物','000{rootCount + 1}',1,1,
            '{now:yyyy-MM-dd HH:mm:ss}',0,{uid},'{uname}'
        );";

        _categoryRepository.Ado.ExecuteCommand(insertSql);
        return await _categoryRepository.Ado.GetIntAsync("SELECT LAST_INSERT_ID()");
    }

    /// <summary>
    /// 审批通过后，自动将采购数量更新到原料库存
    /// </summary>
    private async Task AutoSyncToStockAsync(PurchaseRequest req)
    {
        if (req.Quantity <= 0) return;

        MaterialInfo matchedMaterial = null;

        if (req.MaterialInfoId.HasValue && req.MaterialInfoId.Value > 0)
        {
            matchedMaterial = await _materialInfoRepository.FirstOrDefaultAsync(x => x.Id == req.MaterialInfoId.Value && x.IsDeleted == false);
        }

        if (matchedMaterial == null && !string.IsNullOrEmpty(req.RawCode))
        {
            matchedMaterial = await _materialInfoRepository.FirstOrDefaultAsync(x => x.IsDeleted == false && x.Code == req.RawCode);
        }

        if (matchedMaterial == null)
        {
            matchedMaterial = await _materialInfoRepository.FirstOrDefaultAsync(x =>
                x.IsDeleted == false &&
                (x.CategoryName == req.RawCategory || x.Name == req.Title) &&
                (string.IsNullOrEmpty(req.Spec) || x.Spec == req.Spec));
        }

        if (matchedMaterial != null)
        {
            var stock = await _stockRepository.FirstOrDefaultAsync(x => x.MaterialInfoId == matchedMaterial.Id && x.IsDeleted == false);
            if (stock != null)
            {
                stock.Quantity += req.Quantity;
                stock.UpdatedTime = DateTime.Now;
                stock.UpdatedUserId = CurrentUserId;
                stock.UpdatedUserName = CurrentUserName;
                await _stockRepository.UpdateAsync(stock);
            }
            else
            {
                var allCategories = await _categoryRepository.ToListAsync(x => x.IsDeleted == false);
                var catMap = allCategories.ToDictionary(c => c.Id, c => new { c.FullId, c.Name });
                catMap.TryGetValue(matchedMaterial.CategoryId, out var cat);
                var now = DateTime.Now;
                var uid = CurrentUserId;
                var uname = MySqlEscape(CurrentUserName);

                var insertSql = $@"INSERT INTO materialstock (
                    CreatedTime, IsDeleted, CreatedUserId, CreatedUserName,
                    MaterialInfoId, Name, Code, Spec, CategoryId, CategoryName, FullId,
                    Quantity, Unit, Brand, PurchasePrice, Status, Remark
                ) VALUES (
                    '{now:yyyy-MM-dd HH:mm:ss}',0,{uid},'{uname}',
                    {matchedMaterial.Id},'{MySqlEscape(matchedMaterial.Name)}','{MySqlEscape(matchedMaterial.Code)}','{MySqlEscape(matchedMaterial.Spec)}',
                    {matchedMaterial.CategoryId},'{MySqlEscape(cat?.Name ?? matchedMaterial.CategoryName)}','{MySqlEscape(cat?.FullId ?? "")}',
                    {req.Quantity},'{MySqlEscape(req.Unit ?? matchedMaterial.Unit)}','{MySqlEscape(matchedMaterial.Brand)}',
                    {matchedMaterial.PurchasePrice.ToString("0.00")},
                    {(matchedMaterial.Status ? 1 : 0)},'{MySqlEscape(matchedMaterial.Remark)}'
                );";
                _stockRepository.Ado.ExecuteCommand(insertSql);
            }
        }
        else
        {
            var zawuCatId = await EnsureZawuCategoryAsync();
            var zawuCat = await _categoryRepository.FirstOrDefaultAsync(x => x.Id == zawuCatId);
            var now = DateTime.Now;
            var uid = CurrentUserId;
            var uname = MySqlEscape(CurrentUserName);
            var code = $"PO{now:yyyyMMddHHmmss}{new Random().Next(100, 999)}";
            var quantity = req.Quantity;
            var unit = MySqlEscape(req.Unit ?? "个");
            var title = MySqlEscape(req.Title ?? "");
            var spec = MySqlEscape(req.Spec ?? "");
            var rawCategory = MySqlEscape(req.RawCategory ?? "");
            var remark = MySqlEscape($"采购申请自动生成：{req.Code}");
            var fullId = MySqlEscape(zawuCat?.FullId ?? $"000{zawuCatId}");
            var catName = MySqlEscape(zawuCat?.Name ?? "杂物");

            var existing = await _stockRepository.FirstOrDefaultAsync(x =>
                x.MaterialInfoId == 0 && x.CategoryId == zawuCatId &&
                x.Spec == req.Spec && x.IsDeleted == false);

            if (existing != null)
            {
                existing.Quantity += req.Quantity;
                existing.UpdatedTime = DateTime.Now;
                existing.UpdatedUserId = CurrentUserId;
                existing.UpdatedUserName = CurrentUserName;
                await _stockRepository.UpdateAsync(existing);
            }
            else
            {
                var insertSql = $@"INSERT INTO materialstock (
                    CreatedTime, IsDeleted, CreatedUserId, CreatedUserName,
                    MaterialInfoId, Name, Code, Spec, CategoryId, CategoryName, FullId,
                    Quantity, Unit, Brand, PurchasePrice, Status, Remark
                ) VALUES (
                    '{now:yyyy-MM-dd HH:mm:ss}',0,{uid},'{uname}',
                    0,'{title}','{code}','{spec}',
                    {zawuCatId},'{catName}','{fullId}',
                    {quantity},'{unit}','',0,1,'{remark}'
                );";
                _stockRepository.Ado.ExecuteCommand(insertSql);
            }
        }
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<PurchaseRequest>> GetPageList(PurchaseRequestPageInput req)
    {
        EnsureTableMigration();

        var query = _purchaseRequestRepository.AsQueryable().Where(x => x.IsDeleted == false);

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
        var entity = await _purchaseRequestRepository.FirstOrDefaultAsync(x => x.Id == id);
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
            await AutoSyncToStockAsync(req);
        }

        return "添加成功";
    }

    /// <summary>
    /// 更新
    /// </summary>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(PurchaseRequest req)
    {
        EnsureTableMigration();
        await _purchaseRequestRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()), "Code");
        return "修改成功";
    }

    /// <summary>
    /// 删除
    /// </summary>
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

        await AutoSyncToStockAsync(model);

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
            MaterialInfo matchedMaterial = null;
            if (req.MaterialInfoId.HasValue && req.MaterialInfoId.Value > 0)
                matchedMaterial = await _materialInfoRepository.FirstOrDefaultAsync(x => x.Id == req.MaterialInfoId.Value && x.IsDeleted == false);
            if (matchedMaterial == null && !string.IsNullOrEmpty(req.RawCode))
                matchedMaterial = await _materialInfoRepository.FirstOrDefaultAsync(x => x.IsDeleted == false && x.Code == req.RawCode);
            if (matchedMaterial == null)
                matchedMaterial = await _materialInfoRepository.FirstOrDefaultAsync(x =>
                    x.IsDeleted == false &&
                    (x.CategoryName == req.RawCategory || x.Name == req.Title) &&
                    (string.IsNullOrEmpty(req.Spec) || x.Spec == req.Spec));

            if (matchedMaterial != null)
                matched++;
            else
                unmatched++;

            await AutoSyncToStockAsync(req);
        }

        var stockList = await _stockRepository.ToListAsync(x => x.IsDeleted == false);
        var totalQty = stockList.Sum(x => x.Quantity);
        return $"同步完成：共处理 {approvedList.Count} 条审批通过的采购申请，其中 {matched} 条匹配到原料、{unmatched} 条归入杂物。库存总数量：{totalQty}";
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

        var domain = App.GetConfig<string>("AppSettings:DomainUrl", true)?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(domain))
        {
            var request = App.HttpContext?.Request;
            if (request != null) domain = $"{request.Scheme}://{request.Host}";
        }
        _logger.LogInformation("{LogPath} - 下载域名: {Domain}", _logPath, domain);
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

/// <summary>
/// 库存查询输入（根据原料信息查询关联的采购申请）
/// </summary>
public class MaterialStockQueryInput
{
    public int? MaterialInfoId { get; set; }
    public string Name { get; set; }
    public string Spec { get; set; }
}