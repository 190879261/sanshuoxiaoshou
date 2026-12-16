﻿﻿﻿﻿﻿﻿﻿﻿﻿﻿namespace MyFurionApi.Application.Controller;

/// <summary>
/// 字典项管理
/// </summary>
// 已改用 SysDirectoryCategory 作为字典管理的权限入口，此控制器内部的接口权限由 SysDirectoryCategory 控制
public class SysDirectoryItemController : BaseApiController
{
    private readonly ILogger<SysDirectoryItemController> _logger;
    private readonly SqlSugarRepository<SysDirectoryItem> _sysDirectoryItemRepository;
    private readonly SqlSugarRepository<SysDirectoryCategory> _sysDirectoryCategoryRepository;
    private readonly string _logPath = "系统设置 - 字典管理";
    private readonly string _logHandler = "字典信息";

    public SysDirectoryItemController(ILogger<SysDirectoryItemController> logger,
        SqlSugarRepository<SysDirectoryItem> sysDirectoryItemRepository,
        SqlSugarRepository<SysDirectoryCategory> sysDirectoryCategoryRepository)
    {
        _logger = logger;
        _sysDirectoryItemRepository = sysDirectoryItemRepository;
        _sysDirectoryCategoryRepository = sysDirectoryCategoryRepository;
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<SysDirectoryItemFullInfo>> GetPageList(SysDirectoryItemPageInput req)
    {
        var data = await _sysDirectoryItemRepository.Change<SysDirectoryItemFullInfo>().ToPageListAsync(req);
        return data;
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("get/info")]
    public async Task<SysDirectoryItemFullInfo> GetInfo(int id)
    {
        var entity = await _sysDirectoryItemRepository.Change<SysDirectoryItemFullInfo>().FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) entity = new SysDirectoryItemFullInfo();
        return entity;
    }

    /// <summary>
    /// 添加
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("add")]
    [Permission("添加", "add")]
    [UnitOfWork]
    public async Task<string> Add(SysDirectoryItem req)
    {
        await ValidateItem(req, 0);
        await _sysDirectoryItemRepository.InsertReturnIdentityAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "添加成功";
    }


    /// <summary>
    /// 更新
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(SysDirectoryItem req)
    {
        var entity = await _sysDirectoryItemRepository.FirstOrDefaultAsync(x => x.Id == req.Id);
        if (entity == null) throw Oops.Bah("数据不存在");
        await ValidateItem(req, req.Id);
        await _sysDirectoryItemRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));

        return "修改成功";
    }

    /// <summary>
    /// 校验字典项数据
    /// </summary>
    /// <param name="req">字典项</param>
    /// <param name="excludeId">校验键值唯一时排除的Id，新增传0</param>
    /// <returns></returns>
    private async Task ValidateItem(SysDirectoryItem req, int excludeId)
    {
        req.Name = req.Name?.Trim();
        req.Value = req.Value?.Trim();
        if (req.Name.IsNull()) throw Oops.Bah("字典项名称不能为空");
        if (req.Value.IsNull()) throw Oops.Bah("字典项键值不能为空");
        if (req.Value.Length > 20) throw Oops.Bah("字典项键值长度不能超过20个字符");
        if (req.CategoryId < 1) throw Oops.Bah("请选择所属字典");
        if (!await _sysDirectoryCategoryRepository.Entities.AnyAsync(x => x.Id == req.CategoryId)) throw Oops.Bah("所属字典不存在");
        if (await _sysDirectoryItemRepository.Entities
                    .WhereIF(excludeId > 0, x => x.Id != excludeId)
                    .AnyAsync(x => x.CategoryId == req.CategoryId && x.Value == req.Value))
        {
            throw Oops.Bah("该字典下键值已存在");
        }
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
        if (idList.Count < 1) throw Oops.Bah("请选择要删除的数据");
        var existsIdList = await _sysDirectoryItemRepository.Entities
                                     .Where(x => idList.Contains(x.Id))
                                     .Select(x => x.Id)
                                     .ToListAsync();
        if (existsIdList.Count < 1) throw Oops.Bah("数据不存在");
        await _sysDirectoryItemRepository.DeleteWithSoftAuditAsync(existsIdList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "删除成功";
    }

    /// <summary>
    /// 修改状态
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("switch/status"), Permission("修改", "edit")]
    public async Task<string> ChangeStatus(int id)
    {
        var model = await _sysDirectoryItemRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) throw Oops.Bah("数据不存在");
        var newStatus = !model.Status;
        var newStatusText = newStatus ? "已启用" : "已禁用";

        await _sysDirectoryItemRepository.UpdateAuditAsync(x => new SysDirectoryItem()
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
}