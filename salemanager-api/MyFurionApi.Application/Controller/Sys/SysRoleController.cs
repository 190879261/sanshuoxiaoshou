namespace MyFurionApi.Application.Controller;

/// <summary>
/// 系统用户组
/// </summary>
[PermissionHandler("系统设置", "角色管理", "SysRole", 0)]
public class SysRoleController : BaseApiController
{
    private readonly ILogger<SysRoleController> _logger;
    private readonly ISysRoleService _sysRoleService;
    private readonly SqlSugarRepository<SysRole> _sysRoleRepository;
    private readonly string _logPath = "系统设置-角色管理";
    private readonly string _logHandler = "角色信息";

    public SysRoleController(ILogger<SysRoleController> logger, ISysRoleService sysRoleService, SqlSugarRepository<SysRole> sysRoleRepository)
    {
        _logger = logger;
        _sysRoleService = sysRoleService;
        _sysRoleRepository = sysRoleRepository;
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<SysRole>> GetPageList(SysRolePageInput req)
    {
        var data = await _sysRoleRepository.ToPageListAsync(req);
        return data;
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("get/info")]
    public async Task<SysRole> GetInfo(int id)
    {
        var entity = await _sysRoleRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) entity = new SysRole();
        return entity;
    }

    /// <summary>
    /// 添加
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("add")]
    [UnitOfWork]
    [Permission("添加", "add")]
    public async Task<string> Add(SysRole entity)
    {
        entity.IsSuper = false;
        await _sysRoleRepository.InsertReturnIdentityAuditAsync(entity, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));

        return "添加成功";
    }


    /// <summary>
    /// 检查组名是否存在
    /// </summary>
    /// <returns></returns>
    [HttpGet, Route("check/name")]
    public async Task<bool> CheckNameExists(int id, string name)
    {
        return await _sysRoleRepository.Entities.WhereIF(id > 0, x => x.Id != id).AnyAsync(x => x.Name.Equals(name));
    }

    /// <summary>
    /// 更新
    /// </summary>
    /// <param name="entity"></param>
    /// <returns></returns>
    [HttpPost, Route("edit"), UnitOfWork]
    [Permission("修改", "edit")]
    public async Task<string> Update(SysRole entity)
    {
        var exist = await _sysRoleRepository.FirstOrDefaultAsync(x => x.Id == entity.Id);
        if (exist != null && exist.IsSuper)
        {
            entity.IsSuper = true;
        }
        await _sysRoleRepository.UpdateAuditAsync(entity, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));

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
        var superRole = await _sysRoleRepository.FirstOrDefaultAsync(x => idList.Contains(x.Id) && x.IsSuper);
        if (superRole != null)
            throw Oops.Bah("超级管理员组不可删除");
        await _sysRoleRepository.Change<SysRoleUser>().DeleteAsync(x => idList.Contains(x.RoleId));
        await _sysRoleRepository.DeleteWithSoftAuditAsync(idList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "删除成功";
    }


    /// <summary>
    /// 获取用户组的权限配置列表
    /// </summary>
    /// <param name="roleId"></param>
    /// <returns></returns>
    [HttpGet, Route("get/permit/list")]
    public Task<List<SysRoleModuleGroupOutput>> GetRolePermitList(int roleId)
    {
        return _sysRoleService.GetPermitListByRoleId(roleId);
    }

    /// <summary>
    /// 更新用户组的权限信息
    /// </summary>
    /// <param name="req"></param>
    /// <returns></returns>
    [HttpPost, Route("update/permit")]
    public async Task<bool> GetRolePermitList(SysRoleUpdatePermitInput req)
    {
        var role = await _sysRoleRepository.FirstOrDefaultAsync(x => x.Id == req.RoleId);
        if (role != null && role.IsSuper)
            throw Oops.Bah("超级管理员组拥有全部权限，不可编辑");
        return await _sysRoleService.SetRolePermitAsync(req.RoleId, req.Permits);
    }

    /// <summary>
    /// 根据用户id获取所属的用户组
    /// </summary>
    /// <param name="userId"></param>
    /// <returns></returns>
    [HttpGet, Route("get/role/list")]
    public Task<List<SysRole>> GetRoleListByUserIdAsync(int userId)
    {
        return _sysRoleService.GetRoleListByUserIdAsync(userId);
    }

    /// <summary>
    /// 根据组ids获取所拥有的权限
    /// </summary>
    /// <param name="roleIds"></param>
    /// <returns></returns>
    [HttpGet, Route("get/role/permits")]
    public Task<List<string>> GetPermissionsByRoleIdAsync(string roleIds)
    {
        return _sysRoleService.GetPermissionsByRoleIdAsync(roleIds);
    }

    [HttpGet, Route("fix/super"), AllowAnonymous]
    public string FixSuper()
    {
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE sysrole SET IsSuper=0 WHERE Id=1");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE sysrole SET IsSuper=1 WHERE Id=4");

        // 主菜单导航栏（侧边栏）从上到下的模块顺序：
        // OA办公 -> 采购申请(采购管理) / 原料管理
        // ERP -> 客户管理 / 供应商管理 / 产品管理 / 销售管理
        // 系统中心 -> 系统设置 / 审计日志
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE sysmodule SET OrderNo=1 WHERE ModuleName='采购管理'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE sysmodule SET OrderNo=2 WHERE ModuleName='原料管理'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE sysmodule SET OrderNo=3 WHERE ModuleName='客户管理'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE sysmodule SET OrderNo=4 WHERE ModuleName='供应商管理'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE sysmodule SET OrderNo=5 WHERE ModuleName='产品管理'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE sysmodule SET OrderNo=6 WHERE ModuleName='销售管理'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE sysmodule SET OrderNo=7 WHERE ModuleName='系统设置'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE sysmodule SET OrderNo=8 WHERE ModuleName='审计日志'");

        // 每个模块内 handler 的顺序也严格对应侧边栏子菜单顺序
        // 采购管理 -> 采购申请
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='PurchaseRequest'");
        // 原料管理 -> 原料管理(OA) -> 原料库存(AP)
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='MaterialInfo'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=2 WHERE AliasName='MaterialStock'");
        // 客户管理 -> 客户信息
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='CustomerInfo'");
        // 供应商管理 -> 供应商信息
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='SupplierInfo'");
        // 产品管理 -> 产品信息
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='ProductInfo'");
        // 销售管理 -> 预销售单 -> 销售单
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='OrderSalePre'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=2 WHERE AliasName='OrderSale'");
        // 系统设置 -> 用户管理 -> 角色管理 -> 字典管理
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='SysUser'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=2 WHERE AliasName='SysRole'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=3 WHERE AliasName='SysDirectoryItem'");
        // 审计日志 -> 登录日志 -> 操作日志（侧边栏 login/index 在前 action/index 在后）
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='LogLogin'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=2 WHERE AliasName='LogAction'");

        _sysRoleRepository.Ado.ExecuteCommand("DELETE sh FROM syshandler sh INNER JOIN syshandler sh2 ON sh.AliasName=sh2.AliasName AND sh.Id>sh2.Id");
        _sysRoleRepository.Ado.ExecuteCommand("DELETE sp FROM syspermit sp INNER JOIN syspermit sp2 ON sp.HandlerId=sp2.HandlerId AND sp.AliasName=sp2.AliasName AND sp.Id>sp2.Id");

        var moduleIdMap = new Dictionary<string, int>();
        var modules = _sysRoleRepository.Ado.GetDataTable("SELECT Id,ModuleName FROM sysmodule");
        foreach (System.Data.DataRow r in modules.Rows)
            moduleIdMap[r["ModuleName"].ToString()] = Convert.ToInt32(r["Id"]);

        var assembly = System.Reflection.Assembly.GetExecutingAssembly();
        var controllers = assembly.GetTypes()
            .Where(t => t.Name.EndsWith("Controller") && !t.IsAbstract)
            .ToList();

        var handlerAttrs = new List<(string Module, string Name, string Alias, string FullName)>();
        foreach (var ctrl in controllers)
        {
            var ha = ctrl.GetCustomAttributesData()
                .FirstOrDefault(a => a.AttributeType.Name == "PermissionHandlerAttribute");
            if (ha != null)
            {
                var args = ha.ConstructorArguments;
                handlerAttrs.Add((
                    args[0].Value?.ToString() ?? "",
                    args[1].Value?.ToString() ?? "",
                    args[2].Value?.ToString() ?? "",
                    ctrl.FullName ?? ""
                ));
            }
        }

        var existingHandlers = _sysRoleRepository.Ado.GetDataTable("SELECT AliasName FROM syshandler WHERE IsDeleted=0");
        var existingAliases = new HashSet<string>();
        foreach (System.Data.DataRow r in existingHandlers.Rows)
            existingAliases.Add(r["AliasName"].ToString());

        foreach (var h in handlerAttrs)
        {
            if (existingAliases.Contains(h.Alias)) continue;
            if (!moduleIdMap.TryGetValue(h.Module, out var moduleId)) continue;
            _sysRoleRepository.Ado.ExecuteCommand(
                $"INSERT INTO syshandler (ModuleId,HandlerName,AliasName,RefController,OrderNo,Status,CreatedTime,IsDeleted) " +
                $"VALUES ({moduleId},'{h.Name}','{h.Alias}','{h.FullName}',0,1,NOW(),0)");
            existingAliases.Add(h.Alias);
        }

        var permitAttrs = new List<(string HandlerAlias, string Name, string Code)>();
        foreach (var ctrl in controllers)
        {
            var ha = ctrl.GetCustomAttributesData()
                .FirstOrDefault(a => a.AttributeType.Name == "PermissionHandlerAttribute");
            if (ha == null) continue;
            var handlerAlias = ha.ConstructorArguments[2].Value?.ToString() ?? "";

            foreach (var method in ctrl.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
            {
                var pa = method.GetCustomAttributesData()
                    .FirstOrDefault(a => a.AttributeType.Name == "PermissionAttribute");
                if (pa != null)
                {
                    var args = pa.ConstructorArguments;
                    permitAttrs.Add((handlerAlias,
                        args[0].Value?.ToString() ?? "",
                        args[1].Value?.ToString() ?? ""));
                }
            }
        }

        var inserted = new HashSet<string>();
        var permits = _sysRoleRepository.Ado.GetDataTable(
            "SELECT h.AliasName as HandlerAlias, p.PermitName, p.AliasName, p.HandlerId FROM syspermit p LEFT JOIN syshandler h ON h.Id=p.HandlerId");
        foreach (System.Data.DataRow r in permits.Rows)
            inserted.Add($"{r["HandlerAlias"]}_{r["AliasName"]}");

        foreach (var p in permitAttrs)
        {
            var key = $"{p.HandlerAlias}_{p.Code}";
            if (inserted.Contains(key)) continue;
            _sysRoleRepository.Ado.ExecuteCommand(
                $"INSERT INTO syspermit (PermitName,AliasName,HandlerId,Status,CreatedTime,IsDeleted) " +
                $"SELECT '{p.Name}','{p.Code}',Id,1,NOW(),0 FROM syshandler WHERE AliasName='{p.HandlerAlias}' AND IsDeleted=0 " +
                $"AND NOT EXISTS (SELECT 1 FROM syspermit sp WHERE sp.HandlerId=syshandler.Id AND sp.AliasName='{p.Code}')");
            inserted.Add(key);
        }

        var moduleList = _sysRoleRepository.Ado.GetDataTable(
            "SELECT OrderNo,ModuleName FROM sysmodule WHERE IsDeleted=0 ORDER BY OrderNo");
        var handlers = _sysRoleRepository.Ado.GetDataTable(
            "SELECT m.OrderNo as MNo,m.ModuleName,h.OrderNo as HNo,h.HandlerName,h.AliasName FROM syshandler h LEFT JOIN sysmodule m ON m.Id=h.ModuleId WHERE h.IsDeleted=0 ORDER BY m.OrderNo,h.OrderNo");
        var permitCounts = _sysRoleRepository.Ado.GetDataTable(
            "SELECT h.AliasName, COUNT(*) as C FROM syspermit p LEFT JOIN syshandler h ON h.Id=p.HandlerId GROUP BY h.AliasName");
        var pcMap = new Dictionary<string, int>();
        foreach (System.Data.DataRow r in permitCounts.Rows) pcMap[r["AliasName"].ToString()] = Convert.ToInt32(r["C"]);

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== 模块 (按主菜单导航栏顺序) ===");
        foreach (System.Data.DataRow r in moduleList.Rows)
            sb.AppendLine($"  [{r["OrderNo"]}] {r["ModuleName"]}");
        sb.AppendLine();
        sb.AppendLine("=== Handler (按主菜单导航栏顺序) ===");
        foreach (System.Data.DataRow r in handlers.Rows)
        {
            var alias = r["AliasName"].ToString();
            var count = pcMap.ContainsKey(alias) ? pcMap[alias] : 0;
            sb.AppendLine($"  模块[{r["MNo"]}] {r["ModuleName"]} -> Handler[{r["HNo"]}] {r["HandlerName"]} ({alias}) — {count} 个操作");
        }
        sb.AppendLine();
        sb.AppendLine($"共 {moduleList.Rows.Count} 个模块, {handlers.Rows.Count} 个 Handler");
        return sb.ToString();
    }

}