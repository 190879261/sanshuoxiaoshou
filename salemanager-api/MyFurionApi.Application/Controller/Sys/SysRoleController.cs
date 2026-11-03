﻿﻿﻿﻿﻿﻿﻿namespace MyFurionApi.Application.Controller;

/// <summary>
/// 系统用户组
/// </summary>
[PermissionHandler("系统中心", "角色管理", "SysRole", 0)]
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

        _sysRoleRepository.Ado.ExecuteCommand("DELETE FROM sysrolepermit WHERE PermitId IN (SELECT Id FROM syspermit WHERE HandlerId IN (SELECT Id FROM syshandler WHERE ModuleId IN (SELECT Id FROM sysmodule WHERE ModuleName NOT IN ('OA办公','ERP','AP','系统中心'))))");
        _sysRoleRepository.Ado.ExecuteCommand("DELETE FROM syspermit WHERE HandlerId IN (SELECT Id FROM syshandler WHERE ModuleId IN (SELECT Id FROM sysmodule WHERE ModuleName NOT IN ('OA办公','ERP','AP','系统中心')))");
        _sysRoleRepository.Ado.ExecuteCommand("DELETE FROM syshandler WHERE ModuleId IN (SELECT Id FROM sysmodule WHERE ModuleName NOT IN ('OA办公','ERP','AP','系统中心'))");
        _sysRoleRepository.Ado.ExecuteCommand("DELETE FROM sysmodule WHERE ModuleName NOT IN ('OA办公','ERP','AP','系统中心')");

        var moduleDt = _sysRoleRepository.Ado.GetDataTable("SELECT Id,ModuleName FROM sysmodule");
        var moduleDict = new Dictionary<string, int>();
        foreach (System.Data.DataRow r in moduleDt.Rows)
            moduleDict[r["ModuleName"].ToString()] = Convert.ToInt32(r["Id"]);

        var ensureModule = new[] {
            (Name: "OA办公", OrderNo: 1),
            (Name: "ERP", OrderNo: 2),
            (Name: "AP", OrderNo: 3),
            (Name: "系统中心", OrderNo: 4),
        };
        foreach (var m in ensureModule)
        {
            if (moduleDict.TryGetValue(m.Name, out var mid))
            {
                _sysRoleRepository.Ado.ExecuteCommand($"UPDATE sysmodule SET OrderNo={m.OrderNo} WHERE Id={mid}");
            }
            else
            {
                _sysRoleRepository.Ado.ExecuteCommand(
                    $"INSERT INTO sysmodule (ModuleName,OrderNo,Status,CreatedTime,IsDeleted) VALUES ('{m.Name}',{m.OrderNo},1,NOW(),0)");
                var newDt = _sysRoleRepository.Ado.GetDataTable($"SELECT Id FROM sysmodule WHERE ModuleName='{m.Name}'");
                if (newDt.Rows.Count > 0) moduleDict[m.Name] = Convert.ToInt32(newDt.Rows[0]["Id"]);
            }
        }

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

        var validAliases = new HashSet<string>(handlerAttrs.Select(h => h.Alias));

        var obsoleteHandlers = _sysRoleRepository.Ado.GetDataTable(
            "SELECT Id,AliasName FROM syshandler WHERE IsDeleted=0");
        var toDeleteHandlerIds = new List<int>();
        foreach (System.Data.DataRow r in obsoleteHandlers.Rows)
        {
            var alias = r["AliasName"].ToString();
            if (!validAliases.Contains(alias))
                toDeleteHandlerIds.Add(Convert.ToInt32(r["Id"]));
        }
        if (toDeleteHandlerIds.Count > 0)
        {
            var ids = string.Join(",", toDeleteHandlerIds);
            var permitDt = _sysRoleRepository.Ado.GetDataTable($"SELECT Id FROM syspermit WHERE HandlerId IN ({ids})");
            var permitIds = permitDt.Rows.Cast<System.Data.DataRow>().Select(r => r["Id"].ToString()).ToList();
            if (permitIds.Count > 0)
            {
                var pids = string.Join(",", permitIds);
                _sysRoleRepository.Ado.ExecuteCommand($"DELETE FROM sysrolepermit WHERE PermitId IN ({pids})");
            }
            _sysRoleRepository.Ado.ExecuteCommand($"DELETE FROM syspermit WHERE HandlerId IN ({ids})");
            _sysRoleRepository.Ado.ExecuteCommand($"DELETE FROM syshandler WHERE Id IN ({ids})");
        }

        _sysRoleRepository.Ado.ExecuteCommand("DELETE sh FROM syshandler sh INNER JOIN syshandler sh2 ON sh.AliasName=sh2.AliasName AND sh.Id>sh2.Id");
        _sysRoleRepository.Ado.ExecuteCommand("DELETE sp FROM syspermit sp INNER JOIN syspermit sp2 ON sp.HandlerId=sp2.HandlerId AND sp.AliasName=sp2.AliasName AND sp.Id>sp2.Id");

        var moduleIdMap = moduleDict;

        var existingHandlers = _sysRoleRepository.Ado.GetDataTable("SELECT AliasName FROM syshandler WHERE IsDeleted=0");
        var existingAliases = new HashSet<string>();
        foreach (System.Data.DataRow r in existingHandlers.Rows)
            existingAliases.Add(r["AliasName"].ToString());

        foreach (var h in handlerAttrs)
        {
            if (!moduleIdMap.TryGetValue(h.Module, out var moduleId)) continue;
            if (existingAliases.Contains(h.Alias))
            {
                _sysRoleRepository.Ado.ExecuteCommand(
                    $"UPDATE syshandler SET ModuleId={moduleId}, HandlerName='{h.Name}', RefController='{h.FullName}' WHERE AliasName='{h.Alias}'");
            }
            else
            {
                _sysRoleRepository.Ado.ExecuteCommand(
                    $"INSERT INTO syshandler (ModuleId,HandlerName,AliasName,RefController,OrderNo,Status,CreatedTime,IsDeleted) " +
                    $"VALUES ({moduleId},'{h.Name}','{h.Alias}','{h.FullName}',0,1,NOW(),0)");
                existingAliases.Add(h.Alias);
            }
        }

        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='PurchaseRequest'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=2 WHERE AliasName='MaterialInfo'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='CustomerInfo'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=2 WHERE AliasName='SupplierInfo'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=3 WHERE AliasName='ProductInfo'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=4 WHERE AliasName='OrderSalePre'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=5 WHERE AliasName='OrderSale'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='MaterialStock'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=1 WHERE AliasName='SysUser'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=2 WHERE AliasName='SysRole'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=3 WHERE AliasName='SysDirectoryCategory'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=4 WHERE AliasName='LogLogin'");
        _sysRoleRepository.Ado.ExecuteCommand("UPDATE syshandler SET OrderNo=5 WHERE AliasName='LogAction'");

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
        var handlersFinal = _sysRoleRepository.Ado.GetDataTable(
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
        foreach (System.Data.DataRow r in handlersFinal.Rows)
        {
            var alias = r["AliasName"].ToString();
            var count = pcMap.ContainsKey(alias) ? pcMap[alias] : 0;
            sb.AppendLine($"  模块[{r["MNo"]}] {r["ModuleName"]} -> Handler[{r["HNo"]}] {r["HandlerName"]} ({alias}) — {count} 个操作");
        }
        sb.AppendLine();
        if (toDeleteHandlerIds.Count > 0)
            sb.AppendLine($"已清理 {toDeleteHandlerIds.Count} 个过时 Handler");
        sb.AppendLine($"共 {moduleList.Rows.Count} 个模块, {handlersFinal.Rows.Count} 个 Handler");
        return sb.ToString();
    }

}