namespace MyFurionApi.Application.Controller;

/// <summary>
/// 原料库存
/// </summary>
[PermissionHandler("AP", "原料库存", "MaterialStock", 0)]
public class MaterialStockController : BaseApiController
{
    private readonly SqlSugarRepository<MaterialStock> _stockRepository;
    private readonly SqlSugarRepository<MaterialInfo> _materialInfoRepository;
    private readonly SqlSugarRepository<MaterialCategory> _categoryRepository;
    private readonly SqlSugarRepository<MaterialStockFlow> _flowRepository;
    private readonly SqlSugarRepository<OrderSale> _orderSaleRepository;

    public MaterialStockController(
        SqlSugarRepository<MaterialStock> stockRepository,
        SqlSugarRepository<MaterialInfo> materialInfoRepository,
        SqlSugarRepository<MaterialCategory> categoryRepository,
        SqlSugarRepository<MaterialStockFlow> flowRepository,
        SqlSugarRepository<OrderSale> orderSaleRepository)
    {
        _stockRepository = stockRepository;
        _materialInfoRepository = materialInfoRepository;
        _categoryRepository = categoryRepository;
        _flowRepository = flowRepository;
        _orderSaleRepository = orderSaleRepository;
    }

    /// <summary>
    /// 确保库存流水表已创建（幂等）
    /// </summary>
    private static bool _flowTableReady;
    private void EnsureFlowTable()
    {
        if (_flowTableReady) return;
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
    }

    /// <summary>
    /// 确保 materialstock 表有所有必要列（幂等，多次执行安全）
    /// </summary>
    private void EnsureTableMigration()
    {
        var columns = _stockRepository.Ado.GetDataTable("SHOW COLUMNS FROM materialstock");
        var colNames = new HashSet<string>(columns.Rows.Cast<System.Data.DataRow>().Select(r => r["Field"].ToString()), StringComparer.OrdinalIgnoreCase);

        if (!colNames.Contains("Brand"))
        {
            _stockRepository.Ado.ExecuteCommand(
                "ALTER TABLE materialstock ADD COLUMN Brand NVARCHAR(50) NULL AFTER Unit");
        }
    }

    /// <summary>
    /// 从原料管理增量同步库存数据（新增/修改/软删除对齐）
    /// </summary>
    private async Task SyncFromMaterialInfoAsync()
    {
        var allMaterials = await _materialInfoRepository.ToListAsync(x => x.IsDeleted == false);
        var allCategories = await _categoryRepository.ToListAsync(x => x.IsDeleted == false);
        var categoryMap = allCategories.ToDictionary(c => c.Id, c => new { c.FullId, c.Name });

        var stockData = await _stockRepository.ToListAsync();
        var stockMap = stockData.GroupBy(s => s.MaterialInfoId).ToDictionary(g => g.Key, g => g.First());

        var now = DateTime.Now;
        var uid = CurrentUserId;
        var uname = CurrentUserName;

        var updateSql = new List<string>();
        var insertSql = new List<string>();

        foreach (var m in allMaterials)
        {
            categoryMap.TryGetValue(m.CategoryId, out var cat);
            var fullId = cat?.FullId ?? "";
            var catName = cat?.Name ?? m.CategoryName ?? "";

            if (stockMap.TryGetValue(m.Id, out var stock))
            {
                if (stock.IsDeleted)
                {
                    updateSql.Add($@"UPDATE materialstock SET
                        IsDeleted=0, UpdatedTime='{now:yyyy-MM-dd HH:mm:ss}', UpdatedUserId={uid}, UpdatedUserName='{MySqlEscape(uname)}',
                        Name='{MySqlEscape(m.Name)}', Code='{MySqlEscape(m.Code)}', Spec='{MySqlEscape(m.Spec)}',
                        CategoryId={m.CategoryId}, CategoryName='{MySqlEscape(catName)}', FullId='{MySqlEscape(fullId)}',
                        Unit='{MySqlEscape(m.Unit)}', Brand='{MySqlEscape(m.Brand)}',
                        PurchasePrice={m.PurchasePrice.ToString("0.00")}, Status={(m.Status ? 1 : 0)}
                        WHERE Id={stock.Id};");
                }
                else if (
                    stock.Name != m.Name || stock.Code != m.Code || stock.Spec != m.Spec ||
                    stock.CategoryId != m.CategoryId || stock.CategoryName != catName || stock.FullId != fullId ||
                    stock.Unit != m.Unit || stock.Brand != m.Brand ||
                    stock.PurchasePrice != m.PurchasePrice || stock.Status != m.Status)
                {
                    updateSql.Add($@"UPDATE materialstock SET
                        UpdatedTime='{now:yyyy-MM-dd HH:mm:ss}', UpdatedUserId={uid}, UpdatedUserName='{MySqlEscape(uname)}',
                        Name='{MySqlEscape(m.Name)}', Code='{MySqlEscape(m.Code)}', Spec='{MySqlEscape(m.Spec)}',
                        CategoryId={m.CategoryId}, CategoryName='{MySqlEscape(catName)}', FullId='{MySqlEscape(fullId)}',
                        Unit='{MySqlEscape(m.Unit)}', Brand='{MySqlEscape(m.Brand)}',
                        PurchasePrice={m.PurchasePrice.ToString("0.00")}, Status={(m.Status ? 1 : 0)}
                        WHERE Id={stock.Id};");
                }
            }
            else
            {
                insertSql.Add($@"INSERT INTO materialstock (
                    CreatedTime,IsDeleted,CreatedUserId,CreatedUserName,MaterialInfoId,Name,Code,Spec,
                    CategoryId,CategoryName,FullId,Quantity,Unit,Brand,PurchasePrice,Status,Remark
                ) VALUES (
                    '{now:yyyy-MM-dd HH:mm:ss}',0,{uid},'{MySqlEscape(uname)}',{m.Id},
                    '{MySqlEscape(m.Name)}','{MySqlEscape(m.Code)}','{MySqlEscape(m.Spec)}',
                    {m.CategoryId},'{MySqlEscape(catName)}','{MySqlEscape(fullId)}',
                    0,'{MySqlEscape(m.Unit)}','{MySqlEscape(m.Brand)}',{m.PurchasePrice.ToString("0.00")},
                    {(m.Status ? 1 : 0)},'{MySqlEscape(m.Remark)}'
                );");
            }
        }

        var materialIds = allMaterials.Select(m => m.Id).ToHashSet();
        var deletedStocks = stockData.Where(s => s.MaterialInfoId > 0 && !materialIds.Contains(s.MaterialInfoId) && !s.IsDeleted);
        foreach (var ds in deletedStocks)
        {
            updateSql.Add($@"UPDATE materialstock SET
                IsDeleted=1, UpdatedTime='{now:yyyy-MM-dd HH:mm:ss}',
                UpdatedUserId={uid}, UpdatedUserName='{MySqlEscape(uname)}'
                WHERE Id={ds.Id};");
        }

        if (updateSql.Count > 0)
            _stockRepository.Ado.ExecuteCommand(string.Join("\n", updateSql));
        if (insertSql.Count > 0)
            _stockRepository.Ado.ExecuteCommand(string.Join("\n", insertSql));
    }

    private static string MySqlEscape(string val)
    {
        if (string.IsNullOrEmpty(val)) return "";
        return val.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\"", "\\\"");
    }

    /// <summary>
    /// 建表 + 从原料管理同步库存数据（一次性初始化接口）
    /// </summary>
    [HttpGet, Route("init/create-table-and-sync")]
    [Permission("初始化", "init")]
    public async Task<string> InitCreateTableAndSync()
    {
        var createSql = @"
CREATE TABLE IF NOT EXISTS materialstock (
    Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
    CreatedTime DATETIME NULL,
    UpdatedTime DATETIME NULL,
    IsDeleted TINYINT NOT NULL DEFAULT 0,
    CreatedUserId INT NULL,
    CreatedUserName NVARCHAR(50) NULL,
    UpdatedUserId INT NULL,
    UpdatedUserName NVARCHAR(50) NULL,
    MaterialInfoId INT NOT NULL,
    Name NVARCHAR(200) NULL,
    Code NVARCHAR(50) NULL,
    Spec NVARCHAR(200) NULL,
    CategoryId INT NOT NULL DEFAULT 0,
    CategoryName NVARCHAR(100) NULL,
    FullId NVARCHAR(500) NULL,
    Quantity DECIMAL(18,2) NOT NULL DEFAULT 0,
    Unit NVARCHAR(50) NULL,
    Brand NVARCHAR(50) NULL,
    PurchasePrice DECIMAL(18,2) NOT NULL DEFAULT 0,
    Status TINYINT NOT NULL DEFAULT 1,
    Remark NVARCHAR(500) NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";

        try
        {
            _stockRepository.Ado.ExecuteCommand(createSql);
            EnsureTableMigration();
        }
        catch (Exception ex)
        {
            return $"建表失败: {ex.Message}";
        }

        await SyncFromMaterialInfoAsync();
        var total = _stockRepository.Ado.GetInt("SELECT COUNT(*) FROM materialstock WHERE IsDeleted=0");
        return $"初始化完成：库存表共 {total} 条数据";
    }

    /// <summary>
    /// 获取列表（自动同步原料管理最新数据）
    /// </summary>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<MaterialStock>> GetPageList(MaterialStockPageInput req)
    {
        EnsureTableMigration();
        await SyncFromMaterialInfoAsync();
        return await _stockRepository.ToPageListAsync(req);
    }

    /// <summary>
    /// 获取详情（自动同步原料管理最新数据）
    /// </summary>
    [HttpGet, Route("get/info")]
    [Permission("详情", "info")]
    public async Task<MaterialStock> GetInfo(int id)
    {
        EnsureTableMigration();
        await SyncFromMaterialInfoAsync();
        var entity = await _stockRepository.FirstOrDefaultAsync(x => x.Id == id);
        return entity ?? new MaterialStock();
    }

    /// <summary>
    /// 查询该库存关联的销售单（依据库存流水的销售出库记录）
    /// </summary>
    /// <param name="id">库存Id</param>
    [HttpGet, Route("get/listbysale")]
    [Permission("详情", "info")]
    public async Task<List<OrderSale>> GetListBySale(int id)
    {
        EnsureFlowTable();
        var stock = await _stockRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (stock == null) return [];

        // 杂物库存没有关联原料，无法反查销售单
        if (stock.MaterialInfoId <= 0) return [];

        var saleOrderIds = _flowRepository.Ado.SqlQuery<int>(
            $"SELECT DISTINCT SourceId FROM materialstockflow WHERE IsDeleted=0 AND SourceType={(int)StockFlowSourceEnum.销售出库} AND MaterialInfoId={stock.MaterialInfoId} AND SourceId>0");

        if (saleOrderIds.Count == 0) return [];

        var list = await _orderSaleRepository.ToListAsync(x => saleOrderIds.Contains(x.Id));
        return list.OrderByDescending(x => x.OrderDate).Take(50).ToList();
    }

    /// <summary>
    /// 查询该库存的变动流水（入库/出库记录）
    /// </summary>
    /// <param name="id">库存Id</param>
    [HttpGet, Route("get/flow-list")]
    [Permission("详情", "info")]
    public async Task<List<MaterialStockFlow>> GetFlowList(int id)
    {
        EnsureFlowTable();
        var stock = await _stockRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (stock == null) return [];

        var list = await _flowRepository.ToListAsync(x => x.MaterialInfoId == stock.MaterialInfoId && x.IsDeleted == false);
        return list.OrderByDescending(x => x.CreatedTime).Take(200).ToList();
    }
}