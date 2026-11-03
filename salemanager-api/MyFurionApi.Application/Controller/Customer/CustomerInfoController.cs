﻿﻿﻿﻿﻿﻿﻿namespace MyFurionApi.Application.Controller;

/// <summary>
/// 客户信息
/// </summary>
[PermissionHandler("ERP", "客户信息", "CustomerInfo", 0)]
public class CustomerInfoController : BaseApiController
{
    private readonly ILogger<CustomerInfoController> _logger;
    private readonly ISysDirectoryService _sysDirectoryService;
    private readonly ICommonFuncService _commonFuncService;
    private readonly SqlSugarRepository<CustomerInfo> _customerInfoRepository;
    private readonly string _logPath = "客户管理 - 客户信息";
    private readonly string _logHandler = "客户信息";

    public CustomerInfoController(ILogger<CustomerInfoController> logger, ISysDirectoryService sysDirectoryService, ICommonFuncService commonFuncService,
        SqlSugarRepository<CustomerInfo> customerInfoRepository)
    {
        _logger = logger;
        _sysDirectoryService = sysDirectoryService;
        _commonFuncService = commonFuncService;
        _customerInfoRepository = customerInfoRepository;
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<CustomerInfo>> GetPageList(CustomerInfoPageInput req)
    {
        UnifyContext.Fill(new
        {
            Enums = await BuildEnums()
        });
        var data = await _customerInfoRepository.ToPageListAsync(req);
        return data;
    }

    /// <summary>
    /// 构建枚举列表
    /// </summary>
    /// <returns></returns>
    async Task<List<dynamic>> BuildEnums()
    {
        var enums = new List<dynamic>
        {
            //new { Name = "BusType", Options = new List<dynamic>
            //            {
            //                new { Label = "送货", Value = "送货" },
            //                new { Label = "拉货", Value = "拉货" },
            //                new { Label = "内倒", Value = "内倒" },
            //                new { Label = "其他", Value = "其他" },
            //            }
            //},
            //new { Name = "ApplyFlag", Options = typeof(OrderBookApplyFlagEnum).GetEnumOptions() },
        };
        var dny = await _sysDirectoryService.BuildEnumList("customer_level", "customer_job");
        return [enums, .. dny];
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("get/info")]
    public async Task<CustomerInfo> GetInfo(int id)
    {
        UnifyContext.Fill(new
        {
            Enums = await BuildEnums()
        });

        var entity = await _customerInfoRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) entity = new CustomerInfo();
        return entity;
    }

    /// <summary>
    /// 添加
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("add")]
    [Permission("添加", "add")]
    [UnitOfWork]
    public async Task<string> Add(CustomerInfo req)
    {
        req.Code = await _commonFuncService.GenerateNextCodeAsync(typeof(CustomerInfo), "Code", 3, "", false);
        var id = await _customerInfoRepository.InsertReturnIdentityAuditAsync(req, new LogAction()
        {
            Local = _logPath,
            ExtraHandler = _logHandler,
            ClientType = CommonHelper.GetClientType(),
        });
        return "添加成功";
    }


    /// <summary>
    /// 更新
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(CustomerInfo req)
    {
        await _customerInfoRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()), "Code");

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
        await _customerInfoRepository.DeleteWithSoftAuditAsync(idList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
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
        var model = await _customerInfoRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (model == null) throw Oops.Bah("数据不存在");
        var newStatus = !model.Status;
        var newStatusText = newStatus ? "已启用" : "已禁用";

        await _customerInfoRepository.UpdateAuditAsync(x => new CustomerInfo()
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