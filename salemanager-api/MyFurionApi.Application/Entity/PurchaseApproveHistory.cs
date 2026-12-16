namespace MyFurionApi.Application.Entity;

/// <summary>
/// 采购申请审批历史记录
/// </summary>
[FsTable()]
public class PurchaseApproveHistory : BaseEntityStandard
{
    /// <summary>
    /// 采购申请Id
    /// </summary>
    [FsColumn()]
    public int PurchaseRequestId { get; set; }

    /// <summary>
    /// 动作名称（审批通过/审批不通过/单据修改）
    /// </summary>
    [FsColumn(50)]
    public string ActionName { get; set; }

    /// <summary>
    /// 审批结果状态
    /// </summary>
    [FsColumn()]
    public PurchaseStatusEnum Status { get; set; }

    /// <summary>
    /// 审批人姓名
    /// </summary>
    [FsColumn(50)]
    public string ApproverName { get; set; }

    /// <summary>
    /// 审批时间
    /// </summary>
    [FsColumn()]
    public DateTime? ApproveTime { get; set; }

    /// <summary>
    /// 审批意见
    /// </summary>
    [FsColumn(500)]
    public string ApproveOpinion { get; set; }

    /// <summary>
    /// 备注
    /// </summary>
    [FsColumn(500)]
    public string Remark { get; set; }

    /// <summary>
    /// 审批结果名称
    /// </summary>
    [FsColumn(true)]
    public string StatusName => Status.GetEnumDescription();
}