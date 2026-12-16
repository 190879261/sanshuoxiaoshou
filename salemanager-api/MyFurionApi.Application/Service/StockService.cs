namespace MyFurionApi.Application;

/// <summary>
/// 原料库存服务（统一处理采购入库、销售出库、库存清理以及库存流水）
/// </summary>
public class StockService : IStockService, ITransient
{
    private readonly SqlSugarRepository<MaterialStock> _stockRepository;
    private readonly SqlSugarRepository<MaterialStockFlow> _flowRepository;
    private readonly SqlSugarRepository<MaterialInfo> _materialInfoRepository;
    private readonly SqlSugarRepository<MaterialCategory> _categoryRepository;

    private static readonly SemaphoreSlim _mutex = new SemaphoreSlim(1, 1);
    private static bool _flowTableReady;

    public StockService(
        SqlSugarRepository<MaterialStock> stockRepository,
        SqlSugarRepository<MaterialStockFlow> flowRepository,
        SqlSugarRepository<MaterialInfo> materialInfoRepository,
        SqlSugarRepository<MaterialCategory> categoryRepository)
    {
        _stockRepository = stockRepository;
        _flowRepository = flowRepository;
        _materialInfoRepository = materialInfoRepository;
        _categoryRepository = categoryRepository;
    }

    private static int CurrentUserId => App.User?.FindFirst(ClaimConst.UserId)?.Value.ObjToInt() ?? 0;
    private static string CurrentUserName => App.User?.FindFirst(ClaimConst.UserName)?.Value ?? "";

    private static string MySqlEscape(string val)
    {
        if (string.IsNullOrEmpty(val)) return "";
        return val.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\"", "\\\"");
    }

    private static string Trim(string val) => (val ?? "").Trim();

    /// <summary>
    /// 确保库存流水表已创建（幂等）
    /// </summary>
    public Task EnsureFlowTableAsync()
    {
        if (_flowTableReady) return Task.CompletedTask;

        var createSql = @"
CREATE TABLE IF NOT EXISTS materialstockflow (
    Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    CreatedTime DATETIME NULL,
    UpdatedTime DATETIME NULL,
    IsDeleted TINYINT NOT NULL DEFAULT 0,
    CreatedUserId INT NULL,
    CreatedUserName NVARCHAR(50) NULL,
    UpdatedUserId INT NULL,
    UpdatedUserName NVARCHAR(50) NULL,
    MaterialInfoId INT NOT NULL DEFAULT 0,
    MaterialName NVARCHAR(200) NULL,
    MaterialCode NVARCHAR(50) NULL,
    MaterialSpec NVARCHAR(200) NULL,
    Unit NVARCHAR(50) NULL,
    Quantity DECIMAL(18,2) NOT NULL DEFAULT 0,
    BalanceQuantity DECIMAL(18,2) NOT NULL DEFAULT 0,
    FlowType INT NOT NULL DEFAULT 1,
    SourceType INT NOT NULL DEFAULT 1,
    SourceId INT NOT NULL DEFAULT 0,
    SourceCode NVARCHAR(50) NULL,
    Remark NVARCHAR(500) NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";

        _flowRepository.Ado.ExecuteCommand(createSql);
        _flowTableReady = true;
        return Task.CompletedTask;
    }

    /// <summary>
    /// 根据采购申请匹配原料，匹配不到返回 null（表示归入杂物）
    /// 匹配顺序：显式关联原料Id → 原料编号 → 名称+规格型号，不做模糊猜测，避免误配
    /// </summary>
    public async Task<MaterialInfo> MatchMaterialAsync(PurchaseRequest req)
    {
        if (req.MaterialInfoId.HasValue && req.MaterialInfoId.Value > 0)
        {
            var byId = await _materialInfoRepository.FirstOrDefaultAsync(x => x.Id == req.MaterialInfoId.Value && x.IsDeleted == false);
            if (byId != null) return byId;
        }

        var rawCode = Trim(req.RawCode);
        if (rawCode != "")
        {
            var byCode = await _materialInfoRepository.FirstOrDefaultAsync(x => x.IsDeleted == false && x.Code == rawCode);
            if (byCode != null) return byCode;

            // 指定了原料编号却查不到，直接归入杂物，避免错误匹配到同名原料
            return null;
        }

        var title = Trim(req.Title);
        var spec = Trim(req.Spec);
        if (title == "") return null;

        var candidates = await _materialInfoRepository.ToListAsync(x => x.IsDeleted == false && x.Name == title);
        if (candidates.Count == 0) return null;

        // 名称相同的情况下，必须规格型号也一致才算匹配
        var matched = candidates.Where(x => Trim(x.Spec) == spec).ToList();
        if (matched.Count == 1) return matched[0];

        // 同名同规格有多条时，用单位进一步区分
        var unit = Trim(req.Unit);
        if (unit != "" && matched.Count > 1)
        {
            var byUnit = matched.Where(x => Trim(x.Unit) == unit).ToList();
            if (byUnit.Count == 1) return byUnit[0];
        }

        return matched.Count == 1 ? matched[0] : null;
    }

    /// <summary>
    /// 同步采购申请入库数量到库存（按差值同步，可重复执行）
    /// </summary>
    public async Task<decimal> SyncPurchaseStockAsync(PurchaseRequest req)
    {
        if (req.Quantity <= 0) return 0;

        await EnsureFlowTableAsync();
        await _mutex.WaitAsync();
        try
        {
            var delta = req.Quantity - await GetAppliedPurchaseQtyAsync(req.Id);
            if (delta == 0) return 0;

            return await ApplyPurchaseDeltaAsync(req, delta, "采购申请修改后数量下调");
        }
        finally
        {
            _mutex.Release();
        }
    }

    /// <summary>
    /// 采购申请作废（驳回、删除）时回滚已入库的数量
    /// </summary>
    public async Task<decimal> RevertPurchaseStockAsync(PurchaseRequest req)
    {
        if (req == null) return 0;

        await EnsureFlowTableAsync();
        await _mutex.WaitAsync();
        try
        {
            var appliedQty = await GetAppliedPurchaseQtyAsync(req.Id);
            if (appliedQty <= 0) return 0;

            return await ApplyPurchaseDeltaAsync(req, -appliedQty, "采购申请作废，回滚已入库数量");
        }
        finally
        {
            _mutex.Release();
        }
    }

    /// <summary>
    /// 该采购申请已入库的净数量（入库为正、出库为负，支持重复同步而不重复累加）
    /// </summary>
    private async Task<decimal> GetAppliedPurchaseQtyAsync(int purchaseRequestId)
    {
        return await _flowRepository.Ado.SqlQuerySingleAsync<decimal?>(
            $"SELECT SUM(CASE WHEN FlowType={(int)StockFlowTypeEnum.入库} THEN Quantity ELSE -Quantity END) FROM materialstockflow WHERE IsDeleted=0 AND SourceType={(int)StockFlowSourceEnum.采购入库} AND SourceId={purchaseRequestId}") ?? 0;
    }

    /// <summary>
    /// 按差值调整采购入库对应的库存并写入流水（调用方需已持有互斥锁）
    /// </summary>
    private async Task<decimal> ApplyPurchaseDeltaAsync(PurchaseRequest req, decimal delta, string outboundRemark)
    {
        var matchedMaterial = await MatchMaterialAsync(req);

        if (matchedMaterial != null)
        {
            var stock = await _stockRepository.FirstOrDefaultAsync(x => x.MaterialInfoId == matchedMaterial.Id && x.IsDeleted == false);
            if (stock == null && delta > 0)
            {
                var allCategories = await _categoryRepository.ToListAsync(x => x.IsDeleted == false);
                var cat = allCategories.FirstOrDefault(c => c.Id == matchedMaterial.CategoryId);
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
                    0,'{MySqlEscape(req.Unit ?? matchedMaterial.Unit)}','{MySqlEscape(matchedMaterial.Brand)}',
                    {matchedMaterial.PurchasePrice.ToString("0.00")},
                    {(matchedMaterial.Status ? 1 : 0)},'{MySqlEscape(matchedMaterial.Remark)}'
                );";
                _stockRepository.Ado.ExecuteCommand(insertSql);
                stock = await _stockRepository.FirstOrDefaultAsync(x => x.MaterialInfoId == matchedMaterial.Id && x.IsDeleted == false);
            }

            if (stock == null) return 0;

            stock.Quantity += delta;
            stock.UpdatedTime = DateTime.Now;
            stock.UpdatedUserId = CurrentUserId;
            stock.UpdatedUserName = CurrentUserName;
            await _stockRepository.UpdateAsync(stock);

            await AddFlowAsync(new MaterialStockFlow
            {
                MaterialInfoId = matchedMaterial.Id,
                MaterialName = matchedMaterial.Name,
                MaterialCode = matchedMaterial.Code,
                MaterialSpec = matchedMaterial.Spec,
                Unit = req.Unit ?? matchedMaterial.Unit,
                Quantity = Math.Abs(delta),
                BalanceQuantity = stock.Quantity,
                FlowType = delta > 0 ? StockFlowTypeEnum.入库 : StockFlowTypeEnum.出库,
                SourceType = StockFlowSourceEnum.采购入库,
                SourceId = req.Id,
                SourceCode = req.Code,
                Remark = delta > 0 ? "采购申请审批通过入库" : outboundRemark,
            });

            return delta;
        }

        // 匹配不到原料，归入"杂物"分类库存
        var zawuCatId = await EnsureZawuCategoryAsync();
        var zawuCat = await _categoryRepository.FirstOrDefaultAsync(x => x.Id == zawuCatId);
        var title = Trim(req.Title);
        var spec = Trim(req.Spec);
        var zawuStock = await _stockRepository.FirstOrDefaultAsync(x =>
            x.MaterialInfoId == 0 && x.CategoryId == zawuCatId &&
            x.Name == title && x.Spec == spec && x.IsDeleted == false);

        if (zawuStock == null && delta > 0)
        {
            var now = DateTime.Now;
            var uid = CurrentUserId;
            var uname = MySqlEscape(CurrentUserName);
            var code = $"PO{now:yyyyMMddHHmmss}{new Random().Next(100, 999)}";
            var insertSql = $@"INSERT INTO materialstock (
                CreatedTime, IsDeleted, CreatedUserId, CreatedUserName,
                MaterialInfoId, Name, Code, Spec, CategoryId, CategoryName, FullId,
                Quantity, Unit, Brand, PurchasePrice, Status, Remark
            ) VALUES (
                '{now:yyyy-MM-dd HH:mm:ss}',0,{uid},'{uname}',
                0,'{MySqlEscape(title)}','{code}','{MySqlEscape(spec)}',
                {zawuCatId},'{MySqlEscape(zawuCat?.Name ?? "杂物")}','{MySqlEscape(zawuCat?.FullId ?? "")}',
                0,'{MySqlEscape(req.Unit ?? "个")}','',0,1,'采购申请自动生成'
            );";
            _stockRepository.Ado.ExecuteCommand(insertSql);
            zawuStock = await _stockRepository.FirstOrDefaultAsync(x =>
                x.MaterialInfoId == 0 && x.CategoryId == zawuCatId &&
                x.Name == title && x.Spec == spec && x.IsDeleted == false);
        }

        if (zawuStock == null) return 0;

        zawuStock.Quantity += delta;
        zawuStock.UpdatedTime = DateTime.Now;
        zawuStock.UpdatedUserId = CurrentUserId;
        zawuStock.UpdatedUserName = CurrentUserName;
        await _stockRepository.UpdateAsync(zawuStock);

        await AddFlowAsync(new MaterialStockFlow
        {
            MaterialInfoId = 0,
            MaterialName = title,
            MaterialCode = zawuStock.Code,
            MaterialSpec = spec,
            Unit = req.Unit ?? "个",
            Quantity = Math.Abs(delta),
            BalanceQuantity = zawuStock.Quantity,
            FlowType = delta > 0 ? StockFlowTypeEnum.入库 : StockFlowTypeEnum.出库,
            SourceType = StockFlowSourceEnum.采购入库,
            SourceId = req.Id,
            SourceCode = req.Code,
            Remark = delta > 0 ? "未匹配到原料，归入杂物分类" : outboundRemark,
        });

        return delta;
    }

    /// <summary>
    /// 按销售单当前明细同步库存：计算「应扣减 - 已扣减」的差值，多退少补
    /// 新增、修改、删除、预售转销售统一走这里，可重复执行而不重复记账
    /// </summary>
    public async Task<int> ResyncSaleOrderAsync(OrderSale order)
    {
        if (order == null) return 0;

        await EnsureFlowTableAsync();
        await _mutex.WaitAsync();
        try
        {
            var demandMap = BuildSaleDemandMap(order);

            // 该销售单当前已经扣减掉的净数量（销售出库为正，销售单冲销为负）
            var appliedMap = new Dictionary<int, decimal>();
            var flows = await _flowRepository.ToListAsync(x => x.SourceId == order.Id && x.IsDeleted == false
                && (x.SourceType == StockFlowSourceEnum.销售出库 || x.SourceType == StockFlowSourceEnum.销售单冲销));
            foreach (var flow in flows)
            {
                var sign = flow.SourceType == StockFlowSourceEnum.销售出库 ? 1 : -1;
                appliedMap[flow.MaterialInfoId] = appliedMap.GetValueOrDefault(flow.MaterialInfoId) + sign * flow.Quantity;
            }

            var materialIds = new HashSet<int>(demandMap.Keys);
            foreach (var key in appliedMap.Keys) materialIds.Add(key);

            var changed = 0;
            foreach (var materialId in materialIds)
            {
                var desired = demandMap.GetValueOrDefault(materialId);
                var applied = appliedMap.GetValueOrDefault(materialId);
                var delta = desired - applied;
                if (delta == 0) continue;

                var stock = await _stockRepository.FirstOrDefaultAsync(x => x.MaterialInfoId == materialId && x.IsDeleted == false);
                if (stock == null) continue;

                stock.Quantity -= delta;
                stock.UpdatedTime = DateTime.Now;
                stock.UpdatedUserId = CurrentUserId;
                stock.UpdatedUserName = CurrentUserName;
                await _stockRepository.UpdateAsync(stock);

                await AddFlowAsync(new MaterialStockFlow
                {
                    MaterialInfoId = materialId,
                    MaterialName = stock.Name,
                    MaterialCode = stock.Code,
                    MaterialSpec = stock.Spec,
                    Unit = stock.Unit,
                    Quantity = Math.Abs(delta),
                    BalanceQuantity = stock.Quantity,
                    FlowType = delta > 0 ? StockFlowTypeEnum.出库 : StockFlowTypeEnum.入库,
                    SourceType = delta > 0 ? StockFlowSourceEnum.销售出库 : StockFlowSourceEnum.销售单冲销,
                    SourceId = order.Id,
                    SourceCode = order.Code,
                    Remark = delta > 0 ? $"销售出库，客户：{order.CustomerName}" : "销售单数量下调或删除，冲销原出库记录",
                });

                changed++;
            }

            return changed;
        }
        finally
        {
            _mutex.Release();
        }
    }

    /// <summary>
    /// 销售单按产品明细拆解原料，扣减对应库存（允许扣成负数）
    /// </summary>
    public async Task<int> DeductBySaleOrderAsync(OrderSale order)
    {
        if (order == null) return 0;

        return await ResyncSaleOrderAsync(order);
    }

    /// <summary>
    /// 汇总销售单中各原料的需求数量（同一原料出现在多个产品时累加）
    /// </summary>
    private static Dictionary<int, decimal> BuildSaleDemandMap(OrderSale order)
    {
        var demandMap = new Dictionary<int, decimal>();
        if (order.ItemList == null) return demandMap;

        foreach (var product in order.ItemList)
        {
            if (product?.ItemList == null) continue;

            foreach (var item in product.ItemList)
            {
                if (item == null || item.Id <= 0 || item.Amount <= 0) continue;

                // 原料行上的数量即为该原料的总用量，直接累加
                demandMap[item.Id] = demandMap.GetValueOrDefault(item.Id) + item.Amount;
            }
        }

        return demandMap;
    }

    /// <summary>
    /// 删除原料时清理库存：数量清零并删除库存记录
    /// </summary>
    public async Task ClearStockAsync(IEnumerable<int> materialIds)
    {
        if (materialIds == null) return;
        var idList = materialIds.Where(x => x > 0).Distinct().ToList();
        if (idList.Count == 0) return;

        await EnsureFlowTableAsync();
        await _mutex.WaitAsync();
        try
        {
            var stocks = await _stockRepository.ToListAsync(x => idList.Contains(x.MaterialInfoId) && x.IsDeleted == false);
            foreach (var stock in stocks)
            {
                if (stock.Quantity != 0)
                {
                    await AddFlowAsync(new MaterialStockFlow
                    {
                        MaterialInfoId = stock.MaterialInfoId,
                        MaterialName = stock.Name,
                        MaterialCode = stock.Code,
                        MaterialSpec = stock.Spec,
                        Unit = stock.Unit,
                        Quantity = Math.Abs(stock.Quantity),
                        BalanceQuantity = 0,
                        FlowType = stock.Quantity > 0 ? StockFlowTypeEnum.出库 : StockFlowTypeEnum.入库,
                        SourceType = StockFlowSourceEnum.库存清理,
                        SourceId = stock.Id,
                        SourceCode = stock.Code,
                        Remark = "原料删除，库存清零",
                    });
                }

                await _stockRepository.UpdateAsync(x => new MaterialStock
                {
                    Quantity = 0,
                    UpdatedTime = DateTime.Now,
                    UpdatedUserId = CurrentUserId,
                    UpdatedUserName = CurrentUserName,
                }, x => x.Id == stock.Id);

                await _stockRepository.DeleteWithSoftAsync(stock.Id);
            }
        }
        finally
        {
            _mutex.Release();
        }
    }

    /// <summary>
    /// 获取指定原料当前库存数量
    /// </summary>
    public async Task<decimal> GetStockQuantityAsync(int materialInfoId)
    {
        var stocks = await _stockRepository.ToListAsync(x => x.MaterialInfoId == materialInfoId && x.IsDeleted == false);
        return stocks.Sum(x => x.Quantity);
    }

    /// <summary>
    /// 写入库存流水
    /// </summary>
    private async Task AddFlowAsync(MaterialStockFlow flow)
    {
        flow.CreatedTime = DateTime.Now;
        flow.CreatedUserId = CurrentUserId;
        flow.CreatedUserName = CurrentUserName;
        await _flowRepository.InsertAsync(flow);
    }

    /// <summary>
    /// 确保"杂物"分类存在于原料分类表中（匹配不到原料的采购归入此类）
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
}
