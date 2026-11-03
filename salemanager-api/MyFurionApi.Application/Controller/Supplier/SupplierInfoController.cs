﻿﻿﻿﻿﻿﻿﻿namespace MyFurionApi.Application.Controller;

/// <summary>
/// 供应商信息
/// </summary>
[PermissionHandler("ERP", "供应商信息", "SupplierInfo", 0)]
public class SupplierInfoController : BaseApiController
{
    private readonly ILogger<SupplierInfoController> _logger;
    private readonly ICommonFuncService _commonFuncService;
    private readonly SqlSugarRepository<SupplierInfo> _supplierInfoRepository;
    private readonly string _logPath = "供应商管理 - 供应商信息";
    private readonly string _logHandler = "供应商信息";

    public SupplierInfoController(ILogger<SupplierInfoController> logger, ICommonFuncService commonFuncService,
        SqlSugarRepository<SupplierInfo> supplierInfoRepository)
    {
        _logger = logger;
        _commonFuncService = commonFuncService;
        _supplierInfoRepository = supplierInfoRepository;
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<SupplierInfo>> GetPageList(SupplierInfoPageInput req)
    {
        var data = await _supplierInfoRepository.ToPageListAsync(req);
        return data;
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("get/info")]
    public async Task<SupplierInfo> GetInfo(int id)
    {
        var entity = await _supplierInfoRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) entity = new SupplierInfo();
        return entity;
    }

    /// <summary>
    /// 添加
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("add")]
    [Permission("添加", "add")]
    [UnitOfWork]
    public async Task<string> Add(SupplierInfo req)
    {
        req.Code = await _commonFuncService.GenerateNextCodeAsync(typeof(SupplierInfo), "Code", 3, "", false);
        var id = await _supplierInfoRepository.InsertReturnIdentityAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));

        if (req.IsDefault)
        {
            await _supplierInfoRepository.UpdateAuditAsync(x => new SupplierInfo()
            {
                IsDefault = false,
            }, x => x.Id != id, new LogAction()
            {
                Local = _logPath,
                ExtraHandler = _logHandler,
                ExtraInfo = $"取消其他供应商为默认",
                ClientType = CommonHelper.GetClientType(),
            });
        }

        return "添加成功";
    }


    /// <summary>
    /// 更新
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(SupplierInfo req)
    {
        await _supplierInfoRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()), "Code");

        if (req.IsDefault)
        {
            await _supplierInfoRepository.UpdateAuditAsync(x => new SupplierInfo()
            {
                IsDefault = false,
            }, x => x.Id != req.Id, new LogAction()
            {
                Local = _logPath,
                ExtraHandler = _logHandler,
                ExtraInfo = $"取消其他供应商为默认",
                ClientType = CommonHelper.GetClientType(),
            });
        }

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
        await _supplierInfoRepository.DeleteWithSoftAuditAsync(idList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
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
        var model = await _supplierInfoRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) throw Oops.Bah("数据不存在");
        var newStatus = !model.Status;
        var newStatusText = newStatus ? "已启用" : "已禁用";

        await _supplierInfoRepository.UpdateAuditAsync(x => new SupplierInfo()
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

    /// <summary>
    /// 修改是否默认
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("switch/default"), UnitOfWork]
    public async Task<string> ChangeDefault(int id)
    {
        var model = await _supplierInfoRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) throw Oops.Bah("数据不存在");
        var newStatus = !model.IsDefault;
        var newStatusText = newStatus ? "已设置位默认" : "已取消默认";

        await _supplierInfoRepository.UpdateAuditAsync(x => new SupplierInfo()
        {
            IsDefault = newStatus,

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

        await _supplierInfoRepository.UpdateAuditAsync(x => new SupplierInfo()
        {
            IsDefault = false,
        }, x => x.Id != id, new LogAction()
        {
            Local = _logPath,
            ExtraHandler = _logHandler,
            ExtraInfo = $"取消其他供应商为默认",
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