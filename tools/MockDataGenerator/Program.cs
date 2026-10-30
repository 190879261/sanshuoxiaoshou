// ============================================================
//  虚拟数据生成器 - 三硕销售平台
//  反射扫描 MyFurionApi.Application 中的 FsTable 实体，
//  依据 SqlSugar 特性（主键自增/长度/Json/可空）自动生成业务数据。
//  系统表（sysuser/sysmodule/syshandler/syspermit/log*）保持真实数据不覆盖。
// ============================================================
using System.Reflection;
using System.Text;
using MyFurionApi.Application.Entity;
using MyFurionApi.Core;
using SqlSugar;

internal static class Program
{
    private static readonly Random Rnd = new(20261027);
    private static ISqlSugarClient _db = null!;
    private static Dictionary<string, List<object>> _pools = new();
    private static readonly Dictionary<Type, PropertyInfo> _pkCache = new();

    // 反射调用泛型 Insertable<T>(T insertObj)（row 在编译期是 object）
    private static readonly MethodInfo InsertableGeneric = typeof(SqlSugarClient)
        .GetMethods(BindingFlags.Public | BindingFlags.Instance)
        .First(m => m.Name == "Insertable" && m.IsGenericMethodDefinition
                    && m.GetGenericArguments().Length == 1 && m.GetParameters().Length == 1
                    && m.GetParameters()[0].ParameterType == m.GetGenericArguments()[0]);

    // 插入顺序与行数（先分类，再主数据，再单据，再权限关联）
    private static readonly (string Type, int Count)[] Plan =
    {
        ("CustomerCategory", 6), ("ProductCategory", 6), ("MaterialCategory", 6),
        ("SupplierCategory", 6), ("SysDirectoryCategory", 5),
        ("SupplierInfo", 8), ("CustomerInfo", 25), ("ProductInfo", 20),
        ("MaterialInfo", 15), ("SysDirectoryItem", 10),
        ("OrderSale", 30), ("Contract", 12), ("ContractItem", 40),
        ("SysRole", 3), ("SysRoleUser", 2), ("SysRolePermit", 12), ("Tree", 8),
    };

    // 列名 -> 数据池（外键取值来源）
    private static readonly Dictionary<string, string> ColumnPool = new()
    {
        ["CustomerId"]          = "CustomerInfo",
        ["SupplierId"]          = "SupplierInfo",
        ["ContractId"]          = "Contract",
        ["OrderId"]             = "OrderSale",
        ["RoleId"]              = "SysRole",
        ["UserId"]              = "SysUser",
        ["PermitId"]            = "SysPermit",
        ["CustomerCategoryId"]  = "CustomerCategory",
        ["ProductCategoryId"]   = "ProductCategory",
        ["MaterialCategoryId"]  = "MaterialCategory",
        ["SupplierCategoryId"]  = "SupplierCategory",
        ["DirectoryCategoryId"] = "SysDirectoryCategory",
        ["DirectoryItemId"]     = "SysDirectoryItem",
    };

    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        var conn = "Data Source=localhost;Database=sale;User ID=root;Password=Mysql@8;pooling=true;port=3306;"
                 + "sslmode=none;AllowPublicKeyRetrieval=True;Allow User Variables=true;CharSet=utf8mb4;";
        _db = new SqlSugarClient(new ConnectionConfig
        {
            ConnectionString = conn,
            DbType = DbType.MySql,
            IsAutoCloseConnection = true,
        });

        // 真实数据池：现有用户与权限（供 SysRoleUser / SysRolePermit / 创建人字段引用）
        _pools["SysUser"]   = _db.Queryable<SysUser>().ToList().Cast<object>().ToList();
        _pools["SysPermit"] = _db.Queryable<SysPermit>().ToList().Cast<object>().ToList();

        var asm  = typeof(OrderSale).Assembly;
        var all  = asm.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && !t.IsNested && !t.IsGenericType)
            .Where(t => t.GetCustomAttribute<FsTableAttribute>() is { IsIgnore: false })
            .ToDictionary(t => t.Name, t => t);

        foreach (var (typeName, count) in Plan)
        {
            if (!all.TryGetValue(typeName, out var type))
            {
                Console.WriteLine($"[跳过] 实体不存在: {typeName}");
                continue;
            }
            InsertTable(type, count);
        }

        Console.WriteLine("== 虚拟数据生成完成 ==");
    }

    private static void InsertTable(Type type, int count)
    {
        var props  = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                         .Where(p => p.CanWrite).ToArray();
        var pkProp = props.FirstOrDefault(p =>
        {
            var a = p.GetCustomAttribute<FsColumnAttribute>();
            return (a != null && a.IsPK) || (p.Name == "Id" && p.PropertyType == typeof(int));
        });
        _pkCache[type] = pkProp;

        var selfPool = new List<object>();
        _pools[type.Name] = selfPool;

        var done = 0;
        for (var i = 0; i < count; i++)
        {
            var row = Activator.CreateInstance(type)!;
            foreach (var prop in props)
            {
                if (prop == pkProp) continue;
                var attr = prop.GetCustomAttribute<FsColumnAttribute>();
                if (attr is { IsIgnore: true } || attr is { IsJson: true }) continue;  // json 列保持实体默认值
                prop.SetValue(row, MakeValue(type, prop, attr, i, selfPool));
            }
            PostFix(type, row, i);

            var insertable = InsertableGeneric.MakeGenericMethod(type).Invoke(_db, new[] { row });
            var retMi = insertable.GetType().GetMethod("ExecuteReturnIdentity", Type.EmptyTypes)
                     ?? insertable.GetType().GetMethod("ExecuteCommand", Type.EmptyTypes);
            var id = Convert.ToInt32(retMi!.Invoke(insertable, null));
            if (pkProp != null && id != 0) pkProp.SetValue(row, Convert.ChangeType(id, pkProp.PropertyType));
            selfPool.Add(row);
            done++;
        }
        Console.WriteLine($"[OK] {type.Name,-24} x {done}");
    }

    // ---------------- 值生成 ----------------

    private static object MakeValue(Type entityType, PropertyInfo prop, FsColumnAttribute attr, int i, List<object> selfPool)
    {
        var name     = prop.Name;
        var realType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
        var nullable = Nullable.GetUnderlyingType(prop.PropertyType) != null;

        // 外键列
        if (realType == typeof(int) && name.Length > 2 && name.EndsWith("Id"))
        {
            if (name == "ParentId")
                return selfPool.Count > 0 && Rnd.NextDouble() < 0.7 ? PkValue(selfPool) : (object)0;

            if (ColumnPool.TryGetValue(name, out var poolName) &&
                _pools.TryGetValue(poolName, out var pool) && pool.Count > 0)
                return PkValue(pool);

            return nullable ? null! : (object)0;
        }

        // 冗余字段（CustomerName / SupplierName / CustomerContactPhone ... 与外键行保持一致）
        if (realType == typeof(string))
        {
            var fromPool = TryFromPool(name);
            if (fromPool != null) return Truncate(fromPool, attr);
        }

        if (realType == typeof(string))  return Truncate(GenString(entityType.Name, name, i), attr);
        if (realType == typeof(int))     return Rnd.Next(1, 9999);
        if (realType == typeof(long))    return (long)Rnd.Next(1, 999999);
        if (realType == typeof(short))   return (short)Rnd.Next(1, 999);
        if (realType == typeof(byte))    return (byte)Rnd.Next(0, 255);
        if (realType == typeof(decimal)) return Math.Round((decimal)(Rnd.NextDouble() * 89999 + 100), 2);
        if (realType == typeof(double))  return Math.Round(Rnd.NextDouble() * 89999 + 100, 2);
        if (realType == typeof(float))   return (float)Math.Round(Rnd.NextDouble() * 8999 + 10, 2);
        if (realType == typeof(bool))
        {
            if (name == "IsDeleted") return false;
            if (name == "Status")    return Rnd.NextDouble() < 0.85;
            return Rnd.NextDouble() < 0.5;
        }
        if (realType == typeof(DateTime))
            return DateTime.Now.AddDays(-Rnd.Next(0, 540)).AddMinutes(-Rnd.Next(0, 600));
        if (realType == typeof(Guid)) return Guid.NewGuid();
        if (realType.IsEnum)
        {
            var vs = Enum.GetValues(realType);
            return vs.GetValue(Rnd.Next(vs.Length))!;
        }
        return nullable ? null! : Activator.CreateInstance(realType)!;
    }

    private static object PkValue(List<object> pool)
    {
        var row = Pick(pool);
        var t   = row.GetType();
        if (!_pkCache.TryGetValue(t, out var pk))
        {
            pk = t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                  .FirstOrDefault(p =>
                  {
                      var a = p.GetCustomAttribute<FsColumnAttribute>();
                      return (a != null && a.IsPK) || (p.Name == "Id" && p.PropertyType == typeof(int));
                  });
            _pkCache[t] = pk;
        }
        return pk!.GetValue(row)!;
    }

    private static string TryFromPool(string name)
    {
        foreach (var prefix in new[] { "Customer", "Supplier", "Product", "Material", "Contract", "Order" })
        {
            if (!name.StartsWith(prefix) || name.Length <= prefix.Length) continue;
            var poolKey = prefix + "Info";
            if (!_pools.TryGetValue(poolKey, out var pool) || pool.Count == 0) continue;
            var row     = Pick(pool);
            var sub     = name.Substring(prefix.Length);   // Name / ContactName / ContactPhone / Address ...
            var rowProp = row.GetType().GetProperty(sub);
            if (rowProp != null && rowProp.GetValue(row) is string s && !string.IsNullOrWhiteSpace(s))
                return s;
            if (sub == "Name") return GenName(poolKey, 0);
            break;
        }
        return null;
    }

    // ---------------- 特定实体的修正 ----------------

    private static void PostFix(Type type, object row, int i)
    {
        if (type == typeof(OrderSale))
        {
            // 金额勾稽：订单金额 = 合计 - 优惠；税额 = 合计 * 税率；含税 = 订单金额 + 税额
            var total    = Math.Round((decimal)(Rnd.NextDouble() * 89900 + 1000), 2);
            var balance  = Math.Round(total * (decimal)Rnd.NextDouble() * 0.2m, 2);
            var order    = Math.Round(total - balance, 2);
            var taxRate  = new[] { 1, 3, 6, 9, 13 }[Rnd.Next(5)];
            var taxValue = Math.Round(total * taxRate / 100m, 2);
            row.GetType().GetProperty("TotalPrice")!.SetValue(row, total);
            row.GetType().GetProperty("Balance")!.SetValue(row, balance);
            row.GetType().GetProperty("OrderPrice")!.SetValue(row, order);
            row.GetType().GetProperty("TaxRate")!.SetValue(row, taxRate);
            row.GetType().GetProperty("TaxValue")!.SetValue(row, taxValue);
            row.GetType().GetProperty("IncludedTaxValue")!.SetValue(row, order + taxValue);
        }

        if (type.Name == "SysRole")
        {
            // 第一个角色为超管组，其余普通角色
            row.GetType().GetProperty("IsSuper")?.SetValue(row, i == 0);
        }
    }

    // ---------------- 字符串词库 ----------------

    private static readonly string[] Cities   = { "郑州", "洛阳", "开封", "新乡", "南阳", "许昌", "武汉", "长沙", "合肥", "济南" };
    private static readonly string[] CorpIn   = { "鑫", "恒", "天", "联", "泰", "瑞", "宏", "盛", "华", "凯", "锐", "博" };
    private static readonly string[] CorpMid  = { "电子", "机械", "建材", "贸易", "科技", "物流", "食品", "化工" };
    private static readonly string[] CorpTail = { "有限公司", "股份有限公司", "实业有限公司" };
    private static readonly string[] ProdA    = { "多功能", "智能", "全自动", "高精度", "便携式", "一体式" };
    private static readonly string[] ProdB    = { "灌装", "包装", "检测", "输送", "称重", "切割", "焊接", "贴标", "分拣", "数控" };
    private static readonly string[] ProdC    = { "机", "仪", "设备", "系统", "工作站" };
    private static readonly string[] Mater    = { "304不锈钢板 2mm", "6061铝合金型材", "T2紫铜棒", "PVC颗粒", "环氧树脂", "碳钢圆钢", "镀锌方管", "ABS工程塑料", "尼龙棒", "石英玻璃片", "亚克力板", "橡胶密封条" };
    private static readonly string[] Cates    = { "电子电器", "五金工具", "建材装饰", "包装材料", "仪器仪表", "化工原料", "办公设备", "劳保安防", "日用百货", "食品原料" };
    private static readonly string[] Direc    = { "客户等级", "付款方式", "发票类型", "订单状态", "供货类型", "销售区域", "币种", "结算方式" };
    private static readonly string[] Roles    = { "销售部", "仓储部", "财务部", "客服部", "采购部", "管理层" };
    private static readonly string[] Specs    = { "标准型", "升级型", "定制款", "工业级", "旗舰款" };
    private static readonly string[] Units    = { "个", "台", "件", "箱", "米", "公斤", "套" };
    private static readonly string[] Roads    = { "农业路", "经三路", "花园路", "东风路", "科学大道", "建设路", "文化路" };
    private static readonly string[] Family   = { "张", "王", "李", "赵", "刘", "陈", "杨", "黄", "周", "吴", "徐", "孙", "马", "朱", "胡", "郭", "何", "高", "林", "郑" };
    private static readonly string[] Given    = { "伟", "芳", "娜", "敏", "静", "磊", "军", "洋", "艳", "杰", "娟", "涛", "明", "超", "霞", "平", "刚", "华" };
    private static readonly string[] Remarks  =
    {
        "客户要求月底前交货，注意备货。", "已确认样品，等待排产。", "运输走德邦，到货后电话通知。",
        "老客户，享受 95 折优惠。", "发票开增值税专用发票。", "本单包含安装调试服务。",
        "急单，请优先安排生产。", "按合同约定分期付款。", "外包装需加固，防潮处理。", "后续追加订单可能性较大。",
    };

    private static T Pick<T>(List<T> list) => list[Rnd.Next(list.Count)];
    private static string Pick1(string[] arr) => arr[Rnd.Next(arr.Length)];

    private static string GenName(string entity, int i)
    {
        switch (entity)
        {
            case "CustomerInfo":
            case "SupplierInfo":
                return $"{Pick1(Cities)}{Pick1(CorpIn)}{Pick1(CorpMid)}{Pick1(CorpTail)}";
            case "ProductInfo":
                return $"{Pick1(ProdA)}{Pick1(ProdB)}{Pick1(ProdC)}";
            case "MaterialInfo":
                return $"{Pick1(Mater)}";
            case "CustomerCategory":
            case "ProductCategory":
            case "MaterialCategory":
            case "SupplierCategory":
            case "SysDirectoryCategory":
                return $"{Pick1(Cates)}{(i > 0 ? Rnd.Next(2, 5) + "级" : "")}";
            case "SysDirectoryItem":
                return $"{Pick1(Direc)}{Rnd.Next(1, 9)}";
            case "SysRole":
                return $"{Pick1(Roles)}";
            case "Tree":
                return $"{Pick1(Cities)}{Pick1(new[] { "区域中心", "分公司", "办事处", "仓储中心" })}";
            case "Contract":
                return $"{Pick1(new[] { "年度框架采购", "设备购销", "产品供应", "技术服务" })}合同-{i + 1:D3}";
            case "ContractItem":
                return $"{Pick1(ProdA)}{Pick1(ProdB)}{Pick1(ProdC)}";
            default:
                return $"{Pick1(Cates)}-{i:D3}";
        }
    }

    private static string GenString(string entity, string name, int i)
    {
        if (name.EndsWith("UserName") || name.EndsWith("Man") || (name.Contains("Contact") && name.Contains("Name")))
            return Person();
        if (name.Contains("Phone") || name.Contains("Mobile") || name.Contains("Tel")) return Phone();
        if (name.Contains("Email")) return $"user{Rnd.Next(100, 999)}@example.com";
        if (name.Contains("Address")) return Address();
        if (name.Contains("Avatar") || name.Contains("Logo") || name.Contains("Image") || name.Contains("Pic")
            || name.Contains("Url") || name.EndsWith("Path"))
            return $"/upload/mock/{Rnd.Next(1000, 9999)}.png";
        if (name.EndsWith("Code") || name.EndsWith("No"))
        {
            var prefix = entity.Length >= 2 ? entity.Substring(0, 2).ToUpper() : "MOCK";
            return $"{prefix}-2026{DateTime.Now.Month:D2}-{i + 1:D4}";
        }
        if (name.EndsWith("Name") || name.EndsWith("Title")) return GenName(entity, i);
        if (name.EndsWith("Spec") || name.Contains("Model"))
            return $"{Pick1(Specs)}-{Rnd.Next(100, 999)}";
        if (name.Contains("Remark") || name.Contains("Note") || name.Contains("Desc"))
            return Pick1(Remarks);
        if (name.Contains("Unit")) return Pick1(Units);
        var sb = new StringBuilder();
        for (var k = 0; k < 10; k++) sb.Append((char)('a' + Rnd.Next(26)));
        return sb.ToString();
    }

    private static string Person()  => $"{Pick1(Family)}{Pick1(Given)}{(Rnd.NextDouble() < 0.5 ? Pick1(Given) : "")}";
    private static string Phone()   => "1" + "3589"[Rnd.Next(4)] + Rnd.Next(100000000, 999999999).ToString();
    private static string Address() => $"河南省{Pick1(Cities)}市{Pick1(new[] { "金水区", "二七区", "洛龙区", "高新区", "经开区", "中原区" })}{Pick1(Roads)}{Rnd.Next(1, 199)}号";
    private static string Truncate(string v, FsColumnAttribute attr)
    {
        var len = attr?.Length ?? 0;
        if (len > 0 && v.Length > len) v = v.Substring(0, len);
        return v;
    }
}
