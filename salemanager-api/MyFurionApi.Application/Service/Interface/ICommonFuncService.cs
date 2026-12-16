
namespace MyFurionApi.Application;
public interface ICommonFuncService
{
    /// <summary>
    /// 生成今日下一个编号,按照每天递增
    /// </summary>
    /// <param name="entityType">实体对象，内部会查找对应的表名</param>
    /// <param name="columnName">数据中Code部分列名</param>
    /// <param name="codeLength">编号部分长度，比如001、002这种就传入3，0001、0002就传入4</param>
    /// <param name="extWhere">额外的sql where条件： and OrderType = 1 </param>
    /// <param name="isToDay">是否是今天的</param>
    /// <returns>001、002、003</returns>
    Task<string> GenerateNextCodeAsync(Type entityType, string columnName, int codeLength, string extWhere, bool isToDay = true);
}