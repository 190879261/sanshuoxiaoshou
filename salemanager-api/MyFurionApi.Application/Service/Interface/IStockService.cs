namespace MyFurionApi.Application;

/// <summary>
/// 原料库存服务（统一处理采购入库、销售出库、库存清理以及库存流水）
/// </summary>
public interface IStockService
{
    /// <summary>
    /// 确保库存流水表已创建（幂等）
    /// </summary>
    Task EnsureFlowTableAsync();

    /// <summary>
    /// 根据采购申请匹配原料（匹配失败返回 null，表示归入杂物）
    /// </summary>
    Task<MaterialInfo> MatchMaterialAsync(PurchaseRequest req);

    /// <summary>
    /// 同步采购申请入库数量到库存（按差值同步，可重复执行）
    /// </summary>
    /// <param name="req">采购申请</param>
    /// <returns>实际变动的数量，0 表示无变化</returns>
    Task<decimal> SyncPurchaseStockAsync(PurchaseRequest req);

    /// <summary>
    /// 采购申请作废（驳回、删除）时回滚已入库的数量
    /// </summary>
    /// <param name="req">采购申请</param>
    /// <returns>实际回滚的数量，0 表示无变化</returns>
    Task<decimal> RevertPurchaseStockAsync(PurchaseRequest req);

    /// <summary>
    /// 销售单按产品明细拆解原料，扣减对应库存（允许扣成负数）
    /// </summary>
    /// <param name="order">销售单</param>
    /// <returns>实际扣减的原料条数，0 表示无需扣减</returns>
    Task<int> DeductBySaleOrderAsync(OrderSale order);

    /// <summary>
    /// 销售单修改后重新计算库存（先冲销原出库记录，再按新明细扣减）
    /// </summary>
    /// <param name="order">销售单</param>
    Task<int> ResyncSaleOrderAsync(OrderSale order);

    /// <summary>
    /// 删除原料时清理库存：数量清零并删除库存记录
    /// </summary>
    /// <param name="materialIds">原料Id集合</param>
    Task ClearStockAsync(IEnumerable<int> materialIds);

    /// <summary>
    /// 获取指定原料当前库存数量
    /// </summary>
    Task<decimal> GetStockQuantityAsync(int materialInfoId);
}
