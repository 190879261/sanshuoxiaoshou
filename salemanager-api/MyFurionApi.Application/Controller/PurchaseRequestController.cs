namespace MyFurionApi.Application.Controller;

/// <summary>
/// 采购申请
/// </summary>
[PermissionHandler("采购管理", "采购申请", "PurchaseRequest", 0)]
public class PurchaseRequestController : BaseApiController
{
    private readonly ILogger<PurchaseRequestController> _logger;
    private readonly ICommonFuncService _commonFuncService;
    private readonly SqlSugarRepository<PurchaseRequest> _purchaseRequestRepository;
    private readonly string _logPath = "采购管理 - 采购申请";
    private readonly string _logHandler = "采购申请";

    public PurchaseRequestController(ILogger<PurchaseRequestController> logger, ICommonFuncService commonFuncService,
        SqlSugarRepository<PurchaseRequest> purchaseRequestRepository)
    {
        _logger = logger;
        _commonFuncService = commonFuncService;
        _purchaseRequestRepository = purchaseRequestRepository;
    }

    /// <summary>
    /// 获取列表
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("get/pagelist")]
    [Permission("查看", "show")]
    public async Task<SqlSugarPagedList<PurchaseRequest>> GetPageList(PurchaseRequestPageInput req)
    {
        var data = await _purchaseRequestRepository.ToPageListAsync(req);
        return data;
    }

    /// <summary>
    /// 获取详情
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    [HttpGet, Route("get/info")]
    public async Task<PurchaseRequest> GetInfo(int id)
    {
        var entity = await _purchaseRequestRepository.FirstOrDefaultAsync(x => x.Id == id);
        if (entity == null) entity = new PurchaseRequest();
        return entity;
    }

    /// <summary>
    /// 添加
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("add")]
    [Permission("添加", "add")]
    [UnitOfWork]
    public async Task<string> Add(PurchaseRequest req)
    {
        // 生成申请编号：BUY+年月日+001自增（3位序号）
        var now = DateTime.Now;
        var dateStr = now.ToString("yyMMdd");
        req.Code = await _commonFuncService.GenerateNextCodeAsync(typeof(PurchaseRequest), "Code", 3, $"BUY{dateStr}", false, 3);
        
        // 设置申请人信息
        req.ApplicantId = CurrentUserId;
        req.ApplicantName = CurrentUserName;
        req.ApplyTime = DateTime.Now;
        req.Status = PurchaseStatusEnum.审批中;

        var id = await _purchaseRequestRepository.InsertReturnIdentityAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));

        return "添加成功";
    }

    /// <summary>
    /// 更新
    /// </summary>
    /// <returns></returns>
    [HttpPost, Route("edit"), Permission("修改", "edit")]
    [UnitOfWork]
    public async Task<string> Update(PurchaseRequest req)
    {
        await _purchaseRequestRepository.UpdateAuditAsync(req, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()), "Code");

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
        await _purchaseRequestRepository.DeleteWithSoftAuditAsync(idList, new LogAction(_logPath, _logHandler, CommonHelper.GetClientType()));
        return "删除成功";
    }

    /// <summary>
    /// 审批通过
    /// </summary>
    /// <param name="id"></param>
    /// <param name="opinion"></param>
    /// <returns></returns>
    [HttpPost, Route("approve/pass")]
    [Permission("审批通过", "approve-pass")]
    [UnitOfWork]
    public async Task<string> ApprovePass(int id, string opinion = "")
    {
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

        return "审批通过";
    }

    /// <summary>
    /// 审批不通过
    /// </summary>
    /// <param name="id"></param>
    /// <param name="opinion"></param>
    /// <returns></returns>
    [HttpPost, Route("approve/reject")]
    [Permission("审批不通过", "approve-reject")]
    [UnitOfWork]
    public async Task<string> ApproveReject(int id, string opinion = "")
    {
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
}
