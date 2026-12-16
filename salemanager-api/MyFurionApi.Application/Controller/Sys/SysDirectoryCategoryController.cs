﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿namespace MyFurionApi.Application.Controller;

/// <summary>
/// 字典分类管理
/// </summary>
[PermissionHandler("系统中心", "字典管理", "SysDirectoryCategory", 0)]
public class SysDirectoryCategoryController : BaseApiController
{
    private readonly ILogger<SysDirectoryCategoryController> _logger;
    private readonly SqlSugarRepository<SysDirectoryCategory> _treeRepository;
    private readonly string _logPath = "系统设置 - 字典管理";
    private readonly string _logHandler = "字典分类";

    public SysDirectoryCategoryController(ILogger<SysDirectoryCategoryController> logger, SqlSugarRepository<SysDirectoryCategory> treeRepository)
    {
        _logger = logger;
        _treeRepository = treeRepository;
    }

    /// <summary>
    /// 获取树列表
    /// </summary>
    /// <param name="search">搜索关键字</param>
    /// <returns></returns>
    [HttpGet, Route("get/tree")]
    [Permission("查看", "show")]
    public Task<List<SysDirectoryCategory>> GetList(string search)
    {
        //var tt = _categoryRepository.Context.EntityMaintenance.GetEntityInfo(typeof(SysDirectoryCategory)).DbTableName;
        if (search.IsNull())
        {
            //如果没有搜索条件、或者搜索条件不会破坏树的构造，则可以直接加where
            return _treeRepository.Entities
                                  .Includes(x => x.Parent) //同时把父级信息也查出来
                                  .OrderBy(x => x.FullOrderNo)
                                  .ToTreeAsync(x => x.Childs, x => x.ParentId, 0);
        }
        else
        {
            //如果搜索条件破坏树的构造，如果直接where的话，因为可能找不到PId的数据，导致树不完整
            //1.先根据搜索出所有符合筛选条件的数据
            //2.再将搜索的id数据传入ToTree构造器中,ToTree会自动自动构造出缺少的父级数据，形成最终完整的树数据
            //这种会查两次数据库，第一次筛选条件，第二次查询所有的数据
            var ids = _treeRepository.Entities
                                             .Where(x => x.Name.Contains(search) || x.Code.Contains(search))
                                             .Select(x => x.Id)
                                             .ToList()
                                             .Cast<object>()
                                             .ToArray();
            return _treeRepository.Entities
                                  .OrderBy(x => x.FullOrderNo)
                                  .ToTreeAsync(x => x.Childs, x => x.ParentId, 0, ids);
        }
    }

    /// <summary>
    /// 根据Code获取字典下面的项
    /// </summary>
    /// <param name="codes">多个英文逗号分割</param>
    /// <returns></returns>
    [HttpGet, Route("get/item/by/code")]
    public async Task<List<SysDirectoryItem>> GetItemListByCode(string codes)
    {
        var codeArr = codes.SplitWithComma();
        if (codeArr.Length < 1) return new List<SysDirectoryItem>();

        var categoryIdList = await _treeRepository.AsQueryable()
                                  .Where(x => codeArr.Contains(x.Code))
                                  .Select(x => x.Id)
                                  .ToListAsync();
        if (categoryIdList.Count < 1) return new List<SysDirectoryItem>();

        return await _treeRepository.Change<SysDirectoryItem>().AsQueryable()
                            .Where(x => categoryIdList.Contains(x.CategoryId) && x.Status)
                            .ToListAsync();
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("get/info")]
    [Permission("查看", "show")]
    public async Task<SysDirectoryCategory> GetInfo(int id)
    {
        var entity = await _treeRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null)
        {
            entity = new SysDirectoryCategory();
        }

        return entity;
    }

    /// <summary>
    /// 生成排序号
    /// </summary>
    /// <param name="pid"></param>
    /// <returns></returns>
    [HttpGet, Route("get/next/orderno")]
    public async Task<string> GetNextOrderNo(int pid)
    {
        return await BuildNextOrderNo(pid);
    }

    /// <summary>
    /// 生成指定父级下的下一个排序号
    /// </summary>
    /// <param name="pid">父级Id，0表示根级</param>
    /// <returns></returns>
    private async Task<string> BuildNextOrderNo(int pid)
    {
        int length = 3;
        var parentEntity = await _treeRepository.FirstOrDefaultAsync(p => p.Id == pid);
        var parentOrderNo = parentEntity?.OrderNo ?? "";
        var nowMaxEntity = await _treeRepository.FirstOrDefaultAsync(new TreeGenerateNextNoQuery() { ParentId = pid, OrderBy = "OrderNo DESC" });
        var lastOrderNo = "001";
        if (nowMaxEntity != null && nowMaxEntity.OrderNo != null && nowMaxEntity.OrderNo.Length > parentOrderNo.Length)
        {
            var nowOrderNo = nowMaxEntity.OrderNo.Substring(parentOrderNo.Length);
            var nowMaxOrderNo = (nowOrderNo.ObjToInt() + 1).ToString();
            lastOrderNo = nowMaxOrderNo.PadLeft(length, '0');
        }
        return parentOrderNo + lastOrderNo;
    }

    /// <summary>
    /// 检查编码是否存在
    /// </summary>
    /// <returns></returns>
    [HttpGet, Route("check/code")]
    public async Task<bool> CheckNameExists(int id, string code)
    {
        return await _treeRepository.Entities.WhereIF(id > 0, x => x.Id != id).AnyAsync(x => x.Code.Equals(code));
    }

    /// <summary>
    /// 添加
    /// </summary>
    /// <returns></returns>
    [HttpPost]
    [Permission("添加", "add")]
    [UnitOfWork]
    public async Task<string> Add(SysDirectoryCategory req)
    {
        req.Name = req.Name?.Trim();
        req.Code = req.Code?.Trim();
        if (req.Name.IsNull()) throw Oops.Bah("字典名称不能为空");
        if (req.Code.IsNull()) throw Oops.Bah("字典编码不能为空");
        if (req.Code.Length > 30) throw Oops.Bah("字典编码长度不能超过30个字符");
        if (await _treeRepository.Entities.AnyAsync(x => x.Code == req.Code)) throw Oops.Bah("字典编码已存在");
        if (req.ParentId > 0 && !await _treeRepository.Entities.AnyAsync(x => x.Id == req.ParentId)) throw Oops.Bah("父级字典不存在");
        var parentOrderNo = req.ParentId > 0 ? (await _treeRepository.FirstOrDefaultAsync(x => x.Id == req.ParentId))?.OrderNo ?? "" : "";
        if (req.OrderNo.IsNull() || req.OrderNo.Length != parentOrderNo.Length + 3)
        {
            req.OrderNo = await BuildNextOrderNo(req.ParentId);
        }
        else if (await _treeRepository.Entities.AnyAsync(x => x.ParentId == req.ParentId && x.OrderNo == req.OrderNo))
        {
            throw Oops.Bah("同父级下排序号已存在");
        }

        await _treeRepository.InsertReturnIdentityAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));

        //pgsql是函数
        await _treeRepository.Ado.ExecuteCommandAsync("SELECT fn_update_directory_category_layer()");
        //await _categoryRepository.Ado.ExecuteCommandAsync("SELECT fn_update_directory_category_layer(@tenant_id)", new { tenant_id = CurrentTenantId });

        return "添加成功";
    }

    /// <summary>
    /// 修改
    /// </summary>
    /// <returns></returns>
    [HttpPost]
    [Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Edit(SysDirectoryCategory req)
    {
        var entity = await _treeRepository.FirstOrDefaultAsync(x => x.Id == req.Id);
        if (entity == null) throw Oops.Bah("数据不存在");

        req.Name = req.Name?.Trim();
        if (req.Name.IsNull()) throw Oops.Bah("字典名称不能为空");

        if (req.ParentId == req.Id) throw Oops.Bah("父级字典不能是自身");
        if (req.ParentId > 0)
        {
            if (!await _treeRepository.Entities.AnyAsync(x => x.Id == req.ParentId)) throw Oops.Bah("父级字典不存在");
            var childList = await _treeRepository.AsQueryable().ToChildListAsync(x => x.ParentId, req.Id);
            if (childList.Any(x => x.Id == req.ParentId)) throw Oops.Bah("父级字典不能是自身的子级字典");
        }

        //字典编码被业务代码按编码取值，不允许修改
        req.Code = entity.Code;

        //父级发生变更时，按新父级重新生成排序号
        if (req.ParentId != entity.ParentId)
        {
            req.OrderNo = await BuildNextOrderNo(req.ParentId);
        }
        else
        {
            var parentOrderNo = req.ParentId > 0 ? (await _treeRepository.FirstOrDefaultAsync(x => x.Id == req.ParentId))?.OrderNo ?? "" : "";
            if (req.OrderNo.IsNull() || req.OrderNo.Length != parentOrderNo.Length + 3)
            {
                req.OrderNo = entity.OrderNo;
            }
            else if (await _treeRepository.Entities.AnyAsync(x => x.Id != req.Id && x.ParentId == req.ParentId && x.OrderNo == req.OrderNo))
            {
                throw Oops.Bah("同父级下排序号已存在");
            }
        }

        await _treeRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        await _treeRepository.Ado.ExecuteCommandAsync("SELECT fn_update_directory_category_layer()");
        //await _categoryRepository.Ado.ExecuteCommandAsync("SELECT fn_update_directory_category_layer(@tenant_id)", new { tenant_id = CurrentTenantId });

        return "修改成功";
    }

    /// <summary>
    /// 删除
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpDelete]
    [Permission("删除", "delete")]
    [UnitOfWork]
    public async Task<string> Delete(int id)
    {
        var allChilds = await _treeRepository.AsQueryable().ToChildListAsync(x => x.ParentId, id);
        if (allChilds.Count < 1) throw Oops.Bah("数据不存在");

        var categoryIdList = allChilds.Select(x => x.Id).ToList();

        //级联删除这些字典下的字典项，避免产生孤儿数据
        var itemIdList = await _treeRepository.Change<SysDirectoryItem>().AsQueryable()
                                    .Where(x => categoryIdList.Contains(x.CategoryId))
                                    .Select(x => x.Id)
                                    .ToListAsync();
        if (itemIdList.Count > 0)
        {
            await _treeRepository.Change<SysDirectoryItem>().DeleteWithSoftAuditAsync(itemIdList, new LogAction(_logPath, "字典信息", CommonHelper.GetClientType()));
        }

        await _treeRepository.DeleteAuditAsync(categoryIdList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "删除成功";
    }
}