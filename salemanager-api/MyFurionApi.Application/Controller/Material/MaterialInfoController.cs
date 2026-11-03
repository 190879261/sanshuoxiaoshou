﻿﻿﻿﻿﻿﻿﻿namespace MyFurionApi.Application.Controller;

/// <summary>
/// 原料信息
/// </summary>
[PermissionHandler("OA办公", "原料管理", "MaterialInfo", 0)]
public class MaterialInfoController : BaseApiController
{
    private readonly ILogger<MaterialInfoController> _logger;
    private readonly ICommonFuncService _commonFuncService;
    private readonly SqlSugarRepository<MaterialInfo> _materialInfoRepository;
    private readonly string _logPath = "原料管理 - 原料信息";
    private readonly string _logHandler = "原料信息";

    public MaterialInfoController(ILogger<MaterialInfoController> logger, ICommonFuncService commonFuncService,
        SqlSugarRepository<MaterialInfo> materialInfoRepository)
    {
        _logger = logger;
        _commonFuncService = commonFuncService;
        _materialInfoRepository = materialInfoRepository;
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<MaterialInfo>> GetPageList(MaterialInfoPageInput req)
    {
        var data = await _materialInfoRepository.ToPageListAsync(req);
        return data;
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("get/info")]
    public async Task<MaterialInfo> GetInfo(int id)
    {
        var entity = await _materialInfoRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) entity = new MaterialInfo();
        return entity;
    }

    /// <summary>
    /// 添加
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("add")]
    [Permission("添加", "add")]
    [UnitOfWork]
    public async Task<string> Add(MaterialInfo req)
    {
        req.Code = await _commonFuncService.GenerateNextCodeAsync(typeof(MaterialInfo), "Code", 3, "", false);
        var id = await _materialInfoRepository.InsertReturnIdentityAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "添加成功";
    }


    /// <summary>
    /// 更新
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(MaterialInfo req)
    {
        await _materialInfoRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()), "Code");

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
        await _materialInfoRepository.DeleteWithSoftAuditAsync(idList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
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
        var model = await _materialInfoRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) throw Oops.Bah("数据不存在");
        var newStatus = !model.Status;
        var newStatusText = newStatus ? "已启用" : "已禁用";

        await _materialInfoRepository.UpdateAuditAsync(x => new MaterialInfo()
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

    #region 分类权限


    [Permission("分类-添加", "tree-add")]
    public void AAA() { }

    [Permission("分类-编辑", "tree-edit")]
    public void BBB() { }

    [Permission("分类-删除", "tree-delete")]
    public void BCC() { }

    #endregion
}